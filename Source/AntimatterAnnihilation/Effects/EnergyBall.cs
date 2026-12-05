using UnityEngine;
using Verse;
using Keyframe = UnityEngine.Keyframe;

namespace AntimatterAnnihilation.Effects
{
    public class EnergyBall : SpawnedEffect
    {
        private const float LERP_TIME = 0.5f;
        private const float MAX_SCALE = 4.1181f;
        private const float INNER_SCALE = 0.97f;

        public float SizeScale = 1f;
        public bool BallVisible;

        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private float scale;
        private float lerp;
        private AnimationCurve lerpCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.8f, 1.2f), new Keyframe(1f, 1f));

        public EnergyBall(Map map, Vector3 pos, float rot) : base(map)
        {
            position = pos;
            // The extra half turn around the sphere's pole axis puts the mesh's UV seam on the side facing away from the camera.
            rotation = Quaternion.Euler(0f, rot, 90f) * Quaternion.Euler(0f, 180f, 0f);
        }

        public override void Tick()
        {
            base.Tick();

            const float DT = 1f / 60f;

            lerp += DT / LERP_TIME * (BallVisible ? 1f : -1f);
            lerp = Mathf.Clamp01(lerp);
            float t = lerpCurve.Evaluate(lerp);
            scale = MAX_SCALE * t * SizeScale;
        }

        protected override void Draw()
        {
            if (scale <= 0f)
                return;

            // A solid inner sphere with a transparent swirling sphere around it.
            var outer = Matrix4x4.TRS(position, rotation, new Vector3(scale, scale, scale));
            EffectDrawer.Draw(EffectAssets.Sphere, outer * Matrix4x4.Scale(new Vector3(INNER_SCALE, INNER_SCALE, INNER_SCALE)), EffectAssets.EnergyBallInner);
            EffectDrawer.Draw(EffectAssets.Sphere, outer, EffectAssets.EnergyBallOuter);
        }
    }
}
