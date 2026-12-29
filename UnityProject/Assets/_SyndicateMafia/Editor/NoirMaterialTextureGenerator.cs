using UnityEditor;
using UnityEngine;
using System.IO;

namespace SyndicateMafia.Editor
{
    internal static class NoirMaterialTextureGenerator
    {
        private const int Size = 1024;
        private static Texture2D Make(string file, int kind)
        {
            string path = "Assets/_SyndicateMafia/Materials/Generated/" + file + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false) { name = file, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float n = Mathf.PerlinNoise(u * (kind == 1 ? 150f : 42f), v * (kind == 1 ? 150f : 42f));
                    Color c;
                    if (kind == 0) {
                        float grain = Mathf.Sin((u * 13f + Mathf.PerlinNoise(u * 4f, v * 17f) * .12f) * Mathf.PI * 2f) * .5f + .5f;
                        c = Color.Lerp(new Color(.055f,.019f,.009f), new Color(.29f,.105f,.043f), Mathf.Clamp01(grain * .72f + n * .28f));
                    } else if (kind == 1) {
                        float weave = Mathf.Clamp01(n * .7f + Mathf.PerlinNoise(u * 72f + 8f, v * 72f) * .3f);
                        c = Color.Lerp(new Color(.025f,.12f,.065f), new Color(.11f,.34f,.19f), weave);
                    } else if (kind == 2) {
                        float stripe = Mathf.Repeat(u * 18f, 1f);
                        c = new Color(.035f,.043f,.058f);
                        c = Color.Lerp(c, new Color(.42f,.39f,.34f), stripe < .035f ? .72f : .04f);
                        c *= .82f + n * .28f;
                    } else if (kind == 3) {
                        float gx = Mathf.Repeat(u * 6f + ((Mathf.FloorToInt(v * 6f) % 2) * .5f), 1f) - .5f;
                        float gy = Mathf.Repeat(v * 6f, 1f) - .5f;
                        float puff = Mathf.Clamp01(Mathf.Sqrt(gx*gx + gy*gy) * 2.4f);
                        c = Color.Lerp(new Color(.075f,.008f,.016f), new Color(.34f,.055f,.07f), puff);
                        c *= .86f + n * .18f;
                    } else if (kind == 4) {
                        float cx = Mathf.Repeat(u * 4f, 1f) - .5f, cy = Mathf.Repeat(v * 4f, 1f) - .5f;
                        float r = Mathf.Sqrt(cx*cx + cy*cy);
                        float motif = Mathf.Clamp01(1f - Mathf.Abs(r - .23f) * 16f);
                        c = Color.Lerp(new Color(.12f,.09f,.055f), new Color(.55f,.42f,.24f), Mathf.Max(motif, n * .22f));
                    } else {
                        float uu = Mathf.Repeat(u * 6f,1f) - .5f;
                        float vv = Mathf.Repeat(v * 6f,1f) - .5f;
                        float diamond = Mathf.Abs(uu) + Mathf.Abs(vv);
                        float medallion = Mathf.Clamp01(1f - Mathf.Abs(diamond - .24f) * 18f);
                        float inner = Mathf.Clamp01(1f - Mathf.Abs(diamond - .11f) * 24f);
                        float border = Mathf.Min(Mathf.Repeat(u*6f,1f),1f-Mathf.Repeat(u*6f,1f),
                                                 Mathf.Repeat(v*6f,1f),1f-Mathf.Repeat(v*6f,1f));
                        float edge = Mathf.Clamp01(1f - Mathf.Abs(border - .075f) * 36f);
                        c = new Color(.075f,.012f,.025f);
                        c = Color.Lerp(c,new Color(.20f,.055f,.065f),Mathf.Clamp01(n*.18f));
                        c = Color.Lerp(c,new Color(.52f,.34f,.15f),Mathf.Max(medallion,edge*.7f));
                        c = Color.Lerp(c,new Color(.72f,.59f,.34f),inner*.85f);
                    }
                    pixels[y * Size + x] = c;
                }
            tex.SetPixels(pixels); tex.Apply(true, false);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        private static Texture2D MakeNormal(string file, Texture2D source)
        {
            string path = "Assets/_SyndicateMafia/Materials/Generated/" + file + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            Color[] src = source.GetPixels();
            var dst = new Color[src.Length];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int xm = (x + Size - 1) % Size, xp = (x + 1) % Size;
                    int ym = (y + Size - 1) % Size, yp = (y + 1) % Size;
                    float dx = src[y*Size+xp].grayscale - src[y*Size+xm].grayscale;
                    float dy = src[yp*Size+x].grayscale - src[ym*Size+x].grayscale;
                    Vector3 n = new Vector3(-dx * 5f, -dy * 5f, 1f).normalized;
                    dst[y*Size+x] = new Color(n.x*.5f+.5f, n.y*.5f+.5f, n.z*.5f+.5f, 1f);
                }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true) { name=file, wrapMode=TextureWrapMode.Repeat, anisoLevel=8 };
            tex.SetPixels(dst); tex.Apply(true, false);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        public static void Apply(string materialFile, string textureName, int kind, Color tint)
        {
            string matPath = "Assets/_SyndicateMafia/Materials/" + materialFile + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) return;
            Texture2D albedo = Make(textureName + "_Albedo", kind);
            Texture2D normal = MakeNormal(textureName + "_Normal", albedo);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            mat.SetFloat("_Smoothness", kind == 3 ? .38f : (kind == 4 ? .62f : .28f));
            EditorUtility.SetDirty(mat);
        }

        public static Material CreateFeltMaterial()
        {
            const string path = "Assets/_SyndicateMafia/Materials/Casino_Felt.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = "Casino Felt" };
                AssetDatabase.CreateAsset(mat, path);
            }
            Texture2D albedo = Make("CasinoFelt_Albedo", 1);
            Texture2D normal = MakeNormal("CasinoFelt_Normal", albedo);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.color = Color.white;
            mat.SetFloat("_Smoothness", .18f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}