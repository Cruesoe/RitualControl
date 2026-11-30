using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace AutoRituals
{
    public class AutoRitualsMod : Mod
    {
        public static AutoRitualsMod? Instance { get; private set; }
        public static AutoRitualsSettings Settings { get; private set; } = null!;

        public AutoRitualsMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<AutoRitualsSettings>();
        }

        public override string SettingsCategory() => Content.Name;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            SettingsPage.Draw(inRect);
            SettingsCards.ThemeButton(inRect, SettingsCategory());
            Theme.Reset();
        }
    }
}
