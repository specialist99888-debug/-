package main

import (
	"github.com/pion/webrtc/v4"
	"testing"
)

func TestSignalBox(t *testing.T) {
	room := makeRoom(randomID())
	src, id := "brg-"+randomID(), "dc_"+randomID()
	offer := webrtc.SessionDescription{Type: webrtc.SDPTypeOffer, SDP: "local test"}
	msg, err := room.seal(src, room.hostID, "OFFER", id, offer)
	if err != nil {
		t.Fatal(err)
	}
	msg.Src = src
	value, ok := room.open(room.hostID, msg)
	if !ok || value.Description.SDP != offer.SDP {
		t.Fatal("could not read our own offer")
	}
	if _, ok = makeRoom(randomID()).open(room.hostID, msg); ok {
		t.Fatal("unrelated room")
	}
}
