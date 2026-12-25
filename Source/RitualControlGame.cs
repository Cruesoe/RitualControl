using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RitualControl
{
    public class RitualControlGame : GameComponent
    {
        private const int CheckInterval = 250;

        public static RitualControlGame? Current => Verse.Current.Game?.GetComponent<RitualControlGame>();
        // Bumped whenever something the tab shows changes
        public static int Version { get; private set; }

        public readonly RitualCatalog catalog = new RitualCatalog();
        private Dictionary<int, RitualConfig> configs = new Dictionary<int, RitualConfig>();
        // Psychic ritual defName to its settings
        private Dictionary<string, RitualConfig> psychicConfigs = new Dictionary<string, RitualConfig>();
        // Map uniqueID to the tick of its last automatic start
        private Dictionary<int, int> mapLastStart = new Dictionary<int, int>();
        private readonly Dictionary<int, int> lastHour = new Dictionary<int, int>();
        private readonly List<Map> maps = new List<Map>();
        private List<int>? configKeys;
        private List<RitualConfig>? configValues;
        private List<string>? psychicKeys;
        private List<RitualConfig>? psychicValues;
        private List<int>? mapKeys;
        private List<int>? mapValues;

        public RitualControlGame(Game game)
        {
            Changed();
        }

        public static void Changed() => Version++;

        public RitualConfig ConfigFor(RitualEntry entry)
        {
            if (TryGetConfig(entry, out RitualConfig config)) return config;
            config = new RitualConfig();
            if (entry.precept != null) configs.Add(entry.precept.Id, config);
            else psychicConfigs.Add(entry.psychic!.defName, config);
            return config;
        }

        public bool TryGetConfig(RitualEntry entry, out RitualConfig config)
        {
            RitualConfig? found;
            bool has = entry.precept != null ? configs.TryGetValue(entry.precept.Id, out found) : psychicConfigs.TryGetValue(entry.psychic!.defName, out found);
            config = found!;
            return has;
        }

        public void CheckSpots()
        {
            List<RitualEntry> all = catalog.all;
            for (int i = 0; i < all.Count; i++)
            {
                if (TryGetConfig(all[i], out RitualConfig config) && config.enabled) config.CheckSpots(all[i]);
            }
        }

        public int LastStartOn(Map map) => mapLastStart.TryGetValue(map.uniqueID, out int tick) ? tick : -1;

        public void Notify_Started(Map map, RitualConfig config)
        {
            int now = Find.TickManager.TicksGame;
            mapLastStart[map.uniqueID] = now;
            config.lastStartTick = now;
            config.ForgetHeld();
            Changed();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref configs, "rituals", LookMode.Value, LookMode.Deep, ref configKeys, ref configValues);
            Scribe_Collections.Look(ref psychicConfigs, "psychicRituals", LookMode.Value, LookMode.Deep, ref psychicKeys, ref psychicValues);
            Scribe_Collections.Look(ref mapLastStart, "mapLastStart", LookMode.Value, LookMode.Value, ref mapKeys, ref mapValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                configs ??= new Dictionary<int, RitualConfig>();
                psychicConfigs ??= new Dictionary<string, RitualConfig>();
                mapLastStart ??= new Dictionary<int, int>();
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            Prune();
            catalog.Refresh();
        }

        private void Prune()
        {
            HashSet<int> ids = new HashSet<int>();
            foreach (Ideo ideo in Find.IdeoManager.IdeosListForReading)
            {
                List<Precept> precepts = ideo.PreceptsListForReading;
                for (int i = 0; i < precepts.Count; i++)
                {
                    if (precepts[i] is Precept_Ritual) ids.Add(precepts[i].Id);
                }
            }
            List<int> gone = new List<int>();
            foreach (int id in configs.Keys)
            {
                if (!ids.Contains(id)) gone.Add(id);
            }
            for (int i = 0; i < gone.Count; i++) configs.Remove(gone[i]);

            List<string> goneNames = new List<string>();
            foreach (string defName in psychicConfigs.Keys)
            {
                if (DefDatabase<PsychicRitualDef>.GetNamedSilentFail(defName) == null) goneNames.Add(defName);
            }
            for (int i = 0; i < goneNames.Count; i++) psychicConfigs.Remove(goneNames[i]);

            gone.Clear();
            HashSet<int> mapIds = new HashSet<int>();
            foreach (Map map in Find.Maps) mapIds.Add(map.uniqueID);
            foreach (int id in mapLastStart.Keys)
            {
                if (!mapIds.Contains(id)) gone.Add(id);
            }
            for (int i = 0; i < gone.Count; i++) mapLastStart.Remove(gone[i]);
        }

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % CheckInterval != 0) return;
            maps.Clear();
            maps.AddRange(Find.Maps);
            bool refreshed = false;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (!map.IsPlayerHome) continue;
                int hour = GenLocalDate.HourOfDay(map);
                if (lastHour.TryGetValue(map.uniqueID, out int last) && last == hour) continue;
                lastHour[map.uniqueID] = hour;
                if (!refreshed)
                {
                    catalog.Refresh();
                    refreshed = true;
                }
                Scheduler.RunHour(map, this);
            }
            maps.Clear();
        }
    }
}
