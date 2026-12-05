using AntimatterAnnihilation.AI;
using HarmonyLib;
using Verse;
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
}
