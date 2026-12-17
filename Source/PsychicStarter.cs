using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RitualControl
{
    // Starts an Anomaly psychic ritual as its begin window would, filling the roles that window leaves to the player
    public static class PsychicStarter
    {
        private const int MaxTries = 3;

        // Session lifetime: whether a ritual def makes its lord its own way, which only works on the map being viewed
        private static readonly Dictionary<PsychicRitualDef, bool> ownLord = new Dictionary<PsychicRitualDef, bool>();

        // Reused within one call; never held across calls
        private static readonly List<Thing> spots = new List<Thing>();
        private static readonly List<Pawn> pawns = new List<Pawn>();

        public static bool TryStart(RitualEntry entry, RitualConfig config, Map map, bool forced, out string reason)
        {
            try
            {
                return TryStartInner(entry, config, map, forced, out reason);
            }
            finally
            {
                spots.Clear();
                pawns.Clear();
            }
        }

        private static bool TryStartInner(RitualEntry entry, RitualConfig config, Map map, bool forced, out string reason)
        {
            PsychicRitualDef_InvocationCircle def = entry.psychic!;
            if (entry.locked != null)
            {
                reason = entry.locked;
                return false;
            }
            if (!def.Visible)
            {
                reason = "RitualControl_Status_CantBegin".Translate();
                return false;
            }
            if (!forced)
            {
                string? colony = Scheduler.ColonyBlock(config, map);
                if (colony != null)
                {
                    reason = colony;
                    return false;
                }
            }
            AcceptanceReport canInvoke = Find.PsychicRitualManager.CanInvoke(def, map);
            if (!canInvoke.Accepted)
            {
                reason = canInvoke.Reason;
                return false;
            }
            if (map != Find.CurrentMap && OwnLord(def))
            {
                reason = "RitualControl_Status_ViewMap".Translate();
                return false;
            }
            string? none = Spots(def, config, map);
            if (spots.Count == 0)
            {
                reason = none ?? "RitualControl_Status_NoSpot".Translate();
                config.spotProblem = RitualStarter.SpotProblem(entry);
                return false;
            }
            config.spotProblem = null;

            def.InitializeCast(map);
            PsychicRitualRoleAssignments? best = null;
            float bestPower = float.MinValue;
            string? firstFail = null;
            for (int i = 0; i < spots.Count && i < MaxTries; i++)
            {
                PsychicRitualRoleAssignments assignments = def.BuildRoleAssignments(new TargetInfo(spots[i]));
                string? why = Fill(assignments, def, config, map) ?? FirstIssue(assignments, def, map);
                if (why != null)
                {
                    firstFail ??= why;
                    continue;
                }
                def.CalculateMaxPower(assignments, null, out float power);
                if (!forced && power < config.minQuality)
                {
                    firstFail ??= "RitualControl_Status_LowQuality".Translate(power.ToStringPercent(), config.minQuality.ToStringPercent());
                    continue;
                }
                if (power > bestPower)
                {
                    best = assignments;
                    bestPower = power;
                }
            }
            if (best == null)
            {
                reason = firstFail ?? "RitualControl_Status_CantBegin".Translate();
                return false;
            }

            Lord? lord = map == Find.CurrentMap ? def.MakeNewLord(best) : MakeLord(def, best, map);
            if (lord == null)
            {
                reason = "RitualControl_Status_DidntStart".Translate();
                return false;
            }
            Find.PsychicRitualManager.RegisterCooldown(def);
            RitualControlGame.Current?.Notify_Started(map, config);
            reason = "";
            return true;
        }

        // The game's own lord, made on the given map instead of the one being viewed
        private static Lord MakeLord(PsychicRitualDef def, PsychicRitualRoleAssignments assignments, Map map)
        {
            Lord lord = LordMaker.MakeNewLord(Faction.OfPlayer, new LordJob_PsychicRitual(def, assignments), map, assignments.AllAssignedPawns);
            if (assignments.Target.Thing is Building building) lord.AddBuilding(building);
            return lord;
        }

        private static bool OwnLord(PsychicRitualDef def)
        {
            if (!ownLord.TryGetValue(def, out bool own))
            {
                MethodInfo? method = def.GetType().GetMethod(nameof(PsychicRitualDef.MakeNewLord), BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PsychicRitualRoleAssignments) }, null);
                own = method != null && method.DeclaringType != typeof(PsychicRitualDef);
                ownLord[def] = own;
            }
            return own;
        }

        private static string? Spots(PsychicRitualDef def, RitualConfig config, Map map)
        {
            string? firstFail = null;
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                CompPsychicRitualSpot? comp = building.GetComp<CompPsychicRitualSpot>();
                if (comp == null || !building.Spawned) continue;
                if (comp.GetPsychicRitual() != null)
                {
                    firstFail ??= "RitualControl_Status_RitualRunning".Translate();
                    continue;
                }
                if (!def.IsValidTarget(new TargetInfo(building), out AnyEnum invalid))
                {
                    firstFail ??= def.InvalidTargetReason(invalid);
                    continue;
                }
                spots.Add(building);
            }
            Thing? pinned = config.pinned;
            int at = pinned == null ? -1 : spots.IndexOf(pinned);
            if (at > 0)
            {
                spots.RemoveAt(at);
                spots.Insert(0, pinned!);
            }
            return firstFail;
        }

        public static string? SpotProblem(RitualEntry entry, Map map)
        {
            try
            {
                string? why = Spots(entry.psychic!, new RitualConfig(), map);
                return spots.Count > 0 ? null : why ?? "RitualControl_Status_NoSpot".Translate();
            }
            finally
            {
                spots.Clear();
            }
        }

        public static List<TargetInfo> UsableSpots(RitualEntry entry, Map map)
        {
            List<TargetInfo> found = new List<TargetInfo>();
            try
            {
                Spots(entry.psychic!, new RitualConfig(), map);
                for (int i = 0; i < spots.Count; i++) found.Add(new TargetInfo(spots[i]));
            }
            finally
            {
                spots.Clear();
            }
            return found;
        }

        // Puts the chosen target, an invoker and chanters into the roles; returns why it can't go ahead
        private static string? Fill(PsychicRitualRoleAssignments assignments, PsychicRitualDef_InvocationCircle def, RitualConfig config, Map map)
        {
            TargetInfo spot = assignments.Target;
            PsychicRitualRoleDef? targetRole = def.TargetRole;
            if (targetRole != null)
            {
                Pawn? target = config.target;
                if (target == null) return "RitualControl_Status_NoTarget".Translate();
                if (!target.Spawned || target.Map != map) return "RitualControl_Status_TargetAway".Translate(target.Named("PAWN"));
                if (!assignments.TryAssign(target, targetRole, out PsychicRitualRoleDef.Reason why)) return Readable(why) ?? "RitualControl_Status_CantBegin".Translate();
            }

            PsychicRitualRoleDef invokerRole = def.InvokerRole;
            pawns.Clear();
            if (config.invoker != null)
            {
                if (!config.invoker.Spawned || config.invoker.Map != map) return "RitualControl_Status_InvokerAway".Translate(config.invoker.Named("PAWN"));
                pawns.Add(config.invoker);
            }
            else
            {
                Candidates(map);
            }
            string? firstFail = null;
            bool found = false;
            for (int i = 0; i < pawns.Count && !found; i++)
            {
                Pawn pawn = pawns[i];
                if (assignments.PawnParticipating(pawn)) continue;
                string? why = PawnRules.WhyNot(pawn, config, spot, true);
                if (why == null)
                {
                    found = assignments.TryAssign(pawn, invokerRole, out PsychicRitualRoleDef.Reason reason);
                    if (!found) why = Readable(reason);
                }
                firstFail ??= why;
            }
            if (!found) return firstFail ?? "RitualControl_Status_NoInvoker".Translate();

            PsychicRitualRoleDef? chanterRole = def.ChanterRole;
            if (chanterRole != null)
            {
                int limit = config.maxChanters == RitualConfig.NoLimit ? chanterRole.MaxCount : config.maxChanters;
                Candidates(map);
                for (int i = 0; i < pawns.Count && assignments.RoleAssignedCount(chanterRole) < limit; i++)
                {
                    Pawn pawn = pawns[i];
                    if (assignments.PawnParticipating(pawn) || PawnRules.WhyNot(pawn, config, spot, true) != null) continue;
                    assignments.TryAssign(pawn, chanterRole, out _);
                }
            }
            pawns.Clear();
            return null;
        }

        private static void Candidates(Map map)
        {
            pawns.Clear();
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn pawn = colonists[i];
                if (pawn.IsQuestLodger() || pawn.IsSubhuman) continue;
                pawns.Add(pawn);
            }
            pawns.SortByDescending(p => p.GetStatValue(StatDefOf.PsychicSensitivity));
        }

        private static string? FirstIssue(PsychicRitualRoleAssignments assignments, PsychicRitualDef def, Map map)
        {
            foreach (string issue in assignments.BlockingIssues().Concat(def.BlockingIssues(assignments, map)))
            {
                if (!issue.NullOrEmpty()) return issue;
            }
            return null;
        }

        private static string? Readable(PsychicRitualRoleDef.Reason reason)
        {
            string text = reason.ToPlayerReadable();
            return text.NullOrEmpty() ? null : text;
        }

        public static List<Pawn> PawnsFor(PsychicRitualRoleDef role, Map map, bool prisoners)
        {
            List<Pawn> found = new List<Pawn>();
            List<Pawn> source = prisoners ? map.mapPawns.FreeColonistsAndPrisonersSpawned : map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < source.Count; i++)
            {
                Pawn pawn = source[i];
                if (pawn.IsQuestLodger() || pawn.IsSubhuman) continue;
                if (role.PawnCanDo(PsychicRitualRoleDef.Context.Dialog_BeginPsychicRitual, pawn, TargetInfo.Invalid, out PsychicRitualRoleDef.Reason _)) found.Add(pawn);
            }
            found.SortBy(p => p.LabelShortCap);
            return found;
        }
    }
}
