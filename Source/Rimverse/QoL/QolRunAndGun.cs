using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Rimverse
{
    public class GameComponent_QolRunAndGun : GameComponent
    {
        public const float AccuracyFactor = 0.75f;
        public HashSet<int> pawns = new HashSet<int>();
        private List<int> saved = new List<int>();

        public GameComponent_QolRunAndGun(Game game)
        {
        }

        public static GameComponent_QolRunAndGun Instance => Current.Game?.GetComponent<GameComponent_QolRunAndGun>();

        public static bool Active(Pawn p)
        {
            GameComponent_QolRunAndGun c = Instance;
            return c != null && c.pawns.Count > 0 && p != null && c.pawns.Contains(p.thingIDNumber) && QolFeatures.IsEnabled("Rimverse_Qol_RunAndGun");
        }

        public static bool Moving(Pawn p) => p.Spawned && p.pather != null && p.pather.Moving && p.Drafted;

        public static Verb RangedVerb(Pawn p)
        {
            Verb v = p.equipment?.PrimaryEq?.PrimaryVerb;
            if (v == null || v.verbProps.IsMeleeAttack || !v.Available()) return null;
            if (v.verbProps.defaultProjectile?.projectile?.explosionRadius > 2f) return null;
            return v;
        }

        public override void GameComponentTick()
        {
            if (pawns.Count == 0 || Find.TickManager.TicksGame % 15 != 7 || !QolFeatures.IsEnabled("Rimverse_Qol_RunAndGun")) return;
            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                IReadOnlyList<Pawn> list = maps[m].mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < list.Count; i++)
                {
                    Pawn p = list[i];
                    if (!pawns.Contains(p.thingIDNumber) || !Moving(p) || p.stances.curStance is Stance_Busy || p.Downed) continue;
                    Verb v = RangedVerb(p);
                    if (v == null) continue;
                    if (AttackTargetFinder.BestShootTargetFromCurrentPosition(p, TargetScanFlags.NeedLOSToAll | TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable, null, 0f, v.verbProps.range) is Thing t)
                    {
                        v.TryStartCastOn(t);
                    }
                }
            }
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) saved = new List<int>(pawns);
            Scribe_Collections.Look(ref saved, "pawns", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) pawns = saved != null ? new HashSet<int>(saved) : new HashSet<int>();
        }
    }

    [HarmonyPatch(typeof(Pawn_StanceTracker), nameof(Pawn_StanceTracker.FullBodyBusy), MethodType.Getter)]
    public static class Patch_QolRunAndGunBusy
    {
        public static void Postfix(Pawn_StanceTracker __instance, ref bool __result)
        {
            if (!__result) return;
            GameComponent_QolRunAndGun c = GameComponent_QolRunAndGun.Instance;
            if (c == null || c.pawns.Count == 0) return;
            Pawn p = __instance.pawn;
            if (p == null || !c.pawns.Contains(p.thingIDNumber) || __instance.stunner.Stunned) return;
            if (!(__instance.curStance is Stance_Warmup) && !(__instance.curStance is Stance_Cooldown)) return;
            if (!GameComponent_QolRunAndGun.Moving(p) || !QolFeatures.IsEnabled("Rimverse_Qol_RunAndGun")) return;
            __result = false;
        }
    }

    [HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor))]
    public static class Patch_QolRunAndGunAccuracy
    {
        private static readonly AccessTools.StructFieldRef<ShotReport, float> factor = AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromShooterAndDist");

        public static void Postfix(Thing caster, ref ShotReport __result)
        {
            if (!(caster is Pawn p) || !GameComponent_QolRunAndGun.Active(p) || !GameComponent_QolRunAndGun.Moving(p)) return;
            factor(ref __result) *= GameComponent_QolRunAndGun.AccuracyFactor;
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_QolRunAndGunGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Pawn __instance)
        {
            foreach (Gizmo g in values) yield return g;
            if (!__instance.Drafted || !__instance.IsColonistPlayerControlled || !QolFeatures.IsEnabled("Rimverse_Qol_RunAndGun")) yield break;
            if (GameComponent_QolRunAndGun.RangedVerb(__instance) == null) yield break;
            GameComponent_QolRunAndGun c = GameComponent_QolRunAndGun.Instance;
            if (c == null) yield break;
            int id = __instance.thingIDNumber;
            yield return new Command_Toggle
            {
                defaultLabel = "Rimverse_CmdRunAndGun".Translate(),
                defaultDesc = "Rimverse_CmdRunAndGunDesc".Translate(GameComponent_QolRunAndGun.AccuracyFactor.ToStringPercent()),
                icon = TexCommand.Attack,
                isActive = () => c.pawns.Contains(id),
                toggleAction = () => { if (!c.pawns.Remove(id)) c.pawns.Add(id); }
            };
        }
    }
}
