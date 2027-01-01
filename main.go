// North is the public TLS-terminated edge. Only /play and /healthz are public.
// An isolated Unity worker owns every simulation. There is no player host.
package main

import (
	"context"
	"crypto/aes"
	"crypto/cipher"
	"crypto/rand"
	"encoding/base64"
	"encoding/binary"
	"encoding/hex"
	"encoding/json"
	"fmt"
	"github.com/coder/websocket"
	"log"
	"net"
	"net/http"
	"os"
	"os/signal"
	"path/filepath"
	"strconv"
	"strings"
	"sync"
	"sync/atomic"
	"syscall"
	"time"
	"unicode"
)

const revision = 12
const seats = 6
const alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ"
const region = "Франкфурт"
const frameMax = 49152
const saveMax = 32768

var le = binary.LittleEndian
var launched = time.Now()

func randomBytes(n int) []byte {
	b := make([]byte, n)
	if _, err := rand.Read(b); err != nil {
		panic(err)
	}
	return b
}
func newCode() string {
	b := randomBytes(8)
	for i := range b {
		b[i] = alphabet[int(b[i])%len(alphabet)]
	}
	return string(b)
}
func clean(s string) string {
	var r []rune
	for _, c := range s {
		if (unicode.IsLetter(c) || unicode.IsDigit(c) || c == ' ' || c == '-' || c == '_') && c <= 65535 {
			r = append(r, c)
			if len(r) == 20 {
				break
			}
		}
	}
	if name := strings.TrimSpace(string(r)); name != "" {
		return name
	}
	return "Лесоруб"
}
func number(key string, fallback, max int) int {
	n, e := strconv.Atoi(os.Getenv(key))
	if e != nil || n < 1 || n > max {
		return fallback
	}
	return n
}

type edge struct {
	sync.Mutex
	rooms    map[string]*party
	clients  map[*peer]bool
	buckets  map[string]*limits
	aead     cipher.AEAD
	binary   string
	limit    int
	location string
	local    bool
	count    atomic.Int32
	recent   map[string]checkpoint
}
type limits struct {
	period              time.Time
	calls, opens, joins int
}
type peer struct {
	h                  *edge
	cancel             context.CancelFunc
	ws                 *websocket.Conn
	out                chan packet
	pulse              chan struct{}
	last               atomic.Pointer[picture]
	party              *party
	slot               int
	name, identity, ip string
	leaving            bool
}
type picture struct {
	tick uint32
	data []byte
}
type packet struct {
	text bool
	data []byte
}
type joinRequest struct {
	Op, Name, Code, Pass, Save string
	V                          int
	Open, Grove                bool
	Map, Notes, Tips           int
}
type card struct {
	Code, Name                                  string
	Count, Day, Tier, Phase, Time, Weather, Map int
}
type party struct {
	h                                                    *edge
	code, id                                             string
	open, ready, running, done, closed, grove            bool
	leader                                               int
	players                                              [seats]*peer
	visitors                                             [seats]string
	created, empty, changed, lastResponse, launchRequest time.Time
	send                                                 chan []byte
	stop                                                 context.CancelFunc
	view                                                 card
	tick                                                 uint32
	latency                                              [seats]uint16
}

func (p *party) size() int {
	n := 0
	for _, p := range p.players {
		if p != nil {
			n++
		}
	}
	return n
}
func (h *edge) allowance(ip string, action int) bool {
	b := h.buckets[ip]
	if b == nil || time.Since(b.period) >= time.Minute {
		b = &limits{period: time.Now()}
		h.buckets[ip] = b
	}
	switch action {
	case 0:
		b.calls++
		return b.calls <= 54
	case 1:
		b.opens++
		return b.opens <= 10
	default:
		b.joins++
		return b.joins <= 32
	}
}
func (p *peer) queue(b packet) {
	select {
	case p.out <- b:
	default:
		p.cancel()
	}
}
func (p *peer) reply(fields map[string]any) { b, _ := json.Marshal(fields); p.queue(packet{true, b}) }
func (p *peer) problem(reason string)       { p.reply(map[string]any{"op": "error", "why": reason}) }
func (p *peer) listing(grove bool) {
	list := make([]card, 0, len(p.h.rooms))
	for _, r := range p.h.rooms {
		// Closed parties never enter the response, even when full or starting up.
		if r.grove != grove || !r.open || r.done || !r.ready || r.leader < 0 || r.players[r.leader] == nil || r.players[r.leader].leaving {
			continue
		}
		v := r.view
		v.Code = r.code
		v.Name = r.players[r.leader].name
		v.Count = r.size()
		list = append(list, v)
	}
	p.reply(map[string]any{"op": "list", "v": revision, "region": p.h.location, "rooms": list, "free": max(0, p.h.limit-int(p.h.count.Load()))})
}
func (p *peer) serve(w http.ResponseWriter, r *http.Request) {
	ws, err := websocket.Accept(w, r, &websocket.AcceptOptions{CompressionMode: websocket.CompressionDisabled})
	if err != nil {
		return
	}
	defer ws.CloseNow()
	ctx, stop := context.WithCancel(r.Context())
	p.cancel = stop
	p.ws = ws
	defer stop()
	ws.SetReadLimit(frameMax)
	h := p.h
	ip, _, _ := net.SplitHostPort(r.RemoteAddr)
	if !h.local {
		// Only trust the last hop inserted by the managed gateway.
		if x := strings.Split(r.Header.Get("X-Forwarded-For"), ","); len(x) > 0 {
			if last := net.ParseIP(strings.TrimSpace(x[len(x)-1])); last != nil {
				ip = last.String()
			}
		}
	}
	p.ip = ip
	h.Lock()
	if len(h.clients) >= 100 || !h.allowance(ip, 0) {
		h.Unlock()
		return
	}
	h.clients[p] = true
	h.Unlock()
	defer func() { h.Lock(); delete(h.clients, p); p.remove(); h.Unlock() }()
	go p.write(ctx)
	window := time.Now()
	control, motion, speech, pings := 0, 0, 0, 0
	for {
		limit, done := context.WithTimeout(ctx, 22*time.Second)
		kind, data, err := ws.Read(limit)
		done()
		if err != nil || len(data) == 0 {
			return
		}
		if time.Since(window) >= time.Second {
			window = time.Now()
			control, motion, speech, pings = 0, 0, 0, 0
		}
		if kind == websocket.MessageText {
			control++
			if control > 6 {
				return
			}
			var req joinRequest
			if json.Unmarshal(data, &req) != nil {
				return
			}
			h.Lock()
			if req.V != revision {
				p.problem("version")
			} else if p.party == nil {
				switch req.Op {
				case "list":
					p.listing(req.Grove)
				case "join", "create", "resume", "quick":
					p.join(req)
				default:
					p.problem("command")
				}
			} else {
				p.manage(req)
			}
			h.Unlock()
			continue
		}
		if data[0] == 10 && len(data) == 7 {
			pings++
			if pings > 8 {
				return
			}
			response := make([]byte, 17)
			copy(response, data[:5])
			h.Lock()
			if p.party != nil && !p.leaving {
				p.party.latency[p.slot] = min(le.Uint16(data[5:]), 5000)
				for i, n := range p.party.latency {
					le.PutUint16(response[5+2*i:], n)
				}
			}
			h.Unlock()
			p.queue(packet{false, response})
			continue
		}
		h.Lock()
		a := p.party
		if a == nil || p.leaving {
			h.Unlock()
			continue
		}
		switch data[0] {
		case 4:
			motion++
			if len(data) == 16 && motion <= 100 && a.running {
				a.post(4, p.slot, data[1:])
			}
		case 5:
			speech++
			if speech <= 62 && len(data) > 3 && len(data) <= 158 && (data[1] == 10 || data[1] == 11) {
				a.post(5, p.slot, data[1:])
			}
		}
		h.Unlock()
		if motion > 145 || speech > 85 {
			return
		}
	}
}
func (p *peer) write(ctx context.Context) {
	defer p.cancel()
	var base []byte
	for {
		var item packet
		select {
		case <-ctx.Done():
			return
		case item = <-p.out:
		case <-p.pulse:
			snap := p.last.Load()
			if snap == nil {
				continue
			}
			item.data = encode(base, snap.data, snap.tick)
			base = snap.data
		}
		typ := websocket.MessageBinary
		if item.text {
			typ = websocket.MessageText
		}
		send, cancel := context.WithTimeout(ctx, 4*time.Second)
		err := p.ws.Write(send, typ, item.data)
		cancel()
		if err != nil {
			return
		}
	}
}
func (p *peer) manage(req joinRequest) {
	a := p.party
	if p.leaving || a.closed {
		return
	}
	switch req.Op {
	case "start":
		if p.slot == a.leader && !a.running && a.ready && !a.done {
			a.running = true
			a.launchRequest = time.Now()
			a.post(6, p.slot, nil)
			a.roster()
		}
	case "leave":
		p.leaving = true
		if a.ready && !a.done {
			a.post(7, p.slot, nil)
		} else {
			p.remove()
			p.reply(map[string]any{"op": "bye"})
		}
	case "save":
		if a.ready && time.Since(a.changed) > time.Second {
			a.changed = time.Now()
			a.post(10, p.slot, nil)
		}
	}
}
func (p *peer) remove() {
	a := p.party
	if a == nil || a.players[p.slot] != p {
		return
	}
	a.players[p.slot] = nil
	a.latency[p.slot] = 0
	p.party = nil
	a.post(3, p.slot, nil)
	if a.size() == 0 {
		a.leader = -1
		a.empty = time.Now()
		if p.leaving || !a.running || a.done {
			a.shutdown()
		}
		return
	}
	if p.slot == a.leader {
		for i, q := range a.players {
			if q != nil {
				a.leader = i
				break
			}
		}
		a.post(8, a.leader, nil)
	}
	a.roster()
}
func (a *party) roster() {
	for i, q := range a.players {
		if q != nil {
			q.reply(map[string]any{"op": "party", "slot": i, "leader": a.leader, "open": a.open, "code": a.code, "id": a.id, "region": a.h.location, "ready": a.ready, "started": a.running})
		}
	}
}
func (a *party) shutdown() {
	if a.closed {
		return
	}
	a.closed = true
	delete(a.h.rooms, a.code)
	a.stop()
	for _, p := range a.players {
		if p != nil {
			p.problem("ended")
		}
	}
}

// A returning player may own an older copy if the rest of the crew
// played on. Prefer the latest sealed copy while this instance is alive.
// Every client also has its own durable copy for restarts and spin-downs.
type checkpoint struct {
	stamp    time.Time
	sealed   []byte
	finished bool
}

func (a *party) remember(data []byte, finished bool) {
	h := a.h
	if h.recent == nil {
		h.recent = make(map[string]checkpoint)
	}
	if _, ok := h.recent[a.id]; !ok && len(h.recent) >= 128 {
		var key string
		var oldest time.Time
		for k, r := range h.recent {
			if key == "" || r.stamp.Before(oldest) {
				key = k
				oldest = r.stamp
			}
		}
		delete(h.recent, key)
	}
	h.recent[a.id] = checkpoint{stamp: time.Now(), sealed: data, finished: finished}
}

type archive struct {
	ID, Code string
	Open     bool
	Grove    bool
	Visitors [seats]string
	Data     []byte
}

func (h *edge) unseal(req joinRequest) (archive, bool) {
	var a archive
	b, err := base64.StdEncoding.DecodeString(req.Save)
	n := h.aead.NonceSize()
	if err != nil || len(b) <= n || len(b) > saveMax {
		return a, false
	}
	body, err := h.aead.Open(nil, b[:n], b[n:], []byte("PineCampaign12"))
	if err != nil || json.Unmarshal(body, &a) != nil || len(a.Data) == 0 {
		return a, false
	}
	for _, v := range a.Visitors {
		if req.Pass == v {
			return a, true
		}
	}
	return a, false
}
func (a *party) seal(data []byte) []byte {
	body, _ := json.Marshal(archive{ID: a.id, Code: a.code, Open: a.open, Grove: a.grove, Visitors: a.visitors, Data: data})
	iv := randomBytes(a.h.aead.NonceSize())
	return a.h.aead.Seal(iv, iv, body, []byte("PineCampaign12"))
}
func (p *peer) join(req joinRequest) {
	h := p.h
	if b, e := hex.DecodeString(req.Pass); e != nil || len(b) != 16 || req.Pass == strings.Repeat("0", 32) {
		p.problem("identity")
		return
	}
	if !h.allowance(p.ip, 2) {
		p.problem("rate")
		return
	}
	var a *party
	var save archive
	if req.Op == "resume" {
		var ok bool
		if save, ok = h.unseal(req); !ok {
			p.problem("save")
			return
		}
		if latest, exists := h.recent[save.ID]; exists {
			if latest.finished {
				p.problem("finished")
				return
			}
			newer, valid := h.unseal(joinRequest{Pass: req.Pass, Save: base64.StdEncoding.EncodeToString(latest.sealed)})
			if valid {
				save = newer
			}
		}
		for _, row := range h.rooms {
			if row.id == save.ID {
				a = row
				break
			}
		}
	} else if req.Op == "join" {
		a = h.rooms[req.Code]
		if a == nil {
			p.problem("missing")
			return
		}
	} else if req.Op == "quick" {
		for _, row := range h.rooms {
			if row.grove != req.Grove || !row.open || !row.ready || row.done || row.size() == 0 || row.size() >= seats {
				continue
			}
			if a == nil || (!row.running && a.running) || (row.running == a.running && row.size() > a.size()) {
				a = row
			}
		}
		if a == nil {
			p.problem("empty")
			return
		}
	}
	// Keep classic rooms playable. Legacy clients cannot draw roots, animals,
	// cables or the new post. A new host may upgrade a saved old flight, but
	// an older client cannot silently downgrade the work of the entire crew.
	if !req.Grove && (save.Grove || a != nil && a.grove) {
		p.problem("version")
		return
	}
	if a == nil {
		if h.count.Load() >= int32(h.limit) {
			p.problem("capacity")
			return
		}
		if !h.allowance(p.ip, 1) {
			p.problem("rate")
			return
		}
		now := time.Now()
		ctx, cancel := context.WithCancel(context.Background())
		a = &party{h: h, code: save.Code, id: save.ID, open: req.Open, grove: req.Grove, leader: -1, created: now, lastResponse: now, visitors: save.Visitors, stop: cancel, send: make(chan []byte, 256)}
		if a.id == "" {
			a.id = hex.EncodeToString(randomBytes(16))
		} else {
			a.open = save.Open
		}
		for a.code == "" || h.rooms[a.code] != nil {
			a.code = newCode()
		}
		h.rooms[a.code] = a
		h.count.Add(1)
		go a.worker(ctx)
		header := []byte{0, byte(req.Map), byte(req.Notes), byte(req.Notes >> 8), byte(req.Tips)}
		if save.Data != nil {
			header[0] = 1
			header = append(header, save.Data...)
		}
		if !a.grove {
			header[0] |= 2
		}
		a.post(1, 0, header)
	}
	if a.done || a.closed {
		p.problem("finished")
		return
	}
	seat := -1
	for i, v := range a.visitors {
		if v == req.Pass {
			if previous := a.players[i]; previous != nil {
				if req.Op != "resume" || previous.leaving {
					p.problem("duplicate")
					return
				}
				// The returning owner authenticated with both the ticket and
				// a server capsule. Retire a half-open connection immediately.
				previous.party = nil
				previous.cancel()
				a.post(3, i, nil)
				a.players[i] = nil
				a.latency[i] = 0
			}
			seat = i
			break
		}
	}
	if seat < 0 {
		for i, v := range a.visitors {
			if a.players[i] == nil && v == "" {
				seat = i
				break
			}
		}
	}
	if seat < 0 {
		for i, v := range a.players {
			if v == nil {
				seat = i
				break
			}
		}
	}
	if seat < 0 {
		p.problem("full")
		return
	}
	p.slot = seat
	p.party = a
	p.name = clean(req.Name)
	p.identity = req.Pass
	a.visitors[seat] = p.identity
	a.players[seat] = p
	a.empty = time.Time{}
	if a.leader < 0 {
		a.leader = seat
	}
	id, _ := hex.DecodeString(p.identity)
	a.roster()
	a.post(2, seat, append(id, p.name...))
	a.post(8, a.leader, nil)
}
func (h *edge) monitor(ctx context.Context) {
	tick := time.NewTicker(2 * time.Second)
	defer tick.Stop()
	for {
		select {
		case <-ctx.Done():
			return
		case now := <-tick.C:
			h.Lock()
			for id, snap := range h.recent {
				if now.Sub(snap.stamp) > 12*time.Hour {
					delete(h.recent, id)
				}
			}
			for ip, l := range h.buckets {
				if now.Sub(l.period) > time.Minute {
					delete(h.buckets, ip)
				}
			}
			for _, a := range h.rooms {
				if !a.empty.IsZero() && now.Sub(a.empty) > 180*time.Second || now.Sub(a.lastResponse) > 75*time.Second || !a.running && now.Sub(a.created) > 25*time.Minute {
					a.shutdown()
				}
			}
			h.Unlock()
		}
	}
}
func main() {
	port := number("PORT", 9117, 65535)
	ip := "127.0.0.1"
	local := os.Getenv("RENDER") != "true" && os.Getenv("NORTH_PUBLIC") != "1"
	key, err := hex.DecodeString(os.Getenv("PINE_SAVE_KEY"))
	if err != nil || len(key) != 32 {
		log.Fatal("PINE_SAVE_KEY must contain a 32-byte deployment key")
	}
	block, _ := aes.NewCipher(key)
	gcm, _ := cipher.NewGCM(block)
	exe := os.Getenv("PINE_WORKER")
	if exe == "" {
		exe = "./world/PineWorld.x86_64"
	}
	abs, err := filepath.Abs(exe)
	if err != nil {
		log.Fatal(err)
	}
	if _, err = os.Stat(abs); err != nil {
		log.Fatal("Missing worker")
	}
	h := &edge{rooms: map[string]*party{}, clients: map[*peer]bool{}, buckets: map[string]*limits{}, aead: gcm, binary: abs, local: local, limit: number("PINE_ROOMS", 2, 12), location: region}
	if !local {
		ip = "0.0.0.0"
	} else {
		h.location = "Локальный тест"
	}
	handlers := http.NewServeMux()
	handlers.HandleFunc("GET /healthz", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Cache-Control", "no-store")
		w.Header().Set("Content-Type", "application/json")
		fmt.Fprintf(w, "{\"version\":%d,\"uptime\":%d,\"workers\":%d,\"build\":5}", revision, int(time.Since(launched).Seconds()), h.count.Load())
	})
	handlers.HandleFunc("GET /play", func(w http.ResponseWriter, r *http.Request) {
		(&peer{h: h, slot: -1, out: make(chan packet, 96), pulse: make(chan struct{}, 1)}).serve(w, r)
	})
	server := &http.Server{Addr: fmt.Sprintf("%s:%d", ip, port), Handler: handlers, ReadHeaderTimeout: 6 * time.Second, IdleTimeout: 30 * time.Second, MaxHeaderBytes: 8192}
	ctx, stop := signal.NotifyContext(context.Background(), os.Interrupt, syscall.SIGTERM)
	defer stop()
	go h.monitor(ctx)
	go func() {
		<-ctx.Done()
		h.Lock()
		for _, a := range h.rooms {
			a.shutdown()
		}
		h.Unlock()
		server.Close()
	}()
	log.Printf("NORTH ready r%d capacity=%d port=%d", revision, h.limit, port)
	if e := server.ListenAndServe(); e != nil && e != http.ErrServerClosed {
		log.Fatal(e)
	}
}
