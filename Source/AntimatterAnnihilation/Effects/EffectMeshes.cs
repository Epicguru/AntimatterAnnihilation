using System.Collections.Generic;
using UnityEngine;

namespace AntimatterAnnihilation.Effects
{
    /// <summary>
    /// Builds the meshes that the old Unity prefabs used, at runtime.
    /// Triangles are wound the Unity way: clockwise when seen from the outside.
    /// </summary>
    public static class EffectMeshes
    {
        /// <summary>
        /// Same shape as Unity's built-in cylinder: radius 0.5, height 2 along Y, centred on the origin, with caps.
        /// Side UVs wrap around (u) and run bottom to top (v).
        /// </summary>
        public static Mesh MakeCylinderY(int sides = 24)
        {
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                float u0 = i / (float)sides;
                float u1 = (i + 1) / (float)sides;
                Vector3 d0 = Around(u0) * 0.5f;
                Vector3 d1 = Around(u1) * 0.5f;

                int a = b.Vert(d0 + Vector3.down, new Vector2(u0, 0f));
                int c = b.Vert(d1 + Vector3.down, new Vector2(u1, 0f));
                int e = b.Vert(d1 + Vector3.up, new Vector2(u1, 1f));
                int f = b.Vert(d0 + Vector3.up, new Vector2(u0, 1f));
                Vector3 outward = (d0 + d1) * 0.5f;
                b.Quad(a, c, e, f, outward);
            }
            AddCap(b, sides, 1f, Vector3.up);
            AddCap(b, sides, -1f, Vector3.down);
            return b.Build("AA_CylinderY");
        }

        /// <summary>
        /// Same shape as Unity's built-in sphere: radius 0.5. U wraps around the Y axis, V runs from the bottom pole to the top.
        /// </summary>
        public static Mesh MakeSphere(int lonSegments = 32, int latSegments = 20)
        {
            var b = new Builder();
            var grid = new int[lonSegments + 1, latSegments + 1];
            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float u = lon / (float)lonSegments;
                for (int lat = 0; lat <= latSegments; lat++)
                {
                    float v = lat / (float)latSegments;
                    float polar = Mathf.PI * (1f - v); // pi at the bottom, 0 at the top.
                    Vector3 pos = Around(u) * (Mathf.Sin(polar) * 0.5f) + Vector3.up * (Mathf.Cos(polar) * 0.5f);
                    grid[lon, lat] = b.Vert(pos, new Vector2(u, v));
                }
            }
            for (int lon = 0; lon < lonSegments; lon++)
            {
                for (int lat = 0; lat < latSegments; lat++)
                {
                    int a = grid[lon, lat], c = grid[lon + 1, lat], e = grid[lon + 1, lat + 1], f = grid[lon, lat + 1];
                    Vector3 outward = (b.Pos(a) + b.Pos(c) + b.Pos(e) + b.Pos(f)) * 0.25f;
                    b.Quad(a, c, e, f, outward);
                }
            }
            return b.Build("AA_Sphere");
        }

        /// <summary>
        /// Same shape as Unity's built-in quad: 1x1 in the XY plane, facing -Z.
        /// </summary>
        public static Mesh MakeQuad()
        {
            var b = new Builder();
            int a = b.Vert(new Vector3(-0.5f, -0.5f, 0f), new Vector2(0f, 0f));
            int c = b.Vert(new Vector3(0.5f, -0.5f, 0f), new Vector2(1f, 0f));
            int e = b.Vert(new Vector3(0.5f, 0.5f, 0f), new Vector2(1f, 1f));
            int f = b.Vert(new Vector3(-0.5f, 0.5f, 0f), new Vector2(0f, 1f));
            b.Quad(a, c, e, f, Vector3.back);
            return b.Build("AA_Quad");
        }

        /// <summary>
        /// The sky beam cylinder: radius 1 along +Z from 0 to 1, open ended.
        /// It needs many rings because the sky beam shader ripples the vertices along the length.
        /// </summary>
        public static Mesh MakeCylinderZ(int sides = 16, int rings = 120)
        {
            var b = new Builder();
            var grid = new int[sides + 1, rings + 1];
            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides;
                float angle = u * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                for (int r = 0; r <= rings; r++)
                {
                    float v = r / (float)rings;
                    grid[i, r] = b.Vert(dir + new Vector3(0f, 0f, v), new Vector2(u, v));
                }
            }
            for (int i = 0; i < sides; i++)
            {
                for (int r = 0; r < rings; r++)
                {
                    int a = grid[i, r], c = grid[i + 1, r], e = grid[i + 1, r + 1], f = grid[i, r + 1];
                    Vector3 p = (b.Pos(a) + b.Pos(c)) * 0.5f;
                    b.Quad(a, c, e, f, new Vector3(p.x, p.y, 0f));
                }
            }
            return b.Build("AA_CylinderZ");
        }

        private static void AddCap(Builder b, int sides, float y, Vector3 outward)
        {
            int center = b.Vert(new Vector3(0f, y, 0f), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < sides; i++)
            {
                Vector3 d0 = Around(i / (float)sides) * 0.5f;
                Vector3 d1 = Around((i + 1) / (float)sides) * 0.5f;
                int a = b.Vert(d0 + new Vector3(0f, y, 0f), new Vector2(d0.x + 0.5f, d0.z + 0.5f));
                int c = b.Vert(d1 + new Vector3(0f, y, 0f), new Vector2(d1.x + 0.5f, d1.z + 0.5f));
                b.Tri(center, a, c, outward);
            }
        }

        /// <summary>Unit direction in the XZ plane, u = 0..1 for one full turn.</summary>
        private static Vector3 Around(float u)
        {
            float angle = u * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private sealed class Builder
        {
            private readonly List<Vector3> verts = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> tris = new List<int>();

            public int Vert(Vector3 pos, Vector2 uv)
            {
                verts.Add(pos);
                uvs.Add(uv);
                return verts.Count - 1;
            }

            public Vector3 Pos(int index) => verts[index];

            /// <summary>
            /// Adds a triangle wound so that it faces <paramref name="outward"/>.
            /// Unity treats a triangle as front facing when Cross(b - a, c - a) points at the viewer.
            /// </summary>
            public void Tri(int a, int b, int c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                if (Vector3.Dot(n, outward) >= 0f)
                {
                    tris.Add(a);
                    tris.Add(b);
                    tris.Add(c);
                }
                else
                {
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                }
            }

            public void Quad(int a, int b, int c, int d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
