using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoChoques.Visuals
{
    /// <summary>Carretera de montaña: luz, cielo, roca a la derecha y valle con pinos a la izquierda.</summary>
    public static class Scenery
    {
        public const float Edge = 6f; // medio ancho de la vía
        const float Start = -60f, End = 1300f, ChunkLength = 170f;
        static readonly Color Haze = new Color(0.66f, 0.75f, 0.86f);

        public static Transform Build(float trackLength)
        {
            var root = new GameObject("Scenery").transform;
            BuildLight(root);
            BuildRoad(root);
            BuildGround(root);
            BuildMountains(root);
            BuildRocksAndTrees(root);
            BuildColliders(root, trackLength);
            return root;
        }

        /// <summary>Altura visual del terreno. La vía está en y = 0.</summary>
        public static float Height(float x, float z)
        {
            if (Mathf.Abs(x) <= Edge) return 0f;
            float d = Mathf.Abs(x) - Edge;
            if (x > 0f)
            {
                float cliff = 3.2f + 2.6f * Noise(z * 0.045f, 3f);
                float height = d < 2f ? cliff * Mathf.SmoothStep(0f, 1f, d / 2f) : cliff + (d - 2f) * 0.95f;
                height += (Noise(x * 0.16f, z * 0.13f) - 0.5f) * 4.5f * Mathf.Clamp01((d - 0.4f) / 4f);
                height += (Noise(x * 0.03f, z * 0.018f) - 0.4f) * 26f * Mathf.Clamp01((d - 6f) / 30f);
                return height;
            }
            float drop = d < 2.5f ? -9f * d / 2.5f : -9f - Mathf.Min(d - 2.5f, 70f) * 0.52f - Mathf.Max(0f, d - 72.5f) * 0.09f;
            drop += (Noise(x * 0.13f, z * 0.11f) - 0.5f) * 3f * Mathf.Clamp01((d - 2.5f) / 6f);
            drop += (Noise(x * 0.013f, z * 0.011f) - 0.5f) * 42f * Mathf.Clamp01((d - 40f) / 120f);
            return drop;
        }

        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 311.7f, y + 173.3f);

        static void BuildLight(Transform root)
        {
            foreach (Light other in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) other.enabled = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(38f, 52f, 0f); // desde el valle, para iluminar la roca
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;

            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 170f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4;

            Material sky = Materials.Create("Sky");
            sky.SetColor("_Horizon", Haze);
            sky.SetVector("_SunDir", -sun.transform.forward);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.43f, 0.52f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.37f, 0.37f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.24f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Haze;
            RenderSettings.fogDensity = 0.0017f;
        }

        static void BuildRoad(Transform root)
        {
            Material asphalt = Materials.Ground(new Color(0.23f, 0.235f, 0.25f), new Color(0.33f, 0.335f, 0.35f), 3.5f, 0.35f, 0f, 0f, 0.22f);
            asphalt.SetFloat("_Road", 1f);
            Material gravel = Materials.Ground(new Color(0.4f, 0.28f, 0.21f), new Color(0.6f, 0.45f, 0.34f), 4f, 1.2f, 0.25f, 0f, 0.05f);
            var white = new Finish(new Color(0.86f, 0.85f, 0.8f), 0.25f);
            var yellow = new Finish(new Color(0.93f, 0.6f, 0.08f), 0.25f);

            Strip(root, "Asphalt", -5f, 5f, 0.004f, asphalt);
            Strip(root, "Gravel left", -Edge - 0.15f, -5f, 0.002f, gravel);
            Strip(root, "Gravel right", 5f, Edge + 0.15f, 0.002f, gravel);
            var lines = new MeshBuilder();
            foreach (float x in new[] { -4.7f, 4.7f }) Flat(lines, x - 0.08f, x + 0.08f, 0.016f, white);
            foreach (float x in new[] { -0.15f, 0.15f }) Flat(lines, x - 0.065f, x + 0.065f, 0.016f, yellow);
            lines.ToObject("Lines", root, Materials.Prop).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Strip(Transform root, string name, float left, float right, float y, Material material)
        {
            var mesh = new MeshBuilder();
            Flat(mesh, left, right, y, new Finish(Color.white));
            GameObject go = mesh.ToObject(name, root, material);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            SetTangents(go.GetComponent<MeshFilter>().sharedMesh);
        }

        static void Flat(MeshBuilder mesh, float left, float right, float y, Finish finish)
        {
            for (float z = Start; z < End; z += 20f)
                mesh.Quad(new Vector3(left, y, z), new Vector3(right, y, z), new Vector3(right, y, z + 20f), new Vector3(left, y, z + 20f),
                    Vector3.up, Vector3.up, Vector3.up, Vector3.up, finish);
        }

        // Tangentes fijas a lo largo de la vía, necesarias para el relieve del shader.
        static void SetTangents(Mesh mesh)
        {
            var tangents = new Vector4[mesh.vertexCount];
            for (int i = 0; i < tangents.Length; i++) tangents[i] = new Vector4(0f, 0f, 1f, 1f);
            mesh.tangents = tangents;
        }

        static void BuildGround(Transform root)
        {
            Material rock = Materials.Ground(new Color(0.4f, 0.28f, 0.18f), new Color(0.76f, 0.6f, 0.4f), 1.3f, 2.2f, 0.5f, 0.7f, 0.06f);
            Material slope = Materials.Ground(new Color(0.3f, 0.23f, 0.15f), new Color(0.56f, 0.45f, 0.29f), 1f, 1.8f, 0.95f, 0.1f, 0.05f);
            GroundObject(root, "Cliff", Columns(1, 0f, 150f), 3f, rock);
            GroundObject(root, "Valley", Columns(-1, 0f, 900f), 5f, slope);
        }

        // Columnas más juntas cerca de la vía, donde se ve el detalle.
        static float[] Columns(int side, float from, float to)
        {
            var list = new List<float>();
            float step = 0.5f;
            for (float d = from; d < to; d += step)
            {
                list.Add(side * (Edge + 0.02f + d));
                step = Mathf.Min(step * 1.1f, 22f);
            }
            list.Add(side * (Edge + to));
            return list.ToArray();
        }

        static Mesh GroundMesh(string name, float[] columns, float from, float to, float step)
        {
            int rows = Mathf.CeilToInt((to - from) / step) + 1, width = columns.Length;
            var vertices = new Vector3[rows * width];
            var triangles = new List<int>();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < width; c++)
                    vertices[r * width + c] = new Vector3(columns[c], Height(columns[c], from + r * step), from + r * step);
            bool right = columns[0] > 0f;
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < width - 1; c++)
                {
                    int a = r * width + c, b = a + 1, d = a + width, e = d + 1;
                    triangles.AddRange(right ? new[] { a, d, b, b, d, e } : new[] { a, b, d, b, e, d });
                }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = vertices };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            SetTangents(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void GroundObject(Transform root, string name, float[] columns, float step, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(OwnedMesh));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = GroundMesh(name, columns, Start, End, step);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Cordillera lejana que se pierde en la bruma.</summary>
        static void BuildMountains(Transform root)
        {
            var mesh = new MeshBuilder();
            for (int layer = 0; layer < 3; layer++)
            {
                float radius = 850f + layer * 230f, height = (70f + layer * 55f) * 2.2f;
                var finish = new Finish(Color.Lerp(new Color(0.2f, 0.25f, 0.24f), new Color(0.36f, 0.42f, 0.52f), layer / 2f), 0f);
                const int steps = 260;
                for (int i = 0; i < steps; i++)
                {
                    Vector3 a = Ridge(i / (float)steps, radius), b = Ridge((i + 1) / (float)steps, radius);
                    a.y = Peak(i, layer, height);
                    b.y = Peak(i + 1, layer, height);
                    Vector3 normal = (Vector3.up * 1.5f - a.normalized).normalized;
                    mesh.Quad(new Vector3(a.x, -160f, a.z), new Vector3(b.x, -160f, b.z), b, a, normal, normal, normal, normal, finish);
                }
            }
            GameObject go = mesh.ToObject("Far mountains", root, Materials.Prop);
            go.AddComponent<FollowDepth>();
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static float Peak(int i, int layer, float height) =>
            -60f + height * (0.75f * Noise(i * 0.06f + layer * 31f, layer * 7f) + 0.2f * Noise(i * 0.21f, layer * 3f + 40f) + 0.07f * Noise(i * 0.7f, layer * 5f));

        static Vector3 Ridge(float t, float radius)
        {
            float angle = Mathf.Lerp(-200f, 60f, t) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
        }

        static void BuildRocksAndTrees(Transform root)
        {
            var random = new System.Random(7);
            Func<float, float, float> range = (a, b) => a + (float)random.NextDouble() * (b - a);
            var rocks = new MeshBuilder[4];
            var trees = new MeshBuilder[4];
            for (int i = 0; i < 4; i++)
            {
                rocks[i] = Rock(i);
                trees[i] = Tree(i);
            }

            for (float from = Start; from < End; from += ChunkLength)
            {
                var chunk = new MeshBuilder();
                float near = from < 750f ? 1f : 0.35f; // menos detalle donde no se llega
                for (int i = 0; i < 190 * near; i++)
                {
                    bool cliff = i % 2 == 0;
                    float x = cliff ? Edge + 0.9f + Mathf.Pow(range(0f, 1f), 2f) * 34f : -Edge - 3f - Mathf.Pow(range(0f, 1f), 1.6f) * 80f;
                    float z = from + range(0f, ChunkLength), size = Mathf.Lerp(0.25f, cliff ? 1.5f : 2.4f, Mathf.Pow(range(0f, 1f), 3f));
                    if (cliff) size = Mathf.Min(size, (x - Edge - 0.2f) * 0.6f); // no invade la vía
                    var scale = new Vector3(size * range(0.8f, 1.5f), size * range(0.6f, 1f), size * range(0.8f, 1.5f));
                    Quaternion turn = Quaternion.Euler(range(-20f, 20f), range(0f, 360f), range(-20f, 20f));
                    chunk.Append(rocks[i % 4], Matrix4x4.TRS(new Vector3(x, Height(x, z) + size * 0.15f, z), turn, scale), range(0.75f, 1.1f));
                }
                for (int i = 0; i < 520 * near; i++)
                {
                    bool valley = i % 8 != 0;
                    float x = valley ? -Edge - 11f - Mathf.Pow(range(0f, 1f), 1.5f) * 260f : Edge + range(14f, 80f);
                    float z = from + range(0f, ChunkLength);
                    if (Noise(x * 0.03f, z * 0.03f) < 0.33f) continue; // claros
                    float size = range(5f, 12f);
                    var scale = new Vector3(size * range(0.8f, 1.1f), size, size * range(0.8f, 1.1f));
                    Quaternion turn = Quaternion.Euler(range(-3f, 3f), range(0f, 360f), range(-3f, 3f));
                    chunk.Append(trees[i % 4], Matrix4x4.TRS(new Vector3(x, Height(x, z) - 0.3f, z), turn, scale), range(0.7f, 1.15f));
                }
                for (int i = 0; i < 620 * near * near; i++)
                {
                    bool cliff = i % 3 == 0;
                    float x = cliff ? Edge + range(0.1f, 12f) : -range(5.3f, 9f), z = from + range(0f, ChunkLength);
                    Tuft(chunk, new Vector3(x, Height(x, z) - 0.02f, z), range(0.12f, 0.4f), range(0f, 6f), range(0f, 1f));
                }
                chunk.ToObject("Rocks and trees", root, Materials.Prop);
            }
        }

        /// <summary>Mata de pasto seco: hojas finas que salen de un punto.</summary>
        static void Tuft(MeshBuilder mesh, Vector3 position, float size, float turn, float dry)
        {
            var finish = new Finish(Color.Lerp(new Color(0.27f, 0.32f, 0.12f), new Color(0.6f, 0.5f, 0.26f), dry), 0.05f);
            for (int i = 0; i < 6; i++)
            {
                float angle = turn + i * 1.05f;
                var lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = new Vector3(-lean.z, 0f, lean.x) * (size * 0.1f), foot = position + lean * (size * 0.12f);
                mesh.Triangle(foot - side, foot + side, position + lean * (size * 0.6f) + Vector3.up * size, Vector3.up, Vector3.up, Vector3.up, finish);
            }
        }

        static MeshBuilder Rock(int seed)
        {
            const int rows = 6, columns = 9;
            var mesh = new MeshBuilder();
            Func<int, int, Vector3> point = (r, c) =>
            {
                float theta = Mathf.PI * r / rows, phi = Mathf.PI * 2f * (c % columns) / columns;
                var p = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                return p * (0.65f + 0.75f * Noise(p.x * 1.3f + seed * 17f + p.y, p.z * 1.3f + seed * 5f - p.y));
            };
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    Vector3 a = point(r, c), b = point(r, c + 1), d = point(r + 1, c + 1), e = point(r + 1, c);
                    Vector3 normal = Vector3.Cross(d - a, e - b).normalized;
                    if (Vector3.Dot(normal, a + b + d + e) < 0f) normal = -normal;
                    Color color = new Color(0.72f, 0.61f, 0.48f) * (0.85f + 0.3f * Noise(r * 0.9f + seed, c * 0.9f));
                    mesh.Quad(a, b, d, e, normal, normal, normal, normal, new Finish(color, 0.08f));
                }
            return mesh;
        }

        /// <summary>Pino de altura 1: tronco y capas de ramas irregulares.</summary>
        static MeshBuilder Tree(int seed)
        {
            const int layers = 7, branches = 10;
            var mesh = new MeshBuilder();
            var inner = new Finish(new Color(0.075f, 0.13f, 0.06f), 0.05f);
            var outer = new Finish(new Color(0.15f, 0.23f, 0.09f), 0.05f);
            mesh.Cylinder(Vector3.zero, new Vector3(0f, 0.9f, 0f), 0.022f, 0.004f, 5, new Finish(new Color(0.23f, 0.16f, 0.1f), 0.05f));
            for (int layer = 0; layer < layers; layer++)
            {
                float t = layer / (float)(layers - 1);
                float y = Mathf.Lerp(0.14f, 0.86f, t), radius = Mathf.Lerp(0.23f, 0.04f, t), height = Mathf.Lerp(0.2f, 0.14f, t);
                int level = layer;
                Func<int, Vector3> tip = k =>
                {
                    k %= branches;
                    bool longBranch = k % 2 == 0;
                    float angle = k * Mathf.PI * 2f / branches + level * 0.7f;
                    float r = radius * (longBranch ? 1.1f : 0.55f) * (0.75f + 0.5f * Noise(k * 1.7f + seed * 9f, level * 2.3f));
                    return new Vector3(Mathf.Cos(angle) * r, y - (longBranch ? 0.035f : 0f), Mathf.Sin(angle) * r);
                };
                for (int i = 0; i < branches; i++)
                {
                    Vector3 a = tip(i), b = tip(i + 1), top = new Vector3(0f, y + height, 0f);
                    var na = new Vector3(a.x, radius * 0.6f, a.z);
                    var nb = new Vector3(b.x, radius * 0.6f, b.z);
                    mesh.Triangle(a, b, top, na, nb, na + nb, i % 2 == 0 ? outer : inner);
                }
            }
            return mesh;
        }

        /// <summary>Misma vía y mismo muro de siempre; el barranco baja por la ladera en vez de ser plano.</summary>
        static void BuildColliders(Transform root, float trackLength)
        {
            float middle = trackLength / 2f + 60f, length = trackLength + 240f;
            Solid(root, "Road", new Vector3(0f, -0.5f, middle), new Vector3(Edge * 2f, 1f, length));
            Solid(root, "Mountain", new Vector3(10f, 4f, middle), new Vector3(8f, 10f, length));
            // Empieza en y = -9, por debajo de donde la partida termina: el puntaje no cambia.
            var slope = new GameObject("Slope", typeof(MeshFilter), typeof(OwnedMesh));
            slope.transform.SetParent(root, false);
            Mesh mesh = GroundMesh("Slope", Columns(-1, 2.5f, 260f), Start, trackLength + 180f, 6f);
            slope.GetComponent<MeshFilter>().sharedMesh = mesh;
            slope.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        static void Solid(Transform root, string name, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.AddComponent<BoxCollider>().size = size;
        }
    }

    /// <summary>Mantiene la cordillera a la misma distancia de la cámara.</summary>
    public class FollowDepth : MonoBehaviour
    {
        void LateUpdate()
        {
            if (Camera.main != null) transform.position = new Vector3(0f, 0f, Camera.main.transform.position.z);
        }
    }
}
