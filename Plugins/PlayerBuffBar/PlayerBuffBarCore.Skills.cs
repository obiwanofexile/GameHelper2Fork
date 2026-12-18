// <copyright file="PlayerBuffBarCore.Skills.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace PlayerBuffBar
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Text;
    using System.Text.RegularExpressions;
    using GameHelper;
    using GameHelper.RemoteObjects.Components;
    using ImGuiNET;

    public sealed partial class PlayerBuffBarCore
    {
        private readonly List<BuffDisplayEntry> skillEntries = new();
        private string trackedSkillsBuffer = string.Empty;

        private void SyncTrackedSkillsBuffer()
        {
            this.trackedSkillsBuffer = string.Join(Environment.NewLine, this.Settings.TrackedSkills);
        }

        private void ApplyTrackedSkillsBuffer()
        {
            this.Settings.TrackedSkills = this.trackedSkillsBuffer
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void DrawTrackedSkillsSettings()
        {
            ImGui.Separator();
            ImGui.TextUnformatted(this.PluginText.T("section.tracked_skills", "Tracked skills"));
            ImGui.TextWrapped(
                this.PluginText.T("settings.tracked_skills_help", "One skill name per line, exactly as listed in the dump (Dump my buffs). Shown on bars with 'Show tracked skills' enabled."));
            ImGui.InputTextMultiline("###PlayerBuffBarTrackedSkills", ref this.trackedSkillsBuffer, 4096, new Vector2(-1f, 60f));
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                this.ApplyTrackedSkillsBuffer();
            }
        }

        private void UpdateSkillEntries(Actor? actor)
        {
            this.skillEntries.Clear();
            if (actor == null || this.Settings.TrackedSkills.Count == 0 ||
                !this.Settings.BuffBars.Any(bar => bar.Enabled && bar.ShowSkills))
            {
                return;
            }

            foreach (var skillName in this.Settings.TrackedSkills)
            {
                if (!actor.ActiveSkills.TryGetValue(skillName, out var details))
                {
                    continue;
                }

                var usable = actor.IsSkillUsable.Contains(skillName);
                var id = Regex.Replace(skillName, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
                if (actor.ActiveSkillCooldowns.TryGetValue(details.UnknownIdAndEquipmentInfo, out var cooldown))
                {
                    var charges = Math.Max(0, cooldown.MaxUses - cooldown.TotalActiveCooldowns());
                    this.skillEntries.Add(new BuffDisplayEntry
                    {
                        WatchId = id,
                        IsActive = usable,
                        Display = $"{skillName} {charges}/{cooldown.MaxUses}",
                        Stacks = charges,
                        ChargeCount = charges,
                    });
                }
                else
                {
                    this.skillEntries.Add(new BuffDisplayEntry
                    {
                        WatchId = id,
                        IsActive = usable,
                        Display = skillName,
                        ChargeCount = -1,
                    });
                }
            }

            if (this.Settings.AutoDownloadWikiIcons)
            {
                this.iconLoader.RequestDownloads(this.skillEntries.Select(e => e.WatchId));
            }
        }

        private void AppendSkillDump(StringBuilder sb, Actor actor)
        {
            sb.AppendLine();
            sb.AppendLine("=== Player skill dump ===");
            foreach (var (name, details) in actor.ActiveSkills.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                var hasCooldown = actor.ActiveSkillCooldowns.TryGetValue(details.UnknownIdAndEquipmentInfo, out var cooldown);
                var maxUses = hasCooldown ? cooldown.MaxUses.ToString() : "n/a";
                var activeCooldowns = hasCooldown ? cooldown.TotalActiveCooldowns().ToString() : "n/a";
                sb.AppendLine(
                    $"{name} | key=0x{details.UnknownIdAndEquipmentInfo:X} usable={actor.IsSkillUsable.Contains(name)} " +
                    $"totalUses={details.TotalUses} maxUses={maxUses} activeCooldowns={activeCooldowns}");
            }

            sb.AppendLine();
            sb.AppendLine("=== Cooldown records ===");
            foreach (var (key, cooldown) in actor.ActiveSkillCooldowns.OrderBy(k => k.Key))
            {
                sb.AppendLine(
                    $"key=0x{key:X} datId={cooldown.ActiveSkillsDatId} maxUses={cooldown.MaxUses} " +
                    $"activeCooldowns={cooldown.TotalActiveCooldowns()} totalCooldownMs={cooldown.TotalCooldownTimeInMs}");
            }

            sb.AppendLine();
            sb.AppendLine("=== Deployed records ===");
            var awakeEntities = Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values;
            foreach (var record in actor.DeployedEntityRecords)
            {
                var path = awakeEntities.FirstOrDefault(e => e.Id == (uint)record.EntityId)?.Path ?? "?";
                sb.AppendLine(
                    $"entityId={record.EntityId} datId={record.ActiveSkillsDatId} type={record.DeployedObjectType} " +
                    $"counter={record.Counter} path={path}");
            }
        }
    }
}
