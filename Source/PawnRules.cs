using RimWorld;
using Verse;
using Verse.AI;

namespace AutoRituals
{
    // Who an automatic start may take from what they're doing
    public static class PawnRules
    {
        public static string? WhyNot(Pawn pawn, RitualConfig config, TargetInfo target, Precept_Ritual ritual)
        {
            if (pawn.RaceProps.Animal) return null;
            if (pawn.Drafted) return "AutoRituals_Pawn_Drafted".Translate(pawn.Named("PAWN"));
            if (pawn.InMentalState) return "AutoRituals_Pawn_Mental".Translate(pawn.Named("PAWN"));
            if (pawn.Downed) return "AutoRituals_Pawn_Downed".Translate(pawn.Named("PAWN"));
            if (!config.includeSleeping && !pawn.Awake()) return "AutoRituals_Pawn_Asleep".Translate(pawn.Named("PAWN"));
            if (pawn.IsSlaveOfColony && !config.includeSlaves) return "AutoRituals_Pawn_Slave".Translate(pawn.Named("PAWN"));
            if (pawn.IsPrisonerOfColony) return null;
            if (HealthAIUtility.ShouldSeekMedicalRest(pawn)) return "AutoRituals_Pawn_Resting".Translate(pawn.Named("PAWN"));
            if (Busy(pawn)) return "AutoRituals_Pawn_Busy".Translate(pawn.Named("PAWN"));
            if (target.IsValid && target.Map != null)
            {
                Area? area = pawn.playerSettings?.EffectiveAreaRestrictionInPawnCurrentMap;
                if (config.respectAreas && area != null && !area[target.Cell]) return "AutoRituals_Pawn_Area".Translate(pawn.Named("PAWN"));
                if (!ritual.ignoreExtremeTemperatures && !pawn.SafeTemperatureRange().IncludesEpsilon(target.Cell.GetTemperature(target.Map)))
                {
                    return "AutoRituals_Pawn_Temperature".Translate(pawn.Named("PAWN"));
                }
            }
            return null;
        }

        public static bool Busy(Pawn pawn)
        {
            Job? job = pawn.CurJob;
            if (job == null) return false;
            AutoRitualsSettings settings = AutoRitualsMod.Settings;
            WorkTypeDef? work = job.workGiverDef?.workType;
            if (settings.spareDoctors && (work == WorkTypeDefOf.Doctor || job.def == JobDefOf.TendPatient || job.def == JobDefOf.Rescue)) return true;
            if (settings.spareFirefighters && (work == WorkTypeDefOf.Firefighter || job.def == JobDefOf.BeatFire || job.def == JobDefOf.ExtinguishSelf)) return true;
            return false;
        }
    }
}
