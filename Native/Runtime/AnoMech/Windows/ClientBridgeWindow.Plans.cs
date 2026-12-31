using System;
using System.Linq;
using System.Numerics;
using AnoMech.Band;
using Dalamud.Bindings.ImGui;
using static AnoMech.Windows.PracticeGlass;

namespace AnoMech.Windows;

public sealed partial class ClientBridgeWindow
{
    private Plan? overwrite;
    private void DrawPlans(BandSession session)
    {
        var cfg = Plugin.Config;
        ImGui.TextDisabled($"本机方案  {session.Plans.Count} / 24" + (session.Running ? "  ·  换轴下轮生效" : ""));
        DrawHintToggles();
        var seconds = cfg.HintSeconds;
        if (ImGui.SliderInt("提前提示", ref seconds, 1, 10, "%d 秒")) { cfg.HintSeconds = seconds; cfg.Save(); }
        if (PracticeGlass.Toggle("隐藏图标与文字", cfg.HideBandHints)) { cfg.HideBandHints = !cfg.HideBandHints; cfg.Save(); }
        ImGui.Separator();
        if (session.Offered is { } offer)
        {
            if (ImGui.Button($"预览房主方案 · {offer.Cues.Length} 次释放"))
            {
                editing = offer;
                planName = offer.Name;
                session.Offered = null;
                seatFilter = -1;
                phaseFilter = offer.Cues[0].Phase;
            }
            ImGui.SameLine();
            if (ImGui.Button("忽略")) session.Offered = null;
        }
        if (editing == null)
        {
            if (ImGui.Button("导入 FFLogs")) settingsSection = 4;
            ImGui.SameLine();
            if (ImGui.Button("新建")) { editing = new("自定义", [], []); planName = editing.Name; }
            if (session.Selected is not { } selected) return;
            if (ImGui.BeginCombo("当前方案", selected.Name))
            {
                foreach (var p in session.Plans.ToArray())
                    if (ImGui.Selectable(p.Name, p == selected)) { session.Apply(p); confirmDelete = false; }
                ImGui.EndCombo();
            }
            if (ImGui.Button("编辑")) { editing = selected; planName = selected.Name; }
            if (Plugin.Multiplayer.InSession && Plugin.Multiplayer.IsHost)
            {
                ImGui.SameLine();
                if (ImGui.Button("分享给队伍"))
                    session.Notice = Plugin.Multiplayer.SharePlan(selected) ? "已提交分享，请队员自行确认。" : "房间尚未就绪。";
            }
            ImGui.SameLine();
            if (ImGui.Button(confirmDelete ? "确认删除" : "删除"))
            {
                if (confirmDelete) session.Delete(selected);
                confirmDelete = !confirmDelete;
            }
        }
        if (editing is { } draftPlan)
        {
            ImGui.InputText("方案名称", ref planName, 64);
            var plan = draftPlan with { Name = planName.Trim() };
            if (importPreview)
            {
                ImGui.TextColored(Ice, "第 4 / 4 步 · 预览应用");
                if (ImGui.Button("返回核对阶段")) { settingsSection = 4; importStep = 2; }
            }
            var same = session.Plans.FirstOrDefault(p => p.Name == plan.Name);
            var remove = same ?? (session.Plans.Count >= 24 ? session.Plans[^1] : null);
            if (same != null)
            {
                ImGui.TextWrapped($"同名方案 · 新增 {plan.Cues.Except(same.Cues).Count()} 条，移除 {same.Cues.Except(plan.Cues).Count()} 条");
                if (ImGui.Button("另存一份"))
                {
                    var prefix = plan.Name[..Math.Min(20, plan.Name.Length)];
                    var n = 2;
                    do planName = $"{prefix} ({n++})"; while (session.Plans.Any(p => p.Name == planName));
                    overwrite = null;
                }
            }
            else if (remove != null) ImGui.TextWrapped($"已达上限。继续会移除「{remove.Name}」。");
            if (!plan.Valid) ImGui.TextWrapped("请填写有效名称并检查技能、职业和时间。");
            var confirmSave = remove != null && overwrite == plan;
            ImGui.BeginDisabled(!plan.Valid);
            if (ImGui.Button(confirmSave ? "确认替换并应用" : remove != null ? "检查替换" : "保存并应用"))
            {
                if (remove != null && !confirmSave) overwrite = plan;
                else
                {
                    session.Apply(plan);
                    editing = overwrite = null;
                    importPreview = false;
                }
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("放弃编辑"))
            {
                editing = overwrite = null;
                importPreview = false;
                session.Notice = "已放弃编辑，未更改已保存方案。";
            }
        }
        if ((editing ?? session.Selected) is not { } view) return;
        ImGui.Separator();
        for (int i = 1; i <= 5; i++)
        {
            if (i > 1) ImGui.SameLine();
            if (ImGui.RadioButton("P" + i, phaseFilter == i)) phaseFilter = i;
        }
        ImGui.SetNextItemWidth(9 * Em);
        if (ImGui.BeginCombo("席位", seatFilter < 0 ? "全队" : RoomSeats[seatFilter]))
        {
            for (int i = -1; i < 8; i++) if (ImGui.Selectable(i < 0 ? "全队" : RoomSeats[i], seatFilter == i)) seatFilter = i;
            ImGui.EndCombo();
        }
        if (editing != null && ImGui.CollapsingHeader("添加技能"))
        {
            if (ImGui.BeginCombo("职业", Plan.Jobs[newJob]))
            {
                for (int i = 19; i < Plan.Jobs.Length; i++)
                    if (Plan.Fits(Plan.Group(i), i) && ImGui.Selectable(Plan.Jobs[i], newJob == i)) { newJob = i; newSeat = Plan.Group(i); }
                ImGui.EndCombo();
            }
            if (ImGui.BeginCombo("站位", RoomSeats[newSeat]))
            {
                for (int i = 0; i < 8; i++)
                    if (Plan.Fits(i, newJob) && ImGui.Selectable(RoomSeats[i], i == newSeat)) newSeat = i;
                ImGui.EndCombo();
            }
            if (ImGui.BeginCombo("技能", Plan.Allowed(newJob, (uint)newSkill) ? BandSession.Skill((uint)newSkill) : "选择技能"))
            {
                foreach (var id in Plan.Skills(newJob))
                    if (ImGui.Selectable($"{BandSession.Skill(id)}  ·  {id}", id == newSkill)) newSkill = (int)id;
                ImGui.EndCombo();
            }
            ImGui.InputFloat("阶段秒数", ref newTime, .1f, 1);
            bool valid = Plan.Allowed(newJob, (uint)newSkill) && newTime is >= 0 and <= 450 && view.Cues.Length < 1200 &&
                !view.Cues.Any(c => c.Seat == newSeat && (c.Job != newJob ||
                    c.Phase == phaseFilter && c.Skill == newSkill && c.Time == newTime));
            ImGui.BeginDisabled(!valid);
            if (ImGui.Button(valid ? "加入 · " + BandSession.Skill((uint)newSkill) : "请选择有效的减伤或治疗技能"))
                editing = view with { Cues = [..view.Cues, new(phaseFilter, newTime, newSeat, newJob, (uint)newSkill)] };
            ImGui.EndDisabled();
        }
        var entries = view.Cues.Where(c => c.Phase == phaseFilter && (seatFilter == -1 || seatFilter == c.Seat))
            .OrderBy(c => c.Time).ToArray();
        if (entries.Length == 0) { ImGui.TextDisabled("此阶段与席位暂无安排。"); return; }
        if (editing == null) DrawLane(entries);
        var conflicts = Plan.Conflicts(entries).ToHashSet();
        foreach (var cue in entries)
        {
            var index = Array.FindIndex(view.Cues, c => ReferenceEquals(c, cue));
            ImGui.PushID(index);
            var time = cue.Time;
            var target = cue.Target;
            ImGui.TextUnformatted(RoomSeats[cue.Seat]);
            ImGui.SameLine();
            if (editing != null)
            {
                ImGui.SetNextItemWidth(5 * Em);
                ImGui.DragFloat("##at", ref time, .1f, 0, 450, "%.1fs", ImGuiSliderFlags.AlwaysClamp);
                ImGui.SameLine();
                ImGui.SetNextItemWidth(4 * Em);
                if (ImGui.BeginCombo("##target", target < 0 ? "—" : RoomSeats[target]))
                {
                    for (int i = -1; i < 8; i++)
                        if (ImGui.Selectable(i < 0 ? "—" : RoomSeats[i], i == target)) target = i;
                    ImGui.EndCombo();
                }
                if (time != cue.Time || target != cue.Target)
                {
                    var copy = view.Cues.ToArray();
                    copy[index] = cue with { Time = time, Target = target };
                    editing = view with { Cues = copy };
                }
                ImGui.SameLine();
                if (ImGui.SmallButton("移除")) editing = view with { Cues = view.Cues.Where((_, i) => i != index).ToArray() };
            }
            else ImGui.TextUnformatted($"{time,6:F1}s");
            ImGui.SameLine();
            ImGui.TextColored(Plan.Category(cue.Skill) == 1 ? Ice : Mint, BandSession.Describe(cue));
            if (ImGui.IsItemHovered()) ImGui.SetTooltip($"{Plan.Jobs[cue.Job]} · #{cue.Skill}");
            if (conflicts.Contains(cue)) ImGui.TextDisabled("与上次释放间隔较短，请核对冷却。");
            ImGui.PopID();
        }
    }

    private void DrawLane(Cue[] entries)
    {
        var end = MathF.Max(30, MathF.Ceiling(entries[^1].Time / 30) * 30);
        ImGui.TextDisabled($"0 s  —  {end:F0} s     蓝 · 减伤    绿 · 治疗");
        foreach (var group in entries.GroupBy(c => c.Seat).OrderBy(g => g.Key))
        {
            var origin = ImGui.GetCursorScreenPos();
            var width = MathF.Max(1, Width - 4 * Em);
            var start = origin + new Vector2(3 * Em, .55f * Em);
            var list = ImGui.GetWindowDrawList();
            list.AddLine(start, start + new Vector2(width, 0), ImGui.GetColorU32(Line));
            ImGui.TextUnformatted(RoomSeats[group.Key]);
            foreach (var c in group)
            {
                var point = start + new Vector2(width * Math.Clamp(c.Time / end, 0, 1), 0);
                list.AddCircleFilled(point, Em * .19f, ImGui.GetColorU32(Plan.Category(c.Skill) == 1 ? Ice : Mint));
                if (Vector2.DistanceSquared(point, ImGui.GetMousePos()) < Em * Em * .16f)
                    ImGui.SetTooltip($"{c.Time:F1}s  {BandSession.Describe(c)}");
            }
        }
    }
}
