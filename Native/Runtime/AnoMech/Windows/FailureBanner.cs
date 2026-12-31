using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

// The failure mark's stand-in when marks are turned off: without either, a failed mechanic nobody
// died to is easy to miss mid-fight.
internal sealed class FailureBanner : Window, IDisposable
{
    private const float HoldSeconds = 3f;
    private const float FadeSeconds = 1f;
    private static readonly Vector4 TitleColor = new(1f, .72f, .68f, 1f);
    private string reason = "";
    private DateTime shownAt;

    public FailureBanner()
        : base("##AnoMechFailureBanner",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs
            | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.AlwaysAutoResize)
    {
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        Plugin.Game.MechanicFailed += OnMechanicFailed;
    }

    public void Dispose()
    {
        Plugin.Game.MechanicFailed -= OnMechanicFailed;
    }

    private void OnMechanicFailed(string failure)
    {
        if (Plugin.Config.EnableMechanicResultMarks || Plugin.Game.ActiveScenario is Scenarios.Umad.UmadRun) return;
        reason = failure;
        shownAt = DateTime.UtcNow;
        IsOpen = true;
    }

    public override void PreDraw()
    {
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.Pos + new Vector2(viewport.Size.X * 0.5f, viewport.Size.Y * 0.3f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        var age = (float)(DateTime.UtcNow - shownAt).TotalSeconds;
        if (age > HoldSeconds + FadeSeconds) IsOpen = false;
        PracticeGlass.Push();
        ImGui.SetNextWindowBgAlpha(MathF.Max(.58f, PracticeGlass.Options.Opacity));
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, Math.Clamp(1f - (age - HoldSeconds) / FadeSeconds, 0f, 1f));
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar();
        PracticeGlass.Pop();
    }

    public override void Draw()
    {
        PracticeGlass.ApplyWindow();
        var (headline, count) = MechanicTeachingOverlay.DescribeFailure(reason);
        var title = count == null ? "机制失误" : $"{headline}   {count}";
        PracticeGlass.Label(title, 1.15f, TitleColor);
        if (reason.Length == 0) return;
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + MathF.Min(25 * PracticeGlass.Unit, ImGui.GetMainViewport().WorkSize.X * .75f));
        ImGui.TextUnformatted(reason);
        ImGui.PopTextWrapPos();
    }
}
