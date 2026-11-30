using System.Collections.Generic;
using Verse;

namespace RitualControl
{
    // Rituals that are never started automatically, or that warn before being turned on
    public class RitualRulesDef : Def
    {
        public List<string> never = new List<string>();
        public List<string> neverPrefixes = new List<string>();
        public List<string> caution = new List<string>();
        public List<string> cautionPrefixes = new List<string>();

        public static bool Never(Def def)
        {
            List<RitualRulesDef> all = DefDatabase<RitualRulesDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                if (Matches(def.defName, all[i].never, all[i].neverPrefixes)) return true;
            }
            return false;
        }

        public static bool Caution(Def def)
        {
            List<RitualRulesDef> all = DefDatabase<RitualRulesDef>.AllDefsListForReading;
            for (int i = 0; i < all.Count; i++)
            {
                if (Matches(def.defName, all[i].caution, all[i].cautionPrefixes)) return true;
            }
            return false;
        }

        private static bool Matches(string defName, List<string> names, List<string> prefixes)
        {
            if (names != null && names.Contains(defName)) return true;
            if (prefixes == null) return false;
            for (int i = 0; i < prefixes.Count; i++)
            {
                if (defName.StartsWith(prefixes[i])) return true;
            }
            return false;
        }
    }
}
