using HarmonyLib;
using Rimverse.Travel;
using Verse;

namespace Rimverse
{
    [StaticConstructorOnStartup]
    public static class RimverseStartup
    {
        static RimverseStartup()
        {
            new Harmony("agrichex.rimverse").PatchAll(typeof(RimverseStartup).Assembly);
            if (!FrameworkContract.Satisfied)
            {
                Log.Warning("Rimverse_FrameworkMissing".Translate(FrameworkContract.MissingList));
            }
        }
    }
}
