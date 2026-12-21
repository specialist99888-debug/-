using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

// Name/address helpers shared by the Windows player and editor tests.
// The older TCP fixture exists only for archived wire-format regression checks.
public sealed class ResinNet
#if UNITY_EDITOR || !UNITY_5_3_OR_NEWER
    : IDisposable
#endif
{
    static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
    static string localIP,radminIP;
    static double nextScan;
#if UNITY_EDITOR || !UNITY_5_3_OR_NEWER
    public const int Port = 37117;
    public int LocalId { get; private set; } = -1;
    public bool IsHost => LocalId == 0;
    public string Error { get; private set; }
    public Action<int, string> Connected;
    public Action<int> Disconnected;
    public Action<int, byte[]> Received;

    // Wire format: uint16 little-endian length and payload. Empty frames are heartbeats.
    // First payload in both directions is "BRS", protocol version, then name (C) or slot (S).
    const int MaxPayload = 8192;
    const int MaxWaiting = 128;
    const byte Version = 3;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    sealed class Peer
    {
        public readonly Socket Socket;
        public bool Connecting, Ready, Overflow;
        public double LastRead = Now, LastWrite = Now;
        public readonly byte[] Input = new byte[MaxPayload + 2];
        public readonly Queue<byte[]> Output = new Queue<byte[]>();
        public int Used, Sent;

        public Peer(Socket socket)
        {
            Socket = socket;
            socket.Blocking = false;
            socket.NoDelay = true;
        }

        public void Enqueue(byte[] frame)
        {
            if (Output.Count < MaxWaiting) Output.Enqueue(frame);
            else Overflow = true;
        }
    }

    readonly Peer[] peers = new Peer[6];
    Socket listener;
    string myName;

#endif
    public static string CleanName(string name)
    {
        var result = new StringBuilder(20);
        if (name != null)
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') result.Append(c);
                if (result.Length == 20) break;
            }
        string value = result.ToString().Trim();
        return value.Length > 0 ? value : "Лесоруб";
    }

    public static string RadminIP(){ LocalIP();return radminIP; }
    public static void RefreshAddresses(){nextScan=0;}
    public static string LocalIP()
    {
        if (localIP != null && Now < nextScan) return localIP;
        radminIP = null;
        nextScan = Now + 10;
        localIP = "127.0.0.1";
        int best = 0;
        try
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                bool radmin=(adapter.Name+" "+adapter.Description).IndexOf("Radmin VPN",StringComparison.OrdinalIgnoreCase)>=0;
                var props = adapter.GetIPProperties();
                foreach (var unicast in props.UnicastAddresses)
                {
                    var ip = unicast.Address;
                    if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) continue;
                    var bytes = ip.GetAddressBytes();
                    if (bytes[0] == 169 && bytes[1] == 254) continue;
                    if(radmin)radminIP=ip.ToString();
                    int score = 1;
                    if (bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 ||
                        bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) score++;
                    if (props.GatewayAddresses.Count > 0) score += 2;
                    if (score <= best) continue;
                    localIP = ip.ToString();
                    best = score;
                }
            }
        }
        catch (NetworkInformationException) { }
        catch (NotSupportedException) { }
        return localIP;
    }

#if UNITY_EDITOR || !UNITY_5_3_OR_NEWER
    static Socket NewSocket() => new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

    public bool Host(string name) => Host(name, IPAddress.Any);

    internal bool Host(string name, IPAddress bindAddress)
    {
        Dispose();
        myName = CleanName(name);
        Error = null;
        try
        {
            listener = NewSocket();
            listener.Blocking = false;
            listener.Bind(new IPEndPoint(bindAddress, Port));
            listener.Listen(8);
            LocalId = 0;
            return true;
        }
        catch (SocketException)
        {
            Dispose();
            Error = "Не удалось открыть порт " + Port + ". Проверьте, не запущена ли другая сессия.";
            return false;
        }
    }

    public void Join(string ip, string name)
    {
        Dispose();
        Error = null;
        myName = CleanName(name);
        ip = ip?.Trim();
        if (string.Equals(ip, "localhost", StringComparison.OrdinalIgnoreCase)) ip = "127.0.0.1";
        if (!IPAddress.TryParse(ip, out var address) || address.AddressFamily != AddressFamily.InterNetwork ||
            ip.Split('.').Length != 4 || address.Equals(IPAddress.Any))
        {
            Error = "Введите IPv4-адрес ведущего.";
            return;
        }
        try
        {
            var peer = peers[0] = new Peer(NewSocket());
            peer.Enqueue(Frame(Utf8.GetBytes(myName), true));
            try { peer.Socket.Connect(new IPEndPoint(address, Port)); }
            catch (SocketException ex) when (Pending(ex.SocketErrorCode)) { peer.Connecting = true; }
        }
        catch (SocketException)
        {
            Dispose();
            Error = "Не удалось подключиться к ведущему.";
        }
    }

    static bool Pending(SocketError error) =>
        error == SocketError.WouldBlock || error == SocketError.InProgress || error == SocketError.AlreadyInProgress;

    static byte[] Frame(byte[] data, bool greeting = false)
    {
        int length = data.Length + (greeting ? 4 : 0);
        var bytes = new byte[length + 2];
        bytes[0] = (byte)length;
        bytes[1] = (byte)(length >> 8);
        if (greeting)
        {
            bytes[2] = (byte)'B';
            bytes[3] = (byte)'R';
            bytes[4] = (byte)'S';
            bytes[5] = Version;
        }
        Buffer.BlockCopy(data, 0, bytes, greeting ? 6 : 2, data.Length);
        return bytes;
    }

    public void Send(int id, byte[] payload)
    {
        if ((uint)id >= peers.Length || peers[id]?.Ready != true ||
            payload == null || payload.Length == 0 || payload.Length > MaxPayload) return;
        peers[id].Enqueue(Frame(payload));
    }

    public void Broadcast(byte[] payload)
    {
        if (!IsHost || payload == null || payload.Length == 0 || payload.Length > MaxPayload) return;
        byte[] frame = null;
        for (int id = 1; id < peers.Length; id++)
            if (peers[id]?.Ready == true) peers[id].Enqueue(frame ??= Frame(payload));
    }

    void Accept()
    {
        for (int count = 0; count < 6 && listener.Poll(0, SelectMode.SelectRead); count++)
        {
            var socket = listener.Accept();
            int id = Array.IndexOf(peers, null, 1);
            if (id >= 1)
            {
                peers[id] = new Peer(socket);
                continue;
            }
            using (socket)
            {
                socket.Blocking = false;
                socket.Send(Frame(new byte[] { 0 }, true), SocketFlags.None, out _);
            }
        }
    }

    bool Greet(Peer peer, int id, int offset, int length)
    {
        var data = peer.Input;
        if (length < 5 || length > 64 || data[offset] != 'B' || data[offset+1] != 'R' ||
            data[offset+2] != 'S' || data[offset+3] != Version)
        {
            if (!IsHost) Error = "Проверьте версии игры у всех участников.";
            return false;
        }
        string name = myName;
        if (IsHost)
        {
            try { name = CleanName(Utf8.GetString(data, offset + 4, length - 4)); }
            catch (DecoderFallbackException) { return false; }
            peer.Enqueue(Frame(new[] { (byte)id }, true));
        }
        else
        {
            id = data[offset + 4];
            if (length != 5 || id >= peers.Length) return false;
            if (id == 0)
            {
                Error = "Бригада уже заполнена.";
                return false;
            }
            LocalId = id;
        }
        peer.Ready = true;
        Connected?.Invoke(id, name);
        return true;
    }

    bool Read(Peer peer, int id)
    {
        var data = peer.Input;
        int messages = 0;
        for (int n = 0; n < 4 && peer.Socket.Poll(0, SelectMode.SelectRead); n++)
        {
            int read = peer.Socket.Receive(data, peer.Used, data.Length - peer.Used, SocketFlags.None, out var error);
            if (Pending(error)) break;
            if (error != SocketError.Success || read <= 0) return false;
            peer.Used += read;
            int offset = 0;
            while (peer.Used - offset >= 2)
            {
                int length = data[offset] | (data[offset+1] << 8);
                if (length > MaxPayload) return false;
                if (peer.Used - offset < 2 + length) break;
                if (++messages > MaxWaiting) return false;
                offset += 2;
                if (!peer.Ready)
                {
                    if (!Greet(peer, id, offset, length)) return false;
                }
                else if (length > 0)
                {
                    var payload = new byte[length];
                    Buffer.BlockCopy(data, offset, payload, 0, length);
                    Received?.Invoke(id, payload);
                }
                if (peers[id] != peer) return false; // callback closed or restarted the session
                peer.LastRead = Now;
                offset += length;
            }
            peer.Used -= offset;
            if (offset > 0 && peer.Used > 0) Buffer.BlockCopy(data, offset, data, 0, peer.Used);
        }
        return true;
    }

    bool Pump(Peer peer, int id)
    {
        if (peer.Overflow || Now - peer.LastRead > (peer.Ready ? 12 : 6)) return false;
        var socket = peer.Socket;
        if (peer.Connecting)
        {
            if (socket.Poll(0, SelectMode.SelectError)) return false;
            if (!socket.Poll(0, SelectMode.SelectWrite)) return true;
            peer.Connecting = false;
        }
        if (!Read(peer, id)) return false;
        if (peer.Ready && peer.Output.Count == 0 && Now - peer.LastWrite > 1)
            peer.Enqueue(new byte[2]);
        for (int n = 0; n < 32 && peer.Output.Count > 0; n++)
        {
            var data = peer.Output.Peek();
            int written = socket.Send(data, peer.Sent, data.Length - peer.Sent, SocketFlags.None, out var error);
            if (Pending(error)) break;
            if (error != SocketError.Success || written <= 0) return false;
            peer.LastWrite = Now;
            peer.Sent += written;
            if (peer.Sent < data.Length) break;
            peer.Sent = 0;
            peer.Output.Dequeue();
        }
        return true;
    }

    public void Poll()
    {
        if (listener != null)
        {
            try { Accept(); }
            catch (SocketException) { /* Remote may have already left the accept queue. */ }
        }
        for (int id = 0; id < peers.Length; id++)
        {
            var peer = peers[id];
            if (peer == null) continue;
            try { if (Pump(peer, id)) continue; }
            catch (SocketException) { }
            if (peer != peers[id]) continue;
            peers[id] = null;
            peer.Socket.Dispose();
            if (id == 0)
            {
                LocalId = -1;
                Error ??= peer.Ready ? "Связь с ведущим потеряна." : "Ведущий недоступен. Проверьте адрес и сеть.";
            }
            if (peer.Ready) Disconnected?.Invoke(id);
        }
    }

    public void Dispose()
    {
        listener?.Dispose();
        listener = null;
        for (int id = 0; id < peers.Length; id++)
        {
            peers[id]?.Socket.Dispose();
            peers[id] = null;
        }
        LocalId = -1;
    }
#endif
}
