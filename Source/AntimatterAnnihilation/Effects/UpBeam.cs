using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    public class UpBeam : SpawnedEffect
    {
        // The beam is tilted towards the top of the screen, as in the old prefab.
        private static readonly Quaternion beamTilt = new Quaternion(-0.6094535f, 0f, 0f, 0.79282176f);

        public int FadeTicks = 25;
        public bool IsActive;

        private readonly Vector3 position;
        private int tickTimer;

        public UpBeam(Map map, Vector3 pos) : base(map)
        {
            position = pos;
        }

        public override void Tick()
        {
            base.Tick();

            if (IsActive)
                tickTimer++;
            else
                tickTimer--;
            tickTimer = Mathf.Clamp(tickTimer, 0, FadeTicks);
        }

        protected override void Draw()
        {
            float p = Mathf.Clamp01(tickTimer / (float)FadeTicks);
            if (p <= 0f)
                return;

            const float BEAM_MAX_HEIGHT = 250f;
            const float BEAM_MAX_WIDTH = 0.5f;
            const float MOTE_MAX_SCALE = 3.8f;

            float moteScale = MOTE_MAX_SCALE * p;
            float beamHeight = BEAM_MAX_HEIGHT * p;
            float beamWidth = BEAM_MAX_WIDTH * p;

            var root = Matrix4x4.TRS(position, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            var mote = root * Matrix4x4.TRS(new Vector3(0f, 0f, -0.01f), Quaternion.identity, Vector3.one * moteScale);
            var beam = root * Matrix4x4.TRS(Vector3.zero, beamTilt, new Vector3(beamWidth, beamWidth, beamHeight));

            EffectDrawer.Draw(EffectAssets.Quad, mote, EffectAssets.UpBeamMote);
            EffectDrawer.Draw(EffectAssets.SkyBeamCylinder, beam, EffectAssets.SkyBeam);
        }
    }
}
