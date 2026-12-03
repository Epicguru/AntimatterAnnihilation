using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// Shaders, textures, meshes and materials for the visual effects.
    /// The shaders are GLSL ShaderDefs (1.7/Defs/ShaderDefs/AA_Shaders.xml), the textures are in 1.7/Textures/AntimatterAnnihilation/Effects
    /// and the meshes are built in code. The material values are the ones the old Unity asset bundle used.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class EffectAssets
    {
        private const string TEX = "AntimatterAnnihilation/Effects/";

        public static Shader BeamShader, SkyBeamShader, SphereShader, FalloffShader, ParticleShader;
        public static Texture2D CirclesTex, NoiseTex, GradientTex, StripGradientTex, DefaultParticleTex;
        public static Mesh Cylinder, Sphere, Quad, SkyBeamCylinder;

        // Shared materials. Effects that animate material values make their own copies instead.
        public static Material InBeamInner, InBeamOuter, OutBeamInner, OutBeamOuter, RailgunBeam, SkyBeam;
        public static Material EnergyBallOuter, EnergyBallInner, UpBeamMote;
        public static Material ParticleSoft, ParticleDefault, ParticleWhite;

        public static bool Loaded { get; private set; }

        /// <summary>
        /// Must be called on the main thread after defs are loaded (from a static constructor on startup).
        /// </summary>
        public static void Load()
        {
            if (Loaded)
                return;

            BeamShader = GetShader("AA_Beam");
            SkyBeamShader = GetShader("AA_SkyBeam");
            SphereShader = GetShader("AA_Sphere");
            FalloffShader = GetShader("AA_Falloff");
            ParticleShader = GetShader("AA_Particle");

            CirclesTex = ContentFinder<Texture2D>.Get(TEX + "Circles");
            NoiseTex = ContentFinder<Texture2D>.Get(TEX + "Noise");
            GradientTex = ContentFinder<Texture2D>.Get(TEX + "Gradient");
            StripGradientTex = ContentFinder<Texture2D>.Get(TEX + "StripGradient");
            DefaultParticleTex = ContentFinder<Texture2D>.Get(TEX + "DefaultParticle");

            Cylinder = EffectMeshes.MakeCylinderY();
            Sphere = EffectMeshes.MakeSphere();
            Quad = EffectMeshes.MakeQuad();
            SkyBeamCylinder = EffectMeshes.MakeCylinderZ();

            // Reactor injector beam ("In Beam").
            InBeamOuter = MakeBeam(new Color(0f, 0.16810954f, 0.6037736f), new Vector4(1f, 0.03f, 0.73f, 0.3f), 0.2f, 0.05f, 0.3f);
            InBeamInner = MakeBeam(new Color(0.051886797f, 0.74033684f, 1f), new Vector4(2f, 4f, 0f, 0f), -4f, 2.77f, 1f);
            // Reactor output beam ("Out Beam").
            OutBeamOuter = MakeBeam(new Color(1f, 0.96351755f, 0f), new Vector4(1f, 0.02f, 0f, 0f), 1f, 0.6f, 0.3f);
            OutBeamInner = MakeBeam(new Color(1f, 0.76686954f, 0f), new Vector4(1f, 1f, 0f, 0f), 1f, 4.87f, 0.733f);
            // Railgun beam. The Unity prefab mirrored the cylinder vertically, so the vertical scroll is reversed here instead.
            RailgunBeam = MakeBeam(new Color(0f, 0.81988096f, 1f), new Vector4(1f, 1f, 0f, 0f), 3.41f, -1.8f, 0.3f);

            SkyBeam = new Material(SkyBeamShader) { name = "AA_SkyBeam" };
            SetBeamValues(SkyBeam, CirclesTex, new Color(1f, 0.913718f, 0f), new Vector4(1f, 1f, 0f, 0f), 2.36f, 4.76f, 0.748f);

            EnergyBallOuter = MakeSphere(true, 1f, 0.5f, 1f,
                edge: new Color(0f, 1f, 0.96124196f, 0.62352943f),
                fill: new Color(0.39248842f, 0.6700146f, 0.7924528f, 0.4392157f),
                solid: new Color(0.6132076f, 0.26900142f, 0.6132076f, 1f));
            EnergyBallInner = MakeSphere(false, 0.2f, 0.1f, 0.1f,
                edge: new Color(0.7387559f, 0.3039783f, 0.9339623f, 1f),
                fill: new Color(0.45164746f, 0.3160377f, 1f, 1f),
                solid: new Color(0.45164746f, 0.3160377f, 1f, 1f));

            UpBeamMote = MakeFalloff(new Color(0.91564035f, 1f, 0f, 1f), new Color(1f, 0.6820914f, 0.427451f, 0f));

            ParticleSoft = MakeParticle(GradientTex, "AA_ParticleSoft");
            ParticleDefault = MakeParticle(DefaultParticleTex, "AA_ParticleDefault");
            ParticleWhite = MakeParticle(BaseContent.WhiteTex, "AA_ParticleWhite");

            Loaded = true;
        }

        public static Material MakeFalloff(Color a, Color b)
        {
            var mat = new Material(FalloffShader) { name = "AA_Falloff" };
            mat.SetColor("_ColorA", a);
            mat.SetColor("_ColorB", b);
            return mat;
        }

        public static Material MakeParticle(Texture tex, string name)
        {
            var mat = new Material(ParticleShader) { name = name };
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", Color.white);
            return mat;
        }

        private static Material MakeBeam(Color color, Vector4 tiling, float horizontalSpeed, float verticalSpeed, float minAlpha)
        {
            var mat = new Material(BeamShader) { name = "AA_Beam" };
            SetBeamValues(mat, CirclesTex, color, tiling, horizontalSpeed, verticalSpeed, minAlpha);
            return mat;
        }

        private static void SetBeamValues(Material mat, Texture tex, Color color, Vector4 tiling, float horizontalSpeed, float verticalSpeed, float minAlpha)
        {
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", color);
            mat.SetVector("_TexTiling", tiling);
            mat.SetFloat("_HorizontalSpeed", horizontalSpeed);
            mat.SetFloat("_VerticalSpeed", verticalSpeed);
            mat.SetFloat("_MinAlpha", minAlpha);
        }

        private static Material MakeSphere(bool transparent, float lengthSpeed, float rotSpeed, float stretch, Color edge, Color fill, Color solid)
        {
            var mat = new Material(SphereShader) { name = "AA_Sphere" };
            mat.SetTexture("_MainTex", NoiseTex);
            mat.SetColor("_EdgeColor", edge);
            mat.SetColor("_FillColor", fill);
            mat.SetColor("_SolidColor", solid);
            mat.SetFloat("_Transparent", transparent ? 1f : 0f);
            mat.SetFloat("_Luminosity", 1f);
            mat.SetFloat("_Stretch", stretch);
            mat.SetFloat("_LengthSpeed", lengthSpeed);
            mat.SetFloat("_RotSpeed", rotSpeed);
            return mat;
        }

        private static Shader GetShader(string defName)
        {
            var def = DefDatabase<ShaderDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                Log.Error($"[AntimatterAnnihilation] Missing shader def '{defName}', effects will not look right.");
                return ShaderDatabase.Transparent;
            }
            return def.Shader;
        }
    }
}
