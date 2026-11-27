using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survivalist
{
    public enum SurfaceStyle { Paint, Asphalt, Concrete, Metal, Dirt, Bark, Foliage, Tile }

    public sealed class CampaignArt : IDisposable
    {
        private readonly Material template;
        private readonly Material signal;
        private readonly Dictionary<SurfaceStyle, Texture2D> grains = new();
        private readonly Dictionary<(Color32, bool, SurfaceStyle), Material> materials = new();
        public readonly Mesh Cube;
        public readonly Mesh BeveledCube;
        public readonly Mesh Cylinder;
        public readonly Mesh RidgeRoof;
        public readonly Mesh Canopy;

        public CampaignArt(Material template, Material signal)
        {
            this.template = template;
            this.signal = signal;
            Cube = ReadPrimitive(PrimitiveType.Cube);
            BeveledCube = CreateBeveledCube();
            Cylinder = ReadPrimitive(PrimitiveType.Cylinder);
            RidgeRoof = CreateRoof();
            Canopy = CreateCanopy();
        }

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        public Material Paint(string hex, bool glow = false, SurfaceStyle style = SurfaceStyle.Paint)
        {
            Color color = Hex(hex);
            var key = ((Color32)color, glow, style);
            if (materials.TryGetValue(key, out Material existing)) return existing;

            var material = new Material(glow ? signal : template) { name = style + " " + hex };
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", glow ? Texture2D.whiteTexture : Grain(style));
            material.SetColor("_SpecColor", new Color(0.13f, 0.13f, 0.12f));
            material.SetFloat("_Smoothness", style == SurfaceStyle.Metal ? 0.26f : 0.13f);
            if (glow)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 0.65f);
            }
            materials.Add(key, material);
            return material;
        }

        internal Texture2D Grain(SurfaceStyle style)
        {
            if (grains.TryGetValue(style, out Texture2D texture)) return texture;
            const int size = 64;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = style + " grain",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var random = new System.Random(6947 + (int)style * 31);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float weather = PeriodicNoise(u, v, 3);
                float marks = PeriodicNoise(u, v, 9);
                float grit = (float)random.NextDouble();
                float value = style switch
                {
                    SurfaceStyle.Asphalt => 0.51f + weather * 0.18f + grit * 0.30f,
                    SurfaceStyle.Concrete => 0.64f + weather * 0.23f + grit * 0.12f - (marks < 0.31f ? 0.11f : 0f),
                    SurfaceStyle.Metal => 0.56f + weather * 0.28f + grit * 0.12f +
                        (Mathf.Cos(u * 16 * Mathf.PI) > 0.64f ? 0.14f : 0f) - (marks < 0.29f ? 0.23f : 0f),
                    SurfaceStyle.Dirt => 0.43f + weather * 0.31f + marks * 0.14f + grit * 0.17f,
                    SurfaceStyle.Bark => 0.51f + PeriodicNoise(u, v, 8, 2) * 0.30f +
                        Mathf.Sin(u * 34 * Mathf.PI) * 0.12f + grit * 0.09f,
                    SurfaceStyle.Foliage => 0.50f + weather * 0.21f + marks * 0.26f + grit * 0.16f,
                    SurfaceStyle.Tile => x % 16 == 0 || y % 16 == 0
                        ? 0.59f + grit * 0.10f : 0.73f + weather * 0.22f + grit * 0.08f,
                    _ => 0.75f + weather * 0.18f + grit * 0.13f
                };
                byte gray = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
                pixels[y * size + x] = new Color32(gray, gray, gray, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            grains.Add(style, texture);
            return texture;
        }

        private static float PeriodicNoise(float u, float v, float horizontal, float vertical = 0)
        {
            if (vertical <= 0) vertical = horizontal;
            float x = 7.53f + u * horizontal;
            float y = 4.82f + v * vertical;
            float top = Mathf.Lerp(Mathf.PerlinNoise(x, y), Mathf.PerlinNoise(x - horizontal, y), u);
            float bottom = Mathf.Lerp(Mathf.PerlinNoise(x, y - vertical),
                Mathf.PerlinNoise(x - horizontal, y - vertical), u);
            return Mathf.Lerp(top, bottom, v);
        }

        public Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            bool shadow = true)
        {
            return Part(parent, name, position, size, material, Cube, shadow);
        }

        internal Transform Beveled(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            bool shadow = true)
        {
            return Part(parent, name, position, size, material, BeveledCube, shadow);
        }

        public static Transform Part(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            Mesh mesh, bool shadow = true)
        {
            var part = new GameObject(name);
            var transform = part.transform;
            transform.SetParent(parent, false);
            transform.localPosition = position;
            transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = shadow;
            return transform;
        }

        private static Mesh ReadPrimitive(PrimitiveType type)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.SetActive(false);
            Mesh mesh = obj.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.Destroy(obj);
            return mesh;
        }

        private static Mesh CreateRoof()
        {
            Vector3[] corners =
            {
                new(-0.5f, 0, -0.5f), new(0.5f, 0, -0.5f), new(0, 1, -0.5f),
                new(-0.5f, 0, 0.5f), new(0.5f, 0, 0.5f), new(0, 1, 0.5f)
            };
            int[] faces = { 0, 2, 1, 3, 4, 5, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 4 };
            var vertices = new Vector3[faces.Length];
            var uv = new Vector2[faces.Length];
            var triangles = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                vertices[i] = corners[faces[i]];
                uv[i] = new Vector2(vertices[i].x + vertices[i].z + 1f, vertices[i].y);
                triangles[i] = i;
            }
            var mesh = new Mesh { name = "Folded roof", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateBeveledCube()
        {
            const float inner = 0.36f;
            const float bevel = 0.14f;
            float[] steps = { -0.5f, -inner, inner, 0.5f };
            Vector3[] axes = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            var vertices = new List<Vector3>(96);
            var normals = new List<Vector3>(96);
            var uv = new List<Vector2>(96);
            var triangles = new List<int>(324);
            foreach (Vector3 axis in axes)
            {
                int first = vertices.Count;
                Vector3 right = Mathf.Abs(axis.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, axis);
                Vector3 up = Vector3.Cross(axis, right);
                for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    Vector3 point = axis * 0.5f + right * steps[x] + up * steps[y];
                    Vector3 flat = new(Mathf.Clamp(point.x, -inner, inner), Mathf.Clamp(point.y, -inner, inner),
                        Mathf.Clamp(point.z, -inner, inner));
                    Vector3 normal = (point - flat).normalized;
                    vertices.Add(flat + normal * bevel);
                    normals.Add(normal);
                    uv.Add(new Vector2(steps[x] + 0.5f, steps[y] + 0.5f));
                }
                for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                {
                    int vertex = first + y * 4 + x;
                    triangles.Add(vertex);
                    triangles.Add(vertex + 1);
                    triangles.Add(vertex + 5);
                    triangles.Add(vertex);
                    triangles.Add(vertex + 5);
                    triangles.Add(vertex + 4);
                }
            }
            var mesh = new Mesh { name = "Beveled box" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static Mesh CreateCanopy()
        {
            const int sides = 7;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                float next = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 a = new(Mathf.Cos(angle) * 0.5f, -0.04f, Mathf.Sin(angle) * 0.47f);
                Vector3 b = new(Mathf.Cos(next) * 0.5f, -0.04f, Mathf.Sin(next) * 0.47f);
                Vector3 c = a * 0.66f + Vector3.up * (i % 2 == 0 ? 0.32f : 0.45f);
                Vector3 d = b * 0.66f + Vector3.up * ((i + 1) % sides % 2 == 0 ? 0.32f : 0.45f);
                AddFace(a, c, b);
                AddFace(c, d, b);
                AddFace(c, new Vector3(0.05f, 0.57f, 0), d);
                AddFace(a, b, new Vector3(-0.06f, -0.39f, 0.11f));
            }
            var mesh = new Mesh { name = "Faceted canopy" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;

            void AddFace(Vector3 a, Vector3 b, Vector3 c)
            {
                triangles.Add(vertices.Count);
                triangles.Add(vertices.Count + 1);
                triangles.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                uv.Add(Vector2.zero);
                uv.Add(Vector2.right);
                uv.Add(Vector2.up);
            }
        }

        public void Dispose()
        {
            foreach (Material material in materials.Values) UnityEngine.Object.Destroy(material);
            foreach (Texture2D grain in grains.Values) UnityEngine.Object.Destroy(grain);
            UnityEngine.Object.Destroy(BeveledCube);
            UnityEngine.Object.Destroy(RidgeRoof);
            UnityEngine.Object.Destroy(Canopy);
        }
    }
}
