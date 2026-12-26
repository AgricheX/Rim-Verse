using Verse;

namespace Rimverse.Travel
{
    public class VoyageStop : IExposable
    {
        public string systemDefName;
        public int bodyId = -1;
        public string label;

        public void ExposeData()
        {
            Scribe_Values.Look(ref systemDefName, "systemDefName");
            Scribe_Values.Look(ref bodyId, "bodyId", -1);
            Scribe_Values.Look(ref label, "label");
        }
    }
}
