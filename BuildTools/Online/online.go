package main

import (
	"bufio"
	"context"
	"encoding/base64"
	"errors"
	"fmt"
	"github.com/pion/webrtc/v4"
	"os"
	"strconv"
	"strings"
	"sync"
	"time"
)

type reportFunc func(string, int)
type sessions struct {
	guard   sync.Mutex
	current map[string]bool
	recent  []string
}

// Keep a slot for a full-room response. FishNet authenticates every seat
// again, enforces the six-worker limit and rejects an incorrect game version.
func (s *sessions) add(peer, id string) bool {
	s.guard.Lock()
	defer s.guard.Unlock()
	if s.current == nil {
		s.current = make(map[string]bool)
	}
	if len(s.current) >= 8 || s.current[peer] {
		return false
	}
	for _, v := range s.recent {
		if v == id {
			return false
		}
	}
	s.current[peer] = true
	if len(s.recent) >= 128 {
		s.recent = s.recent[1:]
	}
	s.recent = append(s.recent, id)
	return true
}
func (s *sessions) remove(peer string) {
	s.guard.Lock()
	defer s.guard.Unlock()
	delete(s.current, peer)
}

func (r *room) accept(ctx context.Context, conn *signal, port int, offer handshake) {
	peer, err := r.newLink(ctx, port)
	if err != nil {
		return
	}
	defer peer.cancel()
	if peer.pc.SetRemoteDescription(offer.Description) != nil {
		return
	}
	desc, err := peer.local(true)
	if err != nil {
		return
	}
	answer, err := r.seal(conn.id, offer.From, "ANSWER", offer.Connection, desc)
	if err != nil || conn.write(ctx, answer) != nil || peer.wait() != nil {
		return
	}
	<-peer.ctx.Done()
}
func (r *room) serve(ctx context.Context, port int, report reportFunc) error {
	var clients sessions
	started, offline := false, false
	delay := time.Second
	for ctx.Err() == nil {
		sc, cancel := context.WithCancel(ctx)
		conn, err := connect(sc, r, r.hostID)
		if err == nil {
			report("READY", port)
			started = true
			offline = false
			delay = time.Second
			for {
				m, readerr := conn.read(sc)
				if readerr != nil {
					break
				}
				if m.Type != "OFFER" || len(m.Src) != 36 || !strings.HasPrefix(m.Src, "brg-") {
					continue
				}
				offer, ok := r.open(conn.id, m)
				if !ok || offer.Description.Type != webrtc.SDPTypeOffer || !clients.add(offer.From, offer.Connection) {
					continue
				}
				// Existing links outlive a reconnect to the rendezvous service.
				go func() {
					defer clients.remove(offer.From)
					r.accept(ctx, conn, port, offer)
				}()
			}
			conn.ws.CloseNow()
		}
		cancel()
		if ctx.Err() != nil {
			return nil
		}
		if !started && delay >= 2*time.Second {
			return errService
		}
		if !offline && started {
			report("RETRY", 0)
			offline = true
		}
		select {
		case <-time.After(delay):
		case <-ctx.Done():
			return nil
		}
		delay = min(delay*2, 12*time.Second)
	}
	return nil
}
func (r *room) offer(ctx context.Context, l *link, desc webrtc.SessionDescription) error {
	ctx, cancel := context.WithTimeout(ctx, 13*time.Second)
	defer cancel()
	conn, err := connect(ctx, r, "brg-"+randomID())
	if err != nil {
		return err
	}
	defer conn.ws.CloseNow()
	id := "dc_" + randomID()
	req, err := r.seal(conn.id, r.hostID, "OFFER", id, desc)
	if err != nil {
		return err
	}
	if err = conn.write(ctx, req); err != nil {
		return err
	}
	for {
		msg, receiveErr := conn.read(ctx)
		if receiveErr != nil {
			if ctx.Err() != nil {
				return errRoom
			}
			return errService
		}
		if msg.Type == "EXPIRE" || msg.Type == "LEAVE" {
			return errRoom
		}
		if msg.Type != "ANSWER" || msg.Src != r.hostID {
			continue
		}
		reply, ok := r.open(conn.id, msg)
		if !ok || reply.Connection != id || reply.Description.Type != webrtc.SDPTypeAnswer {
			continue
		}
		if l.pc.SetRemoteDescription(reply.Description) != nil {
			return errLink
		}
		return nil
	}
}
func (r *room) join(ctx context.Context, report reportFunc) error {
	peer, err := r.newLink(ctx, 0)
	if err != nil {
		return errLink
	}
	defer peer.cancel()
	desc, err := peer.local(false)
	if err != nil {
		return err
	}
	if err = r.offer(ctx, peer, desc); err != nil {
		return err
	}
	if err = peer.wait(); err != nil {
		return err
	}
	report("READY", peer.port())
	<-peer.ctx.Done()
	if ctx.Err() != nil {
		return nil
	}
	return errLink
}

func report(name string, value int) { fmt.Printf("%s %d\n", name, value) }
func run() int {
	// Only the game knows the ephemeral room code. Never use command-line
	// arguments, environment variables, files or the console for that secret.
	if len(os.Args) != 2 || os.Args[1] != "--pipe" {
		return 2
	}
	for _, file := range []*os.File{os.Stdin, os.Stdout} {
		st, err := file.Stat()
		if err != nil || st.Mode()&os.ModeNamedPipe == 0 {
			return 2
		}
	}
	scanner := bufio.NewScanner(os.Stdin)
	scanner.Buffer(make([]byte, 128), 256)
	if !scanner.Scan() {
		return 2
	}
	args := strings.Fields(scanner.Text())
	if len(args) != 3 || len(args[2]) != 22 {
		return 2
	}
	raw, err := base64.RawURLEncoding.DecodeString(args[2])
	if err != nil || len(raw) != 16 {
		return 2
	}
	port, err := strconv.Atoi(args[1])
	if err != nil || port < 0 || port > 65535 {
		return 2
	}
	if (args[0] != "HOST" || port < 1024) && (args[0] != "JOIN" || port != 0) {
		return 2
	}
	r := makeRoom(args[2])
	ctx, cancel := context.WithCancel(context.Background())
	defer cancel()
	// EOF on either a graceful exit or parent process loss releases all peers.
	go func() {
		for scanner.Scan() {
			if scanner.Text() != "+" {
				break
			}
		}
		cancel()
	}()
	if port > 0 {
		err = r.serve(ctx, port, report)
	} else {
		err = r.join(ctx, report)
	}
	if ctx.Err() != nil || err == nil {
		return 0
	}
	switch {
	case errors.Is(err, errRoom):
		return 12
	case errors.Is(err, errLink):
		return 13
	default:
		return 11
	}
}
func main() { os.Exit(run()) }
