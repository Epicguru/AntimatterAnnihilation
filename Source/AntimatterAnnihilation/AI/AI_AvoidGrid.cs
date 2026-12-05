using System;
using System.Collections.Generic;
using RimWorld;
using Unity.Collections;
using Verse;

namespace AntimatterAnnihilation.AI
{
    /// <summary>
    /// Note that this class doesn't write any data to avoid breaking game saves if the mod is removed.
    /// <para>
    /// Since Rimworld 1.6, pathfinding is grid-job based. This component acts as a path grid customizer
    /// that adds extra cost to cells that should be avoided (such as the antimatter beams).
    /// </para>
    /// </summary>
    public class AI_AvoidGrid : MapComponent, PathRequest.IPathGridCustomizer
    {
        public const byte WEIGHT_INJECTOR_BEAM = 250;
        public const byte WEIGHT_ENERGY_BEAM = 255;

        /// <summary>
        /// Vanilla multiplies avoid grid values by this amount when calculating path cost.
        /// The same multiplier is applied here, to keep the same behaviour as the old avoid grid.
        /// </summary>
        public const int AVOID_GRID_COST_MULTIPLIER = 8;

        private static AI_AvoidGrid lastGrid;

        public static bool PawnUsesAvoidance(Pawn pawn)
            => pawn != null && pawn.Spawned && !pawn.Dead && pawn.Faction != null && pawn.Faction.def.canUseAvoidGrid && ShouldFactionAvoid(pawn.Faction);

        /// <summary>
        /// True if the cell is being avoided (for example, it is in a beam) and the pawn uses the avoidance grid.
        /// Used to mark the cells as known danger, so that pawns that are already walking a path through a beam will find a new path.
        /// </summary>
        public static bool IsAvoidedFor(IntVec3 cell, Map map, Pawn pawn)
        {
            if (map == null || !Settings.EnableCustomPathfinding || !PawnUsesAvoidance(pawn) || !cell.InBounds(map))
                return false;

            var grid = lastGrid;
            if (grid == null || grid.map != map)
                lastGrid = grid = map.GetComponent<AI_AvoidGrid>();

            if (grid == null || !grid.HasAnyAvoidance || grid.buffer == null)
                return false;

            int index = map.cellIndices.CellToIndex(cell);
            return index < grid.buffer.Length && grid.buffer[index] > 0;
        }

        public static void TryApplyCustomizer(Pawn pawn, ref PathRequest.IPathGridCustomizer customizer)
        {
            if (!PawnUsesAvoidance(pawn))
                return;

            // If another customizer is already in use (vanilla or another mod), leave it alone.
            // Combining them would require allocating a new grid for each path request.
            if (customizer != null)
                return;

            var mapGrid = Ensure(pawn.Map);
            if (!mapGrid.HasAnyAvoidance)
                return;

            customizer = mapGrid;
        }

        private static bool ShouldFactionAvoid(Faction f)
        {
            // All factions currently avoid the laser beams.
            // Because they are very obvious and glow and shit. So everyone can see them.
            return true;
        }

        public static AI_AvoidGrid Ensure(Map m)
        {
            var current = m.GetComponent<AI_AvoidGrid>();
            if(current != null)
            {
                return current;
            }
            else
            {
                var newComp = new AI_AvoidGrid(m);
                m.components.Add(newComp);
                return newComp;
            }
        }

        public int RebuildInterval = 30; // Twice per second at normal speed;
        public List<IAvoidanceProvider> AvoidanceProviders = new List<IAvoidanceProvider>();
        public bool HasAnyAvoidance { get; private set; }

        private ushort[] buffer;
        private NativeArray<ushort> offsetGrid;
        private ulong tick;

        public AI_AvoidGrid(Map map) : base(map)
        {
        }

        public NativeArray<ushort> GetOffsetGrid()
        {
            EnsureGrid();
            return offsetGrid;
        }

        private void EnsureGrid()
        {
            int cellCount = map.cellIndices.NumGridCells;
            if (offsetGrid.IsCreated && offsetGrid.Length == cellCount)
                return;

            if (offsetGrid.IsCreated)
                offsetGrid.Dispose();

            buffer = new ushort[cellCount];
            offsetGrid = new NativeArray<ushort>(cellCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        }

        public override void MapComponentTick()
        {
            tick++;
            if(RebuildInterval <= 0 || tick % (ulong)RebuildInterval == 0)
            {
                Rebuild();
            }
        }

        public void Rebuild()
        {
            EnsureGrid();
            Array.Clear(buffer, 0, buffer.Length);
            bool any = false;

            foreach (var thing in AvoidanceProviders)
            {
                if (thing == null)
                    continue;

                foreach (var data in thing.GetAvoidance(this.map))
                {
                    if (!data.cell.InBounds(map))
                        continue;

                    int index = map.cellIndices.CellToIndex(data.cell);
                    ushort proposed = (ushort)(data.weight * AVOID_GRID_COST_MULTIPLIER);
                    if (proposed > buffer[index])
                    {
                        buffer[index] = proposed;
                        any = true;
                    }
                }
            }

            // Only write to the native grid if something changed, to avoid touching it while nothing needs avoiding.
            if (any || HasAnyAvoidance)
                offsetGrid.CopyFrom(buffer);

            HasAnyAvoidance = any;
        }

        public override void MapRemoved()
        {
            base.MapRemoved();

            if (offsetGrid.IsCreated)
                offsetGrid.Dispose();
            buffer = null;
            HasAnyAvoidance = false;
            if (lastGrid == this)
                lastGrid = null;
        }
    }
}
