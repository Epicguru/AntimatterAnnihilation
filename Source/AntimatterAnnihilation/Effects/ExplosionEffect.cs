using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// The antimatter explosion at the end of a railgun shot: two pulsing spheres and a flash that fade out quickly,
    /// plus a burst of sparks. Recreates the old LargeAntimatterExplosion prefab and its Explode animation.
    /// </summary>
    public class ExplosionEffect : IFrameEffect
    {
        public const float DURATION = 0.7f;

        // The Explode animation: sphere and flash colours over 0.4166 seconds, then holds the last frame.
        private static readonly EffectCurve[] sphereA = Rgba(
            new EffectCurve(0f, 0.7339368f, 0.2f, 0f, 0.41666666f, 1f),
            new EffectCurve(0f, 0f, 0.2f, 1f, 0.41666666f, 0f),
            new EffectCurve(0f, 1f, 0.2f, 0.7197337f, 0.41666666f, 0.1395998f),
            new EffectCurve(0f, 1f, 0.2f, 1f, 0.41666666f, 0f));
        private static readonly EffectCurve[] sphere1A = Rgba(
            new EffectCurve(0f, 0f, 0.2f, 0.074971676f, 0.41666666f, 1f),
            new EffectCurve(0f, 0.91717124f, 0.2f, 0f, 0.41666666f, 0f),
            new EffectCurve(0f, 1f, 0.2f, 1f, 0.41666666f, 0.55845547f),
            new EffectCurve(0f, 1f, 0.2f, 1f, 0.41666666f, 0f));
        private static readonly EffectCurve flashAlpha = new EffectCurve(0f, 1f, 0.2f, 1f, 0.33333334f, 0f);

        private static readonly Color sphereB = new Color(1f, 0f, 0.74603796f, 0f);
        private static readonly Color sphere1B = new Color(0f, 0.74464154f, 1f, 0f);
        private static readonly Color flashA = new Color(0f, 1f, 0.9014344f, 1f);
        private static readonly Color flashB = new Color(1f, 0f, 0.88245344f, 0f);

        private static readonly Quaternion sphereRot = new Quaternion(0.5f, 0.5f, -0.5f, 0.5f);
        private static readonly Quaternion sphere1Rot = new Quaternion(0f, 0.7071068f, 0f, 0.7071068f);
        private const float FLASH_SCALE = 5.2963f;

        public Map Map { get; private set; }
        public bool Finished => age >= DURATION && sparks.ParticleCount == 0;

        private readonly Material sphereMat, sphere1Mat, flashMat;
        private readonly ParticleEmitter sparks;
        private Vector3 position;
        private float size;
        private float age;

        public ExplosionEffect()
        {
            sphereMat = EffectAssets.MakeFalloff(Color.white, sphereB);
            sphere1Mat = EffectAssets.MakeFalloff(Color.white, sphere1B);
            flashMat = EffectAssets.MakeFalloff(flashA, flashB);

            sparks = new ParticleEmitter
            {
                Duration = 0.7f,
                Looping = false,
                WorldSpace = false,
                StartLifetime = new Vector2(0.6f, 0.6f),
                StartSpeed = new Vector2(5f, 10f),
                StartSize = new Vector2(0.3f, 0.5f),
                StartColorA = new Color(0.458f, 0.974f, 1f, 1f),
                StartColorB = new Color(0f, 0.144f, 1f, 1f),
                RateOverTime = 0f,
                BurstCount = 25,
                Shape = ParticleEmitter.EmitShape.Circle,
                Radius = 1f,
                RadiusThickness = 1f,
                SpeedModifier = new EffectCurve(0f, 1f, 0.46644497f, 0.42723373f, 1f, 0.3312744f),
                NoiseStrength = 25f,
                NoiseFrequency = 2f,
                TrailRatio = 1f,
                TrailLifetime = 0.1f,
                TrailMinVertexDistance = 0.2f,
                TrailWidth = new EffectCurve(0f, 0.053137183f, 0.3106299f, 0.16544008f, 1f, 0.04375571f),
                TrailAlphaOverLifetime = new EffectCurve(0f, 0f, 0.185f, 1f, 1f, 0f),
                Material = EffectAssets.ParticleDefault,
                TrailMaterial = EffectAssets.ParticleWhite
            };
        }

        public void Play(Map map, Vector3 pos, float scale)
        {
            Map = map;
            position = pos;
            size = scale;
            age = 0f;

            var root = Quaternion.Euler(90f, 0f, 0f);
            sparks.Rotation = root;
            sparks.Position = pos + root * new Vector3(0f, 0f, -1f);
            sparks.Clear();
            sparks.StopEmitting();
            sparks.Play();

            EffectDrawer.Register(this);
        }

        public void FrameUpdate(float deltaTime, bool visible)
        {
            age += deltaTime;
            sparks.Simulate(deltaTime);

            if (Finished)
            {
                Stop();
                return;
            }

            if (visible)
                Draw();
        }

        private void Draw()
        {
            float t = age;
            sphereMat.SetColor("_ColorA", Eval(sphereA, t));
            sphere1Mat.SetColor("_ColorA", Eval(sphere1A, t));
            var flash = flashA;
            flash.a = flashAlpha.Evaluate(t);
            flashMat.SetColor("_ColorA", flash);

            var root = Matrix4x4.TRS(position, Quaternion.Euler(90f, 0f, 0f), new Vector3(size, size, size));
            EffectDrawer.Draw(EffectAssets.Quad, root * Matrix4x4.TRS(new Vector3(0f, 0f, -0.24f), Quaternion.identity, Vector3.one * FLASH_SCALE), flashMat);
            EffectDrawer.Draw(EffectAssets.Sphere, root * Matrix4x4.Rotate(sphereRot), sphereMat);
            EffectDrawer.Draw(EffectAssets.Sphere, root * Matrix4x4.Rotate(sphere1Rot), sphere1Mat);

            sparks.Draw();
        }

        public void Stop()
        {
            sparks.StopEmitting();
            sparks.Clear();
            EffectDrawer.Unregister(this);
            Map = null;
            EffectPool<ExplosionEffect>.Return(this);
        }

        private static EffectCurve[] Rgba(EffectCurve r, EffectCurve g, EffectCurve b, EffectCurve a) => new[] { r, g, b, a };

        private static Color Eval(EffectCurve[] c, float t) => new Color(c[0].Evaluate(t), c[1].Evaluate(t), c[2].Evaluate(t), c[3].Evaluate(t));
    }
}
