using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RitualControl
{
    public class RitualEditor
    {
        private const float LineHeight = 24f;
        private const float SliderRowHeight = 46f;
        private const float TickRowHeight = 28f;
        private const float ButtonHeight = 28f;
        private const float SectionGap = 10f;
        private const float FooterHeight = 40f;
        private const int SliderIds = 734100;

        // Set by a control that changed a value this frame
        private static bool edited;

        private static Skin S => Skin.Current;
        private Vector2 scroll;
        private float contentHeight;
        // Rebuilt when the selection or anything it shows changes
        private RitualEntry? shownEntry;
        private int shownVersion = -1;
        private string heading = "";
        private string note = "";
        private string pinnedLabel = "";
        private string invokerLabel = "";
        private string targetLabel = "";
        private string status = "";

        public void Clear()
        {
            shownEntry = null;
            shownVersion = -1;
        }

        public void Draw(Rect rect, RitualEntry? entry, RitualConfig? config)
        {
            if (entry == null || config == null)
            {
                Rect empty = S.Panel(rect, Texts.listTitle, Texts.ListTex);
                S.Empty(empty, Texts.nothingSelected);
                return;
            }
            Relabel(entry, config);
            Rect panel = S.Panel(rect, entry.label, entry.Icon);
            Rect footer = new Rect(panel.x, panel.yMax - FooterHeight, panel.width, FooterHeight);
            Rect body = new Rect(panel.x, panel.y, panel.width, footer.y - panel.y - 4f);
            Rect view = S.BeginScroll(body, ref scroll, contentHeight);
            try
            {
                float y = view.y + 4f;
                float x = view.x + 8f;
                float width = view.width - 16f;
                if (!heading.NullOrEmpty()) Line(ref y, x, width, heading, S.TextDim);
                S.Wrapped(ref y, x, width, note, S.TextDim);
                y += 4f;
                if (entry.locked != null)
                {
                    Banner(ref y, x, width, Texts.LockTex, entry.locked, S.TextFaint);
                }
                else
                {
                    if (entry.caution) Banner(ref y, x, width, Texts.ProblemTex, entry.psychic != null ? Texts.cautionPsychicNote : Texts.cautionNote, S.TextYellow);
                    if (config.enabled && !status.NullOrEmpty()) Banner(ref y, x, width, config.statusBad ? Texts.ProblemTex : Texts.OnTex, status, config.statusBad ? S.TextYellow : S.TextDim);
                    Schedule(ref y, x, width, entry, config);
                    Conditions(ref y, x, width, config);
                    if (entry.psychic != null) PsychicPeople(ref y, x, width, entry.psychic, config);
                    else People(ref y, x, width, config);
                    Spot(ref y, x, width, entry, config);
                    if (edited)
                    {
                        edited = false;
                        Changed(config);
                    }
                }
                contentHeight = y - view.y + 8f;
            }
            finally
            {
                S.EndScroll();
            }
            Footer(footer, entry, config);
        }

        private void Relabel(RitualEntry entry, RitualConfig config)
        {
            if (entry == shownEntry && shownVersion == RitualControlGame.Version) return;
            if (entry != shownEntry) scroll = Vector2.zero;
            shownEntry = entry;
            shownVersion = RitualControlGame.Version;
            if (entry.psychic != null)
            {
                heading = Texts.psychicHeading;
                note = Texts.psychicNote + "\n\n" + entry.psychic.TimeAndOfferingLabel();
                invokerLabel = config.invoker != null ? (string)"RitualControl_InvokerChosen".Translate(config.invoker.Named("PAWN")) : Texts.invokerAny;
                targetLabel = config.target != null ? (string)"RitualControl_TargetChosen".Translate(config.target.Named("PAWN")) : Texts.targetNone;
            }
            else
            {
                Precept_Ritual precept = entry.precept!;
                heading = entry.type.NullOrEmpty() ? precept.ideo.name : entry.type + " - " + precept.ideo.name;
                RitualObligationTrigger_Date? date = entry.Date;
                note = entry.kind == StartKind.Ability ? Texts.abilityNote
                    : precept.isAnytime ? Texts.anytimeNote
                    : date != null ? "RitualControl_DateNote".Translate(date.DateString, RitualDate.MaxLateDays)
                    : Texts.dueNote;
                if (entry.kind == StartKind.Spot)
                {
                    List<string> needs = precept.obligationTargetFilter.GetTargetInfos(null).ToList();
                    if (needs.Count > 0) note += "\n\n" + "RitualFocusObjects".Translate() + ":\n" + needs.ToLineList("  - ", true);
                }
            }
            Thing? pinned = config.pinned;
            pinnedLabel = pinned != null && pinned.Spawned ? (string)"RitualControl_SpotPinned".Translate(pinned.LabelCap, pinned.Map.Parent.LabelCap) : Texts.spotAny;
            status = config.status.NullOrEmpty() || config.status == config.MissedText ? config.status : (string)"RitualControl_LastStatus".Translate(config.status);
        }

        private void Schedule(ref float y, float x, float width, RitualEntry entry, RitualConfig config)
        {
            S.Section(ref y, x, width, Texts.scheduleTitle);
            y += 2f;
            bool yearly = entry.Date != null;
            string modeTip = yearly ? Texts.dateModeTip : Texts.modeTip;
            float third = Mathf.Floor((width - 8f) / 3f);
            ModeButton(new Rect(x, y, third, ButtonHeight), Texts.modeAtHour, modeTip, ScheduleMode.AtHour, config);
            ModeButton(new Rect(x + third + 4f, y, third, ButtonHeight), Texts.modeBetween, modeTip, ScheduleMode.Between, config);
            ModeButton(new Rect(x + (third + 4f) * 2f, y, width - (third + 4f) * 2f, ButtonHeight), Texts.modeWhenDue, modeTip, ScheduleMode.WhenDue, config);
            y += ButtonHeight + 6f;
            switch (config.mode)
            {
                case ScheduleMode.AtHour:
                    config.hour = IntSlider(ref y, x, width, 1, Texts.atHour, Texts.atHourTip, config.hour, 0, 23, Texts.Hours);
                    config.lateHours = IntSlider(ref y, x, width, 2, Texts.lateHours, Texts.lateHoursTip, config.lateHours, 0, 12, Texts.Numbers);
                    break;
                case ScheduleMode.Between:
                    config.from = IntSlider(ref y, x, width, 3, Texts.fromHour, Texts.fromHourTip, config.from, 0, 23, Texts.Hours);
                    config.to = IntSlider(ref y, x, width, 4, Texts.toHour, Texts.toHourTip, config.to, 0, 23, Texts.Hours);
                    break;
                default:
                    S.Wrapped(ref y, x, width, Texts.whenDueNote, S.TextDim);
                    y += 4f;
                    break;
            }
            if (yearly)
            {
                int max = RitualDate.MaxLateDays;
                int shown = config.lateDays == RitualConfig.NoLimit ? max : Mathf.Min(config.lateDays, max);
                int picked = IntSliderText(ref y, x, width, 11, Texts.lateDays, Texts.lateDaysTip, shown, 0, max, RitualDate.LateDaysText(shown));
                int value = picked >= max ? RitualConfig.NoLimit : picked;
                if (value != config.lateDays)
                {
                    config.lateDays = value;
                    Changed(config);
                }
            }
            else
            {
                config.minDays = IntSlider(ref y, x, width, 5, Texts.minDays, Texts.minDaysTip, config.minDays, 0, 30, Texts.Numbers);
            }
            if (entry.precept != null && entry.precept.isAnytime && entry.precept.def.useRepeatPenalty)
            {
                config.waitOutPenalty = TickRow(ref y, x, width, Texts.waitPenalty, Texts.waitPenaltyTip, config.waitOutPenalty);
            }
            y += SectionGap;
        }

        private static void ModeButton(Rect rect, string label, string tip, ScheduleMode mode, RitualConfig config)
        {
            bool on = config.mode == mode;
            if (S.Button(rect, label, null, S.Green, true, tip, label, on) && !on)
            {
                config.mode = mode;
                Changed(config);
            }
        }

        private void Conditions(ref float y, float x, float width, RitualConfig config)
        {
            S.Section(ref y, x, width, Texts.conditionsTitle);
            y += 2f;
            config.minColonists = IntSlider(ref y, x, width, 6, Texts.minColonists, Texts.minColonistsTip, config.minColonists, 1, 20, Texts.Numbers);
            config.minMood = PercentSlider(ref y, x, width, 7, Texts.minMood, Texts.minMoodTip, config.minMood);
            config.minQuality = PercentSlider(ref y, x, width, 8, Texts.minQuality, Texts.minQualityTip, config.minQuality);
            y += SectionGap;
        }

        private void People(ref float y, float x, float width, RitualConfig config)
        {
            S.Section(ref y, x, width, Texts.peopleTitle);
            y += 2f;
            int shown = config.maxSpectators == RitualConfig.NoLimit ? RitualConfig.MaxSpectatorsSetting + 1 : config.maxSpectators;
            string text = shown > RitualConfig.MaxSpectatorsSetting ? Texts.noLimit : Texts.Numbers[shown];
            int picked = IntSliderText(ref y, x, width, 9, Texts.maxSpectators, Texts.maxSpectatorsTip, shown, 0, RitualConfig.MaxSpectatorsSetting + 1, text);
            int value = picked > RitualConfig.MaxSpectatorsSetting ? RitualConfig.NoLimit : picked;
            if (value != config.maxSpectators)
            {
                config.maxSpectators = value;
                Changed(config);
            }
            config.includeSleeping = TickRow(ref y, x, width, Texts.sleeping, Texts.sleepingTip, config.includeSleeping);
            config.respectAreas = TickRow(ref y, x, width, Texts.areas, Texts.areasTip, config.respectAreas);
            if (ModsConfig.IdeologyActive)
            {
                config.includeSlaves = TickRow(ref y, x, width, Texts.slaves, Texts.slavesTip, config.includeSlaves);
            }
            y += SectionGap;
        }

        private void PsychicPeople(ref float y, float x, float width, PsychicRitualDef_InvocationCircle def, RitualConfig config)
        {
            S.Section(ref y, x, width, Texts.peopleTitle);
            y += 2f;
            Map? map = Find.CurrentMap;
            if (def.TargetRole != null)
            {
                PsychicRitualRoleDef targetRole = def.TargetRole;
                PawnPick(ref y, x, width, targetLabel, config.target != null, Texts.targetPick, Texts.targetPickTip, Texts.targetClear, map,
                    () => PawnMenu(PsychicStarter.PawnsFor(targetRole, map!, true), pawn => config.target = pawn, config),
                    () => config.target = null);
            }
            PsychicRitualRoleDef invokerRole = def.InvokerRole;
            PawnPick(ref y, x, width, invokerLabel, config.invoker != null, Texts.invokerPick, Texts.invokerPickTip, Texts.invokerClear, map,
                () => PawnMenu(PsychicStarter.PawnsFor(invokerRole, map!, false), pawn => config.invoker = pawn, config),
                () => config.invoker = null);
            if (def.ChanterRole != null)
            {
                int most = def.ChanterRole.MaxCount;
                int shown = config.maxChanters == RitualConfig.NoLimit ? most : Mathf.Min(config.maxChanters, most);
                int picked = IntSliderText(ref y, x, width, 10, Texts.maxChanters, Texts.maxChantersTip, shown, 0, most, Texts.Numbers[Mathf.Clamp(shown, 0, Texts.Numbers.Length - 1)]);
                int value = picked >= most ? RitualConfig.NoLimit : picked;
                if (value != config.maxChanters)
                {
                    config.maxChanters = value;
                    Changed(config);
                }
            }
            config.includeSleeping = TickRow(ref y, x, width, Texts.sleeping, Texts.sleepingTip, config.includeSleeping);
            config.respectAreas = TickRow(ref y, x, width, Texts.areas, Texts.areasTip, config.respectAreas);
            if (ModsConfig.IdeologyActive)
            {
                config.includeSlaves = TickRow(ref y, x, width, Texts.slaves, Texts.slavesTip, config.includeSlaves);
            }
            y += SectionGap;
        }

        private static void PawnPick(ref float y, float x, float width, string line, bool chosen, string pick, string pickTip, string clear, Map? map, System.Action open, System.Action reset)
        {
            Line(ref y, x, width, line, chosen ? S.TextBright : S.TextDim);
            float half = Mathf.Floor((width - 4f) / 2f);
            if (S.Button(new Rect(x, y, half, ButtonHeight), pick, Texts.PeopleTex, S.Green, map != null, map != null ? pickTip : Texts.startNowNoMap))
            {
                S.Later(open);
            }
            if (S.Button(new Rect(x + half + 4f, y, width - half - 4f, ButtonHeight), clear, null, S.Gray, chosen))
            {
                reset();
                edited = true;
            }
            y += ButtonHeight + 6f;
        }

        private static void PawnMenu(List<Pawn> pawns, System.Action<Pawn> choose, RitualConfig config)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                options.Add(new FloatMenuOption(pawn.LabelShortCap, () =>
                {
                    choose(pawn);
                    Changed(config);
                }, pawn, Color.white, MenuOptionPriority.Default, rect =>
                {
                    if (Mouse.IsOver(rect)) TargetHighlighter.Highlight(pawn, true, true, false);
                }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption(Texts.pawnNone, null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void Spot(ref float y, float x, float width, RitualEntry entry, RitualConfig config)
        {
            S.Section(ref y, x, width, Texts.spotTitle);
            y += 2f;
            if (entry.kind == StartKind.Ability)
            {
                S.Wrapped(ref y, x, width, Texts.spotAbility, S.TextDim);
                y += SectionGap;
                return;
            }
            Line(ref y, x, width, pinnedLabel, config.pinned != null ? S.TextBright : S.TextDim);
            float half = Mathf.Floor((width - 4f) / 2f);
            Map? map = Find.CurrentMap;
            if (S.Button(new Rect(x, y, half, ButtonHeight), Texts.spotPin, Texts.SpotTex, S.Green, map != null, map != null ? Texts.spotPinTip : Texts.startNowNoMap))
            {
                S.Later(() => PinMenu(entry, config, map!));
            }
            if (S.Button(new Rect(x + half + 4f, y, width - half - 4f, ButtonHeight), Texts.spotClear, null, S.Gray, config.pinned != null))
            {
                config.pinned = null;
                Changed(config);
            }
            y += ButtonHeight + SectionGap;
        }

        private static void PinMenu(RitualEntry entry, RitualConfig config, Map map)
        {
            List<TargetInfo> spots = RitualStarter.UsableSpots(entry, map);
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            for (int i = 0; i < spots.Count; i++)
            {
                Thing thing = spots[i].Thing;
                options.Add(new FloatMenuOption(thing.LabelCap, () =>
                {
                    config.pinned = thing;
                    Changed(config);
                }, thing, Color.white, MenuOptionPriority.Default, rect =>
                {
                    if (Mouse.IsOver(rect)) TargetHighlighter.Highlight(thing, true, true, false);
                }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption(NoSpotReason(entry), null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static string NoSpotReason(RitualEntry entry)
        {
            Precept_Ritual? ritual = entry.precept;
            if (entry.kind != StartKind.Spot || ritual == null || ritual.isAnytime || !ritual.activeObligations.NullOrEmpty()) return Texts.spotNone;
            RitualObligationTrigger_Date? date = entry.Date;
            return date != null ? (string)"RitualControl_SpotNotDueDate".Translate(date.DateString) : Texts.spotNotDue;
        }

        private static void Footer(Rect rect, RitualEntry entry, RitualConfig config)
        {
            Map? map = Find.CurrentMap;
            bool can = entry.locked == null && map != null && map.IsPlayerHome;
            float width = S.ButtonWidth(Texts.startNow, true) + 16f;
            Rect button = new Rect(rect.xMax - width - 8f, rect.y + (rect.height - ButtonHeight) / 2f, width, ButtonHeight);
            string tip = can ? Texts.startNowTip : entry.locked ?? Texts.startNowNoMap;
            if (S.Button(button, Texts.startNow, Texts.StartTex, S.Green, can, tip, Texts.startNow))
            {
                S.Later(() => StartNow(entry, config, map!));
            }
        }

        private static void StartNow(RitualEntry entry, RitualConfig config, Map map)
        {
            if (RitualStarter.TryStart(entry, config, map, true, out string reason))
            {
                config.SetStatus(Texts.started, false);
                return;
            }
            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
        }

        private static void Changed(RitualConfig config)
        {
            config.ForgetHeld();
            config.ClearStatus();
        }

        private static void Line(ref float y, float x, float width, string text, Color color)
        {
            S.LabelTruncated(new Rect(x, y, width, LineHeight), text, TextAnchor.MiddleLeft, color);
            y += LineHeight;
        }

        private static void Banner(ref float y, float x, float width, Texture2D? icon, string text, Color color)
        {
            float start = y;
            float indent = icon == null ? 0f : 22f;
            S.DrawIcon(new Rect(x, y + 4f, 16f, 16f), icon, color);
            S.Wrapped(ref y, x + indent, width - indent, text, color);
            y = Mathf.Max(y, start + LineHeight) + 4f;
        }

        private static int IntSlider(ref float y, float x, float width, int id, string label, string tip, int value, int lo, int hi, string[] texts)
        {
            return IntSliderText(ref y, x, width, id, label, tip, value, lo, hi, texts[Mathf.Clamp(value, 0, texts.Length - 1)], true);
        }

        private static int IntSliderText(ref float y, float x, float width, int id, string label, string tip, int value, int lo, int hi, string text, bool report = false)
        {
            Rect row = new Rect(x, y, width, SliderRowHeight);
            S.Label(new Rect(x, y, width * 0.7f, 22f), label, TextAnchor.MiddleLeft, S.TextBright);
            S.Label(new Rect(x + width * 0.7f, y, width * 0.3f, 22f), text, TextAnchor.MiddleRight, S.TextDim);
            float picked = S.Slider(new Rect(x, y + 22f, width, 22f), SliderIds + id, value, lo, hi, 1f, S.Green);
            S.Tip(row, label, tip);
            y += SliderRowHeight;
            int result = Mathf.Clamp(Mathf.RoundToInt(picked), lo, hi);
            if (report && result != value) edited = true;
            return result;
        }

        private static float PercentSlider(ref float y, float x, float width, int id, string label, string tip, float value)
        {
            int percent = Mathf.Clamp(Mathf.RoundToInt(value * 100f), 0, 100);
            Rect row = new Rect(x, y, width, SliderRowHeight);
            S.Label(new Rect(x, y, width * 0.7f, 22f), label, TextAnchor.MiddleLeft, S.TextBright);
            S.Label(new Rect(x + width * 0.7f, y, width * 0.3f, 22f), Texts.Percents[percent], TextAnchor.MiddleRight, S.TextDim);
            float picked = S.Slider(new Rect(x, y + 22f, width, 22f), SliderIds + id, percent, 0f, 100f, 5f, S.Green);
            S.Tip(row, label, tip);
            y += SliderRowHeight;
            int result = Mathf.Clamp(Mathf.RoundToInt(picked), 0, 100);
            if (result == percent) return value;
            edited = true;
            return result / 100f;
        }

        private static bool TickRow(ref float y, float x, float width, string label, string tip, bool value)
        {
            Rect row = new Rect(x, y, width, TickRowHeight);
            Rect box = new Rect(x, y + 2f, 24f, 24f);
            bool? picked = S.Tick(box, value, label, tip);
            S.Label(new Rect(box.xMax + 8f, y, width - box.width - 8f, TickRowHeight), label, TextAnchor.MiddleLeft, S.TextBright);
            S.Tip(row, label, tip);
            bool result = value;
            if (picked.HasValue && picked.Value != value) result = picked.Value;
            else if (Widgets.ButtonInvisible(new Rect(box.xMax, y, width - box.width, TickRowHeight))) result = !value;
            if (result != value) edited = true;
            y += TickRowHeight;
            return result;
        }
    }
}
