using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public enum CompanySector
    {
        Shipping,
        Mining,
        Arms,
        Data,
        Biotech,
        Shipyard
    }

    public class Company : IExposable
    {
        public int id;
        public string name;
        public int homeCiv;
        public CompanySector sector;
        public float price = 100f;
        public int shares = 1000;
        public int playerShares;
        public float lastChange;
        public bool bankrupt;
        public List<int> branches = new List<int>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref homeCiv, "homeCiv");
            Scribe_Values.Look(ref sector, "sector");
            Scribe_Values.Look(ref price, "price", 100f);
            Scribe_Values.Look(ref shares, "shares", 1000);
            Scribe_Values.Look(ref playerShares, "playerShares");
            Scribe_Values.Look(ref lastChange, "lastChange");
            Scribe_Values.Look(ref bankrupt, "bankrupt");
            Scribe_Collections.Look(ref branches, "branches", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && branches == null) branches = new List<int>();
        }

        public bool PresentIn(int civ) => !bankrupt && (homeCiv == civ || branches.Contains(civ));

        public string SectorLabel => ("Rimverse_Sector_" + sector).Translate();
    }

    public class GameComponent_Companies : GameComponent
    {
        public const float DividendShare = 0.02f;
        public const int Lot = 10;
        private static readonly string[] Prefixes = { "Aurora", "Helix", "Vanguard", "Nadir", "Kestrel", "Orion", "Meridian", "Halcyon", "Corvid", "Tessera", "Zenith", "Lumen", "Obsidian", "Perihelion", "Sable", "Vesper", "Argent", "Cobalt", "Ember", "Solace" };
        private static readonly string[] Planned = { "Rimverse_Policy_Communism", "Rimverse_Policy_Planned", "Rimverse_Policy_PalaceEconomy", "Rimverse_Policy_Tributary", "Rimverse_Policy_Reciprocity" };

        public List<Company> companies = new List<Company>();
        public List<int> seeded = new List<int>();
        public int nextId = 1;
        public int lastQuadrum;

        public static GameComponent_Companies Instance => Current.Game?.GetComponent<GameComponent_Companies>();

        public GameComponent_Companies(Game game)
        {
        }

        public IEnumerable<Company> In(Civilization c) => companies.Where(x => x.PresentIn(c.id));

        public static bool Allows(Civilization c) => c != null && !c.dead && c.stage >= 8 && c.lore != LoreKind.Mechanoids && c.lore != LoreKind.Pirates && !Planned.Contains(c.economy?.defName ?? "");

        private static float SectorWeight(Civilization c, CompanySector s)
        {
            switch (s)
            {
                case CompanySector.Shipping: return c.HasCivic("Rimverse_Policy_CivicTraders") ? 3f : 1.4f;
                case CompanySector.Mining: return c.HasCivic("Rimverse_Policy_CivicBeltMiners") || c.economy?.defName == "Rimverse_Policy_AsteroidEconomy" ? 3f : 1f;
                case CompanySector.Arms: return c.HasCivic("Rimverse_Policy_CivicWarriorCulture") || c.HasCivic("Rimverse_Policy_CivicMercenaries") ? 2.5f : 0.8f;
                case CompanySector.Data: return c.HasCivic("Rimverse_Policy_CivicScholars") ? 2.5f : 0.8f;
                case CompanySector.Biotech: return c.lore == LoreKind.Glitterworld ? 2f : 0.7f;
                case CompanySector.Shipyard: return c.HasCivic("Rimverse_Policy_CivicShipwrights") ? 3f : 0.6f;
            }
            return 1f;
        }

        private void Seed(Civilization c)
        {
            seeded.Add(c.id);
            if (!Allows(c)) return;
            UniverseRand r = new UniverseRand(UniverseRand.Hash(GameComponent_Universe.Instance?.universeSeed ?? 0, c.id, 4411, 17));
            float corp = c.economy?.defName == "Rimverse_Policy_Corporatist" || (c.government?.defName ?? "").Contains("Corporat") ? 2f : 0f;
            int n = Mathf.Clamp(1 + (c.stage - 8) / 2 + (int)corp + (r.Range(0f, 1f) < 0.4f ? 1 : 0), 1, 5);
            List<CompanySector> all = System.Enum.GetValues(typeof(CompanySector)).Cast<CompanySector>().ToList();
            for (int i = 0; i < n; i++)
            {
                float total = all.Sum(s => SectorWeight(c, s));
                float roll = r.Range(0f, total);
                CompanySector pick = all[0];
                foreach (CompanySector s in all)
                {
                    roll -= SectorWeight(c, s);
                    if (roll <= 0f) { pick = s; break; }
                }
                Company co = new Company
                {
                    id = nextId++,
                    homeCiv = c.id,
                    sector = pick,
                    price = Mathf.Round(40f + c.stage * 12f + r.Range(0f, 60f)),
                    shares = 1000 * (1 + c.sizeClass / 40)
                };
                co.name = Prefixes[r.RangeInclusive(0, Prefixes.Length - 1)] + " " + ("Rimverse_CompanySuffix_" + pick).Translate();
                companies.Add(co);
            }
        }

        private static bool AtWar(Civilization c) => c.relations.Any(x => x.state == DiploState.War);

        private float Growth(GameComponent_Civilizations gc, Company co, Civilization home)
        {
            float g = 0.03f * (home.stability - 50f) / 50f + 0.01f * co.branches.Count;
            bool war = AtWar(home) || home.playerState == DiploState.War;
            switch (co.sector)
            {
                case CompanySector.Arms: g += war ? 0.05f : -0.01f; break;
                case CompanySector.Shipping: g += war ? -0.05f : home.HasCivic("Rimverse_Policy_CivicTraders") ? 0.02f : 0.005f; break;
                case CompanySector.Mining: g += home.Stock(CivResource.Metal) < 0f ? 0.03f : 0.01f; break;
                case CompanySector.Data: g += home.Modifier(CivStat.Research) / 1000f; break;
                case CompanySector.Biotech: g += home.Stock(CivResource.Food) <= 0f ? 0.04f : 0.005f; break;
                case CompanySector.Shipyard: g += war ? 0.03f : 0.005f; break;
            }
            if (OrbitalSiege.Besieged(home.capitalKey)) g -= 0.06f;
            return g + Rand.Range(-0.06f, 0.06f);
        }

        private void Quarter(GameComponent_Civilizations gc)
        {
            GameComponent_RimverseBank bank = GameComponent_RimverseBank.Instance;
            foreach (Company co in companies)
            {
                if (co.bankrupt) continue;
                Civilization home = gc.Civ(co.homeCiv);
                if (home == null || home.dead || co.price < 3f)
                {
                    co.bankrupt = true;
                    if (co.playerShares > 0) Find.LetterStack.ReceiveLetter("Rimverse_LetterCompanyBankruptLabel".Translate(), "Rimverse_LetterCompanyBankrupt".Translate(co.name, co.playerShares), LetterDefOf.NegativeEvent);
                    co.playerShares = 0;
                    continue;
                }
                co.branches.RemoveAll(b => { Civilization o = gc.Civ(b); return o == null || o.dead || o.RelationWith(home.id, false)?.state == DiploState.War; });
                float g = Growth(gc, co, home);
                co.lastChange = g;
                co.price = Mathf.Max(2f, co.price * (1f + g));
                if (Rand.Chance(0.15f + 0.05f * (home.stage - 8)))
                {
                    Civilization target = gc.Alive.Where(o => o != home && Allows(o) && !co.branches.Contains(o.id) && o.galaxy == home.galaxy && home.RelationWith(o.id, false)?.state != DiploState.War && gc.DistanceLy(home, o) <= GameComponent_Civilizations.RelationRangeLy).RandomElementWithFallback();
                    if (target != null) co.branches.Add(target.id);
                }
                float cap = co.price * co.shares;
                home.treasury += cap * 0.002f;
                foreach (int b in co.branches)
                {
                    Civilization o = gc.Civ(b);
                    if (o != null) o.treasury += cap * 0.0005f;
                }
                if (co.playerShares > 0 && bank != null && home.playerState != DiploState.War)
                {
                    float div = co.price * co.playerShares * DividendShare * Mathf.Clamp01(0.5f + g * 5f);
                    if (div >= 1f)
                    {
                        bank.Add(home, div);
                        Messages.Message("Rimverse_MsgDividend".Translate(co.name, div.ToString("0"), home.ShownName), MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            }
        }

        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (tick % GenDate.TicksPerDay != 777) return;
            GameComponent_Civilizations gc = GameComponent_Civilizations.Instance;
            if (gc == null || !gc.generated) return;
            foreach (Civilization c in gc.Known) if (!seeded.Contains(c.id)) Seed(c);
            int q = tick / GenDate.TicksPerQuadrum;
            if (q != lastQuadrum)
            {
                lastQuadrum = q;
                Quarter(gc);
            }
        }

        public void EnsureFor(Civilization c)
        {
            if (c != null && !seeded.Contains(c.id)) Seed(c);
        }

        public static AcceptanceReport CanDeal(Civilization c)
        {
            if (c == null || !c.known || c.Hostile || c.NoDiplomacy) return false;
            if (c.playerState == DiploState.War) return "Rimverse_CompanyWar".Translate();
            return true;
        }

        public bool Buy(Company co, Civilization c)
        {
            GameComponent_RimverseBank bank = GameComponent_RimverseBank.Instance;
            float cost = co.price * Lot;
            if (bank == null || bank.Balance(c) < cost || co.playerShares + Lot > co.shares / 2) return false;
            bank.Add(c, -cost);
            co.playerShares += Lot;
            co.price *= 1.003f;
            return true;
        }

        public bool Sell(Company co, Civilization c)
        {
            GameComponent_RimverseBank bank = GameComponent_RimverseBank.Instance;
            if (bank == null || co.playerShares < Lot) return false;
            bank.Add(c, co.price * Lot * 0.98f);
            co.playerShares -= Lot;
            co.price *= 0.997f;
            return true;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref companies, "companies", LookMode.Deep);
            Scribe_Collections.Look(ref seeded, "seeded", LookMode.Value);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            Scribe_Values.Look(ref lastQuadrum, "lastQuadrum");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (companies == null) companies = new List<Company>();
                if (seeded == null) seeded = new List<int>();
            }
        }
    }

    public class Window_Companies : Window
    {
        private readonly Civilization civ;
        private Vector2 scroll;

        public Window_Companies(Civilization civ)
        {
            this.civ = civ;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(720f, 520f);

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_Companies gc = GameComponent_Companies.Instance;
            GameComponent_RimverseBank bank = GameComponent_RimverseBank.Instance;
            gc?.EnsureFor(civ);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "Rimverse_CompaniesTitle".Translate(civ.Name));
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inRect.x, inRect.y + 36f, inRect.width, 24f), "Rimverse_CompaniesBalance".Translate((bank?.Balance(civ) ?? 0f).ToString("0")));
            List<Company> list = gc?.In(civ).ToList() ?? new List<Company>();
            AcceptanceReport deal = GameComponent_Companies.CanDeal(civ);
            Rect outer = new Rect(inRect.x, inRect.y + 64f, inRect.width, inRect.height - 64f);
            Rect view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(outer.height, list.Count * 58f + 30f));
            Widgets.BeginScrollView(outer, ref scroll, view);
            float y = 0f;
            if (list.Count == 0) Widgets.Label(new Rect(0f, 0f, view.width, 24f), "Rimverse_CompaniesNone".Translate());
            if (!deal.Accepted && !deal.Reason.NullOrEmpty())
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(0f, y, view.width, 24f), deal.Reason);
                GUI.color = Color.white;
                y += 26f;
            }
            foreach (Company co in list)
            {
                Rect row = new Rect(0f, y, view.width, 54f);
                Widgets.DrawMenuSection(row);
                Civilization home = GameComponent_Civilizations.Instance?.Civ(co.homeCiv);
                Widgets.Label(new Rect(row.x + 8f, row.y + 4f, 360f, 24f), co.name + " (" + co.SectorLabel + ")");
                GUI.color = co.lastChange >= 0f ? new Color(0.5f, 0.9f, 0.5f) : new Color(0.95f, 0.5f, 0.45f);
                Widgets.Label(new Rect(row.x + 8f, row.y + 28f, 360f, 24f), "Rimverse_CompanyLine".Translate(co.price.ToString("0.#"), co.lastChange.ToStringPercent("0.#"), co.branches.Count + 1, home?.ShownName ?? "?"));
                GUI.color = Color.white;
                Widgets.Label(new Rect(row.x + 370f, row.y + 4f, 150f, 48f), "Rimverse_CompanyOwned".Translate(co.playerShares, co.shares));
                if (deal.Accepted && home != null)
                {
                    if (Widgets.ButtonText(new Rect(row.xMax - 170f, row.y + 12f, 80f, 30f), "Rimverse_CompanyBuy".Translate(GameComponent_Companies.Lot)))
                    {
                        if (!gc.Buy(co, home)) Messages.Message("Rimverse_CompanyBuyFail".Translate(home.ShownName), MessageTypeDefOf.RejectInput, false);
                    }
                    if (co.playerShares > 0 && Widgets.ButtonText(new Rect(row.xMax - 86f, row.y + 12f, 80f, 30f), "Rimverse_CompanySell".Translate(GameComponent_Companies.Lot))) gc.Sell(co, home);
                }
                y += 58f;
            }
            Widgets.EndScrollView();
        }
    }
}
