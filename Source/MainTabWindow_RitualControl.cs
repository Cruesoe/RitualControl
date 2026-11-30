using System;
using System.Collections.Generic;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace RitualControl
{
    public class MainTabWindow_RitualControl : MainTabWindow
    {
        private const string Part = "Ritual Control";
        private const float TitleHeight = 40f;
        private const float Pad = 6f;
        private const float UsualWidth = 1040f;
        private const float MinHeight = 560f;
        private const float MaxHeight = 900f;
        private const float HeightOfScreen = 0.8f;
        private const float ListShare = 0.44f;
        private const float GroupHeight = 30f;
        private const float RowHeight = 50f;
        private const float RowGap = 2f;
        private const float SwitchWidth = 40f;
        private const float SwitchHeight = 20f;

        private readonly Action draw;
        private readonly Action close;
        private readonly RitualEditor editor = new RitualEditor();
        private readonly List<SummaryStat> stats = new List<SummaryStat>();
        // Window lifetime: second line of each row, rebuilt when anything shown changes
        private readonly Dictionary<RitualEntry, string> lines = new Dictionary<RitualEntry, string>();
        private readonly Dictionary<RitualEntry, bool> lineBad = new Dictionary<RitualEntry, bool>();
        private Rect inner;
        private float openedAt;
        private Vector2 listScroll;
        private int shownVersion = -1;
        private int shownCatalog = -1;
        private float listHeight;
        private int selectedId = -1;
        private float nextRefresh;

        public MainTabWindow_RitualControl()
        {
            doWindowBackground = false;
            draw = DrawContents;
            close = () => Failsafe.Later(() => Find.MainTabsRoot.EscapeCurrentTab());
        }

        protected override float Margin => 0f;

        public override Vector2 RequestedTabSize
        {
            get
            {
                float height = Mathf.Clamp(UI.screenHeight * HeightOfScreen, MinHeight, MaxHeight);
                return RitualControlMod.Settings.size.Size(new Vector2(UsualWidth, height));
            }
        }

        private static RitualControlGame? Game => RitualControlGame.Current;

        public override void WindowUpdate()
        {
            base.WindowUpdate();
            RitualControlMod.Settings.size.Follow(this, RequestedTabSize);
            if (Time.realtimeSinceStartup >= nextRefresh)
            {
                nextRefresh = Time.realtimeSinceStartup + 2f;
                Game?.catalog.Refresh();
            }
        }

        public override void PreOpen()
        {
            Texts.Load();
            Game?.catalog.Refresh();
            shownVersion = -1;
            shownCatalog = -1;
            base.PreOpen();
        }

        public override void PostOpen()
        {
            base.PostOpen();
            openedAt = ThemeMotion.Now;
        }

        public override void PostClose()
        {
            base.PostClose();
            lines.Clear();
            lineBad.Clear();
            editor.Clear();
        }

        public override void DoWindowContents(Rect inRect)
        {
            inner = inRect;
            if (Failsafe.Failed(Part))
            {
                Rounded.WindowBackground(inRect, Corners.TopRight);
                CoreWidgets.Empty(inRect, Texts.failed);
                return;
            }
            try
            {
                Failsafe.Run(Part, draw);
            }
            finally
            {
                Theme.CloseScrolls();
                Theme.Reset();
            }
        }

        private float Age => ThemeMotion.On ? ThemeMotion.Now - openedAt : float.MaxValue;

        private void DrawContents()
        {
            Rounded.WindowBackground(inner, Corners.TopRight);
            RitualControlGame? game = Game;
            if (game == null) return;
            Relabel(game);
            Rect rect = inner.ContractedBy(Pad);
            Rect titleBar = new Rect(rect.x, rect.y, rect.width, TitleHeight);
            Rect room = CoreWidgets.TitleBar(titleBar, Texts.TitleTex, def.LabelCap, Age, close, RitualControlMod.Instance);
            CoreWidgets.SummaryStrip(new Rect(room.x + 16f, Mathf.Round(titleBar.center.y - 14f), room.width - 16f, 28f), stats);

            Rect body = new Rect(rect.x, titleBar.yMax + Pad, rect.width, rect.yMax - titleBar.yMax - Pad);
            float listWidth = Mathf.Floor(body.width * ListShare);
            DrawList(new Rect(body.x, body.y, listWidth, body.height), game);
            Rect editorRect = new Rect(body.x + listWidth + Pad, body.y, body.width - listWidth - Pad, body.height);
            RitualEntry? selected = game.catalog.Find(selectedId);
            editor.Draw(editorRect, selected, selected == null ? null : game.ConfigFor(selected));
        }

        // Row texts and title counts change only when a status, a setting or the rituals change
        private void Relabel(RitualControlGame game)
        {
            RitualCatalog catalog = game.catalog;
            if (shownVersion == RitualControlGame.Version && shownCatalog == catalog.Version) return;
            shownVersion = RitualControlGame.Version;
            shownCatalog = catalog.Version;
            lines.Clear();
            lineBad.Clear();
            int on = 0;
            int bad = 0;
            listHeight = 0f;
            for (int g = 0; g < catalog.groups.Count; g++)
            {
                RitualGroup group = catalog.groups[g];
                listHeight += GroupHeight + RowGap;
                if (!group.folded) listHeight += group.entries.Count * (RowHeight + RowGap);
                for (int i = 0; i < group.entries.Count; i++)
                {
                    RitualEntry entry = group.entries[i];
                    string line;
                    bool isBad = false;
                    if (entry.locked != null)
                    {
                        line = Texts.locked;
                    }
                    else if (!game.TryGetConfig(entry, out RitualConfig config) || !config.enabled)
                    {
                        line = Texts.off;
                    }
                    else
                    {
                        on++;
                        isBad = config.statusBad;
                        if (isBad) bad++;
                        line = config.status.NullOrEmpty() ? ScheduleText.Summary(config) : config.status;
                    }
                    lines[entry] = line;
                    lineBad[entry] = isBad;
                }
            }
            if (selectedId != -1 && catalog.Find(selectedId) == null) selectedId = -1;
            if (selectedId == -1 && catalog.all.Count > 0) selectedId = catalog.all[0].id;
            stats.Clear();
            stats.Add(new SummaryStat(Texts.OnTex, on, Theme.HighlightGreen, Texts.onTitle, Texts.onTip));
            stats.Add(new SummaryStat(Texts.ProblemTex, bad, Theme.HighlightYellow, Texts.problemTitle, Texts.problemTip));
        }

        private void DrawList(Rect rect, RitualControlGame game)
        {
            Rect panel = CoreWidgets.Panel(rect, Texts.listTitle, Texts.ListTex);
            RitualCatalog catalog = game.catalog;
            if (catalog.groups.Count == 0)
            {
                CoreWidgets.Empty(panel, Texts.nothingSelected);
                return;
            }
            Rect view = Theme.BeginScroll(panel, ref listScroll, listHeight);
            try
            {
                float y = view.y;
                float width = view.width;
                bool odd = false;
                for (int g = 0; g < catalog.groups.Count; g++)
                {
                    RitualGroup group = catalog.groups[g];
                    Rect head = new Rect(view.x, y, width, GroupHeight);
                    float hover = CoreWidgets.GroupRow(head, group.folded);
                    Rect iconRect = new Rect(head.x + 24f, head.y + 4f, GroupHeight - 8f, GroupHeight - 8f);
                    CoreWidgets.DrawIcon(iconRect, group.ideo?.Icon ?? group.icon, group.ideo?.Color ?? group.color);
                    Theme.LabelTruncated(new Rect(iconRect.xMax + 6f, head.y, head.width - iconRect.xMax - 12f + head.x, head.height), group.ideo?.name ?? group.name, TextAnchor.MiddleLeft, Color.Lerp(Theme.TextDim, Theme.TextBright, hover));
                    if (Widgets.ButtonInvisible(head))
                    {
                        RitualGroup clicked = group;
                        Failsafe.Later(() => catalog.SetFolded(clicked, !clicked.folded));
                    }
                    y = head.yMax + RowGap;
                    if (group.folded) continue;
                    for (int i = 0; i < group.entries.Count; i++)
                    {
                        Row(new Rect(view.x, y, width, RowHeight), group.entries[i], odd, game);
                        odd = !odd;
                        y += RowHeight + RowGap;
                    }
                }
            }
            finally
            {
                Theme.EndScroll();
            }
        }

        private void Row(Rect rect, RitualEntry entry, bool odd, RitualControlGame game)
        {
            bool selected = entry.id == selectedId;
            float hover = CoreWidgets.ListRow(rect, selected, odd, Theme.HighlightGreen);
            bool on = entry.locked == null && game.TryGetConfig(entry, out RitualConfig existing) && existing.enabled;
            Rect iconRect = new Rect(rect.x + 8f, rect.y + (rect.height - 28f) / 2f, 28f, 28f);
            CoreWidgets.DrawIcon(iconRect, entry.Icon, entry.locked == null ? entry.Color : Theme.TextFaint);

            Rect switchRect = new Rect(rect.xMax - SwitchWidth - 10f, rect.y + (rect.height - SwitchHeight) / 2f, SwitchWidth, SwitchHeight);
            float textX = iconRect.xMax + 8f;
            float textWidth = switchRect.x - 8f - textX;
            Color nameColor = entry.locked != null ? Theme.TextFaint : selected ? Color.white : Color.Lerp(Theme.TextBright, Color.white, hover);
            Theme.LabelTruncated(new Rect(textX, rect.y + 4f, textWidth, 22f), entry.label, TextAnchor.MiddleLeft, nameColor);
            lines.TryGetValue(entry, out string? line);
            lineBad.TryGetValue(entry, out bool bad);
            Color lineColor = bad ? Theme.TextYellow : on ? Theme.TextDim : Theme.TextFaint;
            Theme.LabelTruncated(new Rect(textX, rect.y + 24f, textWidth, 22f), line ?? "", TextAnchor.MiddleLeft, lineColor);

            CoreWidgets.Switch(switchRect, on, Theme.HighlightGreen, entry.locked == null);
            if (entry.locked != null)
            {
                CoreWidgets.Tip(switchRect, Texts.switchLockedTip, entry.locked);
            }
            else
            {
                CoreWidgets.Tip(switchRect, Texts.switchTip);
                if (Widgets.ButtonInvisible(switchRect))
                {
                    RitualEntry clicked = entry;
                    Failsafe.Later(() => Toggle(clicked, game));
                }
            }
            if (Widgets.ButtonInvisible(rect))
            {
                selectedId = entry.id;
            }
        }

        private void Toggle(RitualEntry entry, RitualControlGame game)
        {
            selectedId = entry.id;
            RitualConfig config = game.ConfigFor(entry);
            if (config.enabled || !entry.caution)
            {
                SetEnabled(config, !config.enabled);
                return;
            }
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(entry.psychic != null ? Texts.cautionPsychicConfirm : Texts.cautionConfirm, () => SetEnabled(config, true), destructive: true));
        }

        public static void SetEnabled(RitualConfig config, bool value)
        {
            config.enabled = value;
            config.status = "";
            config.statusBad = false;
            RitualControlGame.Changed();
        }
    }
}
