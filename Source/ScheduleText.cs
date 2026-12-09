using RimWorld;
using Verse;

namespace RitualControl
{
    public static class ScheduleText
    {
        public static string Summary(RitualConfig config, RitualObligationTrigger_Date? date)
        {
            string time;
            switch (config.mode)
            {
                case ScheduleMode.AtHour:
                    time = config.lateHours > 0
                        ? "RitualControl_Summary_AtHourLate".Translate(Texts.Hours[config.hour], config.lateHours)
                        : "RitualControl_Summary_AtHour".Translate(Texts.Hours[config.hour]);
                    break;
                case ScheduleMode.Between:
                    time = "RitualControl_Summary_Between".Translate(Texts.Hours[config.from], Texts.Hours[config.to]);
                    break;
                default:
                    time = "RitualControl_Summary_WhenDue".Translate();
                    break;
            }
            return date == null ? time : (string)"RitualControl_Summary_Date".Translate(date.DateString, time.UncapitalizeFirst());
        }
    }
}
