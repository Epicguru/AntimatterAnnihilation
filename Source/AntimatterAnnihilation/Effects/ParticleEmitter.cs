using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// A small particle system that replaces the Unity particle systems the old prefabs used.
    /// It supports the parts those systems used: circle and rectangle shapes, bursts and rate over time,
    /// speed over lifetime, constant force, noise, size and alpha over lifetime, and ribbon trails.
    /// Particles are drawn as flat quads facing the (top down) camera.
    /// Simulation runs on real time, as the Unity systems did.
    /// </summary>
    public class ParticleEmitter
    {
        public enum EmitShape
        {
            /// <summary>A disc in the local XY plane, particles move away from the centre.</summary>
            Circle,
            /// <summary>A rectangle in the local XY plane, particles move along local +Z.</summary>
            Rectangle
        }

        private struct Particle
        {
            public Vector3 Position; // In simulation space (world or local).
            public Vector3 Velocity;
            public float Age;
            public float Lifetime;
            public float Size;
            public Color Color;
            public Vector3 NoiseOffset;
            public List<TrailPoint> Trail;
        }

        private struct TrailPoint
        {
            public Vector3 Position;
            public float Age;
        }

        // Main settings.
        public float Duration = 5f;
        public bool Looping = true;
        public bool WorldSpace = true;
        public int MaxParticles = 1000;
        public Vector2 StartLifetime = new Vector2(1f, 1f);
        public Vector2 StartSpeed = new Vector2(5f, 5f);
        public Vector2 StartSize = new Vector2(1f, 1f);
        public Color StartColorA = Color.white, StartColorB = Color.white;

        // Emission.
        public float RateOverTime = 10f;
        public int BurstCount;

        // Shape.
        public EmitShape Shape = EmitShape.Circle;
        public float Radius = 1f;
        public float RadiusThickness = 1f;
        public Vector2 RectangleSize = Vector2.one;

        // Over lifetime.
        public EffectCurve SpeedModifier = EffectCurve.One;
        public EffectCurve SizeOverLifetime = EffectCurve.One;
        public EffectCurve AlphaOverLifetime = EffectCurve.One;
        public Vector3 Force; // Local space.
        public float NoiseStrength;
        public float NoiseFrequency = 1f;

        // Trails.
        public float TrailRatio;
        public float TrailLifetime = 1f; // Fraction of the particle lifetime.
        public float TrailMinVertexDistance = 0.2f;
        public EffectCurve TrailWidth = EffectCurve.One; // 0 is the head of the trail, 1 the tail.
        public bool TrailSizeAffectsWidth;
        public EffectCurve TrailAlphaOverLifetime = EffectCurve.One;
        public EffectCurve TrailAlphaOverTrail = EffectCurve.One;

        public Material Material;
        public Material TrailMaterial;

        // Transform, in world space.
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;

        public bool IsEmitting { get; private set; }
        public int ParticleCount => particles.Count;

        private readonly List<Particle> particles = new List<Particle>();
        private readonly System.Random rand = new System.Random();
        private float time;
        private float emitBank;
        private bool burstPending;
        private float noiseTime;

        private Mesh particleMesh, trailMesh;
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> tris = new List<int>();

        public void Play()
        {
            if (IsEmitting)
                return;

            IsEmitting = true;
            time = 0f;
            emitBank = 0f;
            burstPending = BurstCount > 0;
        }

        public void StopEmitting()
        {
            IsEmitting = false;
        }

        public void Clear()
        {
            particles.Clear();
        }

        public void Simulate(float dt)
        {
            if (dt <= 0f)
                return;

            noiseTime += dt;
            if (IsEmitting)
                Emit(dt);

            Vector3 force = WorldSpace ? Rotation * Force : Force;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    particles.RemoveAt(i);
                    continue;
                }

                float t = p.Age / p.Lifetime;
                p.Velocity += force * dt;
                Vector3 move = p.Velocity * SpeedModifier.Evaluate(t);
                if (NoiseStrength != 0f)
                    move += Noise(p.Position * NoiseFrequency + p.NoiseOffset) * NoiseStrength;
                p.Position += move * dt;

                if (p.Trail != null)
                    UpdateTrail(ref p, dt);

                particles[i] = p;
            }
        }

        private void Emit(float dt)
        {
            time += dt;
            if (!Looping && time > Duration)
            {
                IsEmitting = false;
                return;
            }

            if (burstPending)
            {
                burstPending = false;
                for (int i = 0; i < BurstCount; i++)
                    SpawnOne();
            }

            emitBank += RateOverTime * dt;
            while (emitBank >= 1f)
            {
                emitBank -= 1f;
                SpawnOne();
            }
        }

        private void SpawnOne()
        {
            if (particles.Count >= MaxParticles)
                return;

            Vector3 localPos, localDir;
            if (Shape == EmitShape.Circle)
            {
                float angle = Range(0f, Mathf.PI * 2f);
                // Uniform over the area of the ring between (1 - thickness) * radius and radius.
                float inner = 1f - Mathf.Clamp01(RadiusThickness);
                float r = Radius * Mathf.Sqrt(Range(inner * inner, 1f));
                localDir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                localPos = localDir * r;
            }
            else
            {
                localPos = new Vector3(Range(-0.5f, 0.5f) * RectangleSize.x, Range(-0.5f, 0.5f) * RectangleSize.y, 0f);
                localDir = Vector3.forward;
            }

            float speed = Range(StartSpeed.x, StartSpeed.y);
            var p = new Particle
            {
                Position = WorldSpace ? Position + Rotation * localPos : localPos,
                Velocity = (WorldSpace ? Rotation * localDir : localDir) * speed,
                Lifetime = Mathf.Max(0.01f, Range(StartLifetime.x, StartLifetime.y)),
                Size = Range(StartSize.x, StartSize.y),
                Color = Color.Lerp(StartColorA, StartColorB, (float)rand.NextDouble()),
                NoiseOffset = new Vector3(Range(0f, 100f), Range(0f, 100f), Range(0f, 100f))
            };
            if (TrailRatio > 0f && rand.NextDouble() < TrailRatio)
            {
                p.Trail = new List<TrailPoint>();
                p.Trail.Add(new TrailPoint { Position = p.Position });
            }
            particles.Add(p);
        }

        private void UpdateTrail(ref Particle p, float dt)
        {
            var trail = p.Trail;
            float maxAge = TrailLifetime * p.Lifetime;
            for (int i = 0; i < trail.Count; i++)
            {
                var tp = trail[i];
                tp.Age += dt;
                trail[i] = tp;
            }
            trail.RemoveAll(tp => tp.Age > maxAge);

            // The last point is the head, which follows the particle. A new head is added once it has moved far enough.
            if (trail.Count < 2 || (trail[trail.Count - 2].Position - p.Position).sqrMagnitude >= TrailMinVertexDistance * TrailMinVertexDistance)
                trail.Add(new TrailPoint { Position = p.Position });
            else
                trail[trail.Count - 1] = new TrailPoint { Position = p.Position };
        }

        public void Draw()
        {
            if (particles.Count == 0)
                return;

            Matrix4x4 toWorld = WorldSpace ? Matrix4x4.identity : Matrix4x4.TRS(Position, Rotation, Vector3.one);

            if (TrailMaterial != null && TrailRatio > 0f)
            {
                BuildTrails(toWorld);
                if (verts.Count > 0)
                {
                    trailMesh ??= MakeDynamicMesh("AA_Trails");
                    Upload(trailMesh);
                    EffectDrawer.Draw(trailMesh, Matrix4x4.identity, TrailMaterial);
                }
            }

            BuildParticles(toWorld);
            if (verts.Count > 0)
            {
                particleMesh ??= MakeDynamicMesh("AA_Particles");
                Upload(particleMesh);
                EffectDrawer.Draw(particleMesh, Matrix4x4.identity, Material);
            }
        }

        private void BuildParticles(Matrix4x4 toWorld)
        {
            ClearBuffers();
            foreach (var p in particles)
            {
                float t = p.Age / p.Lifetime;
                float half = p.Size * SizeOverLifetime.Evaluate(t) * 0.5f;
                if (half <= 0f)
                    continue;

                Color c = p.Color;
                c.a *= AlphaOverLifetime.Evaluate(t);
                Vector3 center = toWorld.MultiplyPoint3x4(p.Position);

                // Billboard: the camera looks straight down, so particles lie flat in the XZ plane.
                int start = verts.Count;
                verts.Add(center + new Vector3(-half, 0f, -half));
                verts.Add(center + new Vector3(-half, 0f, half));
                verts.Add(center + new Vector3(half, 0f, half));
                verts.Add(center + new Vector3(half, 0f, -half));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));
                for (int i = 0; i < 4; i++)
                    colors.Add(c);
                tris.Add(start);
                tris.Add(start + 1);
                tris.Add(start + 2);
                tris.Add(start);
                tris.Add(start + 2);
                tris.Add(start + 3);
            }
        }

        private void BuildTrails(Matrix4x4 toWorld)
        {
            ClearBuffers();
            foreach (var p in particles)
            {
                var trail = p.Trail;
                if (trail == null || trail.Count < 2)
                    continue;

                float lifeT = p.Age / p.Lifetime;
                float sizeScale = TrailSizeAffectsWidth ? p.Size * SizeOverLifetime.Evaluate(lifeT) : 1f;
                Color baseColor = p.Color;
                baseColor.a *= TrailAlphaOverLifetime.Evaluate(lifeT);

                int count = trail.Count;
                int start = verts.Count;
                for (int i = 0; i < count; i++)
                {
                    // u = 0 at the head (newest point), 1 at the tail.
                    float u = 1f - i / (float)(count - 1);
                    Vector3 pos = toWorld.MultiplyPoint3x4(trail[i].Position);
                    Vector3 next = toWorld.MultiplyPoint3x4(trail[Mathf.Min(i + 1, count - 1)].Position);
                    Vector3 prev = toWorld.MultiplyPoint3x4(trail[Mathf.Max(i - 1, 0)].Position);
                    Vector3 dir = next - prev;
                    dir.y = 0f;
                    Vector3 side = dir.sqrMagnitude > 0.000001f ? new Vector3(-dir.z, 0f, dir.x).normalized : Vector3.right;
                    float halfWidth = TrailWidth.Evaluate(u) * sizeScale * 0.5f;

                    Color c = baseColor;
                    c.a *= TrailAlphaOverTrail.Evaluate(u);

                    verts.Add(pos - side * halfWidth);
                    verts.Add(pos + side * halfWidth);
                    uvs.Add(new Vector2(u, 0f));
                    uvs.Add(new Vector2(u, 1f));
                    colors.Add(c);
                    colors.Add(c);
                }
                for (int i = 0; i < count - 1; i++)
                {
                    int a = start + i * 2;
                    tris.Add(a);
                    tris.Add(a + 1);
                    tris.Add(a + 3);
                    tris.Add(a);
                    tris.Add(a + 3);
                    tris.Add(a + 2);
                }
            }
        }

        private void ClearBuffers()
        {
            verts.Clear();
            uvs.Clear();
            colors.Clear();
            tris.Clear();
        }

        private void Upload(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private static Mesh MakeDynamicMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            return mesh;
        }

        private float Range(float min, float max) => min + (float)rand.NextDouble() * (max - min);

        /// <summary>
        /// Smooth noise in the range -1 to 1 on each axis, scrolling over time.
        /// </summary>
        private Vector3 Noise(Vector3 p)
        {
            float t = noiseTime * 0.5f;
            return new Vector3(
                Mathf.PerlinNoise(p.x + t, p.y + 17.3f) * 2f - 1f,
                Mathf.PerlinNoise(p.y + 31.7f, p.z + t) * 2f - 1f,
                Mathf.PerlinNoise(p.z + t, p.x + 53.1f) * 2f - 1f);
        }
    }
}
