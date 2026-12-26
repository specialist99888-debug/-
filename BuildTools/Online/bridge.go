// A link has a private loopback socket and a single unordered, non-retrying
// data channel. Tugboat retains ownership of ordering and reliable delivery.
package main

import (
	"context"
	"github.com/pion/webrtc/v4"
	"net"
	"strings"
	"sync/atomic"
	"time"
)

const maxDatagram = 1536

var loopback = net.IPv4(127, 0, 0, 1)

type link struct {
	ctx    context.Context
	cancel context.CancelFunc
	pc     *webrtc.PeerConnection
	dc     *webrtc.DataChannel
	udp    *net.UDPConn
	target atomic.Pointer[net.UDPAddr]
	ready  chan struct{}
}

// Rooms by code must not silently use the same Radmin subnet that
// people switched away from. No interface or operating system route is
// changed. Explicit LAN invitations still use the chosen adapter.
func roomInterface(name string) bool {
	return !strings.Contains(strings.ToLower(name), "radmin vpn")
}

func (r *room) newLink(parent context.Context, serverPort int) (*link, error) {
	engine := webrtc.SettingEngine{}
	engine.SetNetworkTypes([]webrtc.NetworkType{webrtc.NetworkTypeUDP4, webrtc.NetworkTypeUDP6})
	engine.SetIncludeLoopbackCandidate(r.local)
	engine.SetInterfaceFilter(roomInterface)
	// Local QA never does DNS, STUN or network discovery outside localhost.
	if r.local {
		engine.SetIPFilter(func(address net.IP) bool { return address.IsLoopback() })
		engine.SetNetworkTypes([]webrtc.NetworkType{webrtc.NetworkTypeUDP4})
	}
	engine.SetICETimeouts(5*time.Second, 13*time.Second, 1500*time.Millisecond)
	engine.SetSTUNGatherTimeout(2200 * time.Millisecond)
	engine.SetSCTPMaxMessageSize(2048)
	engine.SetSCTPMaxReceiveBufferSize(256 << 10)
	if err := engine.SetICERenomination(); err != nil {
		return nil, err
	}
	api := webrtc.NewAPI(webrtc.WithSettingEngine(engine))
	pc, err := api.NewPeerConnection(webrtc.Configuration{ICEServers: r.ice})
	if err != nil {
		return nil, err
	}
	ok := false
	defer func() {
		if !ok {
			pc.Close()
		}
	}()
	// Both endpoints create the same channel, so an unexpected remote label
	// can never result in an additional local port.
	no, yes, zero := false, true, uint16(0)
	dc, err := pc.CreateDataChannel("resin-udp", &webrtc.DataChannelInit{
		Ordered: &no, MaxRetransmits: &zero, Negotiated: &yes, ID: &zero,
	})
	if err != nil {
		return nil, err
	}
	udp, err := net.ListenUDP("udp4", &net.UDPAddr{IP: loopback})
	if err != nil {
		return nil, err
	}
	ctx, cancel := context.WithCancel(parent)
	l := &link{ctx: ctx, cancel: cancel, pc: pc, dc: dc, udp: udp, ready: make(chan struct{})}
	if serverPort > 0 {
		l.target.Store(&net.UDPAddr{IP: loopback, Port: serverPort})
	}
	dc.OnOpen(func() { close(l.ready) })
	dc.OnClose(cancel)
	dc.OnError(func(error) { cancel() })
	dc.OnMessage(func(m webrtc.DataChannelMessage) {
		destination := l.target.Load()
		if m.IsString || len(m.Data) == 0 || len(m.Data) > maxDatagram || destination == nil {
			return
		}
		_, _ = udp.WriteToUDP(m.Data, destination)
	})
	pc.OnConnectionStateChange(func(s webrtc.PeerConnectionState) {
		if s == webrtc.PeerConnectionStateFailed || s == webrtc.PeerConnectionStateClosed {
			cancel()
		}
	})
	go func() {
		<-ctx.Done()
		udp.Close()
		pc.Close()
	}()
	go l.forward()
	ok = true
	return l, nil
}
func (l *link) forward() {
	defer l.cancel()
	var buf [maxDatagram + 1]byte
	for {
		n, source, err := l.udp.ReadFromUDP(buf[:])
		if err != nil {
			return
		}
		if n < 1 || n > maxDatagram || !source.IP.Equal(loopback) {
			continue
		}
		l.target.CompareAndSwap(nil, source)
		if source.Port != l.target.Load().Port || l.dc.ReadyState() != webrtc.DataChannelStateOpen {
			continue
		}
		// Never allow a congested path to accumulate a multi-second backlog.
		if l.dc.BufferedAmount() > 32<<10 {
			continue
		}
		if err = l.dc.Send(buf[:n]); err != nil {
			return
		}
	}
}
func (l *link) port() int { return l.udp.LocalAddr().(*net.UDPAddr).Port }
func (l *link) local(answer bool) (webrtc.SessionDescription, error) {
	var d webrtc.SessionDescription
	var err error
	if answer {
		d, err = l.pc.CreateAnswer(nil)
	} else {
		d, err = l.pc.CreateOffer(nil)
	}
	if err != nil {
		return d, errLink
	}
	done := webrtc.GatheringCompletePromise(l.pc)
	if err = l.pc.SetLocalDescription(d); err != nil {
		return d, errLink
	}
	// An unresponsive STUN endpoint need not delay known LAN candidates.
	select {
	case <-done:
	case <-time.After(2850 * time.Millisecond):
	case <-l.ctx.Done():
		return d, errLink
	}
	ready := l.pc.LocalDescription()
	if ready == nil {
		return d, errLink
	}
	return *ready, nil
}
func (l *link) wait() error {
	select {
	case <-l.ready:
		return nil
	case <-l.ctx.Done():
		return errLink
	case <-time.After(12 * time.Second):
		return errLink
	}
}
