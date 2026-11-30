using System.Collections.Generic;
using RimWorld;
using Verse;

namespace AutoRituals
{
    public class AutoRitualsGame : GameComponent
    {
        private const int CheckInterval = 250;

        public static AutoRitualsGame? Current => Verse.Current.Game?.GetComponent<AutoRitualsGame>();
        // Bumped whenever something the tab shows changes
        public static int Version { get; private set; }

        public readonly RitualCatalog catalog = new RitualCatalog();
        private Dictionary<int, RitualConfig> configs = new Dictionary<int, RitualConfig>();
        // Map uniqueID to the tick of its last automatic start
        private Dictionary<int, int> mapLastStart = new Dictionary<int, int>();
        private readonly Dictionary<int, int> lastHour = new Dictionary<int, int>();
        private readonly List<Map> maps = new List<Map>();
        private List<int>? configKeys;
        private List<RitualConfig>? configValues;
        private List<int>? mapKeys;
        private List<int>? mapValues;

        public AutoRitualsGame(Game game)
        {
            Changed();
        }

        public static void Changed() => Version++;

        public RitualConfig ConfigFor(Precept_Ritual precept)
        {
            if (!configs.TryGetValue(precept.Id, out RitualConfig? config))
            {
                config = new RitualConfig();
                configs.Add(precept.Id, config);
            }
            return config;
        }

        public bool TryGetConfig(Precept_Ritual precept, out RitualConfig config)
        {
            if (configs.TryGetValue(precept.Id, out RitualConfig? found))
            {
                config = found;
                return true;
            }
            config = null!;
            return false;
        }

        public int LastStartOn(Map map) => mapLastStart.TryGetValue(map.uniqueID, out int tick) ? tick : -1;

        public void Notify_Started(Map map, RitualConfig config)
        {
            int now = Find.TickManager.TicksGame;
            mapLastStart[map.uniqueID] = now;
            config.lastStartTick = now;
            Changed();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref configs, "rituals", LookMode.Value, LookMode.Deep, ref configKeys, ref configValues);
            Scribe_Collections.Look(ref mapLastStart, "mapLastStart", LookMode.Value, LookMode.Value, ref mapKeys, ref mapValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                configs ??= new Dictionary<int, RitualConfig>();
                mapLastStart ??= new Dictionary<int, int>();
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            Prune();
            catalog.Refresh();
        }

        // Drops settings for rituals that no longer exist and starts for maps that are gone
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
