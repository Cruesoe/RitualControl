using System;
using System.Collections.Generic;

namespace RitualControl
{
    public sealed class SortList
    {
        public readonly string title;
        public readonly List<SortItem> sorts = new List<SortItem>();
        public readonly Action<ListSort> pick;
        public readonly Action<bool> setDescending;

        public SortList(string title, Action<ListSort> pick, Action<bool> setDescending)
        {
            this.title = title;
            this.pick = pick;
            this.setDescending = setDescending;
        }

        public static ListSort SortBy => RitualControlMod.Settings.listSort;

        public static bool Descending => RitualControlMod.Settings.listDescending;
    }
}
