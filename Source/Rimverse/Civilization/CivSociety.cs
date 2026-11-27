using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public enum PopStratum
    {
        Elite,
        Middle,
        Workers,
        Underclass
    }

    public class PopGroup : IExposable
    {
        public string species;
        public PopStratum stratum;
        public string ideology;
        public float share;

        public void ExposeData()
        {
            Scribe_Values.Look(ref species, "species");
            Scribe_Values.Look(ref stratum, "stratum");
            Scribe_Values.Look(ref ideology, "ideology");
            Scribe_Values.Look(ref share, "share");
        }
    }

    public static class CivSociety
    {
        public const string Human = "Human";
        private static List<string> lineages;

        public static List<string> Lineages => lineages ?? (lineages = DefDatabase<HediffDef>.AllDefsListForReading.Where(d => d.HasModExtension<LineageExtension>()).Select(d => d.defName).ToList());

        public static bool Applies(Civilization c) => c != null && !c.dead && c.lore != LoreKind.Mechanoids;

        public static float MainShare(Civilization c)
        {
            string x = c.xeno?.defName ?? "";
            if (x == "Rimverse_Policy_Xenophobia") return 0.95f;
            if (x == "Rimverse_Policy_Xenophilia") return 0.65f;
            if (x == "Rimverse_Policy_XenoUnity") return 0.55f;
            return 0.82f;
        }

        public static float[] StrataFor(Civilization c)
        {
            string e = c.economy?.defName ?? "";
            string g = c.government?.defName ?? "";
            if (e == "Rimverse_Policy_Communism" || e == "Rimverse_Policy_Socialism" || e == "Rimverse_Policy_PostScarcity" || e == "Rimverse_Policy_Welfare" || e == "Rimverse_Policy_FilamentCommons") return new[] { 0.03f, 0.37f, 0.52f, 0.08f };
            if (e == "Rimverse_Policy_LaissezFaire" || e == "Rimverse_Policy_Corporatist" || e == "Rimverse_Policy_Manorial" || g.Contains("Feudal") || g.Contains("Corporatocracy")) return new[] { 0.08f, 0.2f, 0.42f, 0.3f };
            return new[] { 0.05f, 0.27f, 0.48f, 0.2f };
        }

        private static string RollIdeology(Civilization c, UniverseRand r)
        {
            if (c.ideologySupport.Count == 0) return c.ideology?.defName;
            float total = c.ideologySupport.Values.Sum();
            float roll = r.Range(0f, total);
            foreach (KeyValuePair<string, float> kv in c.ideologySupport)
            {
                roll -= kv.Value;
                if (roll <= 0f) return kv.Key;
            }
            return c.ideology?.defName;
        }

        private static List<string> Minorities(GameComponent_Civilizations gc, Civilization c, UniverseRand r)
        {
            string main = c.lineage.NullOrEmpty() ? Human : c.lineage;
            List<string> pool = new List<string>();
            if (gc != null)
            {
                foreach (Civilization o in gc.Alive)
                {
                    if (o == c || o.galaxy != c.galaxy || !Applies(o)) continue;
                    string s = o.lineage.NullOrEmpty() ? Human : o.lineage;
                    if (s != main && !pool.Contains(s) && gc.DistanceLy(c, o) <= GameComponent_Civilizations.RelationRangeLy) pool.Add(s);
                }
            }
            if (pool.Count < 2)
            {
                if (main != Human && !pool.Contains(Human)) pool.Add(Human);
                foreach (string l in Lineages) if (pool.Count < 3 && l != main && !pool.Contains(l) && r.Range(0f, 1f) < 0.3f) pool.Add(l);
            }
            List<string> picked = new List<string>();
            int n = Mathf.Min(pool.Count, c.stage >= 9 ? 2 : 1);
            for (int i = 0; i < n; i++)
            {
                string s = pool[r.RangeInclusive(0, pool.Count - 1)];
                pool.Remove(s);
                picked.Add(s);
            }
            return picked;
        }

        public static void Ensure(GameComponent_Civilizations gc, Civilization c)
        {
            if (!Applies(c) || c.society.Count > 0) return;
            UniverseRand r = new UniverseRand(UniverseRand.Hash(GameComponent_Universe.Instance?.universeSeed ?? 0, c.id, 7177, 31));
            string main = c.lineage.NullOrEmpty() ? Human : c.lineage;
            List<string> minor = Minorities(gc, c, r);
            float mainShare = minor.Count == 0 ? 1f : MainShare(c);
            float[] strata = StrataFor(c);
            bool phobic = c.xeno?.defName == "Rimverse_Policy_Xenophobia";
            AddSpecies(c, main, mainShare, strata, r, false);
            for (int i = 0; i < minor.Count; i++)
            {
                float share = (1f - mainShare) * (i == 0 ? 0.65f : 0.35f);
                if (minor.Count == 1) share = 1f - mainShare;
                AddSpecies(c, minor[i], share, strata, r, phobic);
            }
            Normalize(c);
        }

        private static void AddSpecies(Civilization c, string species, float share, float[] strata, UniverseRand r, bool oppressed)
        {
            for (int s = 0; s < 4; s++)
            {
                float w = strata[s];
                if (oppressed) w = s == 3 ? w * 2.5f : s == 0 ? w * 0.2f : w;
                c.society.Add(new PopGroup { species = species, stratum = (PopStratum)s, ideology = s == 0 ? c.ideology?.defName : RollIdeology(c, r), share = share * w });
            }
        }

        public static void Normalize(Civilization c)
        {
            c.society.RemoveAll(g => g == null || g.share <= 0.0005f);
            float total = c.society.Sum(g => g.share);
            if (total <= 0f) return;
            foreach (PopGroup g in c.society) g.share /= total;
        }

        public static float SpeciesShare(Civilization c, string species) => c.society.Where(g => g.species == species).Sum(g => g.share);

        public static float StratumShare(Civilization c, PopStratum s) => c.society.Where(g => g.stratum == s).Sum(g => g.share);

        public static void Step(GameComponent_Civilizations gc, Civilization c, float years, UniverseRand r)
        {
            if (!Applies(c)) return;
            Ensure(gc, c);
            if (c.society.Count == 0) return;
            string main = c.lineage.NullOrEmpty() ? Human : c.lineage;
            string x = c.xeno?.defName ?? "";
            float drift = x == "Rimverse_Policy_Xenophobia" ? -0.03f : x == "Rimverse_Policy_Xenophilia" || x == "Rimverse_Policy_XenoUnity" ? 0.02f : 0f;
            bool hard = c.Stock(CivResource.Food) <= 0f || c.stability < 30f;
            float lift = c.stability >= 60f && !hard ? 0.04f : hard ? -0.05f : 0f;
            foreach (PopGroup g in c.society)
            {
                if (g.species != main) g.share *= Mathf.Max(0.2f, 1f + drift * years);
                if (g.stratum == PopStratum.Underclass) g.share *= Mathf.Max(0.3f, 1f - lift * years);
                if (g.stratum == PopStratum.Workers) g.share *= 1f + lift * years * 0.4f;
                if (g.stratum != PopStratum.Elite && r.Range(0f, 1f) < 0.08f * years) g.ideology = RollIdeology(c, r);
                if (g.stratum == PopStratum.Elite && c.ideology != null && r.Range(0f, 1f) < 0.2f * years) g.ideology = c.ideology.defName;
            }
            Normalize(c);
            float under = StratumShare(c, PopStratum.Underclass);
            float minority = 1f - SpeciesShare(c, main);
            float dissent = c.ideology == null ? 0f : c.society.Where(g => g.ideology != c.ideology.defName).Sum(g => g.share);
            float delta = -(under - 0.2f) * 12f * years;
            if (x == "Rimverse_Policy_Xenophobia") delta -= minority * 15f * years;
            if (x == "Rimverse_Policy_XenoUnity") delta += minority * 6f * years;
            c.stability = Mathf.Clamp(c.stability + delta, 0f, 100f);
            if (dissent > 0.6f) c.legitimacy = Mathf.Clamp(c.legitimacy - (dissent - 0.6f) * 10f * years, 0f, 100f);
            foreach (IGrouping<string, PopGroup> grp in c.society.Where(g => !g.ideology.NullOrEmpty()).GroupBy(g => g.ideology))
            {
                float target = grp.Sum(g => g.share) * 100f;
                float now = c.ideologySupport.TryGetValue(grp.Key, out float v) ? v : 0f;
                if (c.ideologySupport.ContainsKey(grp.Key)) c.ideologySupport[grp.Key] = Mathf.Clamp(Mathf.Lerp(now, target, Mathf.Min(1f, 0.05f * years)), 1f, 99f);
            }
            if (c.groupMood.ContainsKey(InterestGroup.Workers)) c.groupMood[InterestGroup.Workers] = Mathf.Clamp(c.groupMood[InterestGroup.Workers] - (under - 0.2f) * 20f * years, 0f, 100f);
        }

        public static string PickLineage(Civilization c)
        {
            if (c.society.Count == 0) return c.lineage.NullOrEmpty() || !Rand.Chance(0.7f) ? null : c.lineage;
            string main = c.lineage.NullOrEmpty() ? Human : c.lineage;
            PopGroup g = c.society.RandomElementByWeight(p => p.share);
            if (g.species == Human) return null;
            if (g.species == main && !Rand.Chance(0.7f)) return null;
            return g.species;
        }

        public static string SpeciesLabel(string species)
        {
            if (species == Human) return "Rimverse_SpeciesHuman".Translate();
            return DefDatabase<HediffDef>.GetNamedSilentFail(species)?.label ?? species;
        }

        public static IEnumerable<string> Lines(Civilization c, int max)
        {
            foreach (PopGroup g in c.society.OrderByDescending(p => p.share).Take(max))
            {
                string ideo = g.ideology.NullOrEmpty() ? "-" : DefDatabase<PolicyDef>.GetNamedSilentFail(g.ideology)?.label ?? g.ideology;
                yield return "Rimverse_SocietyGroup".Translate(SpeciesLabel(g.species), ("Rimverse_Stratum_" + g.stratum).Translate(), ideo, g.share.ToStringPercent("0.#"));
            }
        }
    }
}
