"""Two local players only. Delay and drop UDP on the game's own test sockets."""
from collections import Counter
import heapq
import os
import random
import select
import socket
import sys
import time

server_port, round_trip, loss, jitter = map(int, sys.argv[1:5])
assert 38120 <= server_port < 48100 and 0 <= round_trip <= 1000
assert 0 <= loss <= 12 and 0 <= jitter <= 80
local = "127.0.0.1"
host = (local, server_port)
guest = None
stats = Counter()
rnd = random.Random(1705)
pending = []
start = time.monotonic()
with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
    sock.bind((local, 0))
    # The existence of this flag is the reader's ready signal. Publish
    # only a complete file, even when the OS preempts us after open().
    with open(sys.argv[5]+".pending", "x", encoding="ascii") as output:
        output.write(str(sock.getsockname()[1]))
    os.rename(sys.argv[5]+".pending", sys.argv[5])
    while time.monotonic()-start < 118:
        now = time.monotonic()
        while pending and pending[0][0] <= now:
            _, _, peer, raw = heapq.heappop(pending)
            sock.sendto(raw, peer)
            stats["sent"] += 1
        pause = min(max(pending[0][0]-now, 0), .02) if pending else .02
        if not select.select([sock], [], [], pause)[0]:
            continue
        try:
            frame, sender = sock.recvfrom(2048)
        except ConnectionResetError:
            continue
        if sender[0] != local:
            continue
        if sender != host and guest is None:
            guest = sender
        if sender not in (host, guest) or guest is None:
            continue
        dest = host if sender == guest else guest
        stats["seen"] += 1
        if rnd.random()*100 < loss:
            stats["dropped"] += 1
        else:
            delay = max(0, round_trip/2 + rnd.uniform(-jitter, jitter))
            heapq.heappush(pending, (time.monotonic() + delay/1000,stats["seen"],dest,frame))
        if stats["seen"] % 200 == 0:
            print("local UDP", dict(stats), flush=True)
