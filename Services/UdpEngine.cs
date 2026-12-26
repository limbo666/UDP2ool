using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace UDP2ool.Services;

public sealed class UdpPacketEventArgs(IPEndPoint remoteEndPoint, byte[] data, DateTime timestamp) : EventArgs
{
    public IPEndPoint RemoteEndPoint { get; } = remoteEndPoint;
    public byte[] Data { get; } = data;
    public DateTime Timestamp { get; } = timestamp;
}

public sealed class UdpEngine : IDisposable
{
    private UdpClient? _listener;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private readonly object _sync = new();

    public bool IsListening { get; private set; }
    public int ListeningPort { get; private set; }
    public long TxCount { get; private set; }
    public long RxCount { get; private set; }
    public DateTime? LastRxTime { get; private set; }
    public string LastError { get; private set; } = string.Empty;

    public event EventHandler<UdpPacketEventArgs>? PacketReceived;
    public event EventHandler<string>? ListenerError;
    public event EventHandler? StateChanged;

    public bool StartListening(int port, bool reuseAddress = true)
    {
        StopListening();
        port = Math.Clamp(port, 1, 65535);

        try
        {
            var client = new UdpClient();
            client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, reuseAddress);
            client.EnableBroadcast = true;
            client.Client.Bind(new IPEndPoint(IPAddress.Any, port));

            var cts = new CancellationTokenSource();
            lock (_sync)
            {
                _listener = client;
                _cts = cts;
                ListeningPort = port;
                IsListening = true;
                LastError = string.Empty;
                _listenTask = Task.Run(() => ReceiveLoopAsync(client, cts.Token));
            }

            StateChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            IsListening = false;
            ListenerError?.Invoke(this, $"Could not listen on port {port}: {ex.Message}");
            StateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }
    }

    public void StopListening()
    {
        UdpClient? client;
        CancellationTokenSource? cts;

        lock (_sync)
        {
            client = _listener;
            cts = _cts;
            _listener = null;
            _cts = null;
            IsListening = false;
        }

        try { cts?.Cancel(); } catch { /* ignore */ }
        try { client?.Close(); } catch { /* ignore */ }
        try { client?.Dispose(); } catch { /* ignore */ }
        try { cts?.Dispose(); } catch { /* ignore */ }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<(bool Ok, string? Error)> SendAsync(string targetIp, int targetPort, byte[] payload)
    {
        if (!IPAddress.TryParse(targetIp.Trim(), out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            return (false, $"Invalid IPv4 address: {targetIp}");

        if (targetPort is < 1 or > 65535)
            return (false, $"Invalid port: {targetPort}");

        try
        {
            using var sender = new UdpClient();
            sender.EnableBroadcast = true;
            await sender.SendAsync(payload, payload.Length, new IPEndPoint(ip, targetPort));
            TxCount++;
            return (true, null);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return (false, ex.Message);
        }
    }

    public void ResetCounters()
    {
        TxCount = 0;
        RxCount = 0;
        LastRxTime = null;
    }

    private async Task ReceiveLoopAsync(UdpClient client, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = await client.ReceiveAsync(ct);
                RxCount++;
                LastRxTime = DateTime.Now;
                PacketReceived?.Invoke(this, new UdpPacketEventArgs(result.RemoteEndPoint, result.Buffer, LastRxTime.Value));
            }
        }
        catch (OperationCanceledException)
        {
            // clean shutdown
        }
        catch (ObjectDisposedException)
        {
            // clean shutdown
        }
        catch (SocketException ex) when (ct.IsCancellationRequested || ex.SocketErrorCode == SocketError.Interrupted)
        {
            // clean shutdown
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            IsListening = false;
            ListenerError?.Invoke(this, $"Listener error: {ex.Message}");
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public static List<(string Label, string Address)> GetBroadcastTargets()
    {
        var list = new List<(string Label, string Address)>
        {
            ("Global Broadcast", "255.255.255.255")
        };

        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback) continue;

                foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    var ipBytes = ua.Address.GetAddressBytes();
                    var maskBytes = ua.IPv4Mask?.GetAddressBytes();
                    if (maskBytes is null || maskBytes.Length != 4) continue;

                    var bcast = new byte[4];
                    for (var i = 0; i < 4; i++)
                        bcast[i] = (byte)(ipBytes[i] | ~maskBytes[i]);

                    var addr = new IPAddress(bcast).ToString();
                    if (list.All(x => x.Address != addr))
                        list.Add(($"{nic.Name} ({ua.Address})", addr));
                }
            }
        }
        catch { /* ignore NIC enumeration errors */ }

        return list;
    }

    public void Dispose() => StopListening();
}
