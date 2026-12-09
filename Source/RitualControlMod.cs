using System;
using UnityEngine;
using Verse;

namespace RitualControl
{
    public class RitualControlMod : Mod
    {
        public static RitualControlMod? Instance { get; private set; }
        public static RitualControlSettings Settings { get; private set; } = null!;

        public RitualControlMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<RitualControlSettings>();
        }

        public override string SettingsCategory() => Content.Name;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Texts.Load();
            try
            {
                Skin.Current.DrawSettings(inRect);
            }
            catch (Exception ex) when (Skin.Themed)
            {
                Skin.FallBack(ex);
            }
            Skin.Current.Reset();
        }
    }
}
