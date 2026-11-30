using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace AutoRituals
{
    public enum StartKind
    {
        Spot,
        Ability,
        Unsupported
    }

    public class RitualEntry
    {
        public readonly Precept_Ritual precept;
        public readonly StartKind kind;
        public readonly AbilityDef? ability;
        public readonly string? locked;
        public readonly bool caution;
        public readonly string label;
        public readonly string type;

        public RitualEntry(Precept_Ritual precept)
        {
            this.precept = precept;
            ability = RitualCatalog.AbilityFor(precept.def);
            kind = precept.obligationTargetFilter != null ? StartKind.Spot
                : precept.targetFilter != null && ability != null ? StartKind.Ability
                : StartKind.Unsupported;
            if (RitualRulesDef.Never(precept.def)) locked = "AutoRituals_Locked_Never".Translate();
            else if (ChangesRoles(precept)) locked = "AutoRituals_Locked_RoleChange".Translate();
            else if (kind == StartKind.Unsupported) locked = "AutoRituals_Locked_Unsupported".Translate();
            caution = locked == null && RitualRulesDef.Caution(precept.def);
            label = precept.LabelCap;
            string kindLabel = (precept.shortDescOverride ?? precept.def.label ?? "").CapitalizeFirst();
            type = kindLabel == label ? "" : kindLabel;
        }

        public Ideo Ideo => precept.ideo;

        public Texture2D Icon => precept.Icon;

        private static bool ChangesRoles(Precept_Ritual precept)
        {
            List<RitualRole>? roles = precept.behavior?.def?.roles;
            if (roles == null) return false;
            for (int i = 0; i < roles.Count; i++)
            {
                if (roles[i] is RitualRoleIdeoRoleChanger) return true;
            }
            return false;
        }
    }

    public class RitualGroup
    {
        public readonly Ideo ideo;
        public readonly List<RitualEntry> entries = new List<RitualEntry>();
        public bool folded;

        public RitualGroup(Ideo ideo)
        {
            this.ideo = ideo;
        }
    }

    // Game lifetime: owned by AutoRitualsGame, rebuilt when the player's ideoligions or their rituals change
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
            if (value) folded.Add(group.ideo.id);
            else folded.Remove(group.ideo.id);
            Version++;
        }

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
                    RitualGroup group = new RitualGroup(ideo) { folded = folded.Contains(ideo.id) };
                    List<Precept> precepts = ideo.PreceptsListForReading;
                    for (int i = 0; i < precepts.Count; i++)
                    {
                        if (!(precepts[i] is Precept_Ritual ritual) || ritual.def == null || ritual.behavior == null) continue;
                        RitualEntry entry = new RitualEntry(ritual);
                        group.entries.Add(entry);
                    }
                    if (group.entries.Count == 0) continue;
                    // Rituals that can run first, then by name
                    group.entries.SortBy(e => e.locked == null ? 0 : 1, e => e.label);
                    groups.Add(group);
                    for (int i = 0; i < group.entries.Count; i++)
                    {
                        all.Add(group.entries[i]);
                        byId[group.entries[i].precept.Id] = group.entries[i];
                    }
                }
            }
            Version++;
            AutoRitualsGame.Changed();
        }
    }
}
