using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public static class PlayerBorders
    {
        public const float BaseRadius = 4f;
        public const float MaxRadius = 25f;
        private static readonly List<KeyValuePair<Vec3d, float>> centers = new List<KeyValuePair<Vec3d, float>>();
        private static readonly List<int> galaxies = new List<int>();
        private static readonly HashSet<string> owned = new HashSet<string>();
        private static int signature = -1;
        private static int builtTick = -99999;

        public static float Radius(PlayerColony c) => Mathf.Min(MaxRadius, BaseRadius + 1.5f * c.facilities.Count + Mathf.Sqrt(Mathf.Max(0f, c.population)) * 0.8f);

        private static void Rebuild()
        {
            int now = Find.TickManager.TicksGame;
            GameComponent_PlayerColonies pc = GameComponent_PlayerColonies.Instance;
            GameComponent_Universe u = GameComponent_Universe.Instance;
            int sig = 17;
            if (pc != null) foreach (PlayerColony c in pc.colonies) sig = Gen.HashCombineInt(sig, Gen.HashCombineInt(c.id, Mathf.RoundToInt(Radius(c))));
            if (sig == signature && now - builtTick < RimverseUnits.TicksPerDay) return;
            bool changed = sig != signature;
            signature = sig;
            builtTick = now;
            centers.Clear();
            galaxies.Clear();
            owned.Clear();
            if (pc == null || u == null) return;
            foreach (PlayerColony c in pc.colonies)
            {
                if (c.systemKey.NullOrEmpty()) continue;
                StarSystemId id = StarSystemId.FromKey(c.systemKey);
                if (!id.Valid) continue;
                owned.Add(c.systemKey);
                centers.Add(new KeyValuePair<Vec3d, float>(u.PositionOf(id), Radius(c)));
                galaxies.Add(id.galaxy);
            }
            if (changed) GameComponent_Civilizations.Instance?.InvalidateTerritory();
        }

        public static bool Owns(string key)
        {
            if (key.NullOrEmpty() || Current.Game == null) return false;
            Rebuild();
            return owned.Contains(key);
        }

        public static bool Covers(StarSystemId id)
        {
            if (!id.Valid || Current.Game == null) return false;
            Rebuild();
            if (centers.Count == 0) return false;
            if (owned.Contains(id.Key)) return true;
            Vec3d pos = GameComponent_Universe.Instance.PositionOf(id);
            for (int i = 0; i < centers.Count; i++)
            {
                if (galaxies[i] != id.galaxy) continue;
                if (Vec3d.Distance(centers[i].Key, pos) <= centers[i].Value) return true;
            }
            return false;
        }
    }
}
