// Standalone test. Run Checks/TestNetwork.ps1 from the project directory.
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

static class ResinNetLoopback
{
    static readonly ResinNet host = new ResinNet();
    static readonly ResinNet[] clients = Enumerable.Range(0, 6).Select(i => new ResinNet()).ToArray();
    static readonly bool[] active = new bool[6];
    static int connected, disconnected;

    static void Check(bool success, string reason)
    {
        if (!success) throw new Exception(reason);
    }

    static void WaitFor(Func<bool> done, string reason)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            host.Poll();
            foreach (var client in clients) client.Poll();
            Check(clock.ElapsedMilliseconds < 5000, reason + " " + string.Join(", ", clients.Select(c => c.Error)));
            Thread.Sleep(1);
        }
    }

    static void MalformedFrames()
    {
        // A fragmented UTF-8 handshake must not become visible half way through.
        using var raw = new TcpClient { NoDelay = true };
        raw.Connect(IPAddress.Loopback, ResinNet.Port);
        var socket = raw.GetStream();
        socket.Write(new byte[] { 6, 0, 66 }, 0, 3);
        host.Poll();
        Check(connected == 0, "partial hello");
        socket.Write(new byte[] { 82, 83, 3, 208, 144 }, 0, 5);
        WaitFor(() => connected == 1, "fragmented hello");
        socket.Write(new byte[] { 0xff, 0xff }, 0, 2);
        WaitFor(() => disconnected == 1, "oversize packet");
    }

    static void Run()
    {
        Check(IPAddress.TryParse(ResinNet.LocalIP(), out _), "LAN address display");
        Check(host.Host("Ведущий", IPAddress.Loopback), host.Error);
        host.Connected = (id, name) =>
        {
            Check(id > 0 && !active[id], "duplicate slot");
            Check(name == "А" || name == "Бригада 1", "invalid wire name " + name);
            active[id] = true;
            connected++;
        };
        host.Disconnected = id =>
        {
            Check(active[id], "disconnect on inactive slot");
            active[id] = false;
            disconnected++;
        };
        MalformedFrames();
        connected = disconnected = 0;
        int joined = 0, lost = 0, inputs = 0, snapshots = 0;
        var last = new int[6];
        host.Received = (id, p) =>
        {
            Check(active[id] && p.Length == 1 && p[0] == id, "client packet");
            inputs++;
        };
        foreach (var client in clients)
        {
            client.Connected = (id, name) =>
            {
                Check(id == client.LocalId && name == "Бригада 1", "client joined");
                joined++;
                client.Send(0, new byte[] { (byte)id });
            };
            client.Disconnected = id => { Check(id == 0, "server disconnect id"); lost++; };
            client.Received = (id, p) =>
            {
                Check(id == 0 && p.Length == 4096 && p[0] == ++last[client.LocalId] &&
                    p[4095] == p[0], "snapshot order or contents");
                snapshots++;
            };
        }
        for (int i = 0; i < 5; i++) clients[i].Join("127.0.0.1", "Бригада 1<>");
        WaitFor(() => connected == 5 && inputs == 5 && joined == 5, "six player connect");
        var data = new byte[4096];
        for (int i = 1; i <= 30; i++)
        {
            data[0] = data[4095] = (byte)i;
            host.Broadcast(data);
        }
        WaitFor(() => snapshots == 150, "ordered broadcasts");
        clients[5].Join("localhost", "Бригада 1");
        WaitFor(() => clients[5].Error != null, "full session refusal");
        Check(clients[5].Error == "Бригада уже заполнена.", clients[5].Error);
        Check(connected == 5 && clients[5].LocalId == -1, "full session");
        int freed = clients[3].LocalId;
        clients[3].Dispose();
        WaitFor(() => disconnected == 1, "slot disconnected");
        clients[5].Join("localhost", "Бригада 1");
        WaitFor(() => joined == 6 && inputs == 6, "rejoin");
        Check(clients[5].LocalId == freed, "slot reuse");
        host.Dispose();
        WaitFor(() => lost == 5, "server closure");
        Check(host.Host("Ведущий", IPAddress.Loopback), "immediate restart");
        clients[0].Join("invalid", "Бригада 1");
        Check(clients[0].Error != null, "bad address");
    }

    static void Main()
    {
        try { Run(); }
        finally { host.Dispose(); foreach (var client in clients) client.Dispose(); }
        Console.WriteLine("PASS  host + 5 clients, 150 snapshots, fragmented hello, invalid packet, capacity, rejoin, restart");
    }
}
