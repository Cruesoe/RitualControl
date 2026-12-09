using System;
using System.Collections.Generic;
using RitualControl;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace RitualControlUIRethemed
{
    [StaticConstructorOnStartup]
    public class CoreSkin : Skin
    {
        // Session lifetime: Phosphor icons by name, loaded on first use
        private readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        private readonly List<SummaryStat> summary = new List<SummaryStat>();
        private Action? close;
        private Action? closeLater;
        // Session lifetime: the sort list converted to Core's form once
        private SortList? sortList;
        private SortChoices? choices;
        private Func<SortChoices>? readChoices;

        static CoreSkin()
        {
            Use(new CoreSkin());
            SettingsWindow.UseTheme(RitualControlMod.Instance);
        }

        public override Color TextBright => Theme.TextBright;
        public override Color TextDim => Theme.TextDim;
        public override Color TextFaint => Theme.TextFaint;
        public override Color TextYellow => Theme.TextYellow;
        public override Color Green => Theme.HighlightGreen;
        public override Color Gray => Theme.HighlightGray;
        public override Color Warning => Theme.HighlightYellow;
        public override float Now => ThemeMotion.Now;
        public override bool Animates => ThemeMotion.On;

        public override Texture2D? Icon(string name)
        {
            if (!icons.TryGetValue(name, out Texture2D? icon))
            {
                icon = CoreWidgets.Icon(name);
                icons[name] = icon;
            }
            return icon;
        }

        public override bool Run(string part, Action draw)
        {
            try
            {
                return Failsafe.Run(part, draw);
            }
            finally
            {
                Theme.CloseScrolls();
                Theme.Reset();
            }
        }

        public override bool Failed(string part) => Failsafe.Failed(part);

        public override void Later(Action action) => Failsafe.Later(action);

        public override void Reset() => Theme.Reset();

        public override void WindowBackground(Rect rect) => Rounded.WindowBackground(rect, Corners.TopRight);

        public override Rect TitleBar(Rect bar, Texture2D? icon, string name, float age, Action close)
        {
            if (close != this.close)
            {
                this.close = close;
                closeLater = () => Failsafe.Later(close);
            }
            return CoreWidgets.TitleBar(bar, icon, name, age, closeLater, RitualControlMod.Instance);
        }

        public override void SummaryStrip(Rect room, List<Stat> stats)
        {
            summary.Clear();
            for (int i = 0; i < stats.Count; i++)
            {
                Stat stat = stats[i];
                summary.Add(new SummaryStat(Icon(stat.icon), stat.count, stat.color, stat.title, stat.tip));
            }
            CoreWidgets.SummaryStrip(room, summary);
        }

        public override Rect Panel(Rect rect, string title, Texture2D? icon) => CoreWidgets.Panel(rect, title, icon);

        public override void Empty(Rect rect, string text) => CoreWidgets.Empty(rect, text);

        public override Rect BeginScroll(Rect outRect, ref Vector2 scroll, float height) => Theme.BeginScroll(outRect, ref scroll, height);

        public override void EndScroll() => Theme.EndScroll();

        public override void CloseScrolls() => Theme.CloseScrolls();

        public override float GroupRow(Rect rect, bool folded) => CoreWidgets.GroupRow(rect, folded);

        public override float ListRow(Rect rect, bool selected, bool odd, Color accent) => CoreWidgets.ListRow(rect, selected, odd, accent);

        public override void DrawIcon(Rect rect, Texture? icon, Color color) => CoreWidgets.DrawIcon(rect, icon, color);

        public override void Label(Rect rect, string text, TextAnchor anchor, Color color) => Theme.Label(rect, text, anchor, color);

        public override void LabelTruncated(Rect rect, string text, TextAnchor anchor, Color color) => Theme.LabelTruncated(rect, text, anchor, color);

        public override void Switch(Rect rect, bool on, Color accent, bool enabled) => CoreWidgets.Switch(rect, on, accent, enabled);

        public override void Tip(Rect rect, string title, string? body = null) => CoreWidgets.Tip(rect, title, body);

        public override void Wrapped(ref float y, float x, float width, string text, Color color) => CoreWidgets.Wrapped(ref y, x, width, text, color);

        public override void Section(ref float y, float x, float width, string title) => CoreWidgets.Section(ref y, x, width, title);

        public override bool Button(Rect rect, string label, Texture2D? icon, Color accent, bool enabled = true, string? tip = null, string? tipTitle = null, bool on = false)
        {
            return CoreWidgets.Button(rect, label, icon, accent, enabled, tip, GameFont.Small, tipTitle, on);
        }

        public override float ButtonWidth(string label, bool icon) => CoreWidgets.ButtonWidth(label, icon);

        public override float Slider(Rect rect, int id, float value, float lo, float hi, float step, Color accent) => CoreWidgets.Slider(rect, id, value, lo, hi, step, accent);

        public override bool? Tick(Rect box, bool value, string tipTitle, string tip)
        {
            return CoreWidgets.Tick(box, tipTitle, value, Theme.HighlightGreen, true, false, false, -1f, tipTitle, tip);
        }

        public override void StopSearchOnClickAway() => SearchField.StopOnClickAway();

        public override bool Search(Rect rect, ref string text, string control, string hint, string? found) => SearchField.Draw(rect, ref text, control, hint, found);

        public override float MenuButtonWidth(string label) => CoreWidgets.ButtonWidth(label, true);

        public override void MenuButton(Rect rect, Rect screen, string label, bool active, string tipTitle, string tip, Func<List<MenuSection>> read, Func<bool> belongs)
        {
            bool open = Find.WindowStack.IsOpen<ChoiceMenu>();
            if (!CoreWidgets.Button(rect, label, CoreWidgets.FilterTex, Theme.HighlightGreen, true, tip, GameFont.Small, tipTitle, active || open)) return;
            if (open)
            {
                Failsafe.Later(() => Find.WindowStack.TryRemove(typeof(ChoiceMenu)));
            }
            else if (Time.realtimeSinceStartup - ChoiceMenu.closedAt > 0.2f)
            {
                Failsafe.Later(() => Find.WindowStack.Add(new ChoiceMenu(tipTitle, CoreWidgets.FilterTex, () => Sections(read()), screen, belongs)));
            }
        }

        private List<ChoiceSection> Sections(List<MenuSection> read)
        {
            List<ChoiceSection> sections = new List<ChoiceSection>(read.Count);
            for (int s = 0; s < read.Count; s++)
            {
                ChoiceSection section = new ChoiceSection { title = read[s].title };
                List<MenuItem> items = read[s].items;
                for (int i = 0; i < items.Count; i++)
                {
                    MenuItem item = items[i];
                    section.items.Add(new ChoiceItem
                    {
                        label = item.label,
                        tip = item.tip,
                        icon = Icon(item.icon),
                        accent = Theme.HighlightGreen,
                        on = item.on,
                        tick = item.tick,
                        action = item.action
                    });
                }
                sections.Add(section);
            }
            return sections;
        }

        public override float SortButtonWidth(string label) => SortMenu.ButtonWidth(label);

        public override void SortButton(Rect rect, Rect screen, string label, bool descending, string tip, SortList list, Func<bool> belongs)
        {
            if (list != sortList)
            {
                sortList = list;
                choices = Convert(list);
                readChoices = ReadChoices;
            }
            SortMenu.Button(rect, screen, label, descending, tip, readChoices!, belongs);
        }

        private SortChoices ReadChoices()
        {
            SortChoices read = choices!;
            read.sortBy = SortList.SortBy;
            read.descending = SortList.Descending;
            return read;
        }

        private SortChoices Convert(SortList list)
        {
            SortChoices converted = new SortChoices
            {
                title = list.title,
                sortBy = SortList.SortBy,
                descending = SortList.Descending,
                pickSort = key =>
                {
                    if (key is ListSort sort) list.pick(sort);
                },
                setDescending = list.setDescending
            };
            for (int i = 0; i < list.sorts.Count; i++)
            {
                SortItem item = list.sorts[i];
                converted.sorts.Add(new SortOption(item.key, item.label, Icon(item.icon), Theme.HighlightGreen, item.tip));
            }
            return converted;
        }

        public override void DrawSettings(Rect rect)
        {
            CoreSettingsPage.Draw(rect);
            SettingsCards.ThemeButton(rect, RitualControlMod.Instance!.SettingsCategory());
        }
    }
}
