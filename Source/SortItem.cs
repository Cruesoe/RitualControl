namespace RitualControl
{
    public sealed class SortItem
    {
        public readonly ListSort key;
        public readonly string label;
        public readonly string tip;
        public readonly string icon;

        public SortItem(ListSort key, string label, string tip, string icon)
        {
            this.key = key;
            this.label = label;
            this.tip = tip;
            this.icon = icon;
        }
    }
}
