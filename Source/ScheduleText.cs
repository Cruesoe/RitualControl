using Verse;

namespace RitualControl
{
    public static class ScheduleText
    {
        public static string Summary(RitualConfig config)
        {
            switch (config.mode)
            {
                case ScheduleMode.AtHour:
                    return config.lateHours > 0
                        ? "RitualControl_Summary_AtHourLate".Translate(Texts.Hours[config.hour], config.lateHours)
                        : "RitualControl_Summary_AtHour".Translate(Texts.Hours[config.hour]);
                case ScheduleMode.Between:
                    return "RitualControl_Summary_Between".Translate(Texts.Hours[config.from], Texts.Hours[config.to]);
                default:
                    return "RitualControl_Summary_WhenDue".Translate();
            }
        }
    }
}
