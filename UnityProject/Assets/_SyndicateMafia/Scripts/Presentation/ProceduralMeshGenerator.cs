using System.Collections.Generic;
using UnityEngine;

namespace SyndicateMafia.Presentation
{
    /// <summary>Reusable smooth meshes for the 1930s speakeasy art pass.</summary>
    public static class ProceduralMeshGenerator
    {
        private static Mesh Lathe(string name, Vector2[] profile, int segments, bool capBottom, bool capTop)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int r = 0; r < profile.Length; r++)
            {
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float a = u * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x));
                    uvs.Add(new Vector2(u, r / (float)(profile.Length - 1)));
                }
            }
            int stride = segments + 1;
            for (int r = 0; r < profile.Length - 1; r++)
                for (int s = 0; s < segments; s++)
                {
                    int i = r * stride + s;
                    triangles.Add(i); triangles.Add(i + stride); triangles.Add(i + 1);
                    triangles.Add(i + 1); triangles.Add(i + stride); triangles.Add(i + stride + 1);
                }
            if (capBottom && profile[0].x > 0.0001f)
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(0, profile[0].y, 0)); uvs.Add(new Vector2(.5f, 0));
                for (int s = 0; s < segments; s++) { triangles.Add(center); triangles.Add(s + 1); triangles.Add(s); }
            }
            if (capTop && profile[profile.Length - 1].x > 0.0001f)
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(0, profile[profile.Length - 1].y, 0)); uvs.Add(new Vector2(.5f, 1));
                int start = (profile.Length - 1) * stride;
                for (int s = 0; s < segments; s++) { triangles.Add(center); triangles.Add(start + s); triangles.Add(start + s + 1); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateTailoredTorso()
        {
            return Lathe("Mesh_Tailored_Torso", new[] {
                new Vector2(.25f, -.50f), new Vector2(.34f, -.40f), new Vector2(.43f, -.12f),
                new Vector2(.49f, .20f), new Vector2(.45f, .42f), new Vector2(.30f, .52f),
                new Vector2(.13f, .57f), new Vector2(.08f, .60f)
            }, 48, true, true);
        }

        public static Mesh CreateSculptedHead()
        {
            const int rings = 28, segments = 40;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= rings; y++)
            {
                float fy = y / (float)rings;
                float phi = (fy - .5f) * Mathf.PI;
                float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                for (int x = 0; x <= segments; x++)
                {
                    float u = x / (float)segments, a = u * Mathf.PI * 2f;
                    float front = Mathf.Max(0, Mathf.Sin(a));
                    float jaw = fy < .43f ? .82f + fy * .42f : 1f;
                    float nose = front * Mathf.Exp(-Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 2f) * 24f) *
                        Mathf.Clamp01(1f - Mathf.Abs(fy - .49f) * 12f) * .12f;
                    v.Add(new Vector3(Mathf.Cos(a) * .5f * cp * jaw, sp * .58f, Mathf.Sin(a) * .48f * cp + nose));
                    uv.Add(new Vector2(u, fy));
                }
            }
            int stride = segments + 1;
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < segments; x++)
                {
                    int i = y * stride + x;
                    t.Add(i); t.Add(i + stride); t.Add(i + 1);
                    t.Add(i + 1); t.Add(i + stride); t.Add(i + stride + 1);
                }
            var mesh = new Mesh { name = "Mesh_Sculpted_Head" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateFedoraCrown()
        {
            return Lathe("Mesh_Pinched_Fedora_Crown", new[] {
                new Vector2(.36f, -.02f), new Vector2(.34f, .02f), new Vector2(.31f, .28f),
                new Vector2(.28f, .39f), new Vector2(.20f, .43f), new Vector2(.10f, .40f),
                new Vector2(.02f, .37f)
            }, 56, true, true);
        }

        public static Mesh CreateFedoraBrim()
        {
            return Lathe("Mesh_Fedora_Brim", new[] {
                new Vector2(.30f, -.035f), new Vector2(.52f, -.028f),
                new Vector2(.58f, -.005f), new Vector2(.55f, .025f), new Vector2(.30f, .035f)
            }, 64, false, false);
        }

        public static Mesh CreateTorus(float majorRadius = 1f, float tubeRadius = .045f, int majorSegments = 72, int tubeSegments = 12)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= majorSegments; i++)
            {
                float u = i / (float)majorSegments, a = u * Mathf.PI * 2f;
                for (int j = 0; j <= tubeSegments; j++)
                {
                    float w = j / (float)tubeSegments, b = w * Mathf.PI * 2f;
                    float r = majorRadius + tubeRadius * Mathf.Cos(b);
                    v.Add(new Vector3(r * Mathf.Cos(a), tubeRadius * Mathf.Sin(b), r * Mathf.Sin(a)));
                    uv.Add(new Vector2(u, w));
                }
            }
            int stride = tubeSegments + 1;
            for (int i = 0; i < majorSegments; i++)
                for (int j = 0; j < tubeSegments; j++)
                {
                    int k = i * stride + j;
                    t.Add(k); t.Add(k + stride); t.Add(k + 1);
                    t.Add(k + 1); t.Add(k + stride); t.Add(k + stride + 1);
                }
            var mesh = new Mesh { name = "Mesh_ArtDeco_Chandelier_Ring" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateWhiskeyTumbler()
        {
            return Lathe("Mesh_Crystal_Whiskey_Tumbler", new[] {
                new Vector2(.040f,0f), new Vector2(.044f,.012f), new Vector2(.047f,.085f),
                new Vector2(.043f,.095f), new Vector2(.039f,.018f), new Vector2(.001f,.018f)
            }, 40, true, false);
        }

        public static Mesh CreateWhiskeyDecanter()
        {
            return Lathe("Mesh_Cut_Crystal_Decanter", new[] {
                new Vector2(.060f,0f), new Vector2(.070f,.018f), new Vector2(.071f,.15f),
                new Vector2(.052f,.19f), new Vector2(.024f,.22f), new Vector2(.022f,.28f),
                new Vector2(.032f,.30f), new Vector2(.030f,.325f), new Vector2(.012f,.34f),
                new Vector2(.001f,.34f)
            }, 48, true, false);
        }

        public static Mesh CreateTablePedestal()
        {
            return Lathe("Mesh_Sculpted_Oak_Table_Pedestal", new[] {
                new Vector2(.42f,0f), new Vector2(.48f,.08f), new Vector2(.31f,.20f),
                new Vector2(.23f,.40f), new Vector2(.28f,.58f), new Vector2(.42f,.78f),
                new Vector2(.58f,.94f), new Vector2(.72f,1.08f), new Vector2(.80f,1.18f)
            }, 64, true, true);
        }

    }
}