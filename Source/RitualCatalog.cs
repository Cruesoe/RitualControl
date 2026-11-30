using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RitualControl
{
    // Game lifetime: owned by RitualControlGame, rebuilt when the player's ideoligions, their rituals or the known psychic rituals change
    public class RitualCatalog
    {
        // Session lifetime: ritual precept def to the ability that starts it
        private static Dictionary<PreceptDef, AbilityDef>? abilities;

        public readonly List<RitualGroup> groups = new List<RitualGroup>();
        public readonly List<RitualEntry> all = new List<RitualEntry>();
        private readonly Dictionary<int, RitualEntry> byId = new Dictionary<int, RitualEntry>();
        private readonly HashSet<int> folded = new HashSet<int>();
        private int signature = int.MinValue;

        public int Version { get; private set; }

        public static AbilityDef? AbilityFor(PreceptDef def)
        {
            if (abilities == null)
            {
                abilities = new Dictionary<PreceptDef, AbilityDef>();
                foreach (AbilityDef ability in DefDatabase<AbilityDef>.AllDefsListForReading)
                {
                    if (ability.comps == null || ability.targetRequired) continue;
                    foreach (AbilityCompProperties comp in ability.comps)
                    {
                        if (comp is CompProperties_AbilityStartRitual start && start.compClass == typeof(CompAbilityEffect_StartRitual) && start.ritualDef != null && !abilities.ContainsKey(start.ritualDef))
                        {
                            abilities.Add(start.ritualDef, ability);
                        }
                    }
                }
            }
            return abilities.TryGetValue(def, out AbilityDef? found) ? found : null;
        }

        public RitualEntry? Find(int id) => byId.TryGetValue(id, out RitualEntry? entry) ? entry : null;

        public void SetFolded(RitualGroup group, bool value)
        {
            group.folded = value;
            if (value) folded.Add(group.key);
            else folded.Remove(group.key);
            Version++;
        }

        // Only psychic rituals the player can already see on a ritual spot, so nothing unresearched is revealed
        public static bool ShowsPsychic(PsychicRitualDef def) => ModsConfig.AnomalyActive && def is PsychicRitualDef_InvocationCircle && def.Visible;

        public void Refresh()
        {
            int sig = Signature();
            if (sig == signature) return;
            signature = sig;
            Build();
        }

        private static int Signature()
        {
            int hash = 17;
            Faction player = Faction.OfPlayer;
            if (player?.ideos == null) return hash;
            foreach (Ideo ideo in player.ideos.AllIdeos)
            {
                hash = hash * 31 + ideo.id;
                List<Precept> precepts = ideo.PreceptsListForReading;
                for (int i = 0; i < precepts.Count; i++)
                {
                    if (precepts[i] is Precept_Ritual) hash = hash * 31 + precepts[i].Id;
                }
            }
            List<PsychicRitualDef> psychic = DefDatabase<PsychicRitualDef>.AllDefsListForReading;
            for (int i = 0; i < psychic.Count; i++)
            {
                if (ShowsPsychic(psychic[i])) hash = hash * 31 + psychic[i].index + 1;
            }
            return hash;
        }

        private void Build()
        {
            groups.Clear();
            all.Clear();
            byId.Clear();
            Faction player = Faction.OfPlayer;
            if (player?.ideos != null)
            {
                foreach (Ideo ideo in player.ideos.AllIdeos)
                {
                    RitualGroup group = new RitualGroup(ideo);
                    List<Precept> precepts = ideo.PreceptsListForReading;
                    for (int i = 0; i < precepts.Count; i++)
                    {
                        if (!(precepts[i] is Precept_Ritual ritual) || ritual.def == null || ritual.behavior == null) continue;
                        RitualEntry entry = new RitualEntry(ritual);
                        group.entries.Add(entry);
                    }
                    Add(group);
                }
            }
            RitualGroup? psychicGroup = null;
            foreach (PsychicRitualDef def in DefDatabase<PsychicRitualDef>.AllDefsListForReading)
            {
                if (!ShowsPsychic(def)) continue;
                psychicGroup ??= new RitualGroup("RitualControl_PsychicGroup".Translate(), def.uiIcon);
                psychicGroup.entries.Add(new RitualEntry((PsychicRitualDef_InvocationCircle)def));
            }
            if (psychicGroup != null) Add(psychicGroup);
            Version++;
            RitualControlGame.Changed();
        }

        private void Add(RitualGroup group)
        {
            if (group.entries.Count == 0) return;
            group.folded = folded.Contains(group.key);
            // Rituals that can run first, then by name
            group.entries.SortBy(e => e.locked == null ? 0 : 1, e => e.label);
            groups.Add(group);
            for (int i = 0; i < group.entries.Count; i++)
            {
                all.Add(group.entries[i]);
                byId[group.entries[i].id] = group.entries[i];
            }
        }
    }
}
