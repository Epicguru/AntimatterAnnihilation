using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// Something that is updated and drawn every frame (not every tick).
    /// </summary>
    public interface IFrameEffect
    {
        Map Map { get; }

        /// <summary>
        /// Called once per frame for every registered effect.
        /// </summary>
        /// <param name="deltaTime">Real time since the last frame, in seconds.</param>
        /// <param name="visible">True if the effect's map is currently being drawn. Only draw when this is true.</param>
        void FrameUpdate(float deltaTime, bool visible);
    }

    /// <summary>
    /// Updates and draws all <see cref="IFrameEffect"/>s. Runs after each map's update, so nothing needs to be saved with the map.
    /// </summary>
    public static class EffectDrawer
    {
        private static readonly List<IFrameEffect> effects = new List<IFrameEffect>();
        private static readonly List<IFrameEffect> scratch = new List<IFrameEffect>();
        private static int lastFrame = -1;

        private static readonly float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
        // Squashes the effect onto a single plane above the map. The camera looks straight down and the effect shaders ignore depth,
        // so this looks the same as the full 3D shape, but it can never be clipped by the camera's near and far planes.
        private static readonly Matrix4x4 flatten = Matrix4x4.TRS(new Vector3(0f, altitude, 0f), Quaternion.identity, new Vector3(1f, 0.001f, 1f));

        public static void Register(IFrameEffect effect)
        {
            if (effect != null && !effects.Contains(effect))
                effects.Add(effect);
        }

        public static void Unregister(IFrameEffect effect)
        {
            effects.Remove(effect);
        }

        /// <summary>
        /// Draws a mesh for one frame. <paramref name="matrix"/> is the effect's world matrix, the same as the old Unity transform.
        /// </summary>
        public static void Draw(Mesh mesh, Matrix4x4 matrix, Material material)
        {
            if (mesh == null || material == null)
                return;

            Graphics.DrawMesh(mesh, flatten * matrix, material, 0);
        }

        private static void UpdateFor(Map map)
        {
            // Map.MapUpdate runs once per map each frame: real time only needs to be read once per frame.
            float dt = Time.deltaTime;
            if (Time.frameCount != lastFrame)
            {
                lastFrame = Time.frameCount;
                RemoveDead();
            }

            bool visible = WorldRendererUtility.DrawingMap && Find.CurrentMap == map;

            scratch.Clear();
            foreach (var effect in effects)
            {
                if (effect.Map == map)
                    scratch.Add(effect);
            }

            foreach (var effect in scratch)
            {
                try
                {
                    effect.FrameUpdate(dt, visible);
                }
                catch (System.Exception e)
                {
                    Log.ErrorOnce($"[AntimatterAnnihilation] Exception updating effect {effect.GetType().Name}: {e}", effect.GetHashCode());
                }
            }
            scratch.Clear();
        }

        private static void RemoveDead()
        {
            // Effects whose map has gone (for example after returning to the main menu) are dropped.
            effects.RemoveAll(e => e.Map == null || e.Map.Disposed || !Find.Maps.Contains(e.Map));
        }

        [HarmonyPatch(typeof(Map), nameof(Map.MapUpdate))]
        private static class Patch_MapUpdate
        {
            [HarmonyPriority(Priority.Low)]
            private static void Postfix(Map __instance)
            {
                if (EffectAssets.Loaded)
                    UpdateFor(__instance);
            }
        }
    }
}
