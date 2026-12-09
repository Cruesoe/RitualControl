using Verse;

namespace RitualControl
{
    public class RitualControlSettings : ModSettings
    {
        public const int UsualGapHours = 6;

        public readonly WindowSize size = new WindowSize(new FloatRange(0.7f, 1.3f), new FloatRange(0.8f, 1.2f), false);
        public bool waitForSafety = true;
        public bool waitForFires = true;
        public bool waitForPatients = true;
        public bool spareDoctors = true;
        public bool spareFirefighters = true;
        public int gapHours = UsualGapHours;
        public ListFilter listFilter = ListFilter.All;
        public bool hideLocked;
        public ListSort listSort = ListSort.Name;
        public bool listDescending;

        public bool WaitsAreDefault => waitForSafety && waitForFires && waitForPatients && gapHours == UsualGapHours;

        public bool SparesAreDefault => spareDoctors && spareFirefighters;

        public override void ExposeData()
        {
            base.ExposeData();
            size.Look();
            Scribe_Values.Look(ref waitForSafety, "waitForSafety", true);
            Scribe_Values.Look(ref waitForFires, "waitForFires", true);
            Scribe_Values.Look(ref waitForPatients, "waitForPatients", true);
            Scribe_Values.Look(ref spareDoctors, "spareDoctors", true);
            Scribe_Values.Look(ref spareFirefighters, "spareFirefighters", true);
            Scribe_Values.Look(ref gapHours, "gapHours", UsualGapHours);
            Scribe_Values.Look(ref listFilter, "listFilter", ListFilter.All);
            Scribe_Values.Look(ref hideLocked, "hideLocked");
            Scribe_Values.Look(ref listSort, "listSort", ListSort.Name);
            Scribe_Values.Look(ref listDescending, "listDescending");
        }

        public void ResetWaits()
        {
            waitForSafety = true;
            waitForFires = true;
            waitForPatients = true;
            gapHours = UsualGapHours;
        }

        public void ResetSpares()
        {
            spareDoctors = true;
            spareFirefighters = true;
        }
    }
}
