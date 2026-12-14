using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RitualControl
{
    // The vanilla look; the UI Rethemed add-on replaces Current with its own skin when Core is active
    [StaticConstructorOnStartup]
    public class Skin
    {
        // Session lifetime: loaded on first draw
        private static Texture2D? sortingTex;
        private static Texture2D? sortingDescendingTex;
        private static readonly Skin Vanilla = new Skin();
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.4f);
        private const float HeadHeight = 30f;
        private const float ScrollBar = 16f;

        public static Skin Current { get; private set; } = Vanilla;

        // Run lifetime: clicks queued while drawing, run once the draw ends
        private readonly List<Action> later = new List<Action>();
        // Session lifetime: truncated labels keyed by their full text
        private readonly Dictionary<string, string> truncated = new Dictionary<string, string>();
        private int openScrolls;

        public static bool Themed => Current != Vanilla;

        public static void Use(Skin skin) => Current = skin;

        public static void FallBack(Exception? cause)
        {
            if (Current == Vanilla) return;
            Current = Vanilla;
            Log.Warning("[Ritual Control] UI Rethemed look failed; using the vanilla look for this session." + (cause == null ? "" : " " + cause));
        }

        public virtual Color TextBright => Color.white;
        public virtual Color TextDim => Color.gray;
        public virtual Color TextFaint => Faint;
        public virtual Color TextYellow => Yellow;
        public virtual Color Green => Color.white;
        public virtual Color Gray => Color.white;
        public virtual Color Warning => Yellow;
        public virtual float Now => Time.realtimeSinceStartup;
        public virtual bool Animates => false;

        public virtual Texture2D? Icon(string name) => null;

        // False when the draw failed and the window should fall back
        public virtual bool Run(string part, Action draw)
        {
            try
            {
                draw();
            }
            finally
            {
                CloseScrolls();
                Reset();
            }
            RunLater();
            return true;
        }

        public virtual bool Failed(string part) => false;

        public virtual void Later(Action action)
        {
            later.Add(action);
        }

        protected void RunLater()
        {
            for (int i = 0; i < later.Count; i++) later[i]();
            later.Clear();
        }

        public virtual void Reset()
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = Color.white;
        }

        public virtual void WindowBackground(Rect rect) => Widgets.DrawWindowBackground(rect);

        // Returns the room left on the title bar
        public virtual Rect TitleBar(Rect bar, Texture2D? icon, string name, float age, Action close)
        {
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            float width = Text.CalcSize(name).x;
            Widgets.Label(new Rect(bar.x + 4f, bar.y, width + 4f, bar.height), name);
            Reset();
            Rect closeRect = new Rect(bar.xMax - 22f, bar.y + (bar.height - 18f) / 2f, 18f, 18f);
            if (Widgets.ButtonImage(closeRect, TexButton.CloseXSmall)) Later(close);
            float x = bar.x + width + 12f;
            return new Rect(x, bar.y, closeRect.x - 8f - x, bar.height);
        }

        public virtual void SummaryStrip(Rect room, List<Stat> stats)
        {
            float x = room.x;
            Text.Anchor = TextAnchor.MiddleLeft;
            for (int i = 0; i < stats.Count; i++)
            {
                Stat stat = stats[i];
                float width = Text.CalcSize(stat.text).x;
                if (x + width > room.xMax) break;
                Rect rect = new Rect(x, room.y, width, room.height);
                GUI.color = stat.count > 0 ? stat.color : TextDim;
                Widgets.Label(rect, stat.text);
                Tip(rect, stat.title, stat.tip);
                x += width + 16f;
            }
            Reset();
        }

        // Returns the inner rect below the panel's heading
        public virtual Rect Panel(Rect rect, string title, Texture2D? icon)
        {
            Widgets.DrawMenuSection(rect);
            Rect head = new Rect(rect.x + 8f, rect.y, rect.width - 16f, HeadHeight);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(head, Truncate(title, head.width));
            Reset();
            Widgets.DrawLineHorizontal(rect.x + 4f, head.yMax, rect.width - 8f);
            return new Rect(rect.x + 1f, head.yMax + 2f, rect.width - 2f, rect.yMax - head.yMax - 3f);
        }

        public virtual void Empty(Rect rect, string text)
        {
            GUI.color = TextDim;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect.ContractedBy(12f), text);
            Reset();
        }

        public virtual Rect BeginScroll(Rect outRect, ref Vector2 scroll, float height)
        {
            Rect view = new Rect(0f, 0f, outRect.width - ScrollBar, Mathf.Max(height, outRect.height));
            Widgets.BeginScrollView(outRect, ref scroll, view);
            openScrolls++;
            return view;
        }

        public virtual void EndScroll()
        {
            if (openScrolls == 0) return;
            openScrolls--;
            Widgets.EndScrollView();
        }

        public virtual void CloseScrolls()
        {
            while (openScrolls > 0) EndScroll();
        }

        // Returns how hovered the row is, 0 to 1
        public virtual float GroupRow(Rect rect, bool folded)
        {
            bool over = Mouse.IsOver(rect);
            if (over) Widgets.DrawHighlight(rect);
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + (rect.height - 16f) / 2f, 16f, 16f), folded ? TexButton.Reveal : TexButton.Collapse);
            return over ? 1f : 0f;
        }

        public virtual float ListRow(Rect rect, bool selected, bool odd, Color accent)
        {
            if (odd) Widgets.DrawLightHighlight(rect);
            if (selected) Widgets.DrawHighlightSelected(rect);
            bool over = Mouse.IsOver(rect);
            if (over) Widgets.DrawHighlight(rect);
            return over ? 1f : 0f;
        }

        public virtual void DrawIcon(Rect rect, Texture? icon, Color color)
        {
            if (icon == null) return;
            GUI.color = color;
            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        public virtual void Label(Rect rect, string text, TextAnchor anchor, Color color)
        {
            GUI.color = color;
            Text.Anchor = anchor;
            Widgets.Label(rect, text);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        public virtual void LabelTruncated(Rect rect, string text, TextAnchor anchor, Color color)
        {
            Label(rect, Truncate(text, rect.width), anchor, color);
        }

        protected string Truncate(string text, float width) => text.Truncate(width, truncated);

        public virtual void Switch(Rect rect, bool on, Color accent, bool enabled)
        {
            Widgets.CheckboxDraw(rect.xMax - 24f, rect.y + (rect.height - 24f) / 2f, on, !enabled);
        }

        public virtual void Tip(Rect rect, string title, string? body = null)
        {
            if (!Mouse.IsOver(rect)) return;
            TooltipHandler.TipRegion(rect, body ?? title);
        }

        public virtual void Wrapped(ref float y, float x, float width, string text, Color color)
        {
            if (text.NullOrEmpty()) return;
            float height = Text.CalcHeight(text, width);
            Label(new Rect(x, y, width, height), text, TextAnchor.UpperLeft, color);
            y += height;
        }

        public virtual void Section(ref float y, float x, float width, string title)
        {
            y += 4f;
            Label(new Rect(x, y, width, 24f), title, TextAnchor.MiddleLeft, TextBright);
            y += 24f;
            GUI.color = Widgets.SeparatorLineColor;
            Widgets.DrawLineHorizontal(x, y, width);
            GUI.color = Color.white;
            y += 4f;
        }

        public virtual bool Button(Rect rect, string label, Texture2D? icon, Color accent, bool enabled = true, string? tip = null, string? tipTitle = null, bool on = false)
        {
            bool clicked = Widgets.ButtonText(rect, label, true, true, enabled);
            if (on) Widgets.DrawHighlightSelected(rect);
            if (tip != null) Tip(rect, tipTitle ?? label, tip);
            return clicked && enabled;
        }

        public virtual float ButtonWidth(string label, bool icon) => Text.CalcSize(label).x + 16f;

        public virtual float Slider(Rect rect, int id, float value, float lo, float hi, float step, Color accent)
        {
            return Widgets.HorizontalSlider(rect, value, lo, hi, true, null, null, null, step);
        }

        // Null when the box wasn't clicked
        public virtual bool? Tick(Rect box, bool value, string tipTitle, string tip)
        {
            bool now = value;
            Widgets.Checkbox(box.x, box.y, ref now, box.width);
            return now == value ? null : now;
        }

        public virtual void StopSearchOnClickAway()
        {
        }

        // True when the text changed; a click outside or Escape lets go of the keyboard
        public virtual bool Search(Rect rect, ref string text, string control, string hint, string? found)
        {
            Event e = Event.current;
            if (GUI.GetNameOfFocusedControl() == control)
            {
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
                {
                    UI.UnfocusCurrentControl();
                    e.Use();
                }
                else if (e.type == EventType.MouseDown && !rect.Contains(e.mousePosition))
                {
                    UI.UnfocusCurrentControl();
                }
            }
            GUI.SetNextControlName(control);
            string next = Widgets.TextField(rect, text);
            if (next.Length == 0 && GUI.GetNameOfFocusedControl() != control) LabelTruncated(rect.ContractedBy(6f, 0f), hint, TextAnchor.MiddleLeft, TextFaint);
            if (next == text) return false;
            text = next;
            return true;
        }

        public virtual float MenuButtonWidth(string label) => Text.CalcSize(label).x + 40f;

        public virtual void MenuButton(Rect rect, Rect screen, string label, bool active, string tipTitle, string tip, Func<List<MenuSection>> read, Func<bool> belongs)
        {
            if (Widgets.ButtonText(rect, label))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                List<MenuSection> sections = read();
                for (int s = 0; s < sections.Count; s++)
                {
                    List<MenuItem> items = sections[s].items;
                    for (int i = 0; i < items.Count; i++)
                    {
                        MenuItem item = items[i];
                        options.Add(new FloatMenuOption(item.label, item.action, item.on ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex, Color.white));
                    }
                }
                Find.WindowStack.Add(new FloatMenu(options, tipTitle));
            }
            if (active) Widgets.DrawHighlightSelected(rect);
            Tip(rect, tipTitle, tip);
        }

        public virtual float SortButtonWidth(string label) => Text.CalcSize(label).x + 40f;

        public virtual void SortButton(Rect rect, Rect screen, string label, bool descending, string tip, SortList list, Func<bool> belongs)
        {
            if (Widgets.ButtonText(new Rect(rect.x, rect.y, rect.width - 26f, rect.height), label))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                for (int i = 0; i < list.sorts.Count; i++)
                {
                    ListSort key = list.sorts[i].key;
                    options.Add(new FloatMenuOption(list.sorts[i].label, () => list.pick(key)));
                }
                Find.WindowStack.Add(new FloatMenu(options, list.title));
            }
            Rect direction = new Rect(rect.xMax - 24f, rect.y + (rect.height - 24f) / 2f, 24f, 24f);
            Texture2D arrow = descending
                ? sortingDescendingTex ??= ContentFinder<Texture2D>.Get("UI/Icons/SortingDescending")
                : sortingTex ??= ContentFinder<Texture2D>.Get("UI/Icons/Sorting");
            if (Widgets.ButtonImage(direction, arrow)) list.setDescending(!descending);
            Tip(rect, list.title, tip);
        }

        public virtual void DrawSettings(Rect rect) => SettingsPage.Draw(rect);
    }
}
