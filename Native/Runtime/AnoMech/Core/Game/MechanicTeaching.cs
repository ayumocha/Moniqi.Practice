using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Moniqi.Control.Protocol;

namespace AnoMech.Core.Game;

internal enum TeachingMode
{
    ReviewOnly,
    WatchCue,
    FullGuide,
    QuizPractice,
}

internal enum TeachingFreezeKind
{
    Manual,
    NewMechanic,
    Mistake,
}

internal enum WatchAnchorKind
{
    TopHud = 0,
    SelfStatus = 1,
    Boss = 2,
    WorldPoint = 3,
    ArenaEdge = 4,
}

// Pull-invariant observation guide for WatchCue mode: tells the player WHERE to look
// and the general Bird PF decision rule, without ever revealing this pull's random roll.
internal sealed record TeachingWatchGuide(
    string LookAt,
    string HowToSolve,
    WatchAnchorKind AnchorKind = WatchAnchorKind.TopHud,
    Vector3? WorldAnchor = null,
    string? AnchorTag = null,
    Func<SimWorld, Vector3?>? DynamicWorldAnchor = null);

internal sealed record TeachingCallout(
    Vector3 Position,
    string Label,
    uint Color = 0xFF66D8FF,
    float VerticalOffset = 1.4f,
    bool IsAnswer = false);

internal sealed record TeachingFacing(Vector3 Target, bool Away, string Label);

internal abstract record TeachingVisual(bool IsAnswer = true)
{
    internal sealed record Cone(
        Vector3 Origin,
        float HeadingRad,
        float HalfAngleRad,
        float Radius,
        uint FillColor,
        uint BorderColor,
        string? Label = null,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record Rect(
        Vector3 Origin,
        float HeadingRad,
        float Length,
        float HalfWidth,
        uint FillColor,
        uint BorderColor,
        string? Label = null,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record Circle(
        Vector3 Center,
        float Radius,
        uint FillColor,
        uint BorderColor,
        string? Label = null,
        bool Pulse = false,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record Arrow(
        Vector3 Origin,
        float HeadingRad,
        float Length,
        uint Color,
        string? Label = null,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record LinkLine(
        Vector3 From,
        Vector3 To,
        uint Color,
        string? MidLabel = null,
        bool Dashed = true,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record KnockbackPreview(
        Vector3 PushOrigin,
        float Distance,
        bool FixedFromOrigin,
        float ClampRadius,
        Func<Vector2, (bool Safe, string Label)> EvaluateLanding,
        bool IsAnswer = true) : TeachingVisual(IsAnswer);

    internal sealed record PartyGhost(
        PartyRole Role,
        Vector3 From,
        Vector3 To,
        string? Tag = null,
        uint Color = 0xCC9AD8FFu) : TeachingVisual(IsAnswer: true);
}

internal sealed record TeachingGuideChapter(
    string Title,
    string Principle,
    string WatchFor,
    string BirdPfSolution);

internal sealed record TeachingOverview(
    string PhaseTitle,
    string StrategyTag,
    IReadOnlyList<string> Bullets,
    IReadOnlyList<TeachingGuideChapter>? Chapters = null);

internal interface ITeachingOverviewProvider
{
    TeachingOverview TeachingOverview { get; }
}

internal sealed record TeachingMistake(
    int Sequence,
    float ElapsedSeconds,
    DateTimeOffset RecordedUtc,
    string Cause,
    string LessonTitle,
    string Principle,
    string WatchFor,
    string Rule,
    string ExpectedAction,
    bool PreventedByGodMode,
    bool HasPlayerPos,
    Vector3 PlayerPos,
    bool HasExpectedPos,
    Vector3 ExpectedPos,
    string? ExpectedLabel,
    float? DistanceError);

internal sealed record TeachingFreeze(
    TeachingFreezeKind Kind,
    DateTimeOffset TriggeredUtc,
    int LessonId,
    string Title,
    string Headline,
    string Principle,
    string WatchFor,
    string Rule,
    string Instruction,
    string? AlternateNote,
    TeachingMistake? Mistake,
    bool HasPlayerPos,
    Vector3 PlayerPos,
    bool HasExpectedPos,
    Vector3 ExpectedPos,
    string? ExpectedLabel,
    IReadOnlyList<TeachingVisual>? Visuals = null);

internal sealed record TeachingOverlaySnapshot(
    TeachingMode Mode,
    bool PrePull,
    TeachingOverview? Overview,
    int LessonId,
    string Title,
    string Headline,
    string Principle,
    string WatchFor,
    string WatchCue,
    TeachingWatchGuide? WatchGuide,
    string Rule,
    string Instruction,
    string? AlternateNote,
    string? ActionBadge,
    bool QuizHidden,
    float QuizRevealIn,
    float Remaining,
    float Duration,
    string? NextTitle,
    float NextIn,
    bool HasPoint,
    Vector3 Point,
    string? PointLabel,
    TeachingFacing? Facing,
    IReadOnlyList<TeachingCallout> Callouts,
    IReadOnlyList<TeachingVisual> Visuals,
    TeachingMistake? Mistake,
    IReadOnlyList<TeachingMistake> Mistakes,
    IReadOnlyList<TeachingMistake> PreviousRunMistakes,
    bool IsTeachingPaused,
    TeachingFreeze? Freeze);

// Read-only presentation on the encounter clock. Each lesson belongs to the same
// scheduler scope as its mechanic, including when a continuous run retires it early.
internal sealed class MechanicTeaching(SimWorld world)
{
    private const float MistakeLessonGraceSeconds = 4.0f;
    private const float MistakeDedupeSeconds = 1.8f;

    private sealed record Lesson(
        int Id,
        float From,
        float Until,
        EventScheduler.Scope? Scope,
        string Title,
        string Principle,
        string WatchFor,
        string WatchCue,
        TeachingWatchGuide WatchGuide,
        string Rule,
        Func<PartyRole, string> Instruction,
        Func<PartyRole, string?>? AlternateNote,
        Func<PartyRole, Vector3?>? Destination,
        Func<PartyRole, string?>? DestinationLabel,
        Func<PartyRole, TeachingFacing?>? Facing,
        Func<PartyRole, string?>? ActionBadge,
        Func<PartyRole, IReadOnlyList<TeachingCallout>>? Callouts,
        Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? Visuals,
        float QuizRevealSeconds);

    private readonly List<Lesson> lessons = [];
    private (float At, float Until, PartyRole Role, Vector3 Position, string? Label, EventScheduler.Scope? Scope)? move;
    private int serial;
    private readonly List<(PracticeCue Cue, EventScheduler.Scope? Scope)> casts = [];
    private readonly HashSet<int> announced = [];
    private readonly HashSet<int> stepPausedLessons = [];
    private readonly List<TeachingMistake> mistakes = [];
    private List<TeachingMistake> previousRunMistakes = [];
    private TeachingMistake? activeMistake;

    internal string RunId { get; private set; } = "";
    internal bool Enabled { get; set; }
    internal bool BriefEnabled { get; set; }
    internal TeachingMode Mode { get; set; } = TeachingMode.ReviewOnly;
    internal bool PauseOnMistake { get; set; } = true;
    internal bool StepPause { get; set; }
    internal bool CompactCombatCard { get; set; } = true;
    internal bool ShowPartyGhosts { get; set; }
    internal bool ShowVisualSandbox { get; set; } = true;
    internal TeachingOverview? Overview { get; private set; }
    internal TeachingFreeze? ActiveFreeze { get; private set; }
    internal IReadOnlyList<TeachingMistake> Mistakes => mistakes;
    internal IReadOnlyList<TeachingMistake> PreviousRunMistakes => previousRunMistakes;

    internal void BeginRun()
    {
        if (mistakes.Count > 0)
            previousRunMistakes = [.. mistakes];
        Clear();
        mistakes.Clear();
        activeMistake = null;
        ActiveFreeze = null;
        stepPausedLessons.Clear();
        serial = 0;
        RunId = Guid.NewGuid().ToString("N");
    }

    internal void SetOverview(TeachingOverview? overview) => Overview = overview;

    internal void CycleMode() => Mode = Mode switch
    {
        TeachingMode.ReviewOnly => TeachingMode.WatchCue,
        TeachingMode.WatchCue => TeachingMode.ReviewOnly,
        _ => TeachingMode.ReviewOnly,
    };

    internal void ClearFreeze() => ActiveFreeze = null;

    internal void ClearMistakeHistory()
    {
        mistakes.Clear();
        previousRunMistakes.Clear();
        activeMistake = null;
    }

    internal static bool CanPresent(Game game) => game.ActiveScenario != null &&
        game.LastRun is { Paused: false, Ended: false } && !game.World.SimEvents.Meter.Finished &&
        game.Status is SessionStatus.Running or SessionStatus.RunningWithMistake or SessionStatus.Failed;

    // The coach, legacy desktop and chat all consume the same pre-rolled lessons.
    internal bool HideLiveAssignments => world.SimEvents.Listener is Scenarios.Umad.UmadRun { CanComplete: false } &&
        !DebugBotControl.Enabled;

    internal void DrainBriefings(Action<int, float, string, Func<PartyRole, string>> emit)
    {
        var now = world.Events.Elapsed;
        foreach (var lesson in lessons)
        {
            if (now < lesson.From || now >= lesson.Until || lesson.Scope?.IsCancelled == true || !announced.Add(lesson.Id)) continue;
            // The host's AI switch cannot opt manual guests into answer-bearing briefings.
            if (HideLiveAssignments || world.SimEvents.Listener is Scenarios.Umad.UmadRun && world.Raidboss.RoomMode == SessionMode.Host)
            {
                if (Mode == TeachingMode.WatchCue && lesson.WatchGuide is { } guide)
                    emit(lesson.Id, lesson.Until, "看点教学", _ => $"{guide.LookAt} {guide.HowToSolve}");
                continue;
            }
            emit(lesson.Id, lesson.Until, lesson.Title, lesson.Instruction);
        }
    }

    internal void Explain(float delay, float duration, string title, string possible,
        Func<PartyRole, string> instruction, Func<PartyRole, Vector3?>? destination = null)
        => ExplainRich(delay, duration, title, possible, "", instruction, destination: destination);

    internal void ExplainRich(
        float delay,
        float duration,
        string title,
        string watchFor,
        string rule,
        Func<PartyRole, string> instruction,
        Func<PartyRole, Vector3?>? destination = null,
        Func<PartyRole, string?>? destinationLabel = null,
        Func<PartyRole, TeachingFacing?>? facing = null,
        Func<PartyRole, string?>? actionBadge = null,
        Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
        float quizRevealSeconds = 2.4f,
        Func<PartyRole, string?>? alternateNote = null,
        string principle = "",
        Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
        string? watchCue = null,
        TeachingWatchGuide? watchGuide = null)
    {
        var now = world.Events.Elapsed;
        lessons.RemoveAll(l => l.Until + MistakeLessonGraceSeconds <= now || l.Scope?.IsCancelled == true);
        var resolvedGuide = watchGuide ?? new TeachingWatchGuide(
            string.IsNullOrWhiteSpace(watchCue) ? BuildSafeFallbackWatchCue(title) : watchCue,
            "",
            WatchAnchorKind.TopHud);
        var resolvedCue = !string.IsNullOrWhiteSpace(watchCue) ? watchCue : resolvedGuide.LookAt;
        lessons.Add(new(
            ++serial,
            now + delay,
            now + delay + MathF.Max(0.1f, duration),
            world.Events.CurrentScope,
            title,
            principle,
            watchFor,
            resolvedCue,
            resolvedGuide,
            rule,
            instruction,
            alternateNote,
            destination,
            destinationLabel,
            facing,
            actionBadge,
            callouts,
            visuals,
            MathF.Max(0.5f, quizRevealSeconds)));
    }

    internal void Point(PartyRole role, Vector3 destination, float? until = null, string? label = null)
    {
        if (role != world.Party.PlayerRole) return;
        var now = world.Events.Elapsed;
        move = (now, MathF.Max(now + 8f, (until ?? now) + .5f), role, destination, label, world.Events.CurrentScope);
    }

    internal void RecordMistake(PartyRole role, string cause, bool preventedByGodMode = false)
    {
        if (role != world.Party.PlayerRole) return;
        RecordMistakeCore(role, cause, preventedByGodMode);
    }

    internal void RecordFailure(string reason)
        => RecordMistakeCore(world.Party.PlayerRole, reason, preventedByGodMode: false);

    private void RecordMistakeCore(PartyRole role, string cause, bool preventedByGodMode)
    {
        cause = LocalizeCause(cause);
        var now = world.Events.Elapsed;
        var isEnrage = cause.Contains("狂暴", StringComparison.Ordinal);
        var lesson = isEnrage ? null : (FindCurrentLesson(now) ?? FindRecentLesson(now));
        var title = isEnrage ? "阶段输出检测（狂暴）" : (lesson?.Title ?? "当前机制");
        var principle = isEnrage ? "Boss 在规定时间轴内未被压下转场血线或击杀，触发全场狂暴团灭。" : (lesson?.Principle ?? "");
        var watchFor = isEnrage ? "检查团队伤降/死亡导致的输出亏损，以及爆发药与循环连贯性。" : (lesson?.WatchFor ?? "");
        var rule = isEnrage ? "减少机制吃伤降与停手，确保按阶段血线要求压过转场。" : (lesson?.Rule ?? "");
        var expected = isEnrage
            ? "压低失误/伤降并保持满覆盖输出，必要时在 P3 双神血量接近平衡下压。"
            : (lesson != null ? SafeInvoke(() => lesson.Instruction(role)) ?? "" : "");
        var alternate = isEnrage ? null : (lesson?.AlternateNote != null ? SafeInvoke(() => lesson.AlternateNote(role)) : null);

        if (mistakes.Count > 0)
        {
            var last = mistakes[^1];
            if (MathF.Abs(now - last.ElapsedSeconds) <= MistakeDedupeSeconds &&
                (string.Equals(last.LessonTitle, title, StringComparison.Ordinal) ||
                 string.Equals(last.Cause, cause, StringComparison.Ordinal)))
                return;
        }

        var player = world.Party.Player;
        var hasPlayerPos = player != null;
        var playerPos = player?.Position ?? Vector3.Zero;
        var (expectedPos, expectedLabel) = ResolveExpectedPoint(lesson, role, now);
        float? distError = null;
        if (hasPlayerPos && expectedPos.HasValue)
        {
            var dx = playerPos.X - expectedPos.Value.X;
            var dz = playerPos.Z - expectedPos.Value.Z;
            distError = MathF.Sqrt(dx * dx + dz * dz);
        }

        var entry = new TeachingMistake(
            mistakes.Count + 1,
            now,
            DateTimeOffset.UtcNow,
            cause,
            title,
            principle,
            watchFor,
            rule,
            expected,
            preventedByGodMode,
            hasPlayerPos,
            playerPos,
            expectedPos.HasValue,
            expectedPos ?? Vector3.Zero,
            expectedLabel,
            distError);

        mistakes.Add(entry);
        activeMistake = entry;

        if (Enabled && PauseOnMistake && !DebugBotControl.Enabled &&
            Plugin.Game is { Mode: SessionMode.Local, LastRun.Ended: false, Opening: null } game &&
            ReferenceEquals(game.World, world) && !game.Paused)
        {
            var actionBadge = lesson?.ActionBadge != null ? SafeInvoke(() => lesson.ActionBadge(role)) : null;
            var facing = lesson?.Facing != null ? SafeInvoke(() => lesson.Facing(role)) : null;
            var headline = BuildHeadline(title, actionBadge, expected, expectedLabel, facing);
            var freezeVisuals = CollectVisuals(lesson, role, playerPos, includeAutoPartyGhosts: true);
            ActiveFreeze = new TeachingFreeze(
                TeachingFreezeKind.Mistake,
                DateTimeOffset.UtcNow,
                lesson?.Id ?? 0,
                title,
                headline,
                principle,
                watchFor,
                rule,
                expected,
                alternate,
                entry,
                hasPlayerPos,
                playerPos,
                expectedPos.HasValue,
                expectedPos ?? Vector3.Zero,
                expectedLabel,
                freezeVisuals);
            game.TeachingPaused = true;
        }
    }

    internal static string LocalizeCause(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "触发机制失误";
        var s = raw.Trim();

        if (s.Contains("two arrows collided", StringComparison.OrdinalIgnoreCase))
            return "【3神像箭头相撞】两枚传送箭头落点间距不足 4m 互相抵消，导致 16 箭头解谜失败（放箭头必须严格沿大正方形错开）。";
        if (s.Contains("expired unused", StringComparison.OrdinalIgnoreCase))
            return "【3神像箭头超时未踩】有地面传送箭头超时仍未被混乱队友踩掉（16 个箭头必须全部由混乱组踩完，否则 P1 解谜失败）。";
        if (s.Contains("while not Confused", StringComparison.OrdinalIgnoreCase))
        {
            var actor = ReplaceRoleTokens(s.Replace("Arrow soak failed:", "", StringComparison.OrdinalIgnoreCase).Trim());
            var sp = actor.IndexOf(' ');
            var seat = sp > 0 ? actor[..sp] : "队友";
            return $"【非混乱误踩箭头】{seat} 在未处于混乱状态时提前踩到了地面传送箭头（放完箭头/跑全固定位时必须绕开箭头！）。";
        }
        if (s.Contains("Arrow soak failed:", StringComparison.OrdinalIgnoreCase) && s.Contains("soaked", StringComparison.OrdinalIgnoreCase))
            return $"【3神像箭头未踩齐】{ReplaceRoleTokens(s.Replace("Arrow soak failed:", "", StringComparison.OrdinalIgnoreCase).Trim())}（混乱阶段必须把 16 个箭头全部踩完）。";
        if (s.Contains("Rock Bullet clipped", StringComparison.OrdinalIgnoreCase))
            return $"【2神像岩石弹炸到队友】{ReplaceRoleTokens(s).Replace("Rock Bullet clipped", "的岩石弹(6m圆)炸到了")}（岩石弹必须独立去四角分散，绝不能贴队友）。";
        if (s.Contains("Rock Bullet hit a gravity puddle", StringComparison.OrdinalIgnoreCase))
            return $"【2神像岩石弹炸到黑泥】{ReplaceRoleTokens(s).Replace("Rock Bullet hit a gravity puddle", "的岩石弹(6m圆)波及了南北重力黑泥")}（岩石弹绝不能炸到黑泥，否则立即团灭）。";
        if (s.Contains("stepped into a gravity puddle before it became clearable", StringComparison.OrdinalIgnoreCase))
            return "【2神像提前踩黑泥】在 2 传毒激活黑泥之前误踩了重力黑泥（未激活黑泥碰触即团灭！）。";
        if (s.Contains("Rock Bullet hit a gravity puddle or another player", StringComparison.OrdinalIgnoreCase))
            return "【2神像岩石弹炸人/炸泥】岩石弹(6m圆)波及了队友或未激活黑泥，触发团灭。";

        s = s.Replace("(had vuln up debuff)", "（携带易伤吃二连）", StringComparison.OrdinalIgnoreCase)
             .Replace("had vuln up debuff", "携带易伤吃二连", StringComparison.OrdinalIgnoreCase);

        return ReplaceRoleTokens(s);
    }

    private static string ReplaceRoleTokens(string text) => text
        .Replace("MainTank", "MT", StringComparison.Ordinal)
        .Replace("OffTank", "ST", StringComparison.Ordinal)
        .Replace("RegenHealer", "H1", StringComparison.Ordinal)
        .Replace("ShieldHealer", "H2", StringComparison.Ordinal)
        .Replace("MeleeDpsA", "D1", StringComparison.Ordinal)
        .Replace("MeleeDpsB", "D2", StringComparison.Ordinal)
        .Replace("PhysRangedDps", "D3", StringComparison.Ordinal)
        .Replace("CasterDps", "D4", StringComparison.Ordinal);

    internal void CheckAutoStepPause(Game game)
    {
        if (!Enabled || !StepPause || DebugBotControl.Enabled || game.Paused ||
            game.Mode != SessionMode.Local || game.Opening != null || !CanPresent(game))
            return;

        var player = world.Party.Player;
        if (player == null || !player.IsAlive()) return;

        var now = world.Events.Elapsed;
        var lesson = FindCurrentLesson(now);
        if (lesson == null || lesson.Id <= 0 || !stepPausedLessons.Add(lesson.Id)) return;

        var role = player.Role;
        var instruction = SafeInvoke(() => lesson.Instruction(role)) ?? "";
        var alternate = lesson.AlternateNote != null ? SafeInvoke(() => lesson.AlternateNote(role)) : null;
        var actionBadge = lesson.ActionBadge != null ? SafeInvoke(() => lesson.ActionBadge(role)) : null;
        var facing = lesson.Facing != null ? SafeInvoke(() => lesson.Facing(role)) : null;
        var (point, pointLabel) = ResolveExpectedPoint(lesson, role, now);
        var headline = BuildHeadline(lesson.Title, actionBadge, instruction, pointLabel, facing);
        var freezeVisuals = CollectVisuals(lesson, role, player.Position, includeAutoPartyGhosts: true);

        ActiveFreeze = new TeachingFreeze(
            TeachingFreezeKind.NewMechanic,
            DateTimeOffset.UtcNow,
            lesson.Id,
            lesson.Title,
            headline,
            lesson.Principle,
            lesson.WatchFor,
            lesson.Rule,
            instruction,
            alternate,
            null,
            true,
            player.Position,
            point.HasValue,
            point ?? Vector3.Zero,
            pointLabel,
            freezeVisuals);
        game.TeachingPaused = true;
    }

    internal void PauseManually(Game game)
    {
        if (!Enabled || game.Paused || game.Mode != SessionMode.Local || game.Opening != null || !CanPresent(game))
            return;

        var now = world.Events.Elapsed;
        var player = world.Party.Player;
        var role = player?.Role ?? world.Party.PlayerRole;
        var lesson = FindCurrentLesson(now) ?? FindRecentLesson(now);
        var title = lesson?.Title ?? Overview?.PhaseTitle ?? "战斗已暂停";
        var instruction = lesson != null ? SafeInvoke(() => lesson.Instruction(role)) ?? "" : "可查看当前场地站位、本P攻略图鉴或下方失误复盘本。";
        var alternate = lesson?.AlternateNote != null ? SafeInvoke(() => lesson.AlternateNote(role)) : null;
        var actionBadge = lesson?.ActionBadge != null ? SafeInvoke(() => lesson.ActionBadge(role)) : null;
        var facing = lesson?.Facing != null ? SafeInvoke(() => lesson.Facing(role)) : null;
        var (point, pointLabel) = ResolveExpectedPoint(lesson, role, now);
        var headline = BuildHeadline(title, actionBadge, instruction, pointLabel, facing);
        var freezeVisuals = CollectVisuals(lesson, role, player?.Position ?? Vector3.Zero, includeAutoPartyGhosts: true);

        ActiveFreeze = new TeachingFreeze(
            TeachingFreezeKind.Manual,
            DateTimeOffset.UtcNow,
            lesson?.Id ?? 0,
            title,
            headline,
            lesson?.Principle ?? "",
            lesson?.WatchFor ?? "",
            lesson?.Rule ?? "",
            instruction,
            alternate,
            activeMistake,
            player != null,
            player?.Position ?? Vector3.Zero,
            point.HasValue,
            point ?? Vector3.Zero,
            pointLabel,
            freezeVisuals);
        game.TeachingPaused = true;
    }

    internal void ResumeFromFreeze(Game game)
    {
        ActiveFreeze = null;
        game.TeachingPaused = false;
    }

    internal void DismissMistake()
    {
        activeMistake = null;
        if (ActiveFreeze?.Kind == TeachingFreezeKind.Mistake)
        {
            ActiveFreeze = null;
            if (Plugin.Game is { } g && ReferenceEquals(g.World, world))
                g.TeachingPaused = false;
        }
    }

    internal TeachingOverlaySnapshot? ReadOverlay(
        bool inCombat,
        TeachingOverview? fallbackOverview = null,
        bool showQuizAnswerImmediately = false)
    {
        if (!Enabled) return null;

        var isTeachingPaused = Plugin.Game is { TeachingPaused: true } g && ReferenceEquals(g.World, world);
        var freeze = isTeachingPaused ? ActiveFreeze : null;
        var mistake = activeMistake;
        var overview = Overview ?? fallbackOverview;

        if (!inCombat)
        {
            if (overview == null && mistake == null && mistakes.Count == 0 && previousRunMistakes.Count == 0)
                return null;
            return new TeachingOverlaySnapshot(
                Mode,
                PrePull: true,
                Overview: overview,
                LessonId: 0,
                Title: overview?.PhaseTitle ?? "机制教学",
                Headline: "",
                Principle: "",
                WatchFor: "",
                WatchCue: "",
                WatchGuide: null,
                Rule: "",
                Instruction: "",
                AlternateNote: null,
                ActionBadge: null,
                QuizHidden: false,
                QuizRevealIn: 0f,
                Remaining: 0f,
                Duration: 0f,
                NextTitle: null,
                NextIn: 0f,
                HasPoint: false,
                Point: Vector3.Zero,
                PointLabel: null,
                Facing: null,
                Callouts: [],
                Visuals: [],
                Mistake: mistake,
                Mistakes: mistakes,
                PreviousRunMistakes: previousRunMistakes,
                IsTeachingPaused: false,
                Freeze: null);
        }

        var player = world.Party.Player;
        var role = player?.Role ?? world.Party.PlayerRole;
        var now = world.Events.Elapsed;
        var alive = player != null && player.IsAlive();

        if (!alive)
        {
            if (mistake == null && mistakes.Count == 0) return null;
            var last = mistake ?? mistakes[^1];
            return new TeachingOverlaySnapshot(
                Mode,
                PrePull: false,
                Overview: overview,
                LessonId: 0,
                Title: last.LessonTitle,
                Headline: last.Cause,
                Principle: last.Principle,
                WatchFor: last.WatchFor,
                WatchCue: "",
                WatchGuide: null,
                Rule: last.Rule,
                Instruction: last.ExpectedAction,
                AlternateNote: null,
                ActionBadge: null,
                QuizHidden: false,
                QuizRevealIn: 0f,
                Remaining: 0f,
                Duration: 0f,
                NextTitle: null,
                NextIn: 0f,
                HasPoint: last.HasExpectedPos,
                Point: last.ExpectedPos,
                PointLabel: last.ExpectedLabel,
                Facing: null,
                Callouts: [],
                Visuals: [],
                Mistake: mistake,
                Mistakes: mistakes,
                PreviousRunMistakes: previousRunMistakes,
                IsTeachingPaused: isTeachingPaused,
                Freeze: freeze);
        }

        var lesson = FindCurrentLesson(now);
        var next = FindNextLesson(now, lesson);
        var nextTitle = next?.Title;
        var nextIn = next != null ? MathF.Max(0f, next.From - now) : 0f;

        var suppressLiveAnswers = !isTeachingPaused && !DebugBotControl.Enabled &&
                                  Mode is TeachingMode.ReviewOnly or TeachingMode.WatchCue;

        var (point, pointLabel) = suppressLiveAnswers ? (null, null) : ResolveExpectedPoint(lesson, role, now);
        var facing = suppressLiveAnswers || lesson?.Facing == null ? null : SafeInvoke(() => lesson.Facing(role));
        var actionBadge = suppressLiveAnswers || lesson?.ActionBadge == null ? null : SafeInvoke(() => lesson.ActionBadge(role));
        var alternateNote = suppressLiveAnswers || lesson?.AlternateNote == null ? null : SafeInvoke(() => lesson.AlternateNote(role));
        var callouts = suppressLiveAnswers || lesson?.Callouts == null
            ? []
            : SafeInvoke(() => lesson.Callouts(role)) ?? [];
        var includeGhosts = ShowPartyGhosts || DebugBotControl.Enabled || isTeachingPaused;
        var visuals = !suppressLiveAnswers && ShowVisualSandbox
            ? CollectVisuals(lesson, role, player!.Position, includeGhosts)
            : [];

        SimEnemy? cast = null;
        if (lesson == null)
            cast = world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.Targetable && e.IsActive && e.IsCasting);

        if (lesson == null && !point.HasValue && cast == null && mistake == null && freeze == null)
        {
            if (overview == null && next == null && mistakes.Count == 0) return null;
            var idleText = next != null ? $"准备下一个机制：{next.Title}" : "留意首领读条与场地变化。";
            return new TeachingOverlaySnapshot(
                Mode,
                PrePull: overview != null && next == null && mistakes.Count == 0,
                Overview: overview,
                LessonId: 0,
                Title: overview?.PhaseTitle ?? "准备中",
                Headline: suppressLiveAnswers ? "" : (next != null ? $"即将来临：{next.Title}" : ""),
                Principle: "",
                WatchFor: "",
                WatchCue: "",
                WatchGuide: null,
                Rule: "",
                Instruction: suppressLiveAnswers ? "" : idleText,
                AlternateNote: null,
                ActionBadge: null,
                QuizHidden: false,
                QuizRevealIn: 0f,
                Remaining: 0f,
                Duration: 0f,
                NextTitle: nextTitle,
                NextIn: nextIn,
                HasPoint: false,
                Point: Vector3.Zero,
                PointLabel: null,
                Facing: null,
                Callouts: [],
                Visuals: [],
                Mistake: mistake,
                Mistakes: mistakes,
                PreviousRunMistakes: previousRunMistakes,
                IsTeachingPaused: isTeachingPaused,
                Freeze: freeze);
        }

        var remaining = lesson != null ? MathF.Max(0f, lesson.Until - now) : 0f;
        var duration = lesson != null ? MathF.Max(0.1f, lesson.Until - lesson.From) : 0f;
        var revealWindow = lesson?.QuizRevealSeconds ?? 2.4f;
        var quizHidden = Mode == TeachingMode.QuizPractice && !showQuizAnswerImmediately && !isTeachingPaused &&
                         lesson != null && remaining > revealWindow;
        var quizRevealIn = quizHidden ? MathF.Max(0f, remaining - revealWindow) : 0f;

        var fallback = cast != null && cast.Casting.TargetId == player!.GameObjectId ? "首领正在对你读条。" : "";
        fallback += point.HasValue ? "移动到高亮位置，留意下一次读条。" : "留意读条和场地预兆。";

        var title = lesson?.Title ?? (cast == null ? "攻略站位" : Natives.Data.ActionName(cast.CastActionId));
        var instruction = suppressLiveAnswers ? "" : (lesson != null ? SafeInvoke(() => lesson.Instruction(role)) ?? fallback : fallback);
        var headline = suppressLiveAnswers ? "" : BuildHeadline(title, actionBadge, instruction, pointLabel, facing);
        var watchGuide = (Mode == TeachingMode.WatchCue || isTeachingPaused) && lesson != null
            ? ResolveWatchGuide(lesson.WatchGuide)
            : null;
        var watchCue = watchGuide?.LookAt ?? "";

        return new TeachingOverlaySnapshot(
            Mode,
            PrePull: false,
            Overview: overview,
            LessonId: lesson?.Id ?? 0,
            Title: title,
            Headline: headline,
            Principle: suppressLiveAnswers ? "" : (lesson?.Principle ?? ""),
            WatchFor: suppressLiveAnswers ? "" : (lesson?.WatchFor ?? ""),
            WatchCue: watchCue,
            WatchGuide: watchGuide,
            Rule: suppressLiveAnswers ? "" : (lesson?.Rule ?? ""),
            Instruction: instruction,
            AlternateNote: alternateNote,
            ActionBadge: actionBadge,
            QuizHidden: quizHidden,
            QuizRevealIn: quizRevealIn,
            Remaining: remaining,
            Duration: duration,
            NextTitle: nextTitle,
            NextIn: nextIn,
            HasPoint: point.HasValue,
            Point: point ?? Vector3.Zero,
            PointLabel: pointLabel,
            Facing: facing,
            Callouts: callouts,
            Visuals: visuals,
            Mistake: mistake,
            Mistakes: mistakes,
            PreviousRunMistakes: previousRunMistakes,
            IsTeachingPaused: isTeachingPaused,
            Freeze: freeze);
    }

    private TeachingWatchGuide ResolveWatchGuide(TeachingWatchGuide source)
    {
        if (source.WorldAnchor.HasValue || source.DynamicWorldAnchor == null)
            return source with { DynamicWorldAnchor = null };
        var pos = SafeInvoke(() => source.DynamicWorldAnchor(world));
        return source with { WorldAnchor = pos, DynamicWorldAnchor = null };
    }

    private static string BuildSafeFallbackWatchCue(string title)
        => string.IsNullOrWhiteSpace(title) ? "观察首领读条、头顶标记与自身状态栏" : $"当前阶段：{title} · 观察首领读条与自身状态栏";

    internal static string BuildHeadline(
        string title,
        string? actionBadge,
        string instruction,
        string? pointLabel,
        TeachingFacing? facing)
    {
        if (!string.IsNullOrWhiteSpace(actionBadge))
            return TrimClause(actionBadge.Trim(), 28);

        if (facing != null && !string.IsNullOrWhiteSpace(facing.Label))
        {
            var facingCue = facing.Away ? $"背对 · {facing.Label}" : $"面对 · {facing.Label}";
            return !string.IsNullOrWhiteSpace(pointLabel) && pointLabel.Length <= 10
                ? $"{facingCue} → {pointLabel}"
                : TrimClause(facingCue, 26);
        }

        if (!string.IsNullOrWhiteSpace(instruction))
        {
            var text = instruction.Trim();
            // Strip leading seat prefix like "你是H2：" or "H2：" to put the action first.
            var colon = text.IndexOf('：');
            if (colon is > 0 and <= 12)
                text = text[(colon + 1)..].Trim();

            var lead = FirstShortClause(text, 24);
            if (!string.IsNullOrWhiteSpace(lead))
            {
                if (!string.IsNullOrWhiteSpace(pointLabel) && pointLabel.Length <= 12 &&
                    !lead.Contains(pointLabel, StringComparison.Ordinal))
                    return TrimClause($"{pointLabel} · {lead}", 28);
                return lead;
            }
        }

        if (!string.IsNullOrWhiteSpace(pointLabel))
            return $"前往 {pointLabel}";

        return TrimClause(title, 24);
    }

    private static string FirstShortClause(string text, int maxLen)
    {
        if (text.Length <= maxLen) return text.TrimEnd('。', '，', '；');
        int cut = text.IndexOfAny(['！', '。', '；']);
        if (cut is >= 4 && cut <= maxLen) return text[..cut];
        int comma = text.IndexOf('，');
        if (comma is >= 5 && comma <= maxLen) return text[..comma];
        return TrimClause(text, maxLen);
    }

    private static string TrimClause(string text, int maxLen)
    {
        text = text.Trim();
        return text.Length <= maxLen ? text : text[..(maxLen - 1)] + "…";
    }

    private (Vector3? Point, string? Label) ResolveExpectedPoint(Lesson? lesson, PartyRole role, float now)
    {
        Vector3? point = lesson?.Destination != null ? SafeInvoke(() => lesson.Destination(role)) : null;
        string? pointLabel = point.HasValue && lesson?.DestinationLabel != null
            ? SafeInvoke(() => lesson.DestinationLabel(role))
            : null;
        if (!point.HasValue && move is { } m && m.Role == role && now < m.Until && m.Scope?.IsCancelled != true &&
            (lesson == null || m.At + .05f >= lesson.From))
        {
            point = m.Position;
            pointLabel = m.Label ?? (lesson?.DestinationLabel != null ? SafeInvoke(() => lesson.DestinationLabel(role)) : null);
        }
        return (point, pointLabel);
    }

    internal TeachingFrame? Read()
    {
        if (!Enabled || HideLiveAssignments || world.Party.Player is not { } player || !player.IsAlive()) return null;
        var now = world.Events.Elapsed;
        var role = player.Role;
        var lesson = FindCurrentLesson(now);
        var (point, _) = ResolveExpectedPoint(lesson, role, now);
        SimEnemy? cast = null;
        if (lesson == null) cast = world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.Targetable && e.IsActive && e.IsCasting);
        if (lesson == null && point == null && cast == null) return null;
        var fallback = cast != null && cast.Casting.TargetId == player.GameObjectId ? "首领正在对你读条。" : "";
        fallback += point.HasValue ? "移动到高亮位置，留意下一次读条。" : "留意读条和场地预兆。";
        var possible = lesson == null ? "" : string.IsNullOrEmpty(lesson.Rule) ? lesson.WatchFor : $"{lesson.WatchFor}｜{lesson.Rule}";
        return new TeachingFrame
        {
            runId = RunId,
            title = lesson?.Title ?? (cast == null ? "攻略站位" : Natives.Data.ActionName(cast.CastActionId)),
            possible = possible,
            instruction = lesson != null ? SafeInvoke(() => lesson.Instruction(role)) ?? fallback : fallback,
            hasPoint = point.HasValue,
            x = point?.X ?? 0,
            z = point?.Z ?? 0,
        };
    }

    internal void CastStarted(string name, float duration, bool targetsPlayer)
    {
        var now = world.Events.Elapsed;
        casts.RemoveAll(c => c.Cue.until + 2 < now || c.Scope?.IsCancelled == true);
        if (casts.Count >= 64) casts.RemoveAt(0);
        casts.Add((new PracticeCue
        {
            id = ++serial,
            cast = true,
            from = now,
            until = now + duration,
            title = name,
            instruction = targetsPlayer ? "首领对你读条，" + name : null
        }, world.Events.CurrentScope));
    }

    internal void PersonalMarker(string label)
    {
        var now = world.Events.Elapsed;
        casts.RemoveAll(c => c.Cue.until + 2 < now || c.Scope?.IsCancelled == true);
        casts.Add((new PracticeCue
        {
            id = ++serial,
            from = now,
            until = now + 2,
            personal = true,
            title = label,
            instruction = "你被点名，" + label
        }, world.Events.CurrentScope));
    }

    internal PracticeCueSheet ReadCues()
    {
        var now = world.Events.Elapsed;
        var player = world.Party.Player;
        var visibleLessons = HideLiveAssignments ? Enumerable.Empty<Lesson>() : lessons;
        var items = visibleLessons.Where(l => l.Scope?.IsCancelled != true && l.Until + 2 >= now && l.From <= now + 45)
            .Select(l =>
            {
                string? speech = null;
                if (l.From <= now && player?.IsAlive() == true)
                {
                    var role = player.Role;
                    var badge = l.ActionBadge != null ? SafeInvoke(() => l.ActionBadge(role)) : null;
                    var instr = SafeInvoke(() => l.Instruction(role)) ?? "";
                    var label = l.DestinationLabel != null ? SafeInvoke(() => l.DestinationLabel(role)) : null;
                    var facing = l.Facing != null ? SafeInvoke(() => l.Facing(role)) : null;
                    speech = BuildHeadline(l.Title, badge, instr, label, facing);
                }
                return new PracticeCue
                {
                    id = l.Id,
                    from = l.From,
                    until = l.Until,
                    title = l.Title,
                    instruction = speech
                };
            })
            .Concat(casts.Where(c => c.Scope?.IsCancelled != true && c.Cue.until + 2 >= now).Select(c => c.Cue))
            .OrderBy(c => c.from).TakeLast(80).ToArray();
        return new PracticeCueSheet { runId = RunId, seconds = now, items = items };
    }

    internal void ClearPoint() => move = null;

    internal void Clear()
    {
        lessons.Clear();
        announced.Clear();
        casts.Clear();
        move = null;
    }

    private Lesson? FindCurrentLesson(float now)
    {
        Lesson? lesson = null;
        foreach (var item in lessons)
            if (item.From <= now && now < item.Until && item.Scope?.IsCancelled != true &&
                (lesson == null || item.From >= lesson.From))
                lesson = item;
        return lesson;
    }

    private Lesson? FindRecentLesson(float now)
    {
        Lesson? recent = null;
        foreach (var item in lessons)
            if (item.Until <= now && now - item.Until <= MistakeLessonGraceSeconds && item.Scope?.IsCancelled != true &&
                (recent == null || item.Until >= recent.Until))
                recent = item;
        return recent;
    }

    private Lesson? FindNextLesson(float now, Lesson? active)
    {
        Lesson? next = null;
        foreach (var item in lessons)
        {
            if (item.Scope?.IsCancelled == true || item.From <= now || item.From > now + 25f) continue;
            if (active != null && item.Id == active.Id) continue;
            if (next == null || item.From < next.From) next = item;
        }
        return next;
    }

    private IReadOnlyList<TeachingVisual> CollectVisuals(
        Lesson? lesson,
        PartyRole role,
        Vector3 playerPos,
        bool includeAutoPartyGhosts)
    {
        List<TeachingVisual>? list = null;
        if (lesson?.Visuals != null)
        {
            var custom = SafeInvoke(() => lesson.Visuals(role, playerPos, world));
            if (custom is { Count: > 0 })
            {
                list = new List<TeachingVisual>(custom.Count + 8);
                for (var i = 0; i < custom.Count; i++) list.Add(custom[i]);
            }
        }

        if (includeAutoPartyGhosts)
        {
            list ??= new List<TeachingVisual>(8);
            var existingRoles = new HashSet<PartyRole>();
            for (var i = 0; i < list.Count; i++)
                if (list[i] is TeachingVisual.PartyGhost g) existingRoles.Add(g.Role);

            foreach (var member in world.Party.ActiveMembers())
            {
                if (member is not ISimPartyMember seat) continue;
                if (existingRoles.Contains(seat.Role)) continue;
                var from = member.Position;
                var to = member.MoveDestination ?? from;
                var color = seat.Role == role ? 0xFF74EA96u
                    : seat.Role.IsTank() ? 0xFFDD9955u
                    : seat.Role is PartyRole.RegenHealer or PartyRole.ShieldHealer ? 0xFF7AE088u
                    : 0xFF7884FFu;
                list.Add(new TeachingVisual.PartyGhost(seat.Role, from, to, null, color));
            }
        }

        return list ?? (IReadOnlyList<TeachingVisual>)[];
    }

    private static T? SafeInvoke<T>(Func<T> getter)
    {
        try { return getter(); }
        catch { return default; }
    }
}
