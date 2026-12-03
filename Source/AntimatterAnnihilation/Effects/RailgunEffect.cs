using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// The antimatter railgun charge and shot. Recreates the old RailgunEffect prefab:
    /// while charging, particles are drawn in around the muzzle and along the line of fire;
    /// when fired, the beam and a glow strip appear and an explosion is spawned at the target.
    /// </summary>
    public class RailgunEffect : IFrameEffect
    {
        private const float BEAM_EXTRA_LENGTH = 3f;

        // The Shoot animation: the glow strip fades in and out every 0.6 seconds while the beam is shown.
        private const float SHOOT_PERIOD = 0.6f;
        private static readonly EffectCurve stripAlpha = new EffectCurve(0f, 0f, 0.13333334f, 0.5529412f, 0.36666667f, 0.5529412f, 0.6f, 0f);
        private static readonly EffectCurve stripGreen = new EffectCurve(0f, 0.6736777f, 0.13333334f, 1f);
        private static readonly EffectCurve stripBlue = new EffectCurve(0f, 1f, 0.13333334f, 0.8857316f);
        private static readonly Quaternion stripRot = new Quaternion(0f, 0f, 0.7071068f, 0.7071068f);

        public Map Map { get; private set; }

        private readonly ParticleEmitter inParticles;
        private readonly ParticleEmitter[] longParticles;
        private readonly Material stripMat;
        private Vector3 start, endPos;
        private Quaternion rotation = Quaternion.identity;
        private float length;
        private bool hidden;
        private bool shooting;
        private float shootTime;

        public RailgunEffect(Map map)
        {
            Map = map;

            // Particles drawn in towards the muzzle.
            inParticles = new ParticleEmitter
            {
                Duration = 5f,
                StartLifetime = new Vector2(1f, 1f),
                StartSpeed = new Vector2(-3f, -3f),
                StartSize = new Vector2(0.7f, 0.7f),
                StartColorA = new Color(1f, 0f, 0.937f, 1f),
                StartColorB = new Color(0f, 0.974f, 1f, 1f),
                RateOverTime = 20f,
                Shape = ParticleEmitter.EmitShape.Circle,
                Radius = 4.12f,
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

            // Particles on both sides of the line of fire, pushed in towards it.
            longParticles = new ParticleEmitter[2];
            for (int i = 0; i < 2; i++)
            {
                longParticles[i] = new ParticleEmitter
                {
                    Duration = 1.5f,
                    StartLifetime = new Vector2(1.5f, 1.5f),
                    StartSpeed = new Vector2(0f, 0f),
                    StartSize = new Vector2(0.5f, 0.5f),
                    StartColorA = new Color(0f, 1f, 0.991f, 1f),
                    StartColorB = new Color(0f, 1f, 0.991f, 1f),
                    RateOverTime = 20f,
                    Shape = ParticleEmitter.EmitShape.Rectangle,
                    RectangleSize = new Vector2(0.67f, 13f),
                    SizeOverLifetime = new EffectCurve(0f, 0f, 0.20232292f, 0.8499999f, 0.7397787f, 0.8499999f, 1f, 0f),
                    AlphaOverLifetime = new EffectCurve(0f, 0f, 0.109f, 1f, 0.812f, 1f, 1f, 0f),
                    SpeedModifier = new EffectCurve(0f, 1f, 0.2287739f, 0.022039339f, 1f, 0.003124237f),
                    Force = new Vector3(20f, 0f, 0f),
                    Material = i == 0 ? EffectAssets.ParticleSoft : EffectAssets.ParticleDefault
                };
            }

            stripMat = EffectAssets.MakeParticle(EffectAssets.StripGradientTex, "AA_RailgunStrip");

            hidden = false;
            Hide(true);
            EffectDrawer.Register(this);
        }

        public void Fire(float explosionSize)
        {
            shooting = true;
            shootTime = 0f;

            inParticles.StopEmitting();
            foreach (var part in longParticles)
                part.StopEmitting();

            if (explosionSize > 0)
                ExplosionEffectManager.Spawn(Map, endPos, explosionSize);
        }

        public void SetParticleRate(float perSecond)
        {
            foreach (var part in longParticles)
                part.RateOverTime = perSecond;
        }

        public void Show(Vector3 start, Vector3 end)
        {
            if (hidden)
            {
                inParticles.Play();
                foreach (var part in longParticles)
                    part.Play();
            }

            this.start = start;
            this.endPos = end;

            // Local +Y points back from the target, as in the old prefab.
            rotation = Quaternion.LookRotation(end - start, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
            length = (start - end).magnitude;
            UpdateEmitterTransforms();

            // Back to the charging state ("Reset" trigger in the old animator).
            shooting = false;
            hidden = false;
        }

        public void Hide(bool clear)
        {
            if (hidden)
                return;

            inParticles.StopEmitting();
            foreach (var part in longParticles)
                part.StopEmitting();
            if (clear)
            {
                inParticles.Clear();
                foreach (var part in longParticles)
                    part.Clear();
            }

            shooting = false;
            hidden = true;
        }

        public void Dispose()
        {
            Hide(true);
            EffectDrawer.Unregister(this);
        }

        private void UpdateEmitterTransforms()
        {
            float beamLength = length + BEAM_EXTRA_LENGTH;

            inParticles.Position = start;
            inParticles.Rotation = rotation;

            // The long particle emitters sit halfway along the beam and stretch along it.
            var particlesRoot = Matrix4x4.TRS(start, rotation, Vector3.one) * Matrix4x4.Translate(new Vector3(0f, beamLength * -0.5f + BEAM_EXTRA_LENGTH, 0f));
            longParticles[0].Position = particlesRoot.MultiplyPoint3x4(new Vector3(-0.68f, 0f, -0.1f));
            longParticles[0].Rotation = rotation;
            longParticles[1].Position = particlesRoot.MultiplyPoint3x4(new Vector3(0.68f, 0f, -0.1f));
            longParticles[1].Rotation = rotation * new Quaternion(0f, 0f, 1f, 0f);
            foreach (var part in longParticles)
                part.RectangleSize = new Vector2(0.67f, beamLength);
        }

        public void FrameUpdate(float deltaTime, bool visible)
        {
            inParticles.Simulate(deltaTime);
            foreach (var part in longParticles)
                part.Simulate(deltaTime);
            if (shooting)
                shootTime += deltaTime;

            if (!visible)
                return;

            if (shooting)
                DrawBeam();

            foreach (var part in longParticles)
                part.Draw();
            inParticles.Draw();
        }

        private void DrawBeam()
        {
            float beamLength = length + BEAM_EXTRA_LENGTH;
            var beam = Matrix4x4.TRS(start, rotation, Vector3.one) * Matrix4x4.TRS(new Vector3(0f, BEAM_EXTRA_LENGTH, 0f), Quaternion.identity, new Vector3(1f, beamLength, 1f));

            float t = shootTime % SHOOT_PERIOD;
            stripMat.SetColor("_Color", new Color(0.41176474f, stripGreen.Evaluate(t), stripBlue.Evaluate(t), stripAlpha.Evaluate(t)));
            EffectDrawer.Draw(EffectAssets.Quad, beam * Matrix4x4.TRS(new Vector3(0f, -0.5f, 0f), stripRot, new Vector3(1f, 2f, 1f)), stripMat);

            EffectDrawer.Draw(EffectAssets.Cylinder, beam * Matrix4x4.TRS(new Vector3(0f, -0.5f, 0f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f)), EffectAssets.RailgunBeam);
        }
    }
}
