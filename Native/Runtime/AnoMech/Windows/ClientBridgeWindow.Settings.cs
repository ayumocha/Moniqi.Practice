using System;
using System.Numerics;
using Moniqi.Control.Protocol;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private static readonly string[] Sections = ["常规", "界面外观", "战斗浮窗", "ACT 日志与语音", "FFLogs", "战斗轴", "战后复盘", "快捷键", "AI 队友"];

    private AiBonusSettings? aiDraft;
    private Guid aiRoom;
    private bool aiUmad;
    private void DrawAiPreferences()
    {
        var mp = Plugin.Multiplayer;
        var id = mp.InSession ? mp.Session.HostId : Guid.Empty;
        var umad = mp.InSession ? mp.UmadSelected : Plugin.Game.Zone == Scenarios.Umad.UmadZone.Instance;
        var personal = Plugin.Config.ReadAiBonuses(umad);
        var locked = mp.InSession && !mp.CanSetRoomAiBonuses;
        if (aiRoom != id || locked || aiUmad != umad) aiDraft = null;
        aiUmad = umad;
        aiRoom = id;
        var ai = aiDraft ??= mp.InSession ? mp.Session.AiBonuses?.Copy() ?? personal.Copy() : personal.Copy();
        ImGui.TextDisabled(locked ? "由房主设置全队增益" : mp.InSession ? "应用后同步给全队" : "单人练习与新建房间");
        ImGui.BeginDisabled(locked);
        ImGui.SliderInt(umad ? "绝妖星伤害提升" : "伤害提升", ref ai.damagePercent, 0, AiBonusSettings.Maximum, "+%d%%");
        ImGui.SliderInt(umad ? "绝妖星 AI 治疗提升" : "治疗提升", ref ai.healingPercent, 0, AiBonusSettings.Maximum, "+%d%%");
        if (umad)
        {
            var percent = ai.umadReductionPercent ?? 0;
            if (ImGui.SliderInt("全队练习减伤", ref percent, 0, AiBonusSettings.MaxUmadReduction, "%d%%"))
                ai.umadReductionPercent = Math.Clamp(percent, 0, AiBonusSettings.MaxUmadReduction);
            var tank = ai.umadAiTankReductionPercent ?? 0;
            if (ImGui.SliderInt("AI 双 T 额外减伤", ref tank, 0, AiBonusSettings.MaxUmadReduction, "%d%%"))
                ai.umadAiTankReductionPercent = Math.Clamp(tank, 0, AiBonusSettings.MaxUmadReduction);
            var taken = (100 - (ai.umadReductionPercent ?? 0)) * (100 - (ai.umadAiTankReductionPercent ?? 0)) / 100m;
            ImGui.TextWrapped($"AI 补位的 MT、ST 承受原伤害的 {taken:0.##}%。真人只享受全队减伤。下一轮生效，机制即死不变。");
        }
        ImGui.SliderInt("治疗优先级", ref ai.healingPriority, 0, AiBonusSettings.MaxPriority, "%d 档");
        if (PracticeGlass.Toggle("自动停手", ai.autoStop)) ai.autoStop = !ai.autoStop;
        if (ImGui.Button("应用增益"))
        {
            var shared = ai.Copy();
            shared.model = personal.model;
            shared.muteVoices = personal.muteVoices;
            Send(new ControlCommand { action = "setAiBonuses", dutyId = duty?.id ?? "", aiBonuses = shared });
            aiDraft = null;
        }
        ImGui.EndDisabled();
        ImGui.Separator();
        if (PracticeGlass.Toggle("本机静音 AI 队友", personal.muteVoices))
        {
            personal.muteVoices = !personal.muteVoices;
            Send(new ControlCommand { action = "setAiPresentation", aiBonuses = personal });
        }
    }

    private void DrawSettingsPage()
    {
        Top("一休尼乐队小帮手   /   设置", true);
        ImGui.Separator();
        var cfg = Plugin.Config;
        var ui = Options;
        var changed = false;
        var height = Math.Min((settingsSection is 3 or 4 or 5 or 6 or 8 ? 33 : 23) * Em, ImGui.GetMainViewport().WorkSize.Y * .72f);
        if (ImGui.BeginChild("##preferences", new Vector2(Width * .26f, height), false))
        {
            void Category(string title, params int[] pages)
            {
                ImGui.TextColored(Quiet, title);
                foreach (var i in pages)
                {
                    if (!Row("pref-" + i, Sections[i], settingsSection == i)) continue;
                    if (i == 6) OpenBand(6);
                    else settingsSection = i;
                }
                ImGui.Spacing();
            }
            Category("个人", 0, 1, 2, 7);
            Category("训练与队伍", 8, 5, 6);
            Category("外部工具", 3, 4);
        }
        ImGui.EndChild();
        ImGui.SameLine();
        if (ImGui.BeginChild("##pref-content" + settingsSection, new Vector2(-1, height), false))
        {
            Label(Sections[settingsSection], 1.25f);
            ImGui.Spacing();
            switch (settingsSection)
            {
                case 0:
                    if (Plugin.Game is { ZoneReady: true } game && plugin.Controls is { } controls)
                    {
                        DrawPlayerControls(game, controls, true);
                        ImGui.Separator();
                    }
                    else ImGui.TextDisabled("默认手动操作，进入副本后可切换托管和无敌。");
                    if (PracticeGlass.Toggle("进入旅馆时打开", cfg.OpenSimMenuOnInn))
                    { cfg.OpenSimMenuOnInn = !cfg.OpenSimMenuOnInn; changed = true; }
                    if (PracticeGlass.Toggle("精简副本选择", ui.CompactLobby))
                    { ui.CompactLobby = !ui.CompactLobby; changed = true; }
                    if (PracticeGlass.Toggle("单人专项结束 6 秒后再练", ui.QuickPractice))
                    { ui.QuickPractice = !ui.QuickPractice; changed = true; }
                    if (ui.QuickPractice) ImGui.TextWrapped("仅主窗可见且开启结算卡时生效。查看复盘或关闭主窗会取消。");
                    var seconds = cfg.PracticeCountdownSeconds;
                    if (ImGui.SliderInt("倒计时", ref seconds, Core.Game.PullCountdown.Minimum,
                        Core.Game.PullCountdown.Maximum, "%d 秒")) cfg.PracticeCountdownSeconds = seconds;
                    changed |= ImGui.IsItemDeactivatedAfterEdit();
                    break;
                case 1:
                    ui.Transparency = Slider("背景透明度", ui.Transparency, 10, 85, "%d%%", ref changed);
                    ui.Scale = Slider("窗口缩放", ui.Scale, 80, 150, "%d%%", ref changed);
                    ui.TextSize = Slider("文字大小", ui.TextSize, 15, 24, "%d px", ref changed);
                    ImGui.Separator();
                    if (PracticeGlass.Toggle("文字阴影", ui.Shadow)) { ui.Shadow = !ui.Shadow; changed = true; }
                    ImGui.BeginDisabled(!BlurAvailable);
                    if (PracticeGlass.Toggle(BlurAvailable ? "背景模糊" : "背景模糊 · 当前卫月不支持", BlurAvailable && ui.Blur))
                    { ui.Blur = !ui.Blur; changed = true; }
                    ImGui.EndDisabled();
                    if (PracticeGlass.Toggle("减少动效", ui.ReducedMotion))
                    { ui.ReducedMotion = !ui.ReducedMotion; changed = true; }
                    break;
                case 2:
                    if (PracticeGlass.Toggle("战斗时自动精简", ui.CompactCombat))
                    { ui.CompactCombat = !ui.CompactCombat; changed = true; }
                    if (PracticeGlass.Toggle("自动展示结算卡", ui.ResultCard))
                    { ui.ResultCard = !ui.ResultCard; changed = true; }
                    if (PracticeGlass.Toggle("锁定战斗轴和结算卡位置", ui.LockOverlays))
                    { ui.LockOverlays = !ui.LockOverlays; changed = true; }
                    if (PracticeGlass.Toggle("锁定窗口位置", ui.LockPosition))
                    { ui.LockPosition = !ui.LockPosition; changed = true; }
                    ImGui.TextWrapped("拖动标题旁的空白处移动窗口。精简时可从更多菜单返回完整控制。");
                    break;
                case 8:
                    DrawAiPreferences();
                    break;
                case 7:
                    ImGui.TextWrapped("/isshoni     打开或收起练习窗口");
                    ImGui.TextWrapped("/isshoni leave     打开离开确认");
                    ImGui.TextWrapped("/isshoni rooms     打开联机房间");
                    break;
                default:
                    if (Plugin.BandSession is { } session) DrawBandSettings(session);
                    else ImGui.TextDisabled("等待练习环境就绪");
                    break;
            }
        }
        ImGui.EndChild();
        ImGui.Separator();
        if (settingsSection == 1 && ImGui.Button("恢复默认##appearance")) { ui.ResetAppearance(); changed = true; }
        if (settingsSection == 1) Right(5 * Em);
        if (PracticeGlass.Action("完成", 5 * Em)) { GoBack(); changed = true; }
        if (changed) cfg.Save();
    }

    private static int Slider(string name, int value, int min, int max, string format, ref bool save)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(name);
        ImGui.SameLine(7 * Em);
        var em = Unit;
        var width = MathF.Max(2 * em, Available - 4.5f * em);
        ImGui.SetNextItemWidth(width);
        value = Math.Clamp(value, min, max);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, Vector4.Zero);
        ImGui.SliderInt("##" + name, ref value, min, max, "", ImGuiSliderFlags.AlwaysClamp | ImGuiSliderFlags.NoInput);
        ImGui.PopStyleColor(5);
        save |= ImGui.IsItemDeactivatedAfterEdit();
        var a = ImGui.GetItemRectMin();
        var b = ImGui.GetItemRectMax();
        var left = new Vector2(a.X + .38f * em, (a.Y + b.Y) / 2);
        var right = new Vector2(b.X - .38f * em, left.Y);
        var thumb = Vector2.Lerp(left, right, (value - min) / (float)(max - min));
        var d = ImGui.GetWindowDrawList();
        d.AddLine(left, right, ImGui.GetColorU32(Line), Scale * 2);
        d.AddLine(left, thumb, ImGui.GetColorU32(Vector4.One), Scale * 2);
        d.AddCircleFilled(thumb, .36f * em, ImGui.GetColorU32(ImGui.IsItemHovered() ? Ice : Vector4.One), 24);
        ImGui.SameLine();
        ImGui.TextUnformatted(value + (format == "%d%%" ? "%" : " px"));
        return Math.Clamp(value, min, max);
    }
}
