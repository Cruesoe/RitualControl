using Verse;

namespace AutoRituals
{
    public static class ScheduleText
    {
        public static string Summary(RitualConfig config)
        {
            switch (config.mode)
            {
                case ScheduleMode.AtHour:
                    return config.lateHours > 0
                        ? "AutoRituals_Summary_AtHourLate".Translate(Texts.Hours[config.hour], config.lateHours)
                        : "AutoRituals_Summary_AtHour".Translate(Texts.Hours[config.hour]);
                case ScheduleMode.Between:
                    return "AutoRituals_Summary_Between".Translate(Texts.Hours[config.from], Texts.Hours[config.to]);
                default:
                    return "AutoRituals_Summary_WhenDue".Translate();
            }
        }
    }
}
