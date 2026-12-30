package main

import (
	"bytes"
	"compress/flate"
	"sync"
)

// Each socket has its own baseline. A slow receiver skips old pictures,
// never the changes that they contained. Edges and sound are independent.
var compressors = sync.Pool{New: func() any { w, _ := flate.NewWriter(nil, flate.BestSpeed); return w }}

func encode(last, world []byte, seq uint32) []byte {
	out := make([]byte, 8, 520)
	out[0] = 1
	le.PutUint32(out[1:], seq)
	le.PutUint16(out[5:], uint16(len(world)))
	if len(last) == len(world) && seq%121 != 0 {
		out[7] = 1
		for i := 0; i < len(world); {
			if last[i] == world[i] {
				i++
				continue
			}
			start := i
			end := i + 1
			for i = end; i < len(world) && i-start < 255 && i-end < 4; i++ {
				if last[i] != world[i] {
					end = i + 1
				}
			}
			out = append(out, byte(start), byte(start>>8), byte(end-start))
			out = append(out, world[start:end]...)
			i = end
		}
		if len(out) < 940 {
			return out
		}
	}
	var buf bytes.Buffer
	writer := compressors.Get().(*flate.Writer)
	writer.Reset(&buf)
	_, _ = writer.Write(world)
	_ = writer.Close()
	compressors.Put(writer)
	out[7] = 0
	return append(out[:8], buf.Bytes()...)
}
