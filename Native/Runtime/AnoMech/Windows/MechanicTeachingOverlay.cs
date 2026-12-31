using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3Full;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

internal static partial class MechanicTeachingOverlay
{
    private const ushort StatusDamageDown = 0xB5F;
    private const ushort StatusPetrification = 610;
    private const ushort StatusDeepFreeze = 0xD98;

    private const float ArrivalRadius = 1.65f;
    private const double AutoFreezeKeyGuardSeconds = 0.45;
    private static readonly float FacingToleranceCos = MathF.Cos(42f * MathF.PI / 180f);

    private static readonly Vector4 GoldColor = Vector4.One;
    private static readonly Vector4 CyanColor = new(0.46f, 0.88f, 0.96f, 1f);
    private static readonly Vector4 SkyBlueColor = new(0.60f, 0.80f, 1.00f, 1f);
    private static readonly Vector4 GreenColor = new(0.48f, 0.94f, 0.62f, 1f);
    private static readonly Vector4 LavenderColor = new(0.80f, 0.74f, 0.98f, 1f);
    private static readonly Vector4 AmberColor = new(1.00f, 0.76f, 0.36f, 1f);
    private static readonly Vector4 CoralColor = new(1.00f, 0.44f, 0.40f, 1f);
    private static readonly Vector4 MutedColor = PracticeGlass.Subtle;
    private static readonly Vector4 WhiteColor = new(0.95f, 0.97f, 0.99f, 1f);

    private static readonly Vector4 PanelBorder = PracticeGlass.Line;
    private static readonly Vector4 SurfaceBg = PracticeGlass.Surface;
    private static readonly Vector4 BtnIdle = PracticeGlass.Surface;
    private static readonly Vector4 BtnHover = PracticeGlass.Hover;
    private static readonly Vector4 BtnActive = PracticeGlass.Selected;

    private static readonly string[] SeatLabels = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    private static string trackedRunId = "";
    private static bool hadDamageDown;
    private static bool hadPetrification;
    private static bool hadDeepFreeze;
    internal static TeachingOverlaySnapshot? Snapshot { get; private set; }
    private static int activeCoachTab; // 0 = 练习, 1 = 复盘, 2 = 点名·设置
    private static bool showFreezeFullText;
    private static int selectedGuideChapter;

    internal static void Draw()
    {
        Snapshot = null;
        var game = Plugin.Game;
        if (game?.Mode is not (SessionMode.Local or SessionMode.Host) || !game.World.Teaching.Enabled) return;
        if (game.Zone == null && game.ActiveScenario == null && game.Opening == null) return;

        var teaching = game.World.Teaching;
        var inCombat = MechanicTeaching.CanPresent(game);
        var isAiDemo = IsAiDemoActive();

        // Manual play must never stay in FullGuide/QuizPractice replay overlay modes.
        if (!isAiDemo && teaching.Mode is TeachingMode.FullGuide or TeachingMode.QuizPractice)
            teaching.Mode = TeachingMode.ReviewOnly;

        if (inCombat)
        {
            if (!game.Paused && game.Player is { } livePlayer)
                TrackPlayerMistakeStatuses(teaching, livePlayer);

            teaching.CheckAutoStepPause(game);
            HandleFreezeHotkey(game, teaching);
        }

        var fallbackOverview =
            (game.ActiveScenario as ITeachingOverviewProvider)?.TeachingOverview ??
            (game.Opening?.Session?.Scenario as ITeachingOverviewProvider)?.TeachingOverview ??
            (game.Opening?.Parameters.Scenario as ITeachingOverviewProvider)?.TeachingOverview;

        var snapshot = Snapshot = teaching.ReadOverlay(inCombat, fallbackOverview);
        if (snapshot == null) return;

        // 3D arena anatomy is ONLY drawn while frozen for post-mortem review or while watching AI Demo replay.
        // Live manual play NEVER draws floor AoEs, safe spots, facing arrows, or knockback previews.
        if (snapshot.IsTeachingPaused && snapshot.Freeze is { } activeFreeze)
        {
            DrawFreezeWorldComparison(game, snapshot, activeFreeze);
        }
        else if (inCombat && isAiDemo && game.Player is { } player && player.IsAlive())
        {
            DrawWorldOverlay(game, player, snapshot);
        }

        if (inCombat && !snapshot.PrePull && !snapshot.IsTeachingPaused)
        {
            if (isAiDemo && !string.IsNullOrWhiteSpace(snapshot.Headline))
                DrawCenterBanner(game, snapshot);
            else if (!isAiDemo && snapshot.Mode == TeachingMode.WatchCue && snapshot.WatchGuide is { } watchGuide)
                DrawWatchGuideOverlay(game, watchGuide);
        }
    }

    private static void HandleFreezeHotkey(Game game, MechanicTeaching teaching)
    {
        if (game.Mode != SessionMode.Local || game.Opening != null || ImGui.GetIO().WantTextInput)
            return;
        if (!ImGui.IsKeyPressed(ImGuiKey.F9, false)) return;

        if (game.TeachingPaused)
        {
            var freeze = teaching.ActiveFreeze;
            if (freeze != null && freeze.Kind != TeachingFreezeKind.Manual &&
                (DateTimeOffset.UtcNow - freeze.TriggeredUtc).TotalSeconds < AutoFreezeKeyGuardSeconds)
                return;
            teaching.ResumeFromFreeze(game);
        }
        else if (!game.Paused)
        {
            teaching.PauseManually(game);
        }
    }

    internal static int? ResolveUmadStage(Game game)
    {
        if (game.ActiveScenario is UmadRun active) return active.Stage;
        if (game.Opening?.Session?.Scenario is UmadRun opening) return opening.StartingStage;
        if (game.Opening?.Parameters.Scenario is UmadRun paramRun) return paramRun.StartingStage;
        if (game.Zone == UmadZone.Instance)
        {
            var id = Plugin.ActiveControls?.EntryPreview("umad");
            return Math.Max(1, Array.FindIndex(Moniqi.Control.Protocol.PracticeEntry.Umad, e => e.Id == id) + 1);
        }
        return null;
    }

    private static void TrackPlayerMistakeStatuses(MechanicTeaching teaching, SimPlayer player)
    {
        if (trackedRunId != teaching.RunId)
        {
            trackedRunId = teaching.RunId;
            hadDamageDown = player.HasStatus(StatusDamageDown);
            hadPetrification = player.HasStatus(StatusPetrification);
            hadDeepFreeze = player.HasStatus(StatusDeepFreeze);
            showFreezeFullText = false;
            return;
        }

        var dd = player.HasStatus(StatusDamageDown);
        if (dd && !hadDamageDown)
            teaching.RecordMistake(player.Role, "吃到了机制判定，获得「伤害降低」", preventedByGodMode: false);
        hadDamageDown = dd;

        var petrify = player.HasStatus(StatusPetrification);
        if (petrify && !hadPetrification)
            teaching.RecordMistake(player.Role, "视线或白洞判定失败，获得「石化」", preventedByGodMode: false);
        hadPetrification = petrify;

        var freeze = player.HasStatus(StatusDeepFreeze);
        if (freeze && !hadDeepFreeze)
            teaching.RecordMistake(player.Role, "冰封结算时停止移动，获得「冻结」", preventedByGodMode: false);
        hadDeepFreeze = freeze;
    }

    // ===================== COACH MODE & SLICE HELPERS =====================

    private static bool IsAiDemoActive() => DebugBotControl.Enabled || Plugin.ActiveControls?.LocalAi == true;

    private static void SyncLocalAiTakeover(Game game, bool enabled)
    {
        Plugin.Config.BotControlsPlayer = enabled;
        if (!enabled)
        {
            DebugBotControl.Enabled = false;
            game.Player?.ClearAiFacing();
            game.Player?.StopMoving();
        }
        else
        {
            DebugBotControl.Enabled = true;
        }

        if (game.Mode != SessionMode.Local || Plugin.ActiveControls is not { } controls) return;
        Plugin.Framework.Run(() =>
        {
            try
            {
                if (!controls.Busy && (!enabled || controls.CanEnableLocalAi))
                {
                    controls.BeginFromPanel(
                        new Moniqi.Control.Protocol.ControlCommand { action = "setPlayerAi", enabled = enabled },
                        _ => { });
                }
            }
            catch
            {
                // Mid-combat AI demo falls back to movement-only DebugBotControl when full combat AI cannot attach mid-pull.
            }
        });
    }

    private static void SetPureManualMode(Game game, MechanicTeaching teaching)
    {
        SyncLocalAiTakeover(game, false);
        teaching.Mode = TeachingMode.ReviewOnly;
        teaching.PauseOnMistake = true;
    }

    private static void SetWatchCueMode(Game game, MechanicTeaching teaching)
    {
        SyncLocalAiTakeover(game, false);
        teaching.Mode = TeachingMode.WatchCue;
        teaching.PauseOnMistake = true;
    }

    private static void SetAiDemoMode(Game game, MechanicTeaching teaching, bool enableSlowMo = false)
    {
        SyncLocalAiTakeover(game, true);
        teaching.Mode = TeachingMode.FullGuide;
        teaching.ShowVisualSandbox = true;
        teaching.ShowPartyGhosts = true;
        if (enableSlowMo) game.EventTimeScale = 0.6f;
    }

    private static void LaunchStageSlice(Game game, MechanicTeaching teaching, int stage, int sliceIndex, bool startImmediately, bool keepSeed = false)
    {
        var director = UmadPracticeDirector.Active;
        director.SetSelectedSlice(stage, sliceIndex);
        director.ClearDrillBanner();
        if (keepSeed)
        {
            var currentSeed = game.Opening?.Parameters.Seed ?? game.LastRun?.ActiveSeed ?? game.World.Rng.Seed;
            if (currentSeed <= 0) currentSeed = 1;
            game.SetRetrySeed(currentSeed);
            director.LockedSeed = currentSeed;
        }

        if (teaching.ActiveFreeze != null)
            teaching.ResumeFromFreeze(game);

        director.SkipCountdownOnce = startImmediately && sliceIndex > 0;
        Plugin.Framework.Run(() =>
        {
            if (game.Opening == null)
                game.ReturnToLocalOpening();
            if (startImmediately)
                game.BeginCountdown(_ => { }, PullCountdown.Minimum);
        });
    }

    private static void RestartCurrentWave(Game game, MechanicTeaching teaching, bool lockSeed = false, bool switchToAiDemo = false)
    {
        var director = UmadPracticeDirector.Active;
        if (switchToAiDemo)
            SetAiDemoMode(game, teaching, enableSlowMo: true);

        if (lockSeed)
        {
            var currentSeed = game.Opening?.Parameters.Seed ?? game.LastRun?.ActiveSeed ?? game.World.Rng.Seed;
            if (currentSeed <= 0) currentSeed = 1;
            game.SetRetrySeed(currentSeed);
            director.LockedSeed = currentSeed;
        }

        teaching.ResumeFromFreeze(game);
        var stage = ResolveUmadStage(game);
        var isSlice = stage is { } s && director.GetSelectedSlice(s) > 0;
        director.SkipCountdownOnce = isSlice;
        Plugin.Framework.Run(() =>
        {
            if (!game.ReturnToLocalOpening()) return;
            if (switchToAiDemo && Plugin.ActiveControls is { Busy: false, CanEnableLocalAi: true } controls)
            {
                try
                {
                    controls.BeginFromPanel(
                        new Moniqi.Control.Protocol.ControlCommand { action = "setPlayerAi", enabled = true },
                        _ => { });
                }
                catch { }
            }
            if (isSlice || switchToAiDemo)
                game.BeginCountdown(_ => { }, PullCountdown.Minimum);
        });
    }

    // ===================== 3D WORLD OVERLAYS & SANDBOX =====================

    private static void DrawWorldOverlay(Game game, SimPlayer player, TeachingOverlaySnapshot snapshot)
    {
        var draw = ImGui.GetBackgroundDrawList();
        var elapsed = game.World.Events.Elapsed;
        var playerPos = player.Position;

        DrawVisualSandbox(draw, game, playerPos, snapshot.Visuals, snapshot.QuizHidden, elapsed);
        DrawCallouts(draw, game, playerPos.Y, snapshot.Callouts, snapshot.QuizHidden);

        if (snapshot.HasPoint && !snapshot.QuizHidden)
            DrawTargetRingAndGuide(draw, game, playerPos, snapshot.Point, snapshot.PointLabel, player.Role, elapsed);

        if (snapshot.Facing is { } facing && !snapshot.QuizHidden)
            DrawFacingArrow(draw, game, player, playerPos, facing, elapsed);
    }

    private static void DrawFreezeWorldComparison(Game game, TeachingOverlaySnapshot snapshot, TeachingFreeze freeze)
    {
        var draw = ImGui.GetBackgroundDrawList();
        var baseY = freeze.HasPlayerPos ? freeze.PlayerPos.Y : (game.Player?.Position.Y ?? 0f);
        var playerPos = freeze.HasPlayerPos ? freeze.PlayerPos : (game.Player?.Position ?? Vector3.Zero);
        var elapsed = game.World.Events.Elapsed;

        var visuals = freeze.Visuals is { Count: > 0 } ? freeze.Visuals : snapshot.Visuals;
        DrawVisualSandbox(draw, game, playerPos, visuals, quizHidden: false, elapsed);
        DrawCallouts(draw, game, baseY, snapshot.Callouts, quizHidden: false);

        if (freeze.Kind == TeachingFreezeKind.Mistake)
        {
            if (freeze.HasPlayerPos)
                DrawFloorCircle(draw, game, freeze.PlayerPos, 1.05f, 0xFF4C5BFFu, 0x364C5BFFu, 3.4f, "× 你的站位", 0xDC2A1416u);

            if (freeze.HasExpectedPos)
            {
                var label = string.IsNullOrWhiteSpace(freeze.ExpectedLabel)
                    ? "✓ 鸟野正确位置"
                    : $"✓ 正确位置 · {freeze.ExpectedLabel}";
                DrawFloorCircle(draw, game, freeze.ExpectedPos, 1.15f, 0xFF74EA96u, 0x3474EA96u, 3.6f, label, 0xDC10281Au);
            }

            if (freeze.HasPlayerPos && freeze.HasExpectedPos)
            {
                var dx = freeze.ExpectedPos.X - freeze.PlayerPos.X;
                var dz = freeze.ExpectedPos.Z - freeze.PlayerPos.Z;
                var dist = MathF.Sqrt(dx * dx + dz * dz);
                if (dist > 1.0f)
                {
                    DrawDashedLine3D(draw, game,
                        new Vector3(freeze.PlayerPos.X, baseY + 0.14f, freeze.PlayerPos.Z),
                        new Vector3(freeze.ExpectedPos.X, baseY + 0.14f, freeze.ExpectedPos.Z),
                        0xEEFFFFFFu, 2f, 1.3f);

                    var midWorld = game.World.Coordinates.ToGlobal(
                        Vector3.Lerp(freeze.PlayerPos, freeze.ExpectedPos, 0.5f) + new Vector3(0f, 0.65f, 0f));
                    if (ProjectSafe(midWorld, out var midScreen))
                        DrawPill(draw, midScreen, $"偏离 {dist:F1}m", 0xFFFFFFFFu, 0xB0171717u);
                }
            }
        }
        else if (freeze.HasExpectedPos)
        {
            DrawTargetRingAndGuide(draw, game, playerPos, freeze.ExpectedPos, freeze.ExpectedLabel,
                game.Player?.Role ?? game.World.Party.PlayerRole, elapsed);
        }
    }

    private static bool ProjectSafe(Vector3 worldPos, out Vector2 screen)
    {
        if (!Plugin.GameGui.WorldToScreen(worldPos, out screen)) return false;
        var vp = ImGui.GetMainViewport();
        var margin = 1200f;
        return float.IsFinite(screen.X) && float.IsFinite(screen.Y) &&
               screen.X >= vp.WorkPos.X - margin && screen.X <= vp.WorkPos.X + vp.WorkSize.X + margin &&
               screen.Y >= vp.WorkPos.Y - margin && screen.Y <= vp.WorkPos.Y + vp.WorkSize.Y + margin;
    }

    private static void DrawVisualSandbox(
        ImDrawListPtr draw,
        Game game,
        Vector3 playerPos,
        IReadOnlyList<TeachingVisual> visuals,
        bool quizHidden,
        float elapsed)
    {
        if (visuals.Count == 0) return;
        var baseY = playerPos.Y;

        // Pass 1: filled zones (Cones & Rects) underneath everything
        for (var i = 0; i < visuals.Count; i++)
        {
            var v = visuals[i];
            if (v.IsAnswer && quizHidden) continue;
            switch (v)
            {
                case TeachingVisual.Cone cone:
                    DrawFloorCone(draw, game, baseY, cone);
                    break;
                case TeachingVisual.Rect rect:
                    DrawFloorRect(draw, game, baseY, rect);
                    break;
            }
        }

        // Pass 2: circles, lines, arrows, party ghosts, and live knockback arcs on top
        for (var i = 0; i < visuals.Count; i++)
        {
            var v = visuals[i];
            if (v.IsAnswer && quizHidden) continue;
            switch (v)
            {
                case TeachingVisual.Circle circle:
                    DrawSandboxCircle(draw, game, baseY, circle, elapsed);
                    break;
                case TeachingVisual.LinkLine link:
                    DrawSandboxLink(draw, game, baseY, link);
                    break;
                case TeachingVisual.Arrow arrow:
                    DrawSandboxArrow(draw, game, baseY, arrow);
                    break;
                case TeachingVisual.PartyGhost ghost:
                    DrawPartyGhost(draw, game, baseY, ghost);
                    break;
                case TeachingVisual.KnockbackPreview kb:
                    DrawKnockbackPreview(draw, game, playerPos, kb, elapsed);
                    break;
            }
        }
    }

    private static void DrawFloorCone(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.Cone cone)
    {
        var coords = game.World.Coordinates;
        var origin = new Vector3(cone.Origin.X, baseY + 0.05f, cone.Origin.Z);
        var slices = cone.HalfAngleRad >= MathF.PI * 0.45f ? 20 : 12;
        var rings = cone.Radius > 14f ? 3 : 2;
        var startAngle = cone.HeadingRad - cone.HalfAngleRad;
        var stepAngle = (cone.HalfAngleRad * 2f) / slices;

        // Draw subdivided radial quads so corners behind the camera clip cleanly.
        for (var r = 0; r < rings; r++)
        {
            var r0 = cone.Radius * r / rings;
            var r1 = cone.Radius * (r + 1) / rings;
            for (var s = 0; s < slices; s++)
            {
                var a0 = startAngle + s * stepAngle;
                var a1 = a0 + stepAngle;
                var d0 = new Vector3(MathF.Sin(a0), 0f, MathF.Cos(a0));
                var d1 = new Vector3(MathF.Sin(a1), 0f, MathF.Cos(a1));

                var p10 = coords.ToGlobal(origin + d0 * r1);
                var p11 = coords.ToGlobal(origin + d1 * r1);
                if (!ProjectSafe(p10, out var s10) || !ProjectSafe(p11, out var s11)) continue;

                if (r == 0)
                {
                    if (ProjectSafe(coords.ToGlobal(origin), out var s0))
                        draw.AddTriangleFilled(s0, s10, s11, cone.FillColor);
                }
                else
                {
                    var p00 = coords.ToGlobal(origin + d0 * r0);
                    var p01 = coords.ToGlobal(origin + d1 * r0);
                    if (ProjectSafe(p00, out var s00) && ProjectSafe(p01, out var s01))
                        draw.AddQuadFilled(s00, s10, s11, s01, cone.FillColor);
                }

                if (r == rings - 1)
                    draw.AddLine(s10, s11, cone.BorderColor, 2.2f);
            }
        }

        // Radial boundary lines
        var leftDir = new Vector3(MathF.Sin(startAngle), 0f, MathF.Cos(startAngle));
        var rightDir = new Vector3(MathF.Sin(cone.HeadingRad + cone.HalfAngleRad), 0f, MathF.Cos(cone.HeadingRad + cone.HalfAngleRad));
        DrawSegmentedLine3D(draw, game, origin, origin + leftDir * cone.Radius, cone.BorderColor, 2.0f, 6);
        DrawSegmentedLine3D(draw, game, origin, origin + rightDir * cone.Radius, cone.BorderColor, 2.0f, 6);

        if (!string.IsNullOrWhiteSpace(cone.Label))
        {
            var midDir = new Vector3(MathF.Sin(cone.HeadingRad), 0f, MathF.Cos(cone.HeadingRad));
            var labelWorld = coords.ToGlobal(origin + midDir * MathF.Min(cone.Radius * 0.58f, 11.5f) + new Vector3(0f, 0.35f, 0f));
            if (ProjectSafe(labelWorld, out var labelScreen))
                DrawPill(draw, labelScreen, cone.Label, cone.BorderColor, 0xB8101620u);
        }
    }

    private static void DrawFloorRect(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.Rect rect)
    {
        var coords = game.World.Coordinates;
        var origin = new Vector3(rect.Origin.X, baseY + 0.06f, rect.Origin.Z);
        var fwd = new Vector3(MathF.Sin(rect.HeadingRad), 0f, MathF.Cos(rect.HeadingRad));
        var right = new Vector3(MathF.Cos(rect.HeadingRad), 0f, -MathF.Sin(rect.HeadingRad));
        const int slices = 10;

        for (var i = 0; i < slices; i++)
        {
            var l0 = rect.Length * i / slices;
            var l1 = rect.Length * (i + 1) / slices;
            var p0L = coords.ToGlobal(origin + fwd * l0 - right * rect.HalfWidth);
            var p0R = coords.ToGlobal(origin + fwd * l0 + right * rect.HalfWidth);
            var p1R = coords.ToGlobal(origin + fwd * l1 + right * rect.HalfWidth);
            var p1L = coords.ToGlobal(origin + fwd * l1 - right * rect.HalfWidth);

            if (!ProjectSafe(p0L, out var s0L) || !ProjectSafe(p0R, out var s0R) ||
                !ProjectSafe(p1R, out var s1R) || !ProjectSafe(p1L, out var s1L))
                continue;

            draw.AddQuadFilled(s0L, s0R, s1R, s1L, rect.FillColor);
            draw.AddLine(s0L, s1L, rect.BorderColor, 2.2f);
            draw.AddLine(s0R, s1R, rect.BorderColor, 2.2f);
            if (i == 0) draw.AddLine(s0L, s0R, rect.BorderColor, 2.0f);
            if (i == slices - 1) draw.AddLine(s1L, s1R, rect.BorderColor, 2.0f);
        }

        if (!string.IsNullOrWhiteSpace(rect.Label))
        {
            var mid = origin + fwd * (rect.Length * 0.5f) + new Vector3(0f, 0.35f, 0f);
            if (ProjectSafe(coords.ToGlobal(mid), out var midScreen))
                DrawPill(draw, midScreen, rect.Label, rect.BorderColor, 0xB8101620u);
        }
    }

    private static void DrawSandboxCircle(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.Circle circle, float elapsed)
    {
        var radius = circle.Pulse && !PracticeGlass.Options.ReducedMotion ? circle.Radius + 0.14f * MathF.Sin(elapsed * 5.2f) : circle.Radius;
        var localCenter = new Vector3(circle.Center.X, baseY + 0.08f, circle.Center.Z);
        var centerGlobal = game.World.Coordinates.ToGlobal(localCenter);
        var hasCenter = ProjectSafe(centerGlobal, out var centerScreen);
        const int segs = 32;

        Vector2? prev = null;
        for (var i = 0; i <= segs; i++)
        {
            var angle = i * MathF.Tau / segs;
            var edge = centerGlobal + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius);
            if (!ProjectSafe(edge, out var screen))
            {
                prev = null;
                continue;
            }
            if (prev is { } from)
            {
                if (hasCenter && (circle.FillColor >> 24) > 0)
                    draw.AddTriangleFilled(centerScreen, from, screen, circle.FillColor);
                draw.AddLine(from, screen, circle.BorderColor, circle.Pulse && !PracticeGlass.Options.ReducedMotion ? 3.0f : 2.2f);
            }
            prev = screen;
        }

        if (!string.IsNullOrWhiteSpace(circle.Label))
        {
            var badgePos = game.World.Coordinates.ToGlobal(new Vector3(circle.Center.X, baseY + 0.72f, circle.Center.Z));
            if (ProjectSafe(badgePos, out var screen))
                DrawPill(draw, screen, circle.Label, circle.BorderColor, 0xC8111722u);
        }
    }

    private static void DrawSandboxLink(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.LinkLine link)
    {
        var a = new Vector3(link.From.X, baseY + 0.12f, link.From.Z);
        var b = new Vector3(link.To.X, baseY + 0.12f, link.To.Z);
        if (link.Dashed)
            DrawDashedLine3D(draw, game, a, b, link.Color, 2.6f, 1.4f);
        else
            DrawSegmentedLine3D(draw, game, a, b, link.Color, 2.6f, 8);

        if (!string.IsNullOrWhiteSpace(link.MidLabel))
        {
            var mid = game.World.Coordinates.ToGlobal(Vector3.Lerp(a, b, 0.5f) + new Vector3(0f, 0.45f, 0f));
            if (ProjectSafe(mid, out var screen))
                DrawPill(draw, screen, link.MidLabel, link.Color, 0xC0121822u);
        }
    }

    private static void DrawSandboxArrow(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.Arrow arrow)
    {
        var coords = game.World.Coordinates;
        var fwd = new Vector3(MathF.Sin(arrow.HeadingRad), 0f, MathF.Cos(arrow.HeadingRad));
        var right = new Vector3(MathF.Cos(arrow.HeadingRad), 0f, -MathF.Sin(arrow.HeadingRad));
        var tail = new Vector3(arrow.Origin.X, baseY + 0.14f, arrow.Origin.Z);
        var tip = tail + fwd * arrow.Length;
        var wingL = tip - fwd * 0.95f + right * 0.58f;
        var wingR = tip - fwd * 0.95f - right * 0.58f;

        DrawSegmentedLine3D(draw, game, tail, tip, arrow.Color, 3.6f, 4);
        if (ProjectSafe(coords.ToGlobal(tip), out var sTip) &&
            ProjectSafe(coords.ToGlobal(wingL), out var sL) &&
            ProjectSafe(coords.ToGlobal(wingR), out var sR))
        {
            draw.AddTriangleFilled(sTip, sL, sR, arrow.Color);
        }

        if (!string.IsNullOrWhiteSpace(arrow.Label) &&
            ProjectSafe(coords.ToGlobal(tail + new Vector3(0f, 0.78f, 0f)), out var sLabel))
        {
            DrawPill(draw, sLabel, arrow.Label, arrow.Color, 0xD0121822u);
        }
    }

    private static void DrawKnockbackPreview(
        ImDrawListPtr draw,
        Game game,
        Vector3 playerPos,
        TeachingVisual.KnockbackPreview kb,
        float elapsed)
    {
        var coords = game.World.Coordinates;
        var away2 = new Vector2(playerPos.X - kb.PushOrigin.X, playerPos.Z - kb.PushOrigin.Z);
        if (away2.LengthSquared() < 0.01f)
        {
            if (ProjectSafe(coords.ToGlobal(playerPos + new Vector3(0f, 1.3f, 0f)), out var warn))
                DrawPill(draw, warn, "[警] 与击退中心重合！挪开半步", 0xFF4C5BFFu, 0xDC2A1416u);
            return;
        }
        away2 = Vector2.Normalize(away2);
        var landing2 = new Vector2(playerPos.X, playerPos.Z) + away2 * kb.Distance;
        if (kb.FixedFromOrigin && landing2.Length() > kb.ClampRadius && landing2.Length() > 0.01f)
            landing2 = Vector2.Normalize(landing2) * kb.ClampRadius;

        var (safe, label) = kb.EvaluateLanding(landing2);
        var lineColor = safe ? 0xFF74EA96u : 0xFF4C5BFFu;
        var fillColor = safe ? 0x2674EA96u : 0x364C5BFFu;
        var pillBg = safe ? 0xD610261Au : 0xDC2A1416u;

        var start = new Vector3(playerPos.X, playerPos.Y + 0.18f, playerPos.Z);
        var end = new Vector3(landing2.X, playerPos.Y + 0.12f, landing2.Y);

        // Parabolic dashed knockback arc
        const int arcSteps = 16;
        for (var i = 0; i < arcSteps; i++)
        {
            if (i % 2 == 1) continue;
            var t0 = (float)i / arcSteps;
            var t1 = MathF.Min(1f, (i + 0.72f) / arcSteps);
            var p0 = Vector3.Lerp(start, end, t0) + new Vector3(0f, 1.45f * MathF.Sin(MathF.PI * t0), 0f);
            var p1 = Vector3.Lerp(start, end, t1) + new Vector3(0f, 1.45f * MathF.Sin(MathF.PI * t1), 0f);
            if (ProjectSafe(coords.ToGlobal(p0), out var s0) && ProjectSafe(coords.ToGlobal(p1), out var s1))
                draw.AddLine(s0, s1, lineColor, 3.2f);
        }

        // Pulsing landing ring
        var pulse = 1.05f + 0.14f * MathF.Sin(elapsed * 6f);
        DrawFloorCircle(draw, game, new Vector3(landing2.X, playerPos.Y, landing2.Y), pulse, lineColor, fillColor, 3.2f, label, pillBg);
    }

    private static void DrawPartyGhost(ImDrawListPtr draw, Game game, float baseY, TeachingVisual.PartyGhost ghost)
    {
        var coords = game.World.Coordinates;
        var from = new Vector3(ghost.From.X, baseY + 0.10f, ghost.From.Z);
        var to = new Vector3(ghost.To.X, baseY + 0.10f, ghost.To.Z);
        var dx = to.X - from.X;
        var dz = to.Z - from.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);

        if (dist > 1.0f)
            DrawDashedLine3D(draw, game, from, to, ghost.Color, 1.9f, 1.3f);

        var center = coords.ToGlobal(to);
        if (ProjectSafe(center, out var sCenter))
        {
            draw.AddCircleFilled(sCenter, 5.5f * ImGuiHelpers.GlobalScale, ghost.Color);
            var text = string.IsNullOrWhiteSpace(ghost.Tag) ? SeatLabels[(int)ghost.Role] : $"{SeatLabels[(int)ghost.Role]} {ghost.Tag}";
            DrawPill(draw, new Vector2(sCenter.X, sCenter.Y - 14f * ImGuiHelpers.GlobalScale), text, ghost.Color, 0xB8111620u);
        }
    }

    private static void DrawSegmentedLine3D(ImDrawListPtr draw, Game game, Vector3 a, Vector3 b, uint color, float thickness, int segments)
    {
        var coords = game.World.Coordinates;
        for (var i = 0; i < segments; i++)
        {
            var p0 = coords.ToGlobal(Vector3.Lerp(a, b, (float)i / segments));
            var p1 = coords.ToGlobal(Vector3.Lerp(a, b, (float)(i + 1) / segments));
            if (ProjectSafe(p0, out var s0) && ProjectSafe(p1, out var s1))
                draw.AddLine(s0, s1, color, thickness);
        }
    }

    private static void DrawDashedLine3D(ImDrawListPtr draw, Game game, Vector3 a, Vector3 b, uint color, float thickness, float stepMeters)
    {
        var dist = Vector3.Distance(a, b);
        if (dist < 0.25f) return;
        var coords = game.World.Coordinates;
        var segments = Math.Clamp((int)(dist / stepMeters), 2, 20);
        for (var s = 0; s < segments; s++)
        {
            var t0 = (float)s / segments;
            var t1 = MathF.Min(1f, t0 + 0.58f / segments);
            var p0 = coords.ToGlobal(Vector3.Lerp(a, b, t0));
            var p1 = coords.ToGlobal(Vector3.Lerp(a, b, t1));
            if (ProjectSafe(p0, out var s0) && ProjectSafe(p1, out var s1))
                draw.AddLine(s0, s1, color, thickness);
        }
    }

    private static void DrawFloorCircle(
        ImDrawListPtr draw,
        Game game,
        Vector3 localPos,
        float radius,
        uint ringColor,
        uint fillColor,
        float thickness,
        string label,
        uint pillBg)
    {
        var center = game.World.Coordinates.ToGlobal(new Vector3(localPos.X, localPos.Y + 0.10f, localPos.Z));
        var hasCenter = ProjectSafe(center, out var centerScreen);
        Vector2? previous = null;
        for (var i = 0; i <= 32; i++)
        {
            var angle = i * MathF.Tau / 32f;
            var edge = center + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius);
            if (!ProjectSafe(edge, out var screen))
            {
                previous = null;
                continue;
            }
            if (previous is { } from)
            {
                if (hasCenter && (fillColor >> 24) > 0)
                    draw.AddTriangleFilled(centerScreen, from, screen, fillColor);
                draw.AddLine(from, screen, ringColor, thickness);
            }
            previous = screen;
        }

        var badgeWorld = game.World.Coordinates.ToGlobal(new Vector3(localPos.X, localPos.Y + 0.85f, localPos.Z));
        if (ProjectSafe(badgeWorld, out var badgeScreen))
            DrawPill(draw, badgeScreen, label, ringColor, pillBg);
    }

    private static void DrawCallouts(
        ImDrawListPtr draw,
        Game game,
        float baseY,
        IReadOnlyList<TeachingCallout> callouts,
        bool quizHidden)
    {
        for (var i = 0; i < callouts.Count; i++)
        {
            var c = callouts[i];
            if (c.IsAnswer && quizHidden) continue;
            var worldPos = game.World.Coordinates.ToGlobal(new Vector3(c.Position.X, baseY + c.VerticalOffset, c.Position.Z));
            if (!ProjectSafe(worldPos, out var screen)) continue;
            DrawPill(draw, screen, c.Label, c.Color, 0xD2121720);
        }
    }

    private static void DrawTargetRingAndGuide(
        ImDrawListPtr draw,
        Game game,
        Vector3 playerLocal,
        Vector3 pointLocal,
        string? pointLabel,
        PartyRole role,
        float elapsed)
    {
        var dx = pointLocal.X - playerLocal.X;
        var dz = pointLocal.Z - playerLocal.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var arrived = dist <= ArrivalRadius;

        var center = game.World.Coordinates.ToGlobal(new Vector3(pointLocal.X, playerLocal.Y + 0.08f, pointLocal.Z));
        var hasCenter = ProjectSafe(center, out var centerScreen);
        var ringColor = arrived ? 0xE674EA96u : 0xFF36DAFFu;
        var fillColor = arrived ? 0x2674EA96u : 0x2836DAFFu;
        var radius = arrived ? 0.85f : 1.08f + 0.14f * MathF.Sin(elapsed * 4.5f);
        var thickness = arrived ? 2.4f : 3.2f;

        Vector2? previous = null;
        for (var i = 0; i <= 32; i++)
        {
            var angle = i * MathF.Tau / 32f;
            var edge = center + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius);
            if (!ProjectSafe(edge, out var screen))
            {
                previous = null;
                continue;
            }
            if (previous is { } from)
            {
                if (hasCenter) draw.AddTriangleFilled(centerScreen, from, screen, fillColor);
                draw.AddLine(from, screen, ringColor, thickness);
            }
            previous = screen;
        }

        if (!arrived && dist > 1.8f)
        {
            var dirX = dx / dist;
            var dirZ = dz / dist;
            var startLocal = new Vector3(playerLocal.X + dirX * 0.65f, playerLocal.Y + 0.10f, playerLocal.Z + dirZ * 0.65f);
            var endLocal = new Vector3(pointLocal.X - dirX * radius, playerLocal.Y + 0.10f, pointLocal.Z - dirZ * radius);
            DrawDashedLine3D(draw, game, startLocal, endLocal, 0xCC55E2FFu, 2.5f, 1.4f);
        }

        var badgeWorld = game.World.Coordinates.ToGlobal(new Vector3(pointLocal.X, playerLocal.Y + 0.75f, pointLocal.Z));
        if (ProjectSafe(badgeWorld, out var badgeScreen))
        {
            var baseLabel = string.IsNullOrWhiteSpace(pointLabel) ? $"{SeatLabels[(int)role]} 落点" : pointLabel;
            var text = arrived ? $"✓ {baseLabel} · 到位" : $"{baseLabel} · {dist:F1}m";
            DrawPill(draw, badgeScreen, text, ringColor, arrived ? 0xCC11261Bu : 0xD4141A24u);
        }
    }

    private static void DrawFacingArrow(
        ImDrawListPtr draw,
        Game game,
        SimPlayer player,
        Vector3 playerLocal,
        TeachingFacing facing,
        float elapsed)
    {
        var dx = facing.Target.X - playerLocal.X;
        var dz = facing.Target.Z - playerLocal.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len < 0.05f) return;

        var desired = new Vector2(dx / len, dz / len);
        if (facing.Away) desired = -desired;

        var playerForward = new Vector2(MathF.Sin(player.Rotation), MathF.Cos(player.Rotation));
        var aligned = Vector2.Dot(playerForward, desired) >= FacingToleranceCos;

        var arrowColor = aligned ? 0xFF70EE96u : 0xFF4C5BFFu;
        var perp = new Vector2(-desired.Y, desired.X);
        var pulse = aligned ? 0f : 0.25f * MathF.Sin(elapsed * 7f);
        var tail = new Vector3(playerLocal.X + desired.X * 0.75f, playerLocal.Y + 0.14f, playerLocal.Z + desired.Y * 0.75f);
        var tip = new Vector3(playerLocal.X + desired.X * (3.2f + pulse), playerLocal.Y + 0.14f, playerLocal.Z + desired.Y * (3.2f + pulse));
        var wingL = new Vector3(tip.X - desired.X * 0.85f + perp.X * 0.55f, playerLocal.Y + 0.14f, tip.Z - desired.Y * 0.85f + perp.Y * 0.55f);
        var wingR = new Vector3(tip.X - desired.X * 0.85f - perp.X * 0.55f, playerLocal.Y + 0.14f, tip.Z - desired.Y * 0.85f - perp.Y * 0.55f);

        var coords = game.World.Coordinates;
        if (ProjectSafe(coords.ToGlobal(tail), out var sTail) && ProjectSafe(coords.ToGlobal(tip), out var sTip))
        {
            draw.AddLine(sTail, sTip, arrowColor, 4.2f);
            if (ProjectSafe(coords.ToGlobal(wingL), out var sL) && ProjectSafe(coords.ToGlobal(wingR), out var sR))
                draw.AddTriangleFilled(sTip, sL, sR, arrowColor);

            var labelPos = new Vector2(sTip.X, sTip.Y - 22f * ImGuiHelpers.GlobalScale);
            var text = aligned ? $"✓ 面向正确 ({facing.Label})" : $"[转向] 立刻转向：{facing.Label}";
            DrawPill(draw, labelPos, text, arrowColor, aligned ? 0xCC11261Bu : 0xDC2A1614u);
        }
    }

    private static void DrawPill(ImDrawListPtr draw, Vector2 center, string text, uint borderColor, uint bgColor)
    {
        var size = ImGui.CalcTextSize(text);
        var padX = 7f * ImGuiHelpers.GlobalScale;
        var padY = 3.2f * ImGuiHelpers.GlobalScale;
        var min = new Vector2(center.X - size.X * 0.5f - padX, center.Y - size.Y * 0.5f - padY);
        var max = new Vector2(center.X + size.X * 0.5f + padX, center.Y + size.Y * 0.5f + padY);
        draw.AddRectFilled(min, max, bgColor, 5f);
        draw.AddRect(min, max, borderColor, 5f, ImDrawFlags.None, 1.4f);
        draw.AddText(new Vector2(min.X + padX, min.Y + padY), 0xFFF5F8FFu, text);
    }

    // ===================== CENTER-TOP ACTION BANNER =====================

    private static void DrawCenterBanner(Game game, TeachingOverlaySnapshot snapshot)
    {
        var scale = PracticeGlass.Scale;
        var viewport = ImGui.GetMainViewport();

        var arrived = false;
        if (snapshot.HasPoint && !snapshot.QuizHidden && game.Player is { } p && p.IsAlive())
        {
            var dx = snapshot.Point.X - p.Position.X;
            var dz = snapshot.Point.Z - p.Position.Z;
            arrived = dx * dx + dz * dz <= ArrivalRadius * ArrivalRadius;
        }

        string primaryText;
        Vector4 accentColor;
        Vector4 bgColor;
        if (snapshot.QuizHidden)
        {
            primaryText = $"先自己判断！（{snapshot.QuizRevealIn:F1}s 后显示 3D 答案）";
            accentColor = AmberColor;
            bgColor = new Vector4(0.16f, 0.12f, 0.06f, 0.86f);
        }
        else
        {
            var urgent = snapshot.Remaining is > 0f and <= 2.2f ||
                         snapshot.Headline.Contains("假", StringComparison.Ordinal) ||
                         snapshot.Headline.Contains("背对", StringComparison.Ordinal) ||
                         snapshot.Headline.Contains("死刑", StringComparison.Ordinal);
            if (arrived && snapshot.Facing == null)
            {
                primaryText = $"✓ 已到位 · {snapshot.Headline}";
                accentColor = GreenColor;
                bgColor = new Vector4(0.06f, 0.16f, 0.11f, 0.86f);
            }
            else if (urgent)
            {
                primaryText = snapshot.Headline;
                accentColor = CoralColor;
                bgColor = new Vector4(0.20f, 0.07f, 0.08f, 0.88f);
            }
            else
            {
                primaryText = snapshot.Headline;
                accentColor = GoldColor;
                bgColor = new Vector4(0.07f, 0.10f, 0.15f, 0.86f);
            }
        }

        var centerPos = new Vector2(
            viewport.WorkPos.X + viewport.WorkSize.X * 0.5f,
            viewport.WorkPos.Y + MathF.Max(68f * scale, viewport.WorkSize.Y * 0.08f));

        ImGui.SetNextWindowPos(centerPos, ImGuiCond.Always, new Vector2(0.5f, 0f));
        ImGui.SetNextWindowSizeConstraints(new Vector2(280f * scale, 0f), new Vector2(600f * scale, 140f * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(16f * scale, 8f * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1.8f * scale);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, PracticeGlass.Background);
        ImGui.PushStyleColor(ImGuiCol.Border, PracticeGlass.Line);

        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.AlwaysAutoResize |
                    ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoSavedSettings;

        if (ImGui.Begin("##MoniqiTeachingCenterBanner", flags))
        {
            ImGui.SetWindowFontScale(1.28f);
            var textSize = ImGui.CalcTextSize(primaryText);
            var avail = ImGui.GetContentRegionAvail().X;
            if (textSize.X < avail)
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (avail - textSize.X) * 0.5f);
            ImGui.TextColored(WhiteColor, primaryText);
            ImGui.SetWindowFontScale(1.0f);

            var aiTag = IsAiDemoActive() ? "[AI示范中 · F9定格] " : "";
            var sub = snapshot.QuizHidden && !string.IsNullOrWhiteSpace(snapshot.WatchFor)
                ? $"看点：{TrimText(snapshot.WatchFor, 36)}"
                : snapshot.Duration > 0.1f
                    ? $"{aiTag}{snapshot.Title} · 剩余 {snapshot.Remaining:F1}s"
                    : $"{aiTag}{snapshot.Title}";

            var subSize = ImGui.CalcTextSize(sub);
            var subAvail = ImGui.GetContentRegionAvail().X;
            if (subSize.X < subAvail)
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (subAvail - subSize.X) * 0.5f);
            ImGui.TextColored(IsAiDemoActive() ? CyanColor : accentColor, sub);

            if (snapshot.Duration > 0.1f)
            {
                var frac = Math.Clamp(snapshot.Remaining / snapshot.Duration, 0f, 1f);
                ImGui.PushStyleColor(ImGuiCol.PlotHistogram, accentColor);
                ImGui.ProgressBar(frac, new Vector2(-1f, 4.5f * scale), "");
                ImGui.PopStyleColor();
            }
        }
        ImGui.End();

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(3);
    }

    private static void DrawWatchGuideOverlay(Game game, TeachingWatchGuide guide)
    {
        if (string.IsNullOrWhiteSpace(guide.LookAt) && string.IsNullOrWhiteSpace(guide.HowToSolve))
            return;

        // Neutral gaze reticle / off-screen camera pointer for off-arena & world visual sources.
        // Never points at a safe/unsafe answer — only at the neutral source the player should inspect.
        if (guide.AnchorKind == WatchAnchorKind.WorldPoint && guide.WorldAnchor is { } localAnchor)
            DrawNeutralGazePointer(game, localAnchor, guide.AnchorTag ?? "看这");

        DrawWatchGuideCard(guide);
    }

    private static void DrawNeutralGazePointer(Game game, Vector3 localAnchor, string tag)
    {
        var scale = PracticeGlass.Scale;
        var vp = ImGui.GetMainViewport();
        var draw = ImGui.GetBackgroundDrawList();
        var coords = game.World.Coordinates;
        var targetWorld = coords.ToGlobal(localAnchor);
        var elapsed = game.World.Events.Elapsed;
        var pulse = 1.0f + 0.12f * MathF.Sin(elapsed * 5.0f);

        const uint goldBright = 0xFF4CD6FFu; // ABGR -> warm gold
        const uint goldSoft = 0xAA4CD6FFu;
        const uint pillBg = 0xDE121620u;

        var pad = 42f * scale;
        var inFront = Plugin.GameGui.WorldToScreen(targetWorld, out var screenPos);
        var finite = float.IsFinite(screenPos.X) && float.IsFinite(screenPos.Y);
        var onScreen = inFront && finite &&
            screenPos.X >= vp.WorkPos.X + pad && screenPos.X <= vp.WorkPos.X + vp.WorkSize.X - pad &&
            screenPos.Y >= vp.WorkPos.Y + pad && screenPos.Y <= vp.WorkPos.Y + vp.WorkSize.Y - pad;

        if (onScreen)
        {
            // Draw four subtle pulsing corner brackets around the neutral visual source (no floor AoE).
            var r = 16f * scale * pulse;
            var arm = 7f * scale;
            var cx = screenPos.X;
            var cy = screenPos.Y;
            draw.AddLine(new Vector2(cx - r, cy - r), new Vector2(cx - r + arm, cy - r), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx - r, cy - r), new Vector2(cx - r, cy - r + arm), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx + r, cy - r), new Vector2(cx + r - arm, cy - r), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx + r, cy - r), new Vector2(cx + r, cy - r + arm), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx - r, cy + r), new Vector2(cx - r + arm, cy + r), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx - r, cy + r), new Vector2(cx - r, cy + r - arm), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx + r, cy + r), new Vector2(cx + r - arm, cy + r), goldBright, 2.4f);
            draw.AddLine(new Vector2(cx + r, cy + r), new Vector2(cx + r, cy + r - arm), goldBright, 2.4f);
            draw.AddCircle(screenPos, 3.2f * scale, goldSoft, 12, 1.8f);

            var pillPos = new Vector2(cx, cy - r - 15f * scale);
            DrawPill(draw, pillPos, $"[看这] {tag}", goldBright, pillBg);
            return;
        }

        // Off-screen or behind camera: compute screen-space direction toward the neutral landmark.
        var vpCenter = vp.WorkPos + vp.WorkSize * 0.5f;
        Vector2 dir;
        if (inFront && finite && Vector2.DistanceSquared(screenPos, vpCenter) > 4f)
        {
            dir = Vector2.Normalize(screenPos - vpCenter);
        }
        else
        {
            var playerLocal = game.Player?.Position ?? Vector3.Zero;
            var p0 = coords.ToGlobal(new Vector3(playerLocal.X, playerLocal.Y + 1.2f, playerLocal.Z));
            var delta3 = targetWorld - p0;
            if (delta3.LengthSquared() > 0.01f &&
                Plugin.GameGui.WorldToScreen(p0, out var s0) &&
                Plugin.GameGui.WorldToScreen(p0 + Vector3.Normalize(delta3) * 0.35f, out var s1) &&
                float.IsFinite(s0.X) && float.IsFinite(s0.Y) && float.IsFinite(s1.X) && float.IsFinite(s1.Y) &&
                Vector2.DistanceSquared(s1, s0) > 0.25f)
            {
                dir = Vector2.Normalize(s1 - s0);
            }
            else
            {
                dir = new Vector2(0f, 1f);
            }
        }

        var minX = vp.WorkPos.X + 120f * scale;
        var maxX = vp.WorkPos.X + vp.WorkSize.X - 120f * scale;
        var minY = vp.WorkPos.Y + 118f * scale;
        var maxY = vp.WorkPos.Y + vp.WorkSize.Y - 84f * scale;
        var halfW = MathF.Max(40f, (maxX - minX) * 0.5f);
        var halfH = MathF.Max(40f, (maxY - minY) * 0.5f);
        var boxCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        var tx = MathF.Abs(dir.X) > 1e-4f ? halfW / MathF.Abs(dir.X) : float.PositiveInfinity;
        var ty = MathF.Abs(dir.Y) > 1e-4f ? halfH / MathF.Abs(dir.Y) : float.PositiveInfinity;
        var tEdge = MathF.Min(tx, ty);
        var edgePos = boxCenter + dir * tEdge;

        // Draw directional chevron pointing outward toward the off-screen landmark.
        var perp = new Vector2(-dir.Y, dir.X);
        var tip = edgePos + dir * (14f * scale * pulse);
        var baseL = edgePos - dir * (4f * scale) + perp * (8f * scale);
        var baseR = edgePos - dir * (4f * scale) - perp * (8f * scale);
        draw.AddTriangleFilled(tip, baseL, baseR, goldBright);

        var dirText = FormatDirectionHint(dir);
        var labelAnchor = edgePos - dir * (22f * scale);
        DrawPill(draw, labelAnchor, $"{dirText} {tag}", goldBright, pillBg);
    }

    private static string FormatDirectionHint(Vector2 dir)
    {
        var ax = MathF.Abs(dir.X);
        var ay = MathF.Abs(dir.Y);
        if (ay > ax * 1.6f) return dir.Y < 0f ? "↑抬头" : "↓转身";
        if (ax > ay * 1.6f) return dir.X < 0f ? "←左转" : "→右转";
        return (dir.X < 0f, dir.Y < 0f) switch
        {
            (true, true) => "↑←左上",
            (false, true) => "↑→右上",
            (true, false) => "↓←左下",
            (false, false) => "↓→右下",
        };
    }

    private static void DrawWatchGuideCard(TeachingWatchGuide guide)
    {
        var scale = PracticeGlass.Scale;
        var viewport = ImGui.GetMainViewport();

        var isSelf = guide.AnchorKind == WatchAnchorKind.SelfStatus;
        var cardPos = isSelf
            ? new Vector2(
                viewport.WorkPos.X + viewport.WorkSize.X * 0.5f,
                viewport.WorkPos.Y + viewport.WorkSize.Y * 0.76f)
            : new Vector2(
                viewport.WorkPos.X + viewport.WorkSize.X * 0.5f,
                viewport.WorkPos.Y + MathF.Max(58f * scale, viewport.WorkSize.Y * 0.068f));
        var pivot = isSelf ? new Vector2(0.5f, 1.0f) : new Vector2(0.5f, 0.0f);

        var (sourcePrefix, accentColor) = guide.AnchorKind switch
        {
            WatchAnchorKind.SelfStatus => ("看状态栏 / 自身", CyanColor),
            WatchAnchorKind.WorldPoint => ("看场外目标", GoldColor),
            WatchAnchorKind.ArenaEdge => ("看场地 / 场边", SkyBlueColor),
            WatchAnchorKind.Boss => ("看 BOSS", AmberColor),
            _ => ("看点教学", GoldColor),
        };
        var badge = string.IsNullOrWhiteSpace(guide.AnchorTag)
            ? $"[{sourcePrefix}]"
            : $"[{sourcePrefix}] {guide.AnchorTag}";

        var maxWidth = MathF.Min(540f * scale, viewport.WorkSize.X - 40f * scale);
        ImGui.SetNextWindowPos(cardPos, ImGuiCond.Always, pivot);
        ImGui.SetNextWindowSizeConstraints(new Vector2(280f * scale, 0f), new Vector2(maxWidth, 175f * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 9f * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(15f * scale, 8f * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6f * scale, 4f * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1.2f * scale);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, PracticeGlass.Background);
        ImGui.PushStyleColor(ImGuiCol.Border, PracticeGlass.Line);

        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.AlwaysAutoResize |
                    ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoSavedSettings;

        if (ImGui.Begin("##MoniqiTeachingWatchCue", flags))
        {
            // Draw crisp left accent stripe inside the card for peripheral source recognition.
            var winPos = ImGui.GetWindowPos();
            var winSize = ImGui.GetWindowSize();
            ImGui.GetWindowDrawList().AddRectFilled(
                winPos + new Vector2(2f * scale, 6f * scale),
                winPos + new Vector2(6f * scale, winSize.Y - 6f * scale),
                ImGui.ColorConvertFloat4ToU32(accentColor),
                2f * scale);

            var wrapLocal = ImGui.GetCursorPosX() + MathF.Max(220f * scale, maxWidth - 32f * scale);
            ImGui.PushTextWrapPos(wrapLocal);
            ImGui.TextColored(accentColor, badge);

            if (!string.IsNullOrWhiteSpace(guide.LookAt))
                DrawCompactCueLine("看", GoldColor, guide.LookAt, WhiteColor);

            if (!string.IsNullOrWhiteSpace(guide.HowToSolve))
                DrawCompactCueLine("解", GreenColor, guide.HowToSolve, new Vector4(0.84f, 0.98f, 0.88f, 1f));

            ImGui.PopTextWrapPos();
        }
        ImGui.End();

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(4);
    }

    private static void DrawCompactCueLine(string tag, Vector4 tagColor, string text, Vector4 textColor)
    {
        ImGui.TextColored(tagColor, $"{tag}：");
        ImGui.SameLine(0f, 3f);
        ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
    }

    // ===================== COMPACT LIVE MINI-TOOLBAR =====================

    internal static void DrawCoachPanel(Game game, MechanicTeaching teaching, TeachingOverlaySnapshot snapshot, bool inCombat)
    {
        var stage = ResolveUmadStage(game);
        var review = snapshot.Mistakes.Count > 0 ? snapshot.Mistakes : snapshot.PreviousRunMistakes;
        ImGui.TextWrapped(snapshot.Overview?.PhaseTitle ?? snapshot.Title);
        var director = UmadPracticeDirector.Active;
        if (snapshot.PrePull && PullCountdown.Remaining(game) is > 0f)
            ImGui.TextColored(AmberColor, $"开战倒计时  {PullCountdown.Remaining(game):F1}s");
        else if (snapshot.PrePull && director.DrillCleanStreak > 0)
            ImGui.TextColored(GreenColor, $"连续无失误  {director.DrillCleanStreak} 轮    {director.LastDrillBanner}");
        DrawCoachTabBar(review.Count);
        var height = Math.Max(6 * PracticeGlass.Unit, ImGui.GetContentRegionAvail().Y);
        if (ImGui.BeginChild("##CoachTabBody" + activeCoachTab, new Vector2(-1, height), false))
        {
            switch (activeCoachTab)
            {
                case 0: DrawPracticeTab(game, teaching, snapshot, stage, inCombat); break;
                case 1: DrawReviewTab(teaching, review, snapshot.Mistakes.Count > 0 ? "本轮失误复盘" : "上轮失误复盘"); break;
                default: DrawTrainerSettingsTab(game, teaching, stage); break;
            }
        }
        ImGui.EndChild();
    }

    private static void DrawCoachTabBar(int mistakeCount)
    {
        var scale = PracticeGlass.Scale;
        var availW = ImGui.GetContentRegionAvail().X;
        var gap = 4f * scale;
        var tabW = (availW - gap * 2f) / 3f;
        var tabH = 28f * scale;

        string[] labels =
        [
            "练习",
            mistakeCount > 0 ? $"复盘 ({mistakeCount})" : "复盘",
            "点名 · 设置",
        ];

        for (var i = 0; i < 3; i++)
        {
            if (i > 0) ImGui.SameLine(0f, gap);
            var active = activeCoachTab == i;
            var accent = i == 1 && mistakeCount > 0 ? AmberColor : CyanColor;
            var bg = active ? BtnActive : BtnIdle;
            ImGui.PushStyleColor(ImGuiCol.Button, bg);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.17f, 0.24f, 0.34f, 0.98f));
            ImGui.PushStyleColor(ImGuiCol.Text, active ? WhiteColor : (i == 1 && mistakeCount > 0 ? AmberColor : MutedColor));
            if (ImGui.Button($"{labels[i]}##CoachTab_{i}", new Vector2(tabW, tabH)))
                activeCoachTab = i;
            ImGui.PopStyleColor(3);

            if (active)
            {
                var rMin = ImGui.GetItemRectMin();
                var rMax = ImGui.GetItemRectMax();
                ImGui.GetWindowDrawList().AddRectFilled(
                    new Vector2(rMin.X + 4f * scale, rMax.Y - 2.5f * scale),
                    new Vector2(rMax.X - 4f * scale, rMax.Y),
                    ImGui.ColorConvertFloat4ToU32(accent),
                    1.5f * scale);
            }
        }
    }

    // --------------------- TAB 0: PRACTICE (CLEAN 3-STEP WORKFLOW) ---------------------

    private static void DrawPracticeTab(
        Game game,
        MechanicTeaching teaching,
        TeachingOverlaySnapshot snapshot,
        int? stage,
        bool inCombat)
    {
        var scale = PracticeGlass.Scale;
        var availW = ImGui.GetContentRegionAvail().X;
        var gap = 6f * scale;

        if (game.Mode == SessionMode.Local)
        {
            // Step 1: Practice Mode (3 equal-width segmented buttons)
            DrawSectionHeading("1. 选择教学模式");
            var isAi = IsAiDemoActive();
            var isPure = !isAi && snapshot.Mode == TeachingMode.ReviewOnly;
            var isCue = !isAi && snapshot.Mode == TeachingMode.WatchCue;
            var modeW = (availW - gap * 2f) / 3f;
            var modeH = 29f * scale;

            if (DrawGridButton("纯净实战", "ModePure", new Vector2(modeW, modeH), isPure,
                    new Vector4(0.12f, 0.46f, 0.30f, 0.98f), GreenColor,
                    "默认：手操零绘图零剧透，100% 还原野队；仅犯错后自动定格 3D 复盘"))
                SetPureManualMode(game, teaching);
            ImGui.SameLine(0f, gap);
            if (DrawGridButton("看点教学", "ModeCue", new Vector2(modeW, modeH), isCue,
                    new Vector4(0.46f, 0.32f, 0.12f, 0.98f), GoldColor,
                    "手操依然零绘图、绝不剧透答案；按机制真实来源引导视线并给出通用鸟野判法"))
                SetWatchCueMode(game, teaching);
            ImGui.SameLine(0f, gap);
            if (DrawGridButton("AI 示范", "ModeAi", new Vector2(modeW, modeH), isAi,
                    new Vector4(0.14f, 0.38f, 0.54f, 0.98f), CyanColor,
                    "AI 托管跑一遍作为 3D 立体攻略录像；切回手操立即关闭全部绘图"))
                SetAiDemoMode(game, teaching);

            var modeDesc = isAi
                ? "AI 托管演示 3D 阵型与判定区，可随时按 F9 定格观察。"
                : isCue
                    ? "零绘图零剧透：按机制来源引导视线（场外/状态栏/场地）+ 通用判法。"
                    : "零绘图零剧透：还原野队手感，仅在失误时 3D 定格复盘。";
            DrawWrappedText(MutedColor, modeDesc);

            // Step 2: Drill Slice Selector (Full-width full stage + clean 2-column slice grid)
            if (stage is { } s)
            {
                ImGui.Spacing();
                DrawSectionHeading($"2. 选择 P{s} 练习段落");
                var director = UmadPracticeDirector.Active;
                var slices = UmadPracticeDirector.GetSlicesForStage(s);
                var selected = director.GetSelectedSlice(s);

                // Row 0: Full stage full-width button
                if (slices.Count > 0)
                {
                    var full = slices[0];
                    if (DrawGridButton(full.FullTitle, $"Slice_{s}_0", new Vector2(availW, 26f * scale), selected == 0,
                            new Vector4(0.14f, 0.36f, 0.48f, 0.98f), CyanColor, full.Hint))
                    {
                        director.SetSelectedSlice(s, 0);
                        director.ClearDrillBanner();
                        if (inCombat) LaunchStageSlice(game, teaching, s, 0, startImmediately: false);
                    }
                }

                // Rows 1..N: Clean 2-column grid for drill slices
                var sliceCount = slices.Count - 1;
                if (sliceCount > 0)
                {
                    var halfW = (availW - gap) * 0.5f;
                    var sliceH = 28f * scale;
                    for (var i = 1; i < slices.Count; i++)
                    {
                        var spec = slices[i];
                        var col = (i - 1) % 2;
                        if (col == 1) ImGui.SameLine(0f, gap);
                        var isLastOdd = i == slices.Count - 1 && col == 0;
                        var btnW = isLastOdd ? availW : halfW;

                        if (DrawGridButton(spec.ShortLabel, $"Slice_{s}_{spec.SliceIndex}", new Vector2(btnW, sliceH),
                                selected == spec.SliceIndex,
                                new Vector4(0.14f, 0.42f, 0.54f, 0.98f), CyanColor,
                                $"{spec.FullTitle}\n{spec.Hint}"))
                        {
                            director.SetSelectedSlice(s, spec.SliceIndex);
                            director.ClearDrillBanner();
                            if (inCombat) LaunchStageSlice(game, teaching, s, spec.SliceIndex, startImmediately: true);
                        }
                    }
                }

                var current = UmadPracticeDirector.GetSliceSpec(s, selected);
                DrawAccentCard(SurfaceBg, new Vector4(0.36f, 0.62f, 0.78f, 0.85f), () =>
                {
                    DrawWrappedText(MutedColor, current.Hint);
                });

                // Step 3: Primary Hero CTA
                ImGui.Spacing();
                if (!inCombat)
                {
                    var ctaH = 34f * scale;
                    if (!current.IsFull)
                    {
                        var loopW = 96f * scale;
                        var ctaW = MathF.Max(120f * scale, availW - loopW - gap);
                        if (DrawHeroButton($"立即开练 · {current.ShortLabel}", "StartSliceHero", ctaW, ctaH,
                                new Vector4(0.11f, 0.52f, 0.33f, 0.98f), new Vector4(0.15f, 0.62f, 0.40f, 1.00f),
                                "跳过 5 秒倒计时，3 秒直接切入本段落开始练习"))
                            LaunchStageSlice(game, teaching, s, current.SliceIndex, startImmediately: true);

                        ImGui.SameLine(0f, gap);
                        var loopText = director.AutoLoopDrill ? "✓ 循环" : "单轮";
                        if (DrawGridButton(loopText, "ToggleLoopDrill", new Vector2(loopW, ctaH), director.AutoLoopDrill,
                                new Vector4(0.14f, 0.40f, 0.32f, 0.98f), GreenColor,
                                "开启后：本切片打完 2 秒自动换新点名续练"))
                            director.AutoLoopDrill = !director.AutoLoopDrill;
                    }
                    else
                    {
                        if (DrawHeroButton($"开始完整 P{s} 练习（5秒倒计时）", "StartFullHero", availW, ctaH,
                                new Vector4(0.11f, 0.52f, 0.33f, 0.98f), new Vector4(0.15f, 0.62f, 0.40f, 1.00f),
                                "启动完整阶段开怪倒计时"))
                            LaunchStageSlice(game, teaching, s, 0, startImmediately: true);
                    }
                }
                else
                {
                    var halfW = (availW - gap) * 0.5f;
                    var ctaH = 31f * scale;
                    if (snapshot.IsTeachingPaused)
                    {
                        if (DrawHeroButton("继续战斗 (F9)", "CombatResumeBtn", halfW, ctaH,
                                new Vector4(0.11f, 0.52f, 0.33f, 0.98f), new Vector4(0.15f, 0.62f, 0.40f, 1.00f), null))
                            teaching.ResumeFromFreeze(game);
                    }
                    else if (!game.Paused)
                    {
                        if (DrawHeroButton("定格观察 (F9)", "CombatPauseBtn", halfW, ctaH,
                                new Vector4(0.18f, 0.32f, 0.46f, 0.96f), new Vector4(0.24f, 0.40f, 0.56f, 1.00f),
                                "暂停画面并展开 3D 阵型与判定解剖"))
                            teaching.PauseManually(game);
                    }
                    ImGui.SameLine(0f, gap);
                    if (DrawHeroButton("重来这一波", "CombatRetryBtn", halfW, ctaH,
                            new Vector4(0.36f, 0.25f, 0.12f, 0.96f), new Vector4(0.46f, 0.32f, 0.16f, 1.00f),
                            "立刻重开当前切片/阶段"))
                        RestartCurrentWave(game, teaching);
                }
            }

            // Bottom quick toggles (2 clean equal-width buttons)
            ImGui.Spacing();
            var toggleW = (availW - gap) * 0.5f;
            var toggleH = 26f * scale;
            var isSlow = game.EventTimeScale < 0.85f;
            if (DrawGridButton(isSlow ? "速度：0.6x 慢放" : "速度：1.0x 原速", "QuickSpeed", new Vector2(toggleW, toggleH), isSlow,
                    new Vector4(0.44f, 0.30f, 0.12f, 0.96f), AmberColor,
                    "点击切换 1.0x 原速 / 0.6x 慢放"))
                game.EventTimeScale = isSlow ? 1.0f : 0.6f;

            ImGui.SameLine(0f, gap);
            if (DrawGridButton(teaching.PauseOnMistake ? "失误定格：开" : "失误定格：关", "QuickFreeze", new Vector2(toggleW, toggleH), teaching.PauseOnMistake,
                    new Vector4(0.46f, 0.18f, 0.18f, 0.96f), CoralColor,
                    "失误瞬间自动 3D 定格，标出红圈→绿圈并可一键「换AI演这把」"))
                teaching.PauseOnMistake = !teaching.PauseOnMistake;
        }

        // In-combat expanded view: show current cue / AI demo lesson cleanly below controls
        if (inCombat && !snapshot.PrePull)
        {
            ImGui.Spacing();
            if (!IsAiDemoActive())
            {
                if (snapshot.Mode == TeachingMode.WatchCue && snapshot.WatchGuide is { } wg)
                {
                    DrawAccentCard(SurfaceBg, GoldColor, () =>
                    {
                        DrawCompactCueLine("看", GoldColor, wg.LookAt, WhiteColor);
                        if (!string.IsNullOrWhiteSpace(wg.HowToSolve))
                            DrawCompactCueLine("解", GreenColor, wg.HowToSolve, new Vector4(0.84f, 0.98f, 0.88f, 1f));
                    });
                }
            }
            else
            {
                DrawCombatLesson(teaching, snapshot);
            }
        }
    }

    // --------------------- TAB 1: MISTAKE REVIEW CARDS ---------------------

    private static void DrawReviewTab(
        MechanicTeaching teaching,
        IReadOnlyList<TeachingMistake> list,
        string heading)
    {
        var scale = PracticeGlass.Scale;
        var availW = ImGui.GetContentRegionAvail().X;

        if (list.Count == 0)
        {
            DrawAccentCard(new Vector4(0.08f, 0.17f, 0.12f, 0.86f), GreenColor, () =>
            {
                ImGui.TextColored(GreenColor, "✓ 暂无失误记录");
                DrawWrappedText(MutedColor, "当前保持干净记录！失误时系统会自动记录错因、偏离距离与鸟野正解，方便逐条复盘。");
            });
            return;
        }

        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(AmberColor, $"{heading}（共 {list.Count} 条）");
        var clearW = 58f * scale;
        ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX(), ImGui.GetWindowContentRegionMax().X - clearW));
        if (DrawGridButton("清空", "ClearMistakesTab", new Vector2(clearW, 22f * scale), false, BtnIdle, PanelBorder, "清空全部失误记录"))
        {
            teaching.ClearMistakeHistory();
            return;
        }

        ImGui.Spacing();
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var m = list[i];
            var accent = m.PreventedByGodMode ? AmberColor : CoralColor;
            var bg = m.PreventedByGodMode
                ? new Vector4(0.18f, 0.14f, 0.08f, 0.88f)
                : new Vector4(0.20f, 0.09f, 0.10f, 0.88f);

            DrawAccentCard(bg, accent, () =>
            {
                var godTag = m.PreventedByGodMode ? " [无敌保命]" : "";
                var distTag = m.DistanceError is > 1.5f ? $" · 偏离 {m.DistanceError.Value:F1}m" : "";
                DrawWrappedText(accent, $"#{m.Sequence}  [{FormatElapsed(m.ElapsedSeconds)}]  {m.LessonTitle}{godTag}{distTag}");
                DrawWrappedText(WhiteColor, $"错因：{m.Cause}");
                if (!string.IsNullOrWhiteSpace(m.ExpectedAction))
                    DrawWrappedText(GreenColor, $"正解：{m.ExpectedAction}");
            });
            if (i > 0) ImGui.Spacing();
        }
    }

    // --------------------- TAB 2: BRANCH TRAINER & ADVANCED SETTINGS ---------------------

    private static void DrawTrainerSettingsTab(Game game, MechanicTeaching teaching, int? stage)
    {
        var scale = PracticeGlass.Scale;
        var availW = ImGui.GetContentRegionAvail().X;
        var gap = 6f * scale;
        var director = UmadPracticeDirector.Active;

        // Advanced practice toggles
        DrawSectionHeading("进阶练习开关");
        var halfW = (availW - gap) * 0.5f;
        var btnH = 27f * scale;

        if (DrawGridButton(teaching.StepPause ? "新机制停：开" : "新机制停：关", "AdvStepPause", new Vector2(halfW, btnH), teaching.StepPause,
                new Vector4(0.14f, 0.42f, 0.34f, 0.96f), GreenColor,
                "每波新机制自动定格 3D 阵型，看懂按 F9 继续（恢复后绘图立刻消失）"))
            teaching.StepPause = !teaching.StepPause;

        if (game.CanSetRetrySeed)
        {
            ImGui.SameLine(0f, gap);
            var locked = !game.RerollOnRetry;
            if (DrawGridButton(locked ? "种子：已锁本把" : "种子：每次换新", "AdvSeedLock", new Vector2(halfW, btnH), locked,
                    new Vector4(0.45f, 0.26f, 0.14f, 0.96f), AmberColor,
                    locked ? "当前已锁定这把点名，重开完全一致；点击恢复自动换新" : "当前每次重开随机换新；点击锁定当前种子原样复盘"))
            {
                if (game.RerollOnRetry)
                {
                    var currentSeed = game.Opening?.Parameters.Seed ?? game.LastRun?.ActiveSeed ?? game.World.Rng.Seed;
                    if (currentSeed <= 0) currentSeed = 1;
                    game.SetRetrySeed(currentSeed);
                    director.LockedSeed = currentSeed;
                }
                else
                {
                    game.SetRetrySeed(0);
                    director.LockedSeed = null;
                }
            }
        }

        if (stage is not { } s) return;

        ImGui.Spacing();
        DrawSectionHeading($"P{s} 点名分支训练");

        var thirdW = (availW - gap * 2f) / 3f;
        if (DrawGridButton("智能轮换", "ModeSmart", new Vector2(thirdW, btnH), director.Mode == UmadPracticeSelectionMode.SmartRotation,
                new Vector4(0.14f, 0.42f, 0.48f, 0.98f), CyanColor, "推荐：自动优先安排还没练过的点名分支"))
            director.Mode = UmadPracticeSelectionMode.SmartRotation;
        ImGui.SameLine(0f, gap);
        if (DrawGridButton("纯随机", "ModeRand", new Vector2(thirdW, btnH), director.Mode == UmadPracticeSelectionMode.Random,
                new Vector4(0.14f, 0.42f, 0.48f, 0.98f), CyanColor, "与真野队一致的全随机点名"))
            director.Mode = UmadPracticeSelectionMode.Random;
        ImGui.SameLine(0f, gap);
        if (DrawGridButton("手动指定", "ModeManual", new Vector2(thirdW, btnH), director.Mode == UmadPracticeSelectionMode.Manual,
                new Vector4(0.14f, 0.42f, 0.48f, 0.98f), CyanColor, "手动锁定特定点名分支专项加练"))
            director.Mode = UmadPracticeSelectionMode.Manual;

        // Coverage is updated when assignments are rolled, so it can reveal the same answers as the summary.
        if (teaching.HideLiveAssignments)
        {
            DrawWrappedText(MutedColor, "本轮点名与分支统计将在练习结束后显示。");
            if (director.Mode == UmadPracticeSelectionMode.Manual)
                DrawManualStagePickers(s, director.Manual);
            return;
        }

        if (!string.IsNullOrWhiteSpace(director.LastPullSummary))
        {
            ImGui.Spacing();
            DrawAccentCard(SurfaceBg, CyanColor, () =>
            {
                DrawWrappedText(WhiteColor, director.LastPullSummary);
            });
        }

        ImGui.Spacing();
        var cov = director.GetCoverage(s);
        var frac = cov.TotalCount > 0 ? (float)cov.SeenCount / cov.TotalCount : 0f;
        var resetW = 54f * scale;
        ImGui.PushStyleColor(ImGuiCol.PlotHistogram, frac >= 1f ? GreenColor : CyanColor);
        ImGui.ProgressBar(frac, new Vector2(MathF.Max(120f * scale, availW - resetW - gap), 18f * scale),
            $"分支覆盖 {cov.SeenCount}/{cov.TotalCount}");
        ImGui.PopStyleColor();
        ImGui.SameLine(0f, gap);
        if (DrawGridButton("清零", "ResetCovBtn", new Vector2(resetW, 18f * scale), false, BtnIdle, PanelBorder, "清空本阶段分支统计"))
            director.ResetCoverage(s);

        ImGui.Spacing();
        if (director.Mode != UmadPracticeSelectionMode.Manual)
            DrawCoverageGrid(cov.Items, availW, scale);
        else
            DrawManualStagePickers(s, director.Manual);
    }

    private static void DrawCoverageGrid(IReadOnlyList<UmadCoverageItem> items, float availW, float scale)
    {
        var cols = availW >= 320f * scale ? 3 : 2;
        var colW = availW / cols;
        var baseX = ImGui.GetCursorPosX();
        for (var i = 0; i < items.Count; i++)
        {
            var col = i % cols;
            if (col > 0) ImGui.SameLine(baseX + col * colW);
            var item = items[i];
            var text = item.Count > 0 ? $"✓ {item.Label}" : $"· {item.Label}";
            ImGui.TextColored(item.Count > 0 ? GreenColor : MutedColor, text);
        }
    }

    // --------------------- REUSABLE MODERN UI PRIMITIVES ---------------------

    private static void DrawSectionHeading(string title)
    {
        ImGui.TextColored(new Vector4(0.76f, 0.84f, 0.94f, 0.92f), title);
    }

    private static bool DrawGridButton(
        string label,
        string id,
        Vector2 size,
        bool active,
        Vector4 activeBg,
        Vector4 activeBorder,
        string? tooltip)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, active ? BtnActive : BtnIdle);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, BtnHover);
        ImGui.PushStyleColor(ImGuiCol.Text, active ? WhiteColor : PracticeGlass.Subtle);
        var clicked = ImGui.Button($"{label}##{id}", size);
        ImGui.PopStyleColor(3);

        if (active)
        {
            var rMin = ImGui.GetItemRectMin();
            var rMax = ImGui.GetItemRectMax();
            ImGui.GetWindowDrawList().AddRectFilled(rMin, new Vector2(rMin.X + 2 * PracticeGlass.Scale, rMax.Y),
                ImGui.GetColorU32(PracticeGlass.Ice));
        }
        if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
        return clicked;
    }

    private static bool DrawHeroButton(
        string label,
        string id,
        float width,
        float height,
        Vector4 bg,
        Vector4 hover,
        string? tooltip)
    {
        var clicked = PracticeGlass.Action($"{label}##{id}", width, height);
        if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
        return clicked;
    }

    private static void DrawManualStagePickers(int stage, UmadManualOverrides m)
    {
        switch (stage)
        {
            case 1:
                m.P1Gi1Tether = DrawTriCombo("1神像连线", m.P1Gi1Tether, "随机", "我被连线(吃击退)", "我无连线");
                m.P1Gi1Fire = DrawTriCombo("1神像火球", m.P1Gi1Fire, "随机", "4人分摊", "8人分散");
                m.P1Gi1Laser = DrawTriCombo("1神像激光", m.P1Gi1Laser, "随机", "我吃激光(生塔)", "我补踩塔");
                m.P1Gi1Trap1 = DrawTriCombo("1神像1毒", m.P1Gi1Trap1, "随机", "我是1毒(站外)", "我无毒(吃击退)");
                m.P1Gi2Role = DrawTriCombo("2神像连线", m.P1Gi2Role, "随机", "1轮重力→2轮岩石", "1轮岩石→2轮重力");
                m.P1Gi3Arrows = DrawTriCombo("3神像箭头", m.P1Gi3Arrows, "随机", "同向箭头", "异向箭头");
                m.P1Gi3Will = DrawTriCombo("3神像心智", m.P1Gi3Will, "随机", "混乱(踩16箭头)", "睡眠(站定不动)");
                m.P1Gi3Gaze = DrawTriCombo("3神像眼睛", m.P1Gi3Gaze, "随机", "紫眼(背对东北)", "黄问号眼(面对西北)");
                break;
            case 2:
                m.P2Group = DrawTriCombo("遗弃AB组", m.P2Group, "随机", "A组(踩1/2/3/8轮)", "B组(踩4/5/6/7轮)");
                m.P2LastEnd = DrawTriCombo("8塔后终结", m.P2LastEnd, "随机", "过去终结(留A点)", "未来终结(对穿C点)");
                m.P2FirstWing = DrawTriCombo("破坏之翼单翼", m.P2FirstWing, "随机", "东翼亮(去西躲)", "西翼亮(去东躲)");
                break;
            case 3:
                m.P3Element = (P3PlayerElementOverride)DrawEnumCombo("一运夜音点名", (int)m.P3Element, ["随机", "[火]火点名(±45°分散)", "[水]水点名(火水晶分摊)", "无水火(火水晶分摊)"]);
                m.P3Wind = (P3PlayerWindOverride)DrawEnumCombo("真空波顺逆风", (int)m.P3Wind, ["随机", "混沌之风(背对艾克斯迪斯)", "混沌之逆风(面对艾克斯迪斯)"]);
                m.P3PlayerNumber = DrawEnumCombo("麻将号(1~8)", m.P3PlayerNumber, ["随机", "1号", "2号", "3号", "4号", "5号", "6号", "7号", "8号"]);
                m.P3BlackHoleLine = (P3LineChoice)DrawEnumCombo("二运黑洞土号", (int)m.P3BlackHoleLine, ["随机", "1号土(攻击1/2/3)", "2号土(锁链1/2/3)", "3号土(禁止1/2)"]);
                m.P3FirstSlap = DrawTriCombo("响亮亮耳光1", m.P3FirstSlap, "随机", "8人抱团分摊", "T/H/D三向分散");
                m.P3StompOrder = DrawTriCombo("NoCCHH踩塔", m.P3StompOrder, "随机", "我先分摊→换踩塔", "我先踩塔→换分摊");
                break;
            case 4:
                m.P4FloodDebuff = DrawTriCombo("鸳鸯锅DEBUFF", m.P4FloodDebuff, "随机", "超越死亡(吃同色)", "亚拉戈领域(吃异色)");
                m.P4FloodTruth = DrawTriCombo("无之泛滥真假", m.P4FloodTruth, "随机", "无问号(真)", "有问号(假·光色取反)");
                m.P4Gaze1Role = DrawTriCombo("第1轮石化眼", m.P4Gaze1Role, "随机", "我是石化眼", "我是人群");
                m.P4Gaze1Truth = DrawTriCombo("第1轮眼真假", m.P4Gaze1Truth, "随机", "真眼(背对)", "假眼(面对互看)");
                m.P4AccelBomb = DrawTriCombo("加速度炸弹", m.P4AccelBomb, "随机", "真炸弹(停手别动)", "假炸弹(保持移动)");
                break;
            default:
                m.P5FloodRotation = DrawTriCombo("洪水旋转方向", m.P5FloodRotation, "随机", "顺时针", "逆时针");
                m.P5Orch1Holy = DrawTriCombo("交响曲1波神圣", m.P5Orch1Holy, "随机", "1波吃神圣(2波退外)", "1波不吃(2波进内)");
                m.P5CelestriadDebuff = (P5CelestriadChoice)DrawEnumCombo("三星属性易伤", (int)m.P5CelestriadDebuff, ["随机", "[火]火易伤", "[冰]冰易伤", "[雷]雷易伤", "无易伤闲人"]);
                m.P5CelestriadSet1 = DrawTriCombo("三星第1轮二选一", m.P5CelestriadSet1, "随机", "龙卷(月环·站内)", "地震(钢铁·站外)");
                break;
        }
        ImGui.Spacing();
        if (DrawGridButton($"恢复 P{stage} 全部随机", $"ResetManualP{stage}", new Vector2(ImGui.GetContentRegionAvail().X, 26f * ImGuiHelpers.GlobalScale),
                false, BtnIdle, PanelBorder, null))
            m.ResetStage(stage);
    }

    private static TriChoice DrawTriCombo(string label, TriChoice current, string opt0, string opt1, string opt2)
        => (TriChoice)DrawEnumCombo(label, (int)current, [opt0, opt1, opt2]);

    private static int DrawEnumCombo(string label, int current, string[] options)
    {
        var scale = PracticeGlass.Scale;
        var labelW = 92f * scale;
        var availW = ImGui.GetContentRegionAvail().X;
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(MutedColor, label);
        ImGui.SameLine(labelW);
        ImGui.SetNextItemWidth(MathF.Max(120f * scale, availW - labelW));
        var idx = Math.Clamp(current, 0, options.Length - 1);
        if (ImGui.BeginCombo($"##umadManual_{label}", options[idx]))
        {
            for (var i = 0; i < options.Length; i++)
            {
                if (ImGui.Selectable(options[i], i == idx))
                    idx = i;
                if (i == idx) ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }
        return idx;
    }

    private static void DrawCombatLesson(MechanicTeaching teaching, TeachingOverlaySnapshot snapshot)
    {
        if (snapshot.Duration > 0.1f)
        {
            var fraction = Math.Clamp(snapshot.Remaining / snapshot.Duration, 0f, 1f);
            var barColor = snapshot.Remaining <= 2.2f ? CoralColor
                : snapshot.Remaining <= 4.5f ? AmberColor
                : CyanColor;
            ImGui.PushStyleColor(ImGuiCol.PlotHistogram, barColor);
            ImGui.ProgressBar(fraction, new Vector2(-1f, 14f * ImGuiHelpers.GlobalScale), $"剩余 {snapshot.Remaining:F1}s");
            ImGui.PopStyleColor();
        }

        if (snapshot.QuizHidden)
        {
            DrawAccentCard(new Vector4(0.18f, 0.14f, 0.07f, 0.88f), AmberColor, () =>
                DrawWrappedText(AmberColor, $"先自己判断！{snapshot.QuizRevealIn:F1}s 后显示 3D 答案。"));
        }
        else
        {
            DrawAccentCard(SurfaceBg, CyanColor, () =>
            {
                if (!string.IsNullOrWhiteSpace(snapshot.Instruction))
                    DrawTaggedRow("动作", GreenColor, snapshot.Instruction, GreenColor);
                if (!string.IsNullOrWhiteSpace(snapshot.Principle))
                    DrawTaggedRow("原理", SkyBlueColor, snapshot.Principle, new Vector4(0.84f, 0.92f, 1.00f, 1f));
                if (!string.IsNullOrWhiteSpace(snapshot.WatchFor))
                    DrawTaggedRow("看点", GoldColor, snapshot.WatchFor, WhiteColor);
            });
        }

        if (!string.IsNullOrWhiteSpace(snapshot.NextTitle))
            ImGui.TextColored(MutedColor, $"下波（{snapshot.NextIn:F1}s）：{snapshot.NextTitle}");
    }

    // ===================== 2-COLUMN STRATEGY CODEX (FREELY MOVABLE & RESIZABLE) =====================

    private static void DrawWrappedText(Vector4 color, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextWrapped(text);
        ImGui.PopStyleColor();
    }

    private static void DrawAccentCard(Vector4 bgColor, Vector4 accentColor, Action drawBody)
    {
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.PushTextWrapPos(0);
        drawBody();
        ImGui.PopTextWrapPos();
    }

    private static void DrawTaggedRow(string tag, Vector4 tagColor, string text, Vector4 textColor)
    {
        ImGui.TextColored(tagColor, $"【{tag}】");
        ImGui.SameLine(0f, 4f);
        ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        ImGui.TextWrapped(text);
        ImGui.PopStyleColor();
    }

    private static string FormatElapsed(float seconds)
    {
        var total = Math.Max(0, (int)seconds);
        return $"{total / 60}:{total % 60:D2}";
    }

    private static string TrimText(string text, int maxLen)
    {
        text = text.Trim();
        return text.Length <= maxLen ? text : text[..(maxLen - 1)] + "…";
    }
}
