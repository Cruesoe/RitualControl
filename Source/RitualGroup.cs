using System.Collections.Generic;
using RimWorld;
using UnityEngine;

namespace RitualControl
{
    public class RitualGroup
    {
        public const int PsychicKey = -1;

        public readonly Ideo? ideo;
        public readonly int key;
        public readonly string name;
        public readonly Texture2D icon;
        public readonly Color color;
        public readonly List<RitualEntry> entries = new List<RitualEntry>();
        public bool folded;

        public RitualGroup(Ideo ideo)
        {
            this.ideo = ideo;
            key = ideo.id;
            name = ideo.name;
            icon = ideo.Icon;
            color = ideo.Color;
        }

        public RitualGroup(string name, Texture2D icon)
        {
            key = PsychicKey;
            this.name = name;
            this.icon = icon;
            color = Color.white;
        }
    }
}
