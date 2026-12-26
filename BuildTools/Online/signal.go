// PeerServer Cloud handles rendezvous only. No chat, gameplay, display names,
// invitation secrets or private ICE addresses are sent through the rendezvous socket.
package main

import (
	"bytes"
	"compress/flate"
	"context"
	"crypto/rand"
	"crypto/sha256"
	"encoding/hex"
	"encoding/json"
	"errors"
	"github.com/coder/websocket"
	"github.com/pion/webrtc/v4"
	"golang.org/x/crypto/nacl/secretbox"
	"io"
	"net/url"
	"strings"
	"time"
)

const peerServer = "wss://0.peerjs.com/peerjs"

var errService = errors.New("service")
var errRoom = errors.New("room")
var errBusy = errors.New("busy")
var errLink = errors.New("link")

type room struct {
	endpoint string
	hostID   string
	key      [32]byte
	ice      []webrtc.ICEServer
	local    bool
}

func makeRoom(code string) *room {
	h := sha256.Sum256([]byte("blackresin/route/1/" + code))
	return &room{
		endpoint: peerServer,
		hostID:   "br17-" + hex.EncodeToString(h[:16]),
		key:      sha256.Sum256([]byte("blackresin/signal/1/" + code)),
		ice:      []webrtc.ICEServer{{URLs: []string{"stun:stun.cloudflare.com:3478", "stun:stun.l.google.com:19302"}}},
	}
}
func randomID() string {
	b := make([]byte, 16)
	if _, err := rand.Read(b); err != nil {
		panic(err)
	}
	return hex.EncodeToString(b)
}

type message struct {
	Type    string          `json:"type"`
	Src     string          `json:"src,omitempty"`
	Dst     string          `json:"dst,omitempty"`
	Payload json.RawMessage `json:"payload,omitempty"`
}
type linkData struct {
	Type          string                    `json:"type"`
	Connection    string                    `json:"connectionId"`
	Box           []byte                    `json:"metadata"`
	Label         string                    `json:"label"`
	Serialization string                    `json:"serialization"`
	Description   webrtc.SessionDescription `json:"sdp"`
}
type handshake struct {
	From, To, Type, Connection string
	Description                webrtc.SessionDescription
}

// Bind the public description to its invitation and both ephemeral peers.
// Only the two invited players receive the private ICE address list.
func descriptionID(src, dst, kind, id string, d webrtc.SessionDescription) [32]byte {
	return sha256.Sum256([]byte(src + "\x00" + dst + "\x00" + kind + "\x00" + id + "\x00" + d.Type.String() + "\x00" + d.SDP))
}
func (r *room) seal(src, dst, kind, id string, d webrtc.SessionDescription) (message, error) {
	var nonce [24]byte
	if _, err := rand.Read(nonce[:]); err != nil {
		return message{}, err
	}
	initial := d
	var lines, candidates []string
	for _, line := range strings.Split(d.SDP, "\r\n") {
		if strings.HasPrefix(line, "a=candidate:") || line == "a=end-of-candidates" {
			candidates = append(candidates, line)
		} else {
			lines = append(lines, line)
		}
	}
	initial.SDP = strings.Join(lines, "\r\n")
	digest := descriptionID(src, dst, kind, id, initial)
	var packed bytes.Buffer
	w, err := flate.NewWriter(&packed, flate.BestSpeed)
	if err != nil {
		return message{}, err
	}
	if _, err = w.Write([]byte(strings.Join(candidates, "\r\n"))); err != nil {
		return message{}, err
	}
	if err = w.Close(); err != nil {
		return message{}, err
	}
	plain := append(digest[:], packed.Bytes()...)
	box := secretbox.Seal(nonce[:], plain, &nonce, &r.key)
	payload, err := json.Marshal(linkData{"data", id, box, "resin-udp", "raw", initial})
	return message{Type: kind, Dst: dst, Payload: payload}, err
}
func (r *room) open(to string, m message) (handshake, bool) {
	var env linkData
	if len(m.Src) > 50 || len(m.Payload) > 32768 || json.Unmarshal(m.Payload, &env) != nil || env.Type != "data" ||
		len(env.Connection) != 35 || len(env.Box) < 72 {
		return handshake{}, false
	}
	var n [24]byte
	copy(n[:], env.Box[:24])
	p, ok := secretbox.Open(nil, env.Box[24:], &n, &r.key)
	digest := descriptionID(m.Src, to, m.Type, env.Connection, env.Description)
	if !ok || len(p) < 32 || !bytes.Equal(p[:32], digest[:]) {
		return handshake{}, false
	}
	d := env.Description
	reader := flate.NewReader(bytes.NewReader(p[32:]))
	defer reader.Close()
	candidates, err := io.ReadAll(io.LimitReader(reader, 16385))
	if err != nil || len(candidates) > 16384 {
		return handshake{}, false
	}
	if len(candidates) > 0 {
		d.SDP += string(candidates) + "\r\n"
	}
	return handshake{m.Src, to, m.Type, env.Connection, d}, true
}

type signal struct {
	ws *websocket.Conn
	id string
}

func connect(ctx context.Context, r *room, id string) (*signal, error) {
	dial, stop := context.WithTimeout(ctx, 9*time.Second)
	defer stop()
	params := url.Values{"key": {"peerjs"}, "id": {id}, "token": {randomID()}, "version": {"1.5.5"}}
	ws, _, err := websocket.Dial(dial, r.endpoint+"?"+params.Encode(), nil)
	if err != nil {
		return nil, errService
	}
	ws.SetReadLimit(48 << 10)
	s := &signal{ws, id}
	hello, err := s.read(dial)
	if err != nil || hello.Type != "OPEN" {
		ws.CloseNow()
		if hello.Type == "ID-TAKEN" {
			return nil, errBusy
		}
		return nil, errService
	}
	go func() {
		tick := time.NewTicker(5 * time.Second)
		defer tick.Stop()
		for {
			select {
			case <-ctx.Done():
				ws.CloseNow()
				return
			case <-tick.C:
				if s.write(ctx, message{Type: "HEARTBEAT"}) != nil {
					ws.CloseNow()
					return
				}
			}
		}
	}()
	return s, nil
}
func (s *signal) read(ctx context.Context) (message, error) {
	var msg message
	_, b, err := s.ws.Read(ctx)
	if err != nil || json.Unmarshal(b, &msg) != nil {
		return msg, errService
	}
	return msg, nil
}
func (s *signal) write(ctx context.Context, m message) error {
	p, err := json.Marshal(m)
	if err != nil {
		return err
	}
	deadline, cancel := context.WithTimeout(ctx, 4*time.Second)
	defer cancel()
	if err = s.ws.Write(deadline, websocket.MessageText, p); err != nil {
		return errService
	}
	return nil
}
