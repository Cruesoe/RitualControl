using RimWorld;
using Verse;
using Verse.AI;

namespace RitualControl
{
    // Who an automatic start may take from what they're doing
    public static class PawnRules
    {
        public static string? WhyNot(Pawn pawn, RitualConfig config, TargetInfo target, bool ignoreTemperature)
        {
            if (pawn.RaceProps.Animal) return null;
            if (pawn.Drafted) return "RitualControl_Pawn_Drafted".Translate(pawn.Named("PAWN"));
            if (pawn.InMentalState) return "RitualControl_Pawn_Mental".Translate(pawn.Named("PAWN"));
            if (pawn.Downed) return "RitualControl_Pawn_Downed".Translate(pawn.Named("PAWN"));
            if (!config.includeSleeping && !pawn.Awake()) return "RitualControl_Pawn_Asleep".Translate(pawn.Named("PAWN"));
            if (pawn.IsSlaveOfColony && !config.includeSlaves) return "RitualControl_Pawn_Slave".Translate(pawn.Named("PAWN"));
            if (pawn.IsPrisonerOfColony) return null;
            if (HealthAIUtility.ShouldSeekMedicalRest(pawn)) return "RitualControl_Pawn_Resting".Translate(pawn.Named("PAWN"));
            if (Busy(pawn)) return "RitualControl_Pawn_Busy".Translate(pawn.Named("PAWN"));
            if (target.IsValid && target.Map != null)
            {
                Area? area = pawn.playerSettings?.EffectiveAreaRestrictionInPawnCurrentMap;
                if (config.respectAreas && area != null && !area[target.Cell]) return "RitualControl_Pawn_Area".Translate(pawn.Named("PAWN"));
                if (!ignoreTemperature && !pawn.SafeTemperatureRange().IncludesEpsilon(target.Cell.GetTemperature(target.Map)))
                {
                    return "RitualControl_Pawn_Temperature".Translate(pawn.Named("PAWN"));
                }
            }
            return null;
        }

        public static bool Busy(Pawn pawn)
        {
            Job? job = pawn.CurJob;
            if (job == null) return false;
            RitualControlSettings settings = RitualControlMod.Settings;
            WorkTypeDef? work = job.workGiverDef?.workType;
            if (settings.spareDoctors && (work == WorkTypeDefOf.Doctor || job.def == JobDefOf.TendPatient || job.def == JobDefOf.Rescue)) return true;
            if (settings.spareFirefighters && (work == WorkTypeDefOf.Firefighter || job.def == JobDefOf.BeatFire || job.def == JobDefOf.ExtinguishSelf)) return true;
            return false;
        }
    }
}
