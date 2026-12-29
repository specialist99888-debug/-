package main

import (
	"context"
	"crypto/subtle"
	"encoding/hex"
	"io"
	"log"
	"net"
	"os"
	"os/exec"
	"path/filepath"
	"time"
)

func (a *party) post(kind, slot int, data []byte) {
	if a.closed {
		return
	}
	b := make([]byte, len(data)+4)
	le.PutUint16(b, uint16(len(data)+2))
	b[2] = byte(kind)
	b[3] = byte(slot)
	copy(b[4:], data)
	select {
	case a.send <- b:
	default:
		a.shutdown()
	}
}
func (a *party) worker(ctx context.Context) {
	h := a.h
	start := time.Now()
	defer func() {
		h.Lock()
		a.shutdown()
		h.count.Add(-1)
		h.Unlock()
		log.Printf("world stopped lifetime=%ds", int(time.Since(start).Seconds()))
	}()
	listener, e := net.Listen("tcp4", "127.0.0.1:0")
	if e != nil {
		return
	}
	defer listener.Close()
	token := hex.EncodeToString(randomBytes(24))
	port := listener.Addr().String()
	file := "-"
	if h.local {
		if dir := os.Getenv("NORTH_LOGS"); dir != "" {
			file = filepath.Join(dir, "world-"+hex.EncodeToString(randomBytes(4))+".log")
		}
	}
	run, stop := context.WithCancel(ctx)
	defer stop()
	cmd := exec.CommandContext(run, h.binary, "-batchmode", "-nographics", "-noaudio", "-job-worker-count", "1", "-logFile", file)
	hideWindow(cmd)
	cmd.Dir = filepath.Dir(h.binary)
	// Never forward deployment credentials or the archive encryption key to workers.
	cmd.Env = []string{"PINE_PIPE=" + port, "PINE_TOKEN=" + token}
	for _, name := range []string{"PATH", "SystemRoot", "WINDIR", "TEMP", "TMP", "USERPROFILE", "USER", "LOGNAME", "HOME", "APPDATA", "LOCALAPPDATA", "LANG", "LD_LIBRARY_PATH", "XDG_RUNTIME_DIR"} {
		if val := os.Getenv(name); val != "" {
			cmd.Env = append(cmd.Env, name+"="+val)
		}
	}
	cmd.Stdout = os.Stdout
	cmd.Stderr = os.Stderr
	if e := cmd.Start(); e != nil {
		log.Printf("unable to start world: %v", e)
		return
	}
	go func() {
		err := cmd.Wait()
		if run.Err() == nil {
			if err != nil {
				log.Printf("simulation exited after %s: %v", time.Since(start), err)
			} else {
				log.Printf("simulation closed before shutdown after %s", time.Since(start))
			}
		}
		stop()
	}()
	go func() { <-run.Done(); listener.Close() }()
	tcp := listener.(*net.TCPListener)
	tcp.SetDeadline(time.Now().Add(60 * time.Second))
	// A platform readiness probe must not be mistaken for the child process.
	var c *net.TCPConn
	for {
		c, e = tcp.AcceptTCP()
		if e != nil {
			if run.Err() == nil {
				log.Printf("simulation startup timeout: %v", e)
			}
			return
		}
		c.SetReadDeadline(time.Now().Add(2 * time.Second))
		buf := make([]byte, len(token))
		if _, e := io.ReadFull(c, buf); e == nil && subtle.ConstantTimeCompare(buf, []byte(token)) == 1 {
			break
		}
		c.Close()
	}
	defer c.Close()
	listener.Close()
	c.SetNoDelay(true)
	go func() { <-run.Done(); c.Close() }()
	log.Printf("simulation connected in %dms", time.Since(start).Milliseconds())
	go func() {
		defer stop()
		for {
			select {
			case <-run.Done():
				return
			case m := <-a.send:
				c.SetWriteDeadline(time.Now().Add(6 * time.Second))
				if _, e := c.Write(m); e != nil {
					return
				}
			}
		}
	}()
	var hdr [2]byte
	for {
		c.SetReadDeadline(time.Now().Add(65 * time.Second))
		if _, e := io.ReadFull(c, hdr[:]); e != nil {
			if run.Err() == nil {
				log.Printf("simulation link closed: %v", e)
			}
			return
		}
		n := int(le.Uint16(hdr[:]))
		if n < 2 || n > frameMax {
			return
		}
		msg := make([]byte, n)
		if _, e := io.ReadFull(c, msg); e != nil {
			return
		}
		h.Lock()
		if msg[0] == 1 && !a.ready {
			log.Printf("world ready in %dms", time.Since(start).Milliseconds())
		}
		a.incoming(msg[0], msg[1], msg[2:])
		h.Unlock()
	}
}
func (a *party) incoming(kind, mask byte, data []byte) {
	if a.closed {
		return
	}
	a.lastResponse = time.Now()
	var snap *picture
	var message []byte
	switch kind {
	case 1:
		if len(data) < 64 || data[0] != 1 || len(data) > 16384 {
			a.shutdown()
			return
		}
		if !a.ready {
			a.ready = true
			a.roster()
		}
		a.tick++
		snap = &picture{a.tick, data}
	case 2, 3:
		if len(data) > 2048 {
			return
		}
		message = append([]byte{2}, data...)
	case 4:
		message = append([]byte{3}, data...)
	case 5:
		if len(data) < 12 || len(data) > 20000 {
			a.shutdown()
			return
		}
		// A capsule is only ever sent to players in the session that produced it.
		message = append([]byte{5}, data[:10]...)
		capsule := a.seal(data[10:])
		a.remember(capsule, false)
		message = append(message, capsule...)
	case 6:
		if len(data) != 12 {
			return
		}
		a.view.Day = int(data[0])
		a.view.Tier = int(le.Uint32(data[1:]))
		a.view.Time = int(le.Uint32(data[5:]))
		a.view.Phase = int(data[9])
		if a.running && a.view.Phase == 0 && time.Since(a.launchRequest) > time.Second {
			a.running = false
			a.roster()
		}
		a.view.Map = int(data[10])
		a.view.Weather = int(data[11])
		return
	case 7:
		a.done = true
		a.remember(nil, true)
		message = []byte{7}
	case 8:
		for _, q := range a.players {
			if q != nil {
				q.problem("save")
			}
		}
		a.shutdown()
		return
	case 9:
		for i, q := range a.players {
			if q != nil && q.leaving && mask&(1<<i) != 0 {
				// The last save is already queued. Release this seat before
				// the ack, even if a reverse proxy holds the old socket open.
				q.remove()
				q.reply(map[string]any{"op": "bye"})
			}
		}
		return
	default:
		return
	}
	for i, p := range a.players {
		if p == nil || mask&(1<<i) == 0 {
			continue
		}
		if snap != nil {
			p.last.Store(snap)
			select {
			case p.pulse <- struct{}{}:
			default:
			}
		} else if kind != 4 || len(p.out) < 24 {
			p.queue(packet{false, message})
		}
	}
}
