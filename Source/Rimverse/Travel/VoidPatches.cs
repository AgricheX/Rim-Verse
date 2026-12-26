using System.Reflection;
using HarmonyLib;
using InterstellarFramework.SystemView;
using InterstellarFramework.SystemView.Data;

namespace Rimverse.Travel
{
    [HarmonyPatch]
    public static class Patch_SystemViewState_HideVoidAnchor
    {
        private const string AnchorDefName = "RV_VoidRock";

        private static MethodBase Target => AccessTools.Method(typeof(SystemViewState), "IsBodyKnown");

        public static bool Prepare()
        {
            return Target != null;
        }

        public static MethodBase TargetMethod()
        {
            return Target;
        }

        public static void Postfix(BodyRecord record, ref bool __result)
        {
            if (record.sourceDefName == AnchorDefName)
            {
                __result = false;
            }
        }
    }
}
