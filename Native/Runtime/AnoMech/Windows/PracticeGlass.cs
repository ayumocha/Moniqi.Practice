using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

[Serializable]
public sealed class PracticeAppearance
{
    public int Transparency { get; set; } = 70;
    public int Scale { get; set; } = 100;
    public int TextSize { get; set; } = 18;
    public bool Shadow { get; set; } = true;
    public bool Blur { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool CompactLobby { get; set; }
    public bool CompactCombat { get; set; } = true;
    public bool LockPosition { get; set; }
    public string LastDuty { get; set; } = "";
    public int LastStage { get; set; } = 1;
    public int LastSlice { get; set; }
    public string? SoloPicks { get; set; }
    public string? HostPicks { get; set; }
    public string? LastRoomEntry { get; set; }
    public bool Reroll { get; set; } = true;
    public bool LastProtected { get; set; }
    public float LastSpeed { get; set; } = 1;
    public int LastMode { get; set; }
    public bool LastFreeze { get; set; } = true;
    public int LastSeat { get; set; } = -2;
    public int[] StageChoices { get; set; } = [-1, -1, -1, -1, -1];
    public int PreferredJob { get; set; }
    public bool QuickPractice { get; set; }
    public bool LockOverlays { get; set; }
    public bool ResultCard { get; set; } = true;

    internal float Zoom => Math.Clamp(Scale, 80, 150) * .01f;
    internal float FontScale => Zoom * Math.Clamp(TextSize, 15, 24) / 18f;
    internal float Opacity => 1 - Math.Clamp(Transparency, 10, 85) * .01f;

    internal void ResetAppearance()
    {
        Transparency = 70;
        Scale = 100;
        TextSize = 18;
        Shadow = Blur = true;
        ReducedMotion = false;
    }
}

internal static class PracticeGlass
{
    internal static readonly Vector4 Subtle = new(.87f, .89f, .91f, 1);
    internal static readonly Vector4 Ice = new(.54f, .94f, .96f, 1);
    internal static readonly Vector4 Mint = new(.60f, .93f, .82f, 1);
    internal static readonly Vector4 Ink = new(.06f, .066f, .07f, 1);
    internal static readonly Vector4 Line = new(1, 1, 1, .26f);
    internal static readonly Vector4 Hover = new(1, 1, 1, .16f);
    internal static readonly Vector4 Selected = new(1, 1, 1, .20f);
    internal static readonly Vector4 Surface = new(1, 1, 1, .065f);
    internal static PracticeAppearance Options => Plugin.Config.PracticeUi ??= new();
    internal static float Unit => ImGui.GetFontSize();
    internal static float Gap => ImGui.GetStyle().ItemSpacing.X;
    internal static float Available => ImGui.GetContentRegionAvail().X;
    internal static Vector4 Background => new(.022f, .024f, .028f, Options.Opacity);
    internal static float Scale => ImGuiHelpers.GlobalScale * Options.Zoom;
    private static int colors, variables;

    // CN builds expose different UI helpers. Keep the optional blur out of the assembly reference contract.
    private delegate void Blur(ImDrawListPtr draw, Vector2 min, Vector2 max, float strength, float rounding,
        Vector4 tint, Vector4 luminosity, float noise);
    private static Blur? blur = typeof(ImGuiHelpers).GetMethod("PrependBlurBehind",
        [typeof(ImDrawListPtr), typeof(Vector2), typeof(Vector2), typeof(float), typeof(float),
         typeof(Vector4), typeof(Vector4), typeof(float)])?.CreateDelegate<Blur>();
    internal static bool BlurAvailable => blur != null;

    internal static void ApplyWindow()
    {
        ImGui.SetWindowFontScale(Options.FontScale);
        if (blur == null || !Options.Blur) return;
        var min = ImGui.GetWindowPos();
        try
        {
            blur(ImGui.GetWindowDrawList(), min, min + ImGui.GetWindowSize(), 1f, ImGui.GetStyle().WindowRounding,
                Vector4.Zero, new(.08f, .08f, .08f, .34f), 0);
        }
        catch (Exception ex)
        {
            blur = null;
            Core.DiagnosticLog.Warn($"[PracticeUI] Blur disabled: {ex.Message}");
        }
    }

    internal static void Push()
    {
        var s = Scale;
        colors = variables = 0;
        void Color(ImGuiCol key, Vector4 value) { ImGui.PushStyleColor(key, value); colors++; }
        void Size(ImGuiStyleVar key, float value) { ImGui.PushStyleVar(key, value * s); variables++; }
        void Space(ImGuiStyleVar key, float x, float y) { ImGui.PushStyleVar(key, new Vector2(x, y) * s); variables++; }
        Color(ImGuiCol.WindowBg, Background);
        Color(ImGuiCol.TitleBg, Surface);
        Color(ImGuiCol.TitleBgActive, Hover);
        Color(ImGuiCol.ChildBg, Vector4.Zero);
        Color(ImGuiCol.PopupBg, new(.07f, .075f, .08f, .97f));
        Color(ImGuiCol.Text, Vector4.One);
        Color(ImGuiCol.TextDisabled, new(.8f, .81f, .82f, .9f));
        Color(ImGuiCol.Border, Line);
        Color(ImGuiCol.Separator, Line);
        Color(ImGuiCol.Button, Surface);
        Color(ImGuiCol.ButtonHovered, Hover);
        Color(ImGuiCol.ButtonActive, Selected);
        Color(ImGuiCol.FrameBg, Surface);
        Color(ImGuiCol.FrameBgHovered, Hover);
        Color(ImGuiCol.FrameBgActive, Selected);
        Color(ImGuiCol.Header, Selected);
        Color(ImGuiCol.HeaderHovered, Hover);
        Color(ImGuiCol.HeaderActive, Selected);
        Color(ImGuiCol.SliderGrab, Vector4.One);
        Color(ImGuiCol.SliderGrabActive, Ice);
        Color(ImGuiCol.CheckMark, Ice);
        Color(ImGuiCol.ScrollbarBg, Vector4.Zero);
        Color(ImGuiCol.ScrollbarGrab, Line);
        Color(ImGuiCol.ResizeGrip, Vector4.Zero);
        Size(ImGuiStyleVar.WindowRounding, 15);
        Size(ImGuiStyleVar.FrameRounding, 5);
        Size(ImGuiStyleVar.WindowBorderSize, 1);
        Size(ImGuiStyleVar.PopupRounding, 9);
        Size(ImGuiStyleVar.GrabRounding, 10);
        Size(ImGuiStyleVar.ScrollbarSize, 7);
        Space(ImGuiStyleVar.WindowPadding, 18, 14);
        Space(ImGuiStyleVar.ItemSpacing, 9, 8);
        Space(ImGuiStyleVar.FramePadding, 8, 5);
    }

    internal static void Pop()
    {
        ImGui.PopStyleVar(variables);
        ImGui.PopStyleColor(colors);
    }

    internal static void Label(string text, float factor = 1, Vector4? tint = null)
    {
        var font = ImGui.GetFont();
        var height = Unit * factor;
        var width = ImGui.CalcTextSize(text).X * factor;
        var pos = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        if (Options.Shadow)
            draw.AddText(font, height, pos + new Vector2(1, 1.4f) * Scale, ImGui.GetColorU32(new Vector4(0, 0, 0, .82f)), text);
        draw.AddText(font, height, pos, ImGui.GetColorU32(tint ?? Vector4.One), text);
        ImGui.Dummy(new(width, height));
    }

    internal static void Right(float width)
        => ImGui.SameLine(MathF.Max(0, ImGui.GetWindowContentRegionMax().X - width));

    private static readonly int[] Sides = [-1, 1];

    internal const float IconSide = 1.85f;
    internal static float TitleToolsWidth(int count, float em, float gap) =>
        count * IconSide * em + Math.Max(0, count - 1) * gap;

    internal static bool Icon(FontAwesomeIcon icon, string hint)
    {
        var em = Unit;
        ImGui.PushStyleColor(ImGuiCol.Button, Vector4.Zero);
        var pressed = ImGui.Button("##" + icon + hint, new Vector2(em * IconSide));
        ImGui.PopStyleColor();
        var d = ImGui.GetWindowDrawList();
        var c = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var tint = ImGui.GetColorU32(ImGui.IsItemHovered() ? Ice : Vector4.One);
        var line = Math.Max(1.2f, em * .08f);
        Vector2 P(float x, float y) => c + new Vector2(x, y) * em;
        void L(float x, float y, float xx, float yy) => d.AddLine(P(x, y), P(xx, yy), tint, line);
        switch (icon)
        {
            case FontAwesomeIcon.Bookmark:
                L(-.33f, -.49f, .33f, -.49f);
                foreach (var side in Sides)
                {
                    L(side * .33f, -.49f, side * .33f, .5f);
                    L(side * .33f, .5f, 0, .25f);
                }
                break;
            case FontAwesomeIcon.Cog:
                d.AddCircle(c, .36f * em, tint, 24, line);
                d.AddCircle(c, .13f * em, tint, 16, line);
                for (int i = 0; i < 8; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 4);
                    var v = new Vector2(cos, sin) * em;
                    d.AddLine(c + v * .35f, c + v * .50f, tint, line * 1.6f);
                }
                break;
            case FontAwesomeIcon.BookOpen:
                L(0, -.30f, 0, .44f);
                foreach (var side in Sides)
                {
                    L(0, -.30f, side * .5f, -.4f);
                    L(side * .5f, -.4f, side * .5f, .34f);
                    L(side * .5f, .34f, 0, .44f);
                }
                break;
            case FontAwesomeIcon.Feather:
                L(-.5f, .5f, .22f, -.22f);
                d.AddBezierCubic(P(-.3f, .30f), P(-.36f, -.15f), P(.06f, -.46f), P(.47f, -.5f), tint, line);
                d.AddBezierCubic(P(.47f, -.5f), P(.43f, -.02f), P(.1f, .29f), P(-.3f, .3f), tint, line);
                break;
            case FontAwesomeIcon.EllipsisH:
                for (var i = -1; i <= 1; i++) d.AddCircleFilled(P(i * .36f, 0), em * .082f, tint);
                break;
            case FontAwesomeIcon.ArrowLeft:
                L(-.5f, 0, .45f, 0); L(-.5f, 0, -.14f, .36f); L(-.5f, 0, -.14f, -.36f);
                break;
            case FontAwesomeIcon.Expand:
            case FontAwesomeIcon.Compress:
                var sign = icon == FontAwesomeIcon.Expand ? 1 : -1;
                foreach (var side in Sides)
                {
                    var edge = side * (sign > 0 ? .43f : .14f);
                    var tail = edge - .29f * sign * side;
                    L(-.36f, tail, 0, edge);
                    L(0, edge, .36f, tail);
                }
                break;
            case FontAwesomeIcon.ChevronDown:
                L(-.35f, -.16f, 0, .2f); L(0, .2f, .35f, -.16f);
                break;
            default:
                L(-.4f, -.4f, .4f, .4f); L(-.4f, .4f, .4f, -.4f);
                break;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(hint);
        return pressed;
    }

    internal static bool Choice(string text, bool selected, float width)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, selected ? new Vector4(.14f,.37f,.4f,.74f) : Surface);
        var hit = ImGui.Button(text, new Vector2(width, 1.9f * Unit));
        ImGui.PopStyleColor();
        if (selected)
        {
            var a = ImGui.GetItemRectMin();
            var b = ImGui.GetItemRectMax();
            ImGui.GetWindowDrawList().AddLine(new Vector2(a.X + 4, b.Y - 1),
                new Vector2(b.X - 4, b.Y - 1), ImGui.GetColorU32(Ice), 2);
        }
        return hit;
    }

    internal static bool Row(string id, string title, bool selected, string? tip = null, bool radio = false)
    {
        float em = Unit;
        float width = Available;
        ImGui.PushStyleColor(ImGuiCol.Button, selected && !radio ? Hover : Vector4.Zero);
        var hit = ImGui.Button("###" + id, new Vector2(width, em * 1.95f));
        ImGui.PopStyleColor();
        var a = ImGui.GetItemRectMin();
        var b = ImGui.GetItemRectMax();
        var center = a + new Vector2(em * .93f, (b.Y - a.Y) * .5f);
        var draw = ImGui.GetWindowDrawList();
        if (radio)
        {
            draw.AddCircle(center, em * .39f, ImGui.GetColorU32(Vector4.One), 24, 1.35f);
            if (selected) draw.AddCircleFilled(center, em * .24f, ImGui.GetColorU32(Vector4.One));
        }
        else if (selected)
            draw.AddRectFilled(a, new Vector2(a.X + 3 * Scale, b.Y), ImGui.GetColorU32(Ice), 2);
        var offset = radio ? 1.85f : .7f;
        var pos = a + new Vector2(em * offset, (b.Y - a.Y - em) / 2);
        var full = title;
        if (ImGui.CalcTextSize(title).X > width - (offset + .3f) * em)
        {
            var length = Math.Clamp((int)(width / em - offset - 1.5f), 0, title.Length);
            title = title[..length] + "…";
        }
        draw.PushClipRect(a, b, true);
        if (Options.Shadow) draw.AddText(pos + Vector2.One, 0xC0000000, title);
        draw.AddText(pos, ImGui.GetColorU32(selected ? Vector4.One : Subtle), title);
        draw.PopClipRect();
        if (ImGui.IsItemHovered() && (tip != null || full != title)) ImGui.SetTooltip(tip ?? full);
        return hit;
    }

    internal static bool RoundPlay()
    {
        var em = Unit;
        var hit = ImGui.InvisibleButton("##quick-start", new Vector2(2.1f * em));
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircleFilled(center, 1.02f * em, ImGui.GetColorU32(ImGui.IsItemHovered() ? Ice : Vector4.One), 40);
        draw.AddTriangleFilled(center + new Vector2(-.27f, -.43f) * em, center + new Vector2(.48f, 0) * em,
            center + new Vector2(-.27f, .43f) * em, ImGui.GetColorU32(Ink));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("进入副本");
        return hit;
    }

    internal static bool Action(string label, float width = 0, float height = 0)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, Vector4.One);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(.86f, .96f, .97f, 1));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(.72f, .87f, .88f, 1));
        ImGui.PushStyleColor(ImGuiCol.Text, Ink);
        var hit = ImGui.Button(label, new Vector2(width, height <= 0 ? 1.85f * Unit : height));
        ImGui.PopStyleColor(4);
        return hit;
    }

    internal static bool Toggle(string text, bool value)
    {
        var em = Unit;
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(text);
        Right(em * 2.36f);
        var pressed = ImGui.InvisibleButton("##" + text, new Vector2(em * 2.36f, em * 1.34f));
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, max, ImGui.GetColorU32(value ? new Vector4(.51f, .83f, .79f, .95f) :
            ImGui.IsItemHovered() ? Line : Hover), em);
        draw.AddCircleFilled(new Vector2(value ? max.X - em * .67f : min.X + em * .67f, min.Y + em * .67f),
            em * .50f, ImGui.GetColorU32(Vector4.One));
        return pressed;
    }
}
