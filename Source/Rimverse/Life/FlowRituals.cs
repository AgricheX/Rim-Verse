using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Rimverse
{
    public class GatheringWorker_FlowRitual : GatheringWorker
    {
        protected override LordJob CreateLordJob(IntVec3 spot, Pawn organizer) => new LordJob_FlowRitual(spot, organizer, def);

        protected override bool TryFindGatherSpot(Pawn organizer, out IntVec3 spot)
        {
            Map map = organizer.Map;
            return CellFinder.TryFindRandomReachableNearbyCell(organizer.Position, map, 6, TraverseParms.For(organizer), c => c.Standable(map) && !c.IsForbidden(organizer) && c.GetRoom(map) == organizer.GetRoom(), null, out spot);
        }

        public override bool CanExecute(Map map, Pawn organizer = null)
        {
            if (organizer == null || !FlowRituals.CanLead(organizer, def)) return false;
            return base.CanExecute(map, organizer);
        }
    }

    public class LordJob_FlowRitual : LordJob_Joinable_Party
    {
        public LordJob_FlowRitual()
        {
        }

        public LordJob_FlowRitual(IntVec3 spot, Pawn organizer, GatheringDef def) : base(spot, organizer, def)
        {
        }

        protected override ThoughtDef AttendeeThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimverse_FlowRitualAttended") ?? ThoughtDefOf.AttendedParty;

        protected override ThoughtDef OrganizerThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("Rimverse_FlowRitualLed") ?? ThoughtDefOf.AttendedParty;

        public override StateGraph CreateGraph()
        {
            StateGraph g = base.CreateGraph();
            if (g.transitions.Count > 1) g.transitions[1].AddPreAction(new TransitionAction_Custom(() => FlowRituals.Outcome(gatheringDef, organizer, lord.ownedPawns.ToList(), spot, Map)));
            return g;
        }
    }

    public static class FlowRituals
    {
        public const string Awakening = "Rimverse_FlowAwakeningRitual";
        public const string BladeForge = "Rimverse_BladeForgeRitual";

        public static bool CanLead(Pawn p, GatheringDef def)
        {
            if (!FlowUtility.Enabled || p == null || !p.IsColonistPlayerControlled || FlowUtility.Side(p) == FlowSide.None) return false;
            if (def.defName == BladeForge) return FlowDepth.Level(p) >= 3 && ShardNear(p) != null;
            return true;
        }

        public static Thing ShardNear(Pawn p)
        {
            ThingDef shard = DefDatabase<ThingDef>.GetNamedSilentFail("Rimverse_ResonanceShard");
            if (shard == null || !p.Spawned) return null;
            if (p.inventory?.innerContainer != null) foreach (Thing t in p.inventory.innerContainer) if (t.def == shard) return t;
            return GenClosest.ClosestThing_Global_Reachable(p.Position, p.Map, p.Map.listerThings.ThingsOfDef(shard), PathEndMode.Touch, TraverseParms.For(p), 20f);
        }

        public static bool Believer(Pawn p)
        {
            if (!ModsConfig.IdeologyActive || p.Ideo == null) return false;
            return p.Ideo.memes.Any(m => m.defName == "Rimverse_GreatFlowMeme");
        }

        public static void Outcome(GatheringDef def, Pawn organizer, List<Pawn> pawns, IntVec3 spot, Map map)
        {
            if (def == null || organizer == null || organizer.Dead) return;
            FlowSide side = FlowUtility.Side(organizer);
            if (def.defName == Awakening)
            {
                int woke = 0;
                foreach (Pawn p in pawns)
                {
                    if (p == organizer || p.Dead) continue;
                    if (FlowDepth.Latent(p) && Rand.Chance(Believer(p) ? 0.7f : 0.45f))
                    {
                        FlowDepth.AwakenLatent(p, "Rimverse_FlowRitualReason");
                        woke++;
                    }
                    else if (FlowUtility.Side(p) != FlowSide.None) FlowDepth.Data(p)?.GainXp(Believer(p) ? 120f : 80f);
                }
                FlowDepth.Data(organizer)?.GainXp(150f + 50f * woke);
                Find.LetterStack.ReceiveLetter("Rimverse_LetterFlowRitualLabel".Translate(), "Rimverse_LetterFlowAwakeningDone".Translate(organizer.Named("PAWN"), woke), woke > 0 ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent, new TargetInfo(spot, map));
                return;
            }
            if (def.defName == BladeForge)
            {
                Thing shard = ShardNear(organizer);
                ThingDef blade = DefDatabase<ThingDef>.GetNamedSilentFail("Rimverse_BeamBlade");
                if (shard == null || blade == null)
                {
                    Messages.Message("Rimverse_MsgBladeForgeNoShard".Translate(), new TargetInfo(spot, map), MessageTypeDefOf.NegativeEvent, false);
                    return;
                }
                if (shard.stackCount > 1) shard.SplitOff(1).Destroy();
                else shard.Destroy();
                Thing made = ThingMaker.MakeThing(blade, blade.MadeFromStuff ? GenStuff.DefaultStuffFor(blade) : null);
                CompQuality q = made.TryGetComp<CompQuality>();
                if (q != null)
                {
                    int lvl = FlowDepth.Level(organizer);
                    QualityCategory qc = lvl >= 8 ? QualityCategory.Legendary : lvl >= 6 ? QualityCategory.Masterwork : lvl >= 4 ? QualityCategory.Excellent : QualityCategory.Good;
                    q.SetQuality(qc, ArtGenerationContext.Colony);
                }
                CompBladeCrystal crystal = made.TryGetComp<CompBladeCrystal>();
                if (crystal != null && side == FlowSide.Rupture) crystal.crystal = CompBladeCrystal.Colors.Length - 1;
                GenPlace.TryPlaceThing(made, spot, map, ThingPlaceMode.Near);
                FlowDepth.Data(organizer)?.GainXp(200f);
                Find.LetterStack.ReceiveLetter("Rimverse_LetterFlowRitualLabel".Translate(), "Rimverse_LetterBladeForgeDone".Translate(organizer.Named("PAWN"), made.LabelCap), LetterDefOf.PositiveEvent, made);
            }
        }

        public static IEnumerable<GatheringDef> Rituals()
        {
            GatheringDef a = DefDatabase<GatheringDef>.GetNamedSilentFail(Awakening);
            GatheringDef b = DefDatabase<GatheringDef>.GetNamedSilentFail(BladeForge);
            if (a != null) yield return a;
            if (b != null) yield return b;
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_FlowRitualGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Pawn __instance)
        {
            foreach (Gizmo g in values) yield return g;
            if (!FlowUtility.Enabled || !__instance.IsColonistPlayerControlled || !__instance.Spawned || __instance.Drafted || FlowUtility.Side(__instance) == FlowSide.None) yield break;
            Pawn p = __instance;
            yield return new Command_Action
            {
                defaultLabel = "Rimverse_CmdFlowRitual".Translate(),
                defaultDesc = "Rimverse_CmdFlowRitualDesc".Translate(),
                icon = TexCommand.Attack,
                action = () =>
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    foreach (GatheringDef d in FlowRituals.Rituals())
                    {
                        GatheringDef def = d;
                        bool ok = def.Worker.CanExecute(p.Map, p);
                        string label = def.LabelCap;
                        if (!ok) label += " (" + ("Rimverse_FlowRitualCant_" + def.defName).Translate() + ")";
                        opts.Add(new FloatMenuOption(label, ok ? () => def.Worker.TryExecute(p.Map, p) : (System.Action)null));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
            };
        }
    }
}
