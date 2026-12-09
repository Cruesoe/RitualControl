using System;

namespace RitualControl
{
    public sealed class MenuItem
    {
        public readonly string label;
        public readonly string tip;
        public readonly string icon;
        public readonly bool on;
        // Ticks keep the menu open; other items close it
        public readonly bool tick;
        public readonly Action action;

        public MenuItem(string label, string tip, string icon, bool on, bool tick, Action action)
        {
            this.label = label;
            this.tip = tip;
            this.icon = icon;
            this.on = on;
            this.tick = tick;
            this.action = action;
        }
    }
}
