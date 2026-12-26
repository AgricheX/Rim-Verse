using RimWorld;
using Rimverse.Travel;
using UnityEngine;
using Verse;

namespace Rimverse.Testing
{
    public class MainTabWindow_StageTests : MainTabWindow
    {
        private string seedText;
        private Vector2 scroll;
        private float contentHeight = 640f;

        public override Vector2 RequestedTabSize => new Vector2(560f, 640f);

        public override void PreOpen()
        {
            base.PreOpen();
            seedText ??= Rand.Range(1, 1000000).ToString();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Rect view = new Rect(0f, 0f, inRect.width - 20f, contentHeight);
            Widgets.BeginScrollView(inRect, ref scroll, view);
            Listing_Standard list = new Listing_Standard();
            list.Begin(new Rect(0f, 0f, view.width, 10000f));
            Text.Font = GameFont.Medium;
            list.Label("Rimverse_TestsTitle".Translate());
            Text.Font = GameFont.Small;
            if (!FrameworkContract.Satisfied)
            {
                list.Label("Rimverse_FrameworkMissing".Translate(FrameworkContract.MissingList));
            }
            else
            {
                RimverseShip ship = StageTests.Ship;
                if (ship == null)
                {
                    DrawCreation(list);
                }
                else
                {
                    DrawShip(list, ship);
                }
                DrawVehicles(list);
            }
            contentHeight = list.CurHeight + 12f;
            list.End();
            Widgets.EndScrollView();
        }

        private static void DrawCreation(Listing_Standard list)
        {
            list.Label("Rimverse_CreateShipInfo".Translate());
            if (list.ButtonText("Rimverse_CreateShip".Translate()))
            {
                StageTests.CreateShip();
            }
        }

        private void DrawShip(Listing_Standard list, RimverseShip ship)
        {
            list.Label(ship.VoyageStatus());
            list.Gap(6f);
            if (list.ButtonText("Rimverse_LookAtShip".Translate()))
            {
                CameraJumper.TryJump(ship.Map.Center, ship.Map);
            }
            if (list.ButtonText("Rimverse_BoardSelected".Translate()))
            {
                StageTests.BoardSelected(ship);
            }
            Header(list, "Rimverse_HeaderSeed");
            seedText = list.TextEntryLabeled("Rimverse_SeedLabel".Translate(), seedText);
            if (list.ButtonText("Rimverse_RandomSeed".Translate()))
            {
                seedText = Rand.Range(1, 1000000).ToString();
            }
            bool valid = uint.TryParse(seedText, out uint seed);
            if (valid)
            {
                list.Label(Describe(SeededSystem.Generate(seed)));
            }
            else
            {
                list.Label("Rimverse_SeedInvalid".Translate());
            }
            if (ship.Busy)
            {
                list.Label("Rimverse_AlreadyTravelling".Translate());
                if (ship.phase == VoyagePhase.Charging && list.ButtonText("Rimverse_CommandCancelJump".Translate()))
                {
                    ship.CancelCharging();
                }
            }
            else
            {
                if (valid && list.ButtonText("Rimverse_WarpToSeed".Translate()))
                {
                    StageTests.TravelToSeed(ship, seed, false);
                }
                if (valid && list.ButtonText("Rimverse_VoidToSeed".Translate(StageTests.VoidDays.ToString("0"))))
                {
                    StageTests.TravelToSeed(ship, seed, true);
                }
                DrawKnownStops(list, ship);
            }
            string problem = FrameworkLink.LastFreezeProblem();
            if (!problem.NullOrEmpty())
            {
                list.Label("Rimverse_FreezeProblem".Translate(problem));
            }
        }

        private static void DrawKnownStops(Listing_Standard list, RimverseShip ship)
        {
            Header(list, "Rimverse_HeaderKnown");
            string here = FrameworkLink.StopAt(ship.Tile)?.systemDefName;
            foreach (VoyageStop stop in ship.visited)
            {
                if (stop.systemDefName == here)
                {
                    list.Label("Rimverse_KnownHere".Translate(stop.label));
                    continue;
                }
                string state = FrameworkLink.IsFrozen(stop) ? "Rimverse_StateFrozen".Translate() : "Rimverse_StateActive".Translate();
                bool isHome = stop.systemDefName == ship.home?.systemDefName;
                string label = isHome ? "Rimverse_ReturnHome".Translate(stop.label, state) : "Rimverse_ReturnTo".Translate(stop.label, state);
                if (list.ButtonText(label))
                {
                    StageTests.Travel(ship, stop, false);
                    return;
                }
            }
        }

        private static void DrawVehicles(Listing_Standard list)
        {
            Header(list, "Rimverse_HeaderVehicles");
            if (list.ButtonText("Rimverse_SpawnRover".Translate()))
            {
                StageTests.SpawnVehicle(RimverseDefOf.RV_ExplorerRover);
            }
            if (list.ButtonText("Rimverse_SpawnShuttle".Translate()))
            {
                StageTests.SpawnVehicle(RimverseDefOf.RV_LandingShuttle);
            }
        }

        private static void Header(Listing_Standard list, string key)
        {
            list.GapLine(18f);
            list.Label(("<b>" + key.Translate() + "</b>"));
        }

        private static string Describe(SeededSystem system)
        {
            string text = "Rimverse_SystemSummary".Translate(system.name, system.spectralLetter, system.temperatureK.ToString("0"), system.worlds.Count);
            foreach (SeededWorld world in system.worlds)
            {
                string line = "Rimverse_WorldLine".Translate(world.name, ("Rimverse_World" + world.kind).Translate(), world.distanceAu.ToString("0.00"));
                text += "\n" + line + (world.landing ? " " + "Rimverse_WorldLanding".Translate() : TaggedString.Empty);
            }
            return text;
        }
    }
}
