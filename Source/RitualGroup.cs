using System.Collections.Generic;
using RimWorld;

namespace AutoRituals
{
    public class RitualGroup
    {
        public readonly Ideo ideo;
        public readonly List<RitualEntry> entries = new List<RitualEntry>();
        public bool folded;

        public RitualGroup(Ideo ideo)
        {
            this.ideo = ideo;
        }
    }
}
