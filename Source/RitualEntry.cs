using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RitualControl
{
    public class RitualEntry
    {
        public readonly int id;
        public readonly Precept_Ritual? precept;
        public readonly PsychicRitualDef_InvocationCircle? psychic;
        public readonly StartKind kind;
        public readonly AbilityDef? ability;
        public readonly string? locked;
        public readonly bool caution;
        public readonly string label;
        public readonly string type;
        private readonly RitualObligationTrigger_Date? dateTrigger;

        public RitualEntry(Precept_Ritual precept)
        {
            this.precept = precept;
            id = precept.Id;
            List<RitualObligationTrigger>? triggers = precept.obligationTriggers;
            if (triggers != null)
            {
                for (int i = 0; i < triggers.Count && dateTrigger == null; i++) dateTrigger = triggers[i] as RitualObligationTrigger_Date;
            }
            ability = RitualCatalog.AbilityFor(precept.def);
            kind = precept.obligationTargetFilter != null ? StartKind.Spot
                : precept.targetFilter != null && ability != null ? StartKind.Ability
                : StartKind.Unsupported;
            if (RitualRulesDef.Never(precept.def)) locked = "RitualControl_Locked_Never".Translate();
            else if (ChangesRoles(precept)) locked = "RitualControl_Locked_RoleChange".Translate();
            else if (kind == StartKind.Unsupported) locked = "RitualControl_Locked_Unsupported".Translate();
            caution = locked == null && RitualRulesDef.Caution(precept.def);
            label = precept.LabelCap;
            string kindLabel = (precept.shortDescOverride ?? precept.def.label ?? "").CapitalizeFirst();
            type = kindLabel == label ? "" : kindLabel;
        }

        public RitualEntry(PsychicRitualDef_InvocationCircle psychic)
        {
            this.psychic = psychic;
            // Precept IDs are positive, -1 means nothing selected
            id = -2 - psychic.index;
            kind = StartKind.Psychic;
            if (RitualRulesDef.Never(psychic)) locked = "RitualControl_Locked_Never".Translate();
            else if (psychic.InvokerRole == null) locked = "RitualControl_Locked_Unsupported".Translate();
            caution = locked == null && RitualRulesDef.Caution(psychic);
            label = psychic.LabelCap;
            type = "";
        }

        public Ideo? Ideo => precept?.ideo;

        // Null unless the ritual is held once a year on a date; an ideoligion can make a date ritual anytime instead
        public RitualObligationTrigger_Date? Date => precept != null && !precept.isAnytime ? dateTrigger : null;

        public Texture2D Icon => precept != null ? precept.Icon : psychic!.uiIcon;

        public Color Color => precept != null ? precept.ideo.Color : Color.white;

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
