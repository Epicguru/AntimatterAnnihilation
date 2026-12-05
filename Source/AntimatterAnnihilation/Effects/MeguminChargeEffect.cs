using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// Particles drawn in towards the MEG-umin while it powers up. Recreates the old MegCharge prefab.
    /// </summary>
    public class MeguminChargeEffect : IFrameEffect
    {
        public Map Map { get; }
        public bool IsEmitting => emitter.IsEmitting;

        private readonly ParticleEmitter emitter;

        public MeguminChargeEffect(Map map, Vector3 position)
        {
            Map = map;
            emitter = new ParticleEmitter
            {
                Duration = 5f,
                Position = position,
                Rotation = Quaternion.Euler(90f, 0f, 0f),
                StartLifetime = new Vector2(2f, 2f),
                StartSpeed = new Vector2(-3f, -3f),
                StartSize = new Vector2(0.3f, 0.5f),
                StartColorA = new Color(1f, 0.634f, 0f, 1f),
                StartColorB = new Color(0.865f, 1f, 0f, 1f),
                RateOverTime = 20f,
                Shape = ParticleEmitter.EmitShape.Circle,
                Radius = 7f,
                RadiusThickness = 0.5f,
                SizeOverLifetime = new EffectCurve(0f, 0f, 0.4118081f, 1f, 1f, 0.5687561f),
                AlphaOverLifetime = new EffectCurve(0f, 0f, 0.121f, 1f, 0.85f, 1f, 1f, 0f),
                SpeedModifier = new EffectCurve(0f, 1f, 1f, 0.03125f),
                TrailRatio = 0.3f,
                TrailLifetime = 1f,
                TrailMinVertexDistance = 0.2f,
                TrailSizeAffectsWidth = true,
                TrailWidth = new EffectCurve(0f, 0.10000038f, 1f, 0f),
                TrailAlphaOverTrail = new EffectCurve(0f, 1f, 0.729f, 1f, 1f, 0f),
                Material = EffectAssets.ParticleSoft,
                TrailMaterial = EffectAssets.ParticleSoft
            };
            EffectDrawer.Register(this);
        }

        public void Play() => emitter.Play();

        public void StopEmitting() => emitter.StopEmitting();

        public void StopAndClear()
        {
            emitter.StopEmitting();
            emitter.Clear();
        }

        public void Dispose()
        {
            StopAndClear();
            EffectDrawer.Unregister(this);
        }

        public void FrameUpdate(float deltaTime, bool visible)
        {
            emitter.Simulate(deltaTime);
            if (visible)
                emitter.Draw();
        }
    }
}
