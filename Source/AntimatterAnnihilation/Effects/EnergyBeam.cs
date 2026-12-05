using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    public class EnergyBeam : SpawnedEffect
    {
        // Small looping jitter, from the old BeamIdle animation (x offsets in the beam's local space).
        private const float JITTER_PERIOD = 0.16666667f;
        private static readonly EffectCurve outerJitter = new EffectCurve(0f, 0f, 0.05f, -0.005f, 0.11666667f, 0.008f, 0.16666667f, 0f);
        private static readonly EffectCurve innerJitter = new EffectCurve(0f, 0f, 0.05f, 0.015f, 0.11666667f, -0.045f, 0.16666667f, 0f);

        public Vector3 Position;
        public bool BeamVisible;
        public float Length = 1f;
        public float Rotation;
        public float RadiusScale = 1f;
        public float BeamExtendPerSecond = 60;
        public float RadiusChangeSpeed = 1f;
        public float LengthOffset;

        private float currentRadiusScale;
        private float currentLength;
        private readonly float outerRadius;
        private readonly Material innerMat, outerMat;

        public EnergyBeam(Map map, Vector3 pos, float rot, bool isInBeam) : base(map)
        {
            this.Rotation = rot;
            this.Position = pos;

            outerRadius = isInBeam ? 0.4f : 0.5f;
            innerMat = isInBeam ? EffectAssets.InBeamInner : EffectAssets.OutBeamInner;
            outerMat = isInBeam ? EffectAssets.InBeamOuter : EffectAssets.OutBeamOuter;
        }

        public override void Tick()
        {
            base.Tick();

            const float DT = 1f / 60f;

            if (BeamVisible)
            {
                float tl = Length + LengthOffset;
                if (currentLength != tl)
                {
                    bool smaller = currentLength < tl;
                    currentLength += BeamExtendPerSecond * DT * (smaller ? 1f : -1f);
                    if (!smaller)
                        currentLength = tl;

                    if (smaller && currentLength > tl)
                        currentLength = tl;
                    if (!smaller && currentLength < tl)
                        currentLength = tl;
                }
                if(currentRadiusScale != RadiusScale)
                {
                    bool smaller = currentRadiusScale < RadiusScale;
                    currentRadiusScale += RadiusChangeSpeed * DT * (smaller ? 1f : -1f);
                    if (smaller && currentRadiusScale > RadiusScale)
                        currentRadiusScale = RadiusScale;
                    if (!smaller && currentRadiusScale < RadiusScale)
                        currentRadiusScale = RadiusScale;
                }
            }
            else
            {
                if (currentRadiusScale > 0)
                {
                    currentRadiusScale -= DT * RadiusChangeSpeed;
                    if (currentRadiusScale < 0)
                    {
                        currentRadiusScale = 0f;
                        currentLength = 0;
                    }
                }
            }
        }

        protected override void Draw()
        {
            if (currentRadiusScale <= 0f || currentLength <= 0f)
                return;

            // Same hierarchy as the old prefab: the beam runs along local +Y from 0 to 1, scaled by length.
            // The outer cylinder (height 2) is moved up by half and halved; the inner one is 75% as wide.
            float jt = Time.time % JITTER_PERIOD;
            var root = Matrix4x4.TRS(Position, Quaternion.Euler(90f, Rotation, 0f), new Vector3(currentRadiusScale, currentLength, currentRadiusScale));
            var outer = root * Matrix4x4.TRS(new Vector3(outerJitter.Evaluate(jt), 0.5f, 0f), Quaternion.identity, new Vector3(outerRadius, 0.5f, outerRadius));
            var inner = outer * Matrix4x4.TRS(new Vector3(innerJitter.Evaluate(jt), 0f, 0f), Quaternion.identity, new Vector3(0.75f, 1f, 0.75f));

            EffectDrawer.Draw(EffectAssets.Cylinder, inner, innerMat);
            EffectDrawer.Draw(EffectAssets.Cylinder, outer, outerMat);
        }
    }
}
