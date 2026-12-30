package main

import (
	"context"
	"crypto/aes"
	"crypto/cipher"
	"encoding/base64"
	"encoding/hex"
	"net/http"
	"net/http/httptest"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func sandbox(t *testing.T) *edge {
	t.Helper()
	bin, e := filepath.Abs("../../Builds/WorldWindows/PineWorld.exe")
	if e != nil {
		t.Fatal(e)
	}
	key := randomBytes(32)
	block, _ := aes.NewCipher(key)
	gcm, _ := cipher.NewGCM(block)
	return &edge{rooms: map[string]*party{}, clients: map[*peer]bool{}, buckets: map[string]*limits{}, aead: gcm, binary: bin, local: true, limit: 3, location: "Проверка"}
}
func TestArchive(t *testing.T) {
	h := sandbox(t)
	key := hex.EncodeToString(randomBytes(16))
	a := &party{h: h, code: newCode(), id: "test", open: false, visitors: [seats]string{key}}
	raw := a.seal([]byte("hello"))
	open := func(k string) bool {
		_, ok := h.unseal(joinRequest{Pass: k, Save: base64.StdEncoding.EncodeToString(raw)})
		return ok
	}
	if !open(key) || open("no") {
		t.Fatal("unrelated ticket")
	}
	raw[len(raw)-1] ^= 1
	if open(key) {
		t.Fatal("corrupt archive")
	}
}
func TestWorld(t *testing.T) {
	if os.Getenv("NORTH_TEST") != "1" {
		t.Skip("needs Windows server build and Node.js 22+")
	}
	h := sandbox(t)
	ctx, stop := context.WithTimeout(context.Background(), 4*time.Minute)
	defer stop()
	go h.monitor(ctx)
	s := httptest.NewServer(http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.URL.Path != "/play" {
			http.NotFound(w, r)
			return
		}
		(&peer{h: h, slot: -1, out: make(chan packet, 96), pulse: make(chan struct{}, 1)}).serve(w, r)
	}))
	defer s.Close()
	defer func() {
		h.Lock()
		for _, a := range h.rooms {
			a.shutdown()
		}
		h.Unlock()
	}()
	url := "ws" + strings.TrimPrefix(s.URL, "http") + "/play"
	args := []string{"../../Checks/TestNorth.mjs", url}
	if os.Getenv("NORTH_PUBLIC_TEST") == "1" {
		args = append(args, "--open")
	}
	cmd := exec.CommandContext(ctx, "node", args...)
	if os.Getenv("NORTH_NETPROBE") != "" {
		cmd = exec.CommandContext(ctx, "pwsh", "-NoProfile", "-File", "../../Checks/ProbeNorth.ps1", "-Endpoint", url, "-Players", os.Getenv("NORTH_NETPROBE"))
		if os.Getenv("NORTH_RECOVERY") == "1" {
			cmd.Args = append(cmd.Args, "-BreakLink")
		}
		if os.Getenv("NORTH_RENDER") == "1" {
			cmd.Args = append(cmd.Args, "-Graphics")
		}
	}
	cmd.Stdout = os.Stdout
	cmd.Stderr = os.Stderr
	if e := cmd.Run(); e != nil {
		t.Fatal(e)
	}
}
