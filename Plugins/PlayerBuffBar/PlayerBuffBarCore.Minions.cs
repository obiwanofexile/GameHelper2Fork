// <copyright file="PlayerBuffBarCore.Minions.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace PlayerBuffBar
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Text.RegularExpressions;
    using GameHelper;
    using GameHelper.RemoteObjects.Components;
    using ImGuiNET;

    public sealed partial class PlayerBuffBarCore
    {
        private readonly List<BuffDisplayEntry> minionEntries = new();
        private string trackedMinionsBuffer = string.Empty;


        private void SyncTrackedMinionsBuffer()
        {
            this.trackedMinionsBuffer = string.Join(Environment.NewLine, this.Settings.TrackedMinions);
        }

        private void ApplyTrackedMinionsBuffer()
        {
            this.Settings.TrackedMinions = this.trackedMinionsBuffer
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void DrawTrackedMinionsSettings()
        {
            ImGui.TextUnformatted(this.PluginText.T("section.tracked_minions", "Tracked minions"));
            ImGui.TextWrapped(
                this.PluginText.T("settings.tracked_minions_help", "Part of a deployed minion's path, one per line, e.g. RagingSpiritPlayerSummoned. Shows the live count."));
            ImGui.InputTextMultiline("###PlayerBuffBarTrackedMinions", ref this.trackedMinionsBuffer, 4096, new Vector2(-1f, 60f));
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                this.ApplyTrackedMinionsBuffer();
            }
        }

        private void UpdateMinionEntries(Actor? actor)
        {
            this.minionEntries.Clear();
            if (actor == null || this.Settings.TrackedMinions.Count == 0 ||
                !this.Settings.BuffBars.Any(bar => bar.Enabled && bar.ShowMinions))
            {
                return;
            }


            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var deployedIds = actor.DeployedEntityRecords.Select(record => (uint)record.EntityId).ToHashSet();
            var minions = area.AwakeEntities.Values
                .Where(entity => entity.IsValid && deployedIds.Contains(entity.Id))
                .ToList();

            foreach (var name in this.Settings.TrackedMinions)
            {
                var count = minions.Count(entity =>
                    entity.Path.Contains(name, StringComparison.OrdinalIgnoreCase) &&
                    entity.TryGetComponent<Life>(out var life, true) && life.IsAlive);
                var id = "minion_" + Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
                this.minionEntries.Add(new BuffDisplayEntry

                {
                    WatchId = id,
                    IsActive = count > 0,
                    Display = $"{name} x{count}",
                    Stacks = count,
                    ChargeCount = count,
                });
            }

            if (this.Settings.AutoDownloadWikiIcons)
            {
                this.iconLoader.RequestDownloads(this.minionEntries.Select(e => e.WatchId));
            }
        }

    }
}
