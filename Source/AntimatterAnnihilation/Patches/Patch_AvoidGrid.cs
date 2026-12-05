using AntimatterAnnihilation.AI;
using HarmonyLib;
using Verse;
using RimWorld;
using Verse.AI;

namespace AntimatterAnnihilation.Patches
{
    /// <summary>
    /// Since Rimworld 1.6 pawns no longer use a ByteGrid avoid grid.
    /// Instead, the antimatter avoidance is applied as a path grid customizer when the path request is created.
    /// </summary>
    [HarmonyPatch(typeof(PathRequest), MethodType.Constructor, new[]
    {
        typeof(Map), typeof(IntVec3), typeof(LocalTargetInfo), typeof(IntVec3?), typeof(TraverseParms), typeof(PathFinderCostTuning),
        typeof(PathEndMode), typeof(Pawn), typeof(int), typeof(int), typeof(int), typeof(PathRequest.IPathGridCustomizer)
    })]
    static class Patch_AvoidGrid
    {
        [HarmonyPriority(Priority.Last)]
        static void Prefix(Pawn pawn, ref PathRequest.IPathGridCustomizer customizer)
        {
            if(Settings.EnableCustomPathfinding)
                AI_AvoidGrid.TryApplyCustomizer(pawn, ref customizer);
        }
    }

    /// <summary>
    /// Pawns only look for a new path when something on their current path changes, such as a cell becoming impassable or dangerous.
    /// Marking avoided cells (beams) as known danger makes pawns that are already walking through a beam find a new path around it.
    /// It also stops pawns picking beam cells as places to wander to or stand at.
    /// </summary>
    [HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.KnownDangerAt))]
    static class Patch_KnownDangerAt
    {
        static void Postfix(IntVec3 c, Map map, Pawn forPawn, ref bool __result)
        {
            if (!__result && AI_AvoidGrid.IsAvoidedFor(c, map, forPawn))
                __result = true;
        }
    }
}
