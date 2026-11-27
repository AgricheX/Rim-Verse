using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public static class CivOfficials
    {
        public static bool Imperial(Civilization c)
        {
            if (c == null || c.dead || c.lore == LoreKind.Mechanoids) return false;
            if (c.lore == LoreKind.Empire) return true;
            string g = c.government?.defName ?? "";
            return g == "Rimverse_Policy_StellarEmpire" || g.Contains("Monarchy") || g == "Rimverse_Policy_Chiefdom";
        }

        public static string NewName()
        {
            string first = PawnNameDatabaseShuffled.BankOf(PawnNameCategory.HumanStandard).GetName(PawnNameSlot.First, Rand.Bool ? Gender.Male : Gender.Female);
            string last = PawnNameDatabaseShuffled.BankOf(PawnNameCategory.HumanStandard).GetName(PawnNameSlot.Last);
            return first + " " + last;
        }

        public static void Ensure(Civilization c)
        {
            if (!Imperial(c)) return;
            foreach (CivPlanet p in c.planets)
            {
                if (p.consul.NullOrEmpty())
                {
                    p.consul = NewName();
                    p.consulTrait = Rand.RangeInclusive(0, 2);
                }
                if (!c.stellarchs.ContainsKey(p.systemKey)) c.stellarchs[p.systemKey] = NewName();
            }
            foreach (string k in c.stellarchs.Keys.ToList()) if (!c.planets.Any(p => p.systemKey == k)) c.stellarchs.Remove(k);
        }

        public static void Step(Civilization c, float years)
        {
            if (!Imperial(c)) return;
            Ensure(c);
            foreach (CivPlanet p in c.planets)
            {
                switch (p.consulTrait)
                {
                    case 0: p.loyalty = Mathf.Clamp(p.loyalty + 3f * years, 0f, 100f); break;
                    case 1: p.loyalty = Mathf.Clamp(p.loyalty - 2f * years, 0f, 100f); break;
                    case 2: c.treasury = Mathf.Max(0f, c.treasury - p.population * 0.5f * years); break;
                }
                if (Rand.Chance(Mathf.Min(0.5f, 0.06f * years)))
                {
                    p.consul = NewName();
                    p.consulTrait = c.legitimacy >= 60f ? (Rand.Chance(0.6f) ? 0 : 2) : Rand.RangeInclusive(0, 2);
                }
            }
            foreach (string k in c.stellarchs.Keys.ToList()) if (Rand.Chance(Mathf.Min(0.5f, 0.03f * years))) c.stellarchs[k] = NewName();
        }

        public static float DefenseFactor(Civilization c, string systemKey) => Imperial(c) && c.stellarchs.ContainsKey(systemKey) ? 1.15f : 1f;

        public static IEnumerable<string> Lines(Civilization c, int max)
        {
            GameComponent_Universe u = GameComponent_Universe.Instance;
            int n = 0;
            foreach (KeyValuePair<string, string> kv in c.stellarchs)
            {
                if (n++ >= max) yield break;
                string sys = u?.GetSystem(StarSystemId.FromKey(kv.Key))?.name ?? "?";
                yield return "Rimverse_StellarchLine".Translate(kv.Value, sys);
                foreach (CivPlanet p in c.planets.Where(x => x.systemKey == kv.Key && !x.consul.NullOrEmpty()))
                {
                    yield return "  " + "Rimverse_ConsulLine".Translate(p.consul, ("Rimverse_ConsulTrait_" + p.consulTrait).Translate(), p.loyalty.ToString("0"));
                }
            }
        }
    }
}
