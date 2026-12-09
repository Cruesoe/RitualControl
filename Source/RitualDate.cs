using RimWorld;
using Verse;

namespace RitualControl
{
    public static class RitualDate
    {
        // A date ritual's obligation lasts this many whole days after its date
        public static int MaxLateDays => RitualObligation.DaysToExpire - 1;

        public static int TicksUntil(RitualObligationTrigger_Date date)
        {
            int at = date.OccursOnTick();
            int now = date.CurrentTickRelative();
            if (now > at) at += GenDate.TicksPerYear;
            return at - now;
        }

        public static string LateDaysText(int days) => days == RitualConfig.NoLimit || days >= MaxLateDays ? Texts.lateDaysAll : days == 0 ? Texts.lateDaysNone : Texts.Numbers[days];
    }
}
