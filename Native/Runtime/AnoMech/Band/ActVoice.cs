using System;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnoMech.Band;

internal sealed class ActVoice : IDisposable
{
    private CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim serial = new(1);
    private int waiting;
    internal volatile string Status = "尚未测试";
    internal void Reset()
    {
        var old = lifetime;
        lifetime = new();
        old.Cancel();
        old.Dispose();
    }
    public void Dispose() { lifetime.Cancel(); lifetime.Dispose(); }

    internal void Speak(int port, string text)
    {
        if (port is < 1 or > 65535 || string.IsNullOrWhiteSpace(text) || waiting >= 4) return;
        var token = lifetime.Token;
        Interlocked.Increment(ref waiting);
        _ = Task.Run(async () =>
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(2000);
                await serial.WaitAsync(timeout.Token).ConfigureAwait(false);
                try
                {
                    await Say(port, text, timeout.Token).ConfigureAwait(false);
                    if (!token.IsCancellationRequested) Status = "ACT 已应答";
                }
                finally { serial.Release(); }
            }
            catch (Exception) { if (!token.IsCancellationRequested) Status = "未收到应答，请检查 OverlayPlugin 的端口与语音设置"; }
            finally { Interlocked.Decrement(ref waiting); }
        });
    }
    internal static async Task Say(int port, string text, CancellationToken token)
    {
        using var socket = new ClientWebSocket();
        socket.Options.Proxy = null;
        await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws"), token).ConfigureAwait(false);
        var id = Guid.NewGuid().ToString("N");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { call = "say", text, rseq = id });
        await socket.SendAsync(bytes.AsMemory(), WebSocketMessageType.Text, true, token).ConfigureAwait(false);
        var buffer = new byte[16384];
        while (true)
        {
            int used = 0;
            while (true)
            {
                var read = await socket.ReceiveAsync(buffer.AsMemory(used), token).ConfigureAwait(false);
                if (read.MessageType != WebSocketMessageType.Text) throw new InvalidDataException();
                used += read.Count;
                if (read.EndOfMessage) break;
                if (used == buffer.Length) throw new InvalidDataException();
            }
            using var packet = JsonDocument.Parse(buffer.AsMemory(0, used));
            var root = packet.RootElement;
            if (!root.TryGetProperty("rseq", out var seq) || seq.ToString() != id) continue;
            if (root.TryGetProperty("$error", out var error) && error.ValueKind != JsonValueKind.False)
                throw new InvalidDataException();
            return;
        }
    }
}
