using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Advanced_Combat_Tracker;
using AnoMech.Band;
using Moniqi.PracticeAct;
using static Moniqi.PracticeAct.ActWire;

namespace Isshoni.Act
{
    public sealed class Plugin : IActPluginV1
    {
        private CancellationTokenSource stop;
        private PracticeEncounter encounter;
        private Label status;
        private string client;
        private long lastSeq, accepted, lastSeen;
        private string roster = "等待小队", lastEvent = "尚无事件";
        private System.Windows.Forms.Timer timer;

        public void InitPlugin(TabPage page, Label label)
        {
            page.Text = "一休尼";
            status = new Label { Dock = DockStyle.Fill, Padding = new Padding(14), Text = "等待卫月插件连接…" };
            page.Controls.Add(status);
            label.Text = "一休尼 · 本机练习日志接收";
            encounter = new PracticeEncounter(ActGlobals.oFormActMain, "一休尼练习");
            timer = new System.Windows.Forms.Timer { Interval = 1000 };
            timer.Tick += (_, _) =>
            {
                encounter.RefreshSelection();
                if (client == null || DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastSeen < 5500) return;
                client = null;
                encounter.Close();
                status.Text = "等待卫月插件连接…";
            };
            timer.Start();
            var token = (stop = new CancellationTokenSource()).Token;
            _ = Task.Run(() => Listen(token));
        }

        public void DeInitPlugin()
        {
            stop?.Cancel();
            timer?.Dispose();
            encounter?.Close();
            status?.Dispose();
        }

        private static NamedPipeServerStream Create(string name)
        {
            using var identity = WindowsIdentity.GetCurrent();
            var user = identity.User ?? throw new UnauthorizedAccessException();
            var access = new PipeSecurity();
            access.SetOwner(user);
            access.SetAccessRuleProtection(true, false);
            access.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                PipeAccessRights.FullControl, AccessControlType.Deny));
            access.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.FullControl, AccessControlType.Allow));
            return new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous, 4096, 4096, access);
        }

        private async Task Listen(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var pipe = Create(ActBatch.Pipe);
                    using var quit = token.Register(pipe.Dispose);
                    await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(2500);
                    using var cancel = timeout.Token.Register(pipe.Dispose);
                    var input = await Receive<ActBatch>(pipe, timeout.Token).ConfigureAwait(false);
                    var result = new TaskCompletionSource<ActAck>(TaskCreationOptions.RunContinuationsAsynchronously);
                    using var cancelled = timeout.Token.Register(() => result.TrySetCanceled());
                    var deadline = timeout.Token;
                    ActGlobals.oFormActMain.BeginInvoke((Action)(() =>
                    {
                        if (deadline.IsCancellationRequested) return;
                        try { result.TrySetResult(Apply(input)); }
                        catch (Exception ex)
                        {
                            status.Text = "练习数据未确认 · " + ex.GetType().Name;
                            result.TrySetResult(new ActAck { client = input.client, seq = input.seq, status = "error" });
                        }
                    }));
                    await Send(pipe, await result.Task.ConfigureAwait(false), deadline).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (token.IsCancellationRequested) break;
                    if (ex is UnauthorizedAccessException || ex is IOException && (ex.HResult & 65535) == 231)
                    {
                        try
                        {
                            ActGlobals.oFormActMain.BeginInvoke((Action)(() =>
                            {
                                if (!token.IsCancellationRequested) status.Text = "无法打开本机通道，请检查其他 ACT 实例是否加载了同一插件。";
                            }));
                        }
                        catch (InvalidOperationException) { return; }
                    }
                    await Task.Delay(500).ConfigureAwait(false);
                }
            }
        }

        private ActAck Apply(ActBatch batch)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var reply = new ActAck { client = batch.client, seq = batch.seq, status = "invalid" };
            if (!batch.Valid(now)) return reply;
            if (client != null && batch.client != client && now - lastSeen < 5000)
            {
                reply.status = "busy";
                return reply;
            }
            if (batch.client != client) { encounter.Close(); lastSeq = accepted = 0; roster = "等待小队"; lastEvent = "尚无事件"; }
            if (batch.seq <= lastSeq) return reply;
            client = batch.client;
            lastSeen = now;
            lastSeq = batch.seq;
            if (batch.close) encounter.Close();
            if (batch.roster != null) roster = batch.roster.Length == 0 ? "已清空练习小队" : "小队提交未确认";
            if (batch.PartyLine() is { } partyLine)
            {
                try
                {
                    ActGlobals.oFormActMain.ParseRawLogLine(false, DateTime.Now, partyLine);
                    reply.partySubmitted = true;
                    if (batch.roster?.Length == 8) roster = "已提交 8 人名单";
                }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    // A rejected roster must not suppress the following casts.
                    System.Diagnostics.Trace.WriteLine("Isshoni party event: " + error.GetType().Name);
                }
            }
            foreach (var raw in batch.lines)
            {
                ActGlobals.oFormActMain.ParseRawLogLine(false, DateTime.Now, raw);
                reply.accepted++;
                accepted++;
            }
            if (!string.IsNullOrWhiteSpace(batch.speech))
                ActGlobals.oFormActMain.TTS(CleanSpeech(batch.speech));
            if (batch.page != null)
            {
                var receipt = encounter.Accept(batch.page);
                reply.next = receipt.next;
                reply.meter = receipt.status;
            }
            reply.status = "ok";
            if (reply.accepted > 0) lastEvent = DateTime.Now.ToString("HH:mm:ss");
            var text = $"一休尼  ·  卫月已连接     {roster}\r\n\r\n已提交 {accepted} 条练习事件     最近事件  {lastEvent}\r\n\r\n触发器识别与语音输出请在本机 ACT 核对。";
            if (status.Text != text) status.Text = text;
            return reply;
        }
    }
}
