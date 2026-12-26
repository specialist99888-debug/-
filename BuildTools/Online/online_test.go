package main

import (
	"bytes"
	"context"
	"encoding/json"
	"github.com/coder/websocket"
	"net"
	"net/http"
	"net/http/httptest"
	"os"
	"strings"
	"sync"
	"testing"
	"time"
)

func testBroker(t *testing.T) string {
	var gate sync.Mutex
	peers := make(map[string]*websocket.Conn)
	server := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		id := r.URL.Query().Get("id")
		ws, err := websocket.Accept(w, r, nil)
		if err != nil {
			return
		}
		defer ws.CloseNow()
		gate.Lock()
		peers[id] = ws
		gate.Unlock()
		defer func() { gate.Lock(); delete(peers, id); gate.Unlock() }()
		ctx := r.Context()
		if ws.Write(ctx, websocket.MessageText, []byte("{\"type\":\"OPEN\"}")) != nil {
			return
		}
		for {
			_, b, e := ws.Read(ctx)
			if e != nil {
				return
			}
			var m message
			if json.Unmarshal(b, &m) != nil || m.Type == "HEARTBEAT" {
				continue
			}
			m.Src = id
			gate.Lock()
			dest := peers[m.Dst]
			gate.Unlock()
			if dest == nil {
				dest = ws
				m = message{Type: "EXPIRE"}
			}
			payload, _ := json.Marshal(m)
			if dest.Write(ctx, websocket.MessageText, payload) != nil {
				return
			}
		}
	}))
	t.Cleanup(server.Close)
	return "ws" + strings.TrimPrefix(server.URL, "http")
}
func TestLocalGroup(t *testing.T) {
	room := makeRoom(randomID())
	room.local = true
	room.ice = nil
	room.endpoint = testBroker(t)
	exercise(t, room, 5)
}
func TestPublicPeer(t *testing.T) {
	if os.Getenv("RESIN_PEER_TEST") != "1" {
		t.Skip("requires explicit public signaling test")
	}
	room := makeRoom(randomID())
	exercise(t, room, 1)
}
func exercise(t *testing.T, r *room, clients int) {
	ctx, cancel := context.WithTimeout(context.Background(), 32*time.Second)
	defer cancel()
	start := time.Now()
	server, err := net.ListenUDP("udp4", &net.UDPAddr{IP: loopback})
	if err != nil {
		t.Fatal(err)
	}
	defer server.Close()
	ready := make(chan int, 8)
	failures := make(chan error, 8)
	report := func(kind string, port int) {
		if kind == "READY" {
			ready <- port
		}
	}
	wait := func() int {
		select {
		case <-ctx.Done():
			t.Fatal("waiting for connection")
		case err := <-failures:
			t.Fatal("connection error", err)
		case port := <-ready:
			return port
		}
		return 0
	}
	go func() { failures <- r.serve(ctx, server.LocalAddr().(*net.UDPAddr).Port, report) }()
	wait()
	for i := 0; i < clients; i++ {
		go func() { failures <- r.join(ctx, report) }()
	}
	ports := make([]int, clients)
	for i := range ports {
		ports[i] = wait()
	}
	t.Log("data channels ready", len(ports), time.Since(start).Round(time.Millisecond))
	for i, port := range ports {
		client, e := net.ListenUDP("udp4", &net.UDPAddr{IP: loopback})
		if e != nil {
			t.Fatal(e)
		}
		defer client.Close()
		var buf [1600]byte
		dest := &net.UDPAddr{IP: loopback, Port: port}
		start = time.Now()
		for test := 0; test < 24; test++ {
			data := bytes.Repeat([]byte{byte(i + 1), byte(test)}, 20+test*29)
			server.SetReadDeadline(time.Now().Add(2 * time.Second))
			if _, e = client.WriteToUDP(data, dest); e != nil {
				t.Fatal(e)
			}
			n, remote, err := server.ReadFromUDP(buf[:])
			if err != nil || !bytes.Equal(buf[:n], data) {
				t.Fatal("UDP to host", test, err)
			}
			client.SetReadDeadline(time.Now().Add(2 * time.Second))
			if _, e = server.WriteToUDP(data, remote); e != nil {
				t.Fatal(e)
			}
			n, _, err = client.ReadFromUDP(buf[:])
			if err != nil || !bytes.Equal(buf[:n], data) {
				t.Fatal("UDP to guest", test, err)
			}
		}
		t.Log("client", i+1, "mean local round trip", (time.Since(start) / 24).Round(time.Microsecond))
	}
	cancel()
	for i := 0; i <= clients; i++ {
		select {
		case <-failures:
		case <-time.After(1500 * time.Millisecond):
			t.Fatal("helper failed to shut down")
		}
	}
}

func TestRoomInterface(t *testing.T) {
	for _, name := range []string{"Radmin VPN", "Famatech RADMIN VPN Ethernet Adapter", "Radmin VPN #2"} {
		if roomInterface(name) {
			t.Fatal("internet room used the alternate LAN")
		}
	}
	for _, name := range []string{"Ethernet", "Wi-Fi", "tun0", "lo", "Подключение по локальной сети"} {
		if !roomInterface(name) {
			t.Fatal("unrelated adapter blocked")
		}
	}
}
