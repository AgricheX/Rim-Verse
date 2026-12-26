using UnityEngine;
using Verse;

namespace Rimverse
{
    [StaticConstructorOnStartup]
    public static class RimverseTextures
    {
        public static readonly Texture2D Warp = ContentFinder<Texture2D>.Get("Rimverse/UI/Commands/Warp");
        public static readonly Texture2D Land = ContentFinder<Texture2D>.Get("Rimverse/UI/Commands/Land");
        public static readonly Texture2D ShipPanel = ContentFinder<Texture2D>.Get("Rimverse/UI/Commands/ShipPanel");
    }
}
