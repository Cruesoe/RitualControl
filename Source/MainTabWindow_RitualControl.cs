using System;
using System.Collections.Generic;
using RimWorld;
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
        private const float ToolHeight = 28f;
        private const float MinSearchWidth = 100f;
        private const string SearchControl = "RitualControl_Search";
        private const int HeldUpRank = 0;
        private const int OnRank = 1;
        private const int OffRank = 2;
        private const int LockedRank = 3;

        private readonly Action draw;
        private readonly Action close;
        private readonly Func<bool> belongs;
        private readonly Func<List<MenuSection>> readFilter;
        private readonly Comparison<RitualEntry> compare;
        private readonly RitualEditor editor = new RitualEditor();
        private readonly List<Stat> stats = new List<Stat>();
        // Window lifetime: second line of each row, status ranks and the groups and rows shown, rebuilt when anything shown changes
        private readonly Dictionary<RitualEntry, string> lines = new Dictionary<RitualEntry, string>();
        private readonly Dictionary<RitualEntry, bool> lineBad = new Dictionary<RitualEntry, bool>();
        private readonly Dictionary<RitualEntry, int> ranks = new Dictionary<RitualEntry, int>();
        private readonly Dictionary<RitualEntry, int> lastStarts = new Dictionary<RitualEntry, int>();
        private readonly List<RitualGroup> shownGroups = new List<RitualGroup>();
        private readonly Dictionary<RitualGroup, List<RitualEntry>> shownRows = new Dictionary<RitualGroup, List<RitualEntry>>();
        private SortList? sortList;
        private string search = "";
        private string found = "";
        private string filterLabel = "";
        private string sortLabel = "";
        private string sortTip = "";
        private int listVersion;
        private int shownList = -1;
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
            close = () => Find.MainTabsRoot.EscapeCurrentTab();
            belongs = () => Find.WindowStack.IsOpen(this);
            readFilter = FilterMenu;
            compare = Compare;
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

        private static Skin S => Skin.Current;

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
            sortList ??= MakeSortList();
            Game?.catalog.Refresh();
            Game?.CheckSpots();
            shownVersion = -1;
            shownCatalog = -1;
            shownList = -1;
            base.PreOpen();
        }

        public override void PostOpen()
        {
            base.PostOpen();
            openedAt = S.Now;
        }

        public override void PostClose()
        {
            base.PostClose();
            lines.Clear();
            lineBad.Clear();
            ranks.Clear();
            lastStarts.Clear();
            shownGroups.Clear();
            shownRows.Clear();
            search = "";
            editor.Clear();
        }

        public override void DoWindowContents(Rect inRect)
        {
            inner = inRect;
            if (S.Failed(Part)) Skin.FallBack(null);
            Exception? cause = null;
            bool drawn;
            try
            {
                drawn = S.Run(Part, draw);
            }
            catch (Exception ex) when (Skin.Themed)
            {
                cause = ex;
                drawn = false;
            }
            if (!drawn)
            {
                Skin.FallBack(cause);
                shownVersion = -1;
            }
        }

        private float Age => S.Animates ? S.Now - openedAt : float.MaxValue;

        private void DrawContents()
        {
            Skin s = S;
            s.StopSearchOnClickAway();
            s.WindowBackground(inner);
            RitualControlGame? game = Game;
            if (game == null) return;
            Relabel(game);
            Rect rect = inner.ContractedBy(Pad);
            Rect titleBar = new Rect(rect.x, rect.y, rect.width, TitleHeight);
            Rect room = s.TitleBar(titleBar, Texts.TitleTex, def.LabelCap, Age, close);
            s.SummaryStrip(new Rect(room.x + 16f, Mathf.Round(titleBar.center.y - 14f), room.width - 16f, 28f), stats);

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
            if (shownVersion == RitualControlGame.Version && shownCatalog == catalog.Version && shownList == listVersion) return;
            shownVersion = RitualControlGame.Version;
            shownCatalog = catalog.Version;
            shownList = listVersion;
            lines.Clear();
            lineBad.Clear();
            ranks.Clear();
            lastStarts.Clear();
            int on = 0;
            int bad = 0;
            for (int g = 0; g < catalog.groups.Count; g++)
            {
                RitualGroup group = catalog.groups[g];
                for (int i = 0; i < group.entries.Count; i++)
                {
                    RitualEntry entry = group.entries[i];
                    string line;
                    bool isBad = false;
                    int rank;
                    int lastStart = -1;
                    if (entry.locked != null)
                    {
                        line = Texts.locked;
                        rank = LockedRank;
                    }
                    else if (!game.TryGetConfig(entry, out RitualConfig config) || !config.enabled)
                    {
                        RitualObligationTrigger_Date? date = entry.Date;
                        line = date == null ? Texts.off : (string)"RitualControl_OffDate".Translate(date.DateString);
                        rank = OffRank;
                        if (config != null) lastStart = config.lastStartTick;
                    }
                    else
                    {
                        on++;
                        isBad = config.statusBad;
                        if (isBad) bad++;
                        line = config.status.NullOrEmpty() ? ScheduleText.Summary(config, entry.Date) : config.status;
                        rank = isBad ? HeldUpRank : OnRank;
                        lastStart = config.lastStartTick;
                    }
                    lines[entry] = line;
                    lineBad[entry] = isBad;
                    ranks[entry] = rank;
                    lastStarts[entry] = lastStart;
                }
            }
            if (selectedId != -1 && catalog.Find(selectedId) == null) selectedId = -1;
            if (selectedId == -1 && catalog.all.Count > 0) selectedId = catalog.all[0].id;
            stats.Clear();
            stats.Add(new Stat("check-circle", on, S.Green, Texts.onTitle, Texts.onTip));
            stats.Add(new Stat("warning", bad, S.Warning, Texts.problemTitle, Texts.problemTip));
            Reshow(catalog);
        }

        private void Reshow(RitualCatalog catalog)
        {
            RitualControlSettings settings = RitualControlMod.Settings;
            string text = search.Trim();
            shownGroups.Clear();
            shownRows.Clear();
            int count = 0;
            listHeight = 0f;
            for (int g = 0; g < catalog.groups.Count; g++)
            {
                RitualGroup group = catalog.groups[g];
                List<RitualEntry>? rows = null;
                for (int i = 0; i < group.entries.Count; i++)
                {
                    RitualEntry entry = group.entries[i];
                    if (!Shows(entry, settings, text)) continue;
                    rows ??= new List<RitualEntry>();
                    rows.Add(entry);
                }
                if (rows == null) continue;
                rows.Sort(compare);
                shownGroups.Add(group);
                shownRows[group] = rows;
                count += rows.Count;
                listHeight += GroupHeight + RowGap;
                if (!group.folded) listHeight += rows.Count * (RowHeight + RowGap);
            }
            if (count > 0 && !IsShown(selectedId)) selectedId = shownRows[shownGroups[0]][0].id;
            found = "RitualControl_SearchFound".Translate(count);
            filterLabel = settings.listFilter switch
            {
                ListFilter.Automatic => Texts.onTitle,
                ListFilter.HeldUp => Texts.problemTitle,
                ListFilter.Off => Texts.off,
                _ => Texts.filterAll
            };
            sortLabel = SortLabel(settings.listSort);
            sortTip = "RitualControl_SortTip".Translate(sortLabel.UncapitalizeFirst(), settings.listDescending ? Texts.descending : Texts.ascending);
        }

        private bool IsShown(int id)
        {
            for (int g = 0; g < shownGroups.Count; g++)
            {
                List<RitualEntry> rows = shownRows[shownGroups[g]];
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].id == id) return true;
                }
            }
            return false;
        }

        private bool Shows(RitualEntry entry, RitualControlSettings settings, string text)
        {
            int rank = ranks[entry];
            if (rank == LockedRank && settings.hideLocked) return false;
            bool shown = settings.listFilter switch
            {
                ListFilter.Automatic => rank == OnRank || rank == HeldUpRank,
                ListFilter.HeldUp => rank == HeldUpRank,
                ListFilter.Off => rank == OffRank || rank == LockedRank,
                _ => true
            };
            if (!shown || text.Length == 0) return shown;
            return entry.label.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0 || entry.type.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        // Rituals that can't start automatically always come last; ties go by name
        private int Compare(RitualEntry a, RitualEntry b)
        {
            int result = (a.locked != null).CompareTo(b.locked != null);
            if (result != 0) return result;
            RitualControlSettings settings = RitualControlMod.Settings;
            result = settings.listSort switch
            {
                ListSort.Status => ranks[a].CompareTo(ranks[b]),
                ListSort.LastStarted => lastStarts[a].CompareTo(lastStarts[b]),
                ListSort.Kind => string.Compare(KindOf(a), KindOf(b), StringComparison.CurrentCultureIgnoreCase),
                _ => string.Compare(a.label, b.label, StringComparison.CurrentCultureIgnoreCase)
            };
            if (settings.listDescending) result = -result;
            return result != 0 ? result : string.Compare(a.label, b.label, StringComparison.CurrentCultureIgnoreCase);
        }

        // An entry's type is empty when its kind is its name
        private static string KindOf(RitualEntry entry) => entry.type.Length > 0 ? entry.type : entry.label;

        private static string SortLabel(ListSort sort) => sort switch
        {
            ListSort.Status => Texts.sortStatus,
            ListSort.LastStarted => Texts.sortLastStarted,
            ListSort.Kind => Texts.sortKind,
            _ => Texts.sortName
        };

        private SortList MakeSortList()
        {
            SortList list = new SortList(Texts.sortTitle, SetSort, SetDescending);
            list.sorts.Add(new SortItem(ListSort.Name, Texts.sortName, Texts.sortNameTip, "text-aa"));
            list.sorts.Add(new SortItem(ListSort.Status, Texts.sortStatus, Texts.sortStatusTip, "warning"));
            list.sorts.Add(new SortItem(ListSort.LastStarted, Texts.sortLastStarted, Texts.sortLastStartedTip, "calendar"));
            list.sorts.Add(new SortItem(ListSort.Kind, Texts.sortKind, Texts.sortKindTip, "tag"));
            return list;
        }

        private List<MenuSection> FilterMenu()
        {
            ListFilter filter = RitualControlMod.Settings.listFilter;
            MenuSection status = new MenuSection(Texts.filterTitle);
            status.items.Add(new MenuItem(Texts.filterAll, Texts.filterAllTip, "list", filter == ListFilter.All, false, () => SetFilter(ListFilter.All)));
            status.items.Add(new MenuItem(Texts.onTitle, Texts.onTip, "check-circle", filter == ListFilter.Automatic, false, () => SetFilter(ListFilter.Automatic)));
            status.items.Add(new MenuItem(Texts.problemTitle, Texts.problemTip, "warning", filter == ListFilter.HeldUp, false, () => SetFilter(ListFilter.HeldUp)));
            status.items.Add(new MenuItem(Texts.off, Texts.filterOffTip, "x-circle", filter == ListFilter.Off, false, () => SetFilter(ListFilter.Off)));
            MenuSection locked = new MenuSection(null);
            locked.items.Add(new MenuItem(Texts.hideLocked, Texts.hideLockedTip, "lock", RitualControlMod.Settings.hideLocked, true, ToggleHideLocked));
            return new List<MenuSection> { status, locked };
        }

        private void SetFilter(ListFilter filter)
        {
            RitualControlMod.Settings.listFilter = filter;
            ListChanged();
        }

        private void ToggleHideLocked()
        {
            RitualControlMod.Settings.hideLocked = !RitualControlMod.Settings.hideLocked;
            ListChanged();
        }

        // Last started reads most recent first by default; the others A to Z or most urgent first
        private void SetSort(ListSort sort)
        {
            RitualControlMod.Settings.listSort = sort;
            RitualControlMod.Settings.listDescending = sort == ListSort.LastStarted;
            ListChanged();
        }

        private void SetDescending(bool value)
        {
            RitualControlMod.Settings.listDescending = value;
            ListChanged();
        }

        private void ListChanged()
        {
            RitualControlMod.Instance?.WriteSettings();
            listVersion++;
        }

        private void DrawList(Rect rect, RitualControlGame game)
        {
            Skin s = S;
            Rect panel = s.Panel(rect, Texts.listTitle, Texts.ListTex);
            RitualCatalog catalog = game.catalog;
            if (catalog.groups.Count == 0)
            {
                s.Empty(panel, Texts.nothingSelected);
                return;
            }
            Rect tools = new Rect(panel.x + Pad, panel.y + Pad, panel.width - Pad * 2f, ToolHeight);
            DrawTools(tools);
            Rect listRect = new Rect(panel.x, tools.yMax + Pad, panel.width, panel.yMax - tools.yMax - Pad);
            if (shownGroups.Count == 0)
            {
                s.Empty(listRect, Texts.noMatch);
                return;
            }
            Rect view = s.BeginScroll(listRect, ref listScroll, listHeight);
            try
            {
                float y = view.y;
                float width = view.width;
                bool odd = false;
                for (int g = 0; g < shownGroups.Count; g++)
                {
                    RitualGroup group = shownGroups[g];
                    List<RitualEntry> rows = shownRows[group];
                    Rect head = new Rect(view.x, y, width, GroupHeight);
                    float hover = s.GroupRow(head, group.folded);
                    Rect iconRect = new Rect(head.x + 24f, head.y + 4f, GroupHeight - 8f, GroupHeight - 8f);
                    s.DrawIcon(iconRect, group.ideo?.Icon ?? group.icon, group.ideo?.Color ?? group.color);
                    s.LabelTruncated(new Rect(iconRect.xMax + 6f, head.y, head.width - iconRect.xMax - 12f + head.x, head.height), group.ideo?.name ?? group.name, TextAnchor.MiddleLeft, Color.Lerp(s.TextDim, s.TextBright, hover));
                    if (Widgets.ButtonInvisible(head))
                    {
                        RitualGroup clicked = group;
                        s.Later(() => catalog.SetFolded(clicked, !clicked.folded));
                    }
                    y = head.yMax + RowGap;
                    if (group.folded) continue;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        Row(new Rect(view.x, y, width, RowHeight), rows[i], odd, game);
                        odd = !odd;
                        y += RowHeight + RowGap;
                    }
                }
            }
            finally
            {
                s.EndScroll();
            }
        }

        private void DrawTools(Rect rect)
        {
            Skin s = S;
            RitualControlSettings settings = RitualControlMod.Settings;
            float sortWidth = s.SortButtonWidth(sortLabel);
            Rect sort = new Rect(rect.xMax - sortWidth, rect.y, sortWidth, rect.height);
            s.SortButton(sort, ScreenRect(sort), sortLabel, settings.listDescending, sortTip, sortList!, belongs);

            float filterWidth = s.MenuButtonWidth(filterLabel);
            Rect filter = new Rect(sort.x - 4f - filterWidth, rect.y, filterWidth, rect.height);
            bool filtered = settings.listFilter != ListFilter.All || settings.hideLocked;
            s.MenuButton(filter, ScreenRect(filter), filterLabel, filtered, Texts.filterTitle, Texts.filterTip, readFilter, belongs);

            Rect searchRect = new Rect(rect.x, rect.y, Mathf.Max(MinSearchWidth, filter.x - 4f - rect.x), rect.height);
            if (s.Search(searchRect, ref search, SearchControl, Texts.searchHint, found))
            {
                listScroll = Vector2.zero;
                listVersion++;
            }
            s.Tip(searchRect, Texts.searchTitle, Texts.searchTip);
        }

        private Rect ScreenRect(Rect rect) => new Rect(windowRect.position + rect.position, rect.size);

        private void Row(Rect rect, RitualEntry entry, bool odd, RitualControlGame game)
        {
            Skin s = S;
            bool selected = entry.id == selectedId;
            float hover = s.ListRow(rect, selected, odd, s.Green);
            bool on = entry.locked == null && game.TryGetConfig(entry, out RitualConfig existing) && existing.enabled;
            Rect iconRect = new Rect(rect.x + 8f, rect.y + (rect.height - 28f) / 2f, 28f, 28f);
            s.DrawIcon(iconRect, entry.Icon, entry.locked == null ? entry.Color : s.TextFaint);

            Rect switchRect = new Rect(rect.xMax - SwitchWidth - 10f, rect.y + (rect.height - SwitchHeight) / 2f, SwitchWidth, SwitchHeight);
            float textX = iconRect.xMax + 8f;
            float textWidth = switchRect.x - 8f - textX;
            Color nameColor = entry.locked != null ? s.TextFaint : selected ? Color.white : Color.Lerp(s.TextBright, Color.white, hover);
            s.LabelTruncated(new Rect(textX, rect.y + 4f, textWidth, 22f), entry.label, TextAnchor.MiddleLeft, nameColor);
            lines.TryGetValue(entry, out string? line);
            lineBad.TryGetValue(entry, out bool bad);
            Color lineColor = bad ? s.TextYellow : on ? s.TextDim : s.TextFaint;
            s.LabelTruncated(new Rect(textX, rect.y + 24f, textWidth, 22f), line ?? "", TextAnchor.MiddleLeft, lineColor);

            s.Switch(switchRect, on, s.Green, entry.locked == null);
            if (entry.locked != null)
            {
                s.Tip(switchRect, Texts.switchLockedTip, entry.locked);
            }
            else
            {
                s.Tip(switchRect, Texts.switchTip);
                if (Widgets.ButtonInvisible(switchRect))
                {
                    RitualEntry clicked = entry;
                    s.Later(() => Toggle(clicked, game));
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
                SetEnabled(entry, config, !config.enabled);
                return;
            }
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(entry.psychic != null ? Texts.cautionPsychicConfirm : Texts.cautionConfirm, () => SetEnabled(entry, config, true), destructive: true));
        }

        private static void SetEnabled(RitualEntry entry, RitualConfig config, bool value)
        {
            config.enabled = value;
            config.spotProblem = null;
            config.ForgetHeld();
            config.ClearStatus();
            config.CheckSpots(entry);
        }
    }
}
