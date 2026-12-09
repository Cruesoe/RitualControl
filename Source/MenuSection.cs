using System.Collections.Generic;

namespace RitualControl
{
    public sealed class MenuSection
    {
        public readonly string? title;
        public readonly List<MenuItem> items = new List<MenuItem>();

        public MenuSection(string? title)
        {
            this.title = title;
        }
    }
}
