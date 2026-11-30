using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace AutoRituals
{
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
}
