using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 옥수수 알갱이의 메시·텍스처·재질·프리팹과 옥수수 상자 안 알갱이 더미를 만든다.
    /// 다시 실행하면 같은 에셋을 덮어쓴다(GUID 유지).
    /// </summary>
    public static class CornKernelBuilder
    {
        private const string TexturePath = "Assets/Materials/Corn_Kernel_Gradient.png";
        private const string MaterialPath = "Assets/Materials/Corn_Kernel_Textured.mat";
        private const string KernelMeshPath = "Assets/Meshes/CornKernel.asset";
        private const string PileMeshPath = "Assets/Meshes/CornKernels.asset";
        private const string CupMeshPath = "Assets/Meshes/CornCupKernels.asset";
        private const string CupPrefabPath = "Assets/Prefabs/Items/Item_CornCup.prefab";
        private const string KernelPrefabPath = "Assets/Prefabs/Items/CornKernel.prefab";
        private const string BoxPrefabPath = "Assets/Prefabs/Supplies/CornBox.prefab";

        // 알갱이 하나의 크기(m): 너비, 두께, 길이
        private static readonly Vector3 KernelSize = new Vector3(0.025f, 0.014f, 0.028f);

        // 더미가 차지하는 영역(상자 로컬 좌표). 씬의 옥수수 상자 안쪽에 맞춘다.
        private static readonly Vector2 PileX = new Vector2(-0.176f, 0.176f);
        private static readonly Vector2 PileZ = new Vector2(-0.33f, 0.226f);
        private const float PileTop = 0.188f;

        // 옥수수 컵이 가득 찼을 때 윗면의 높이와 반지름(m)
        private const float CupSurface = 0.192f;
        private const float CupRadius = 0.064f;

        [MenuItem("CinemaRush/옥수수 알갱이 만들기")]
        public static void Build()
        {
            Material material = BuildMaterial(BuildTexture());

            Mesh kernel = SaveMesh(KernelMesh(16, 12), KernelMeshPath);
            Mesh pile = SaveMesh(PileMesh(), PileMeshPath);

            var single = new GameObject("CornKernel", typeof(MeshFilter), typeof(MeshRenderer));
            single.GetComponent<MeshFilter>().sharedMesh = kernel;
            single.GetComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(single, KernelPrefabPath);
            Object.DestroyImmediate(single);

            GameObject box = PrefabUtility.LoadPrefabContents(BoxPrefabPath);
            Transform kernels = box.transform.Find("Kernels");
            kernels.GetComponent<MeshFilter>().sharedMesh = pile;
            kernels.GetComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(box, BoxPrefabPath);
            PrefabUtility.UnloadPrefabContents(box);

            Mesh cupTop = SaveMesh(CupMesh(), CupMeshPath);
            GameObject cup = PrefabUtility.LoadPrefabContents(CupPrefabPath);
            Transform corn = cup.transform.Find("CornVisual");
            corn.localPosition = new Vector3(0f, CupSurface, 0f);
            corn.localScale = Vector3.one;
            corn.GetComponent<MeshFilter>().sharedMesh = cupTop;
            corn.GetComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(cup, CupPrefabPath);
            PrefabUtility.UnloadPrefabContents(cup);

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 컵 안 옥수수의 윗면. 원점이 윗면 높이이며, 속은 잘린 원뿔로 받치고 위에만 알갱이를 얹는다.
        /// </summary>
        private static Mesh CupMesh()
        {
            Mesh kernel = KernelMesh(10, 8);
            var random = new System.Random(8);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            var parts = new List<CombineInstance>();
            // 아래에서부터 겹마다 (알갱이 수, 퍼지는 반지름, 높이). 위로 갈수록 좁혀 수북하게 만든다.
            var layers = new[] { (34, 0.053f, 0f), (28, 0.05f, 0.011f), (15, 0.034f, 0.021f) };
            foreach (var (count, spread, height) in layers)
            {
                for (int i = 0; i < count; i++)
                {
                    // 해바라기 씨 배열로 원 안에 고르게 놓고 흩뜨린다.
                    float radius = spread * Mathf.Sqrt((i + 0.5f) / count);
                    float angle = i * 2.39996f + height * 100f;
                    var position = new Vector3(Mathf.Cos(angle) * radius + Range(-0.004f, 0.004f), 0f,
                        Mathf.Sin(angle) * radius + Range(-0.004f, 0.004f));
                    position.y = height + Range(-0.004f, 0.005f);
                    parts.Add(new CombineInstance
                    {
                        mesh = kernel,
                        transform = Matrix4x4.TRS(position,
                            Quaternion.Euler(Range(-35f, 35f), Range(0f, 360f), Range(-35f, 35f)), Vector3.one * Range(0.88f, 1.05f))
                    });
                }
            }

            Mesh core = CupCore(20);
            parts.Add(new CombineInstance { mesh = core, transform = Matrix4x4.identity });

            var mesh = new Mesh { name = "CornCupKernels" };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(kernel);
            Object.DestroyImmediate(core);
            return mesh;
        }

        private static Mesh CupCore(int sides)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                var from = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var to = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 topA = from * CupRadius + Vector3.down * 0.004f;
                Vector3 topB = to * CupRadius + Vector3.down * 0.004f;
                Vector3 lowA = from * (CupRadius * 0.85f) + Vector3.down * 0.03f;
                Vector3 lowB = to * (CupRadius * 0.85f) + Vector3.down * 0.03f;

                int n = vertices.Count;
                vertices.AddRange(new[] { Vector3.zero, topB, topA, topA, topB, lowB, lowA });
                triangles.AddRange(new[] { n, n + 2, n + 1, n + 3, n + 4, n + 5, n + 3, n + 5, n + 6 });
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            var uvs = new Vector2[vertices.Count];
            System.Array.Fill(uvs, new Vector2(0.45f, 0.75f));
            mesh.uv = uvs;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>가로축은 알갱이의 뿌리(0)에서 머리(1)까지의 색, 세로축은 둘레 방향.</summary>
        private static Texture2D BuildTexture()
        {
            const int width = 128, height = 64;
            var gradient = new Gradient();
            gradient.SetKeys(new[]
            {
                new GradientColorKey(new Color(1f, 0.96f, 0.68f), 0f),
                new GradientColorKey(new Color(1f, 0.89f, 0.25f), 0.14f),
                new GradientColorKey(new Color(1f, 0.73f, 0.01f), 0.45f),
                new GradientColorKey(new Color(1f, 0.79f, 0.01f), 0.8f),
                new GradientColorKey(new Color(1f, 0.92f, 0.12f), 1f),
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                // 윗면 가운데(v=0.25)의 씨눈 자리는 조금 옅다.
                float across = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float along = (x + 0.5f) / width;
                    float germ = Mathf.Clamp01(1f - new Vector2((along - 0.3f) / 0.24f, (across - 0.25f) / 0.11f).magnitude);
                    texture.SetPixel(x, y, Color.Lerp(gradient.Evaluate(along), new Color(1f, 0.95f, 0.5f), germ * 0.8f));
                }
            }

            File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(TexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        private static Material BuildMaterial(Texture2D texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.58f);
            material.SetFloat("_Metallic", 0f);
            // 상자 안쪽 그늘에서도 노란색이 탁해지지 않게 약하게 스스로 빛난다.
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_EmissionColor", new Color(0.22f, 0.22f, 0.22f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// 뿌리(-Z)가 좁고 머리(+Z)가 넓고 둥근, 납작한 옥니 모양. 윗면 뿌리 쪽에 씨눈 홈이 있다.
        /// </summary>
        private static Mesh KernelMesh(int sides, int rings)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                // 양 끝에 고리를 촘촘히 둬서 둥근 모서리를 만든다.
                float t = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * r / rings);
                float cap = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(t * 2f - 1f), 5f)), 0.4f);
                float width = Mathf.Lerp(0.52f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.72f)) * cap;
                float thickness = Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.6f)) * cap;

                for (int s = 0; s <= sides; s++)
                {
                    float v = (float)s / sides;
                    float angle = v * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                    // 지수가 1보다 작으면 타원이 둥근 사각형에 가까워진다.
                    float x = Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.72f) * 0.5f * width;
                    float y = Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.8f) * 0.5f * thickness;
                    if (y > 0f)
                    {
                        float dent = Mathf.Clamp01(1f - new Vector2(x / 0.24f, (t - 0.3f) / 0.26f).sqrMagnitude);
                        y -= dent * 0.16f;
                    }

                    vertices.Add(Vector3.Scale(new Vector3(x, y, t - 0.5f), KernelSize));
                    uvs.Add(new Vector2(t, v));
                }
            }

            int row = sides + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * row + s, b = a + 1, c = a + row, d = c + 1;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            }

            var mesh = new Mesh { name = "CornKernel" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            // UV 이음새에서 법선이 갈라지지 않게 맞춘다.
            Vector3[] normals = mesh.normals;
            for (int r = 0; r <= rings; r++)
            {
                int first = r * row, last = first + sides;
                normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
            }

            // 양 끝 고리는 한 점으로 모이므로 길이 방향을 법선으로 쓴다.
            for (int s = 0; s <= sides; s++)
            {
                normals[s] = Vector3.back;
                normals[rings * row + s] = Vector3.forward;
            }

            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// 상자를 네모나게 꽉 채우되 윗면은 봉우리와 골이 불규칙하게 있다.
        /// 속은 판 하나로 채우고 윗면에만 알갱이를 흩어 쌓는다.
        /// </summary>
        private static Mesh PileMesh()
        {
            Mesh kernel = KernelMesh(10, 8);
            var random = new System.Random(54);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            var parts = new List<CombineInstance>();
            const float stepX = 0.02f, stepZ = 0.0215f, margin = 0.012f;
            int columns = Mathf.CeilToInt((PileX.y - PileX.x - margin * 2f) / stepX);
            int lines = Mathf.CeilToInt((PileZ.y - PileZ.x - margin * 2f) / stepZ);

            for (int layer = 0; layer < 2; layer++)
            {
                for (int i = 0; i <= columns; i++)
                {
                    for (int j = 0; j <= lines; j++)
                    {
                        float x = Mathf.Lerp(PileX.x + margin, PileX.y - margin, (float)i / columns) + Range(-0.005f, 0.005f);
                        float z = Mathf.Lerp(PileZ.x + margin, PileZ.y - margin, (float)j / lines) + Range(-0.005f, 0.005f);
                        // 윗겹은 뭉친 곳에만 얹는다.
                        if (layer == 1 && Mathf.PerlinNoise(x * 22f + 11f, z * 22f + 5f) < 0.45f) continue;

                        float y = Height(x, z) + layer * 0.009f + Range(-0.004f, 0.004f);
                        // 대부분 납작하게 눕되, 일부는 뒤집히거나 기울어 있다.
                        Quaternion rotation = Quaternion.Euler(Range(-30f, 30f), Range(0f, 360f), Range(-30f, 30f));
                        if (random.NextDouble() < 0.3) rotation *= Quaternion.Euler(0f, 0f, 180f);

                        parts.Add(new CombineInstance
                        {
                            mesh = kernel,
                            transform = Matrix4x4.TRS(new Vector3(x, y, z), rotation, Vector3.one * Range(0.88f, 1.1f))
                        });
                    }
                }
            }

            Mesh bed = BedMesh();
            parts.Add(new CombineInstance { mesh = bed, transform = Matrix4x4.identity });

            var pile = new Mesh { name = "CornKernels", indexFormat = IndexFormat.UInt32 };
            pile.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(kernel);
            Object.DestroyImmediate(bed);
            return pile;
        }

        /// <summary>더미 윗면의 높이. 크고 작은 굴곡을 겹쳐 불규칙하게 만든다.</summary>
        private static float Height(float x, float z)
        {
            float large = (Mathf.PerlinNoise(x * 9f + 3.7f, z * 9f + 8.1f) - 0.5f) * 0.07f;
            float small = (Mathf.PerlinNoise(x * 24f + 7f, z * 24f + 3f) - 0.5f) * 0.022f;
            // 상자 테두리(0.22) 밖으로 솟거나 너무 꺼지지 않게 묶는다.
            return Mathf.Clamp(PileTop - 0.012f + large + small, PileTop - 0.045f, PileTop + 0.012f);
        }

        /// <summary>알갱이 사이 틈으로 상자 바닥이 보이지 않게 받치는 속. 윗면보다 조금 낮다.</summary>
        private static Mesh BedMesh()
        {
            const int columns = 20, lines = 32;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            for (int j = 0; j <= lines; j++)
            {
                for (int i = 0; i <= columns; i++)
                {
                    float x = Mathf.Lerp(PileX.x, PileX.y, (float)i / columns);
                    float z = Mathf.Lerp(PileZ.x, PileZ.y, (float)j / lines);
                    vertices.Add(new Vector3(x, Height(x, z) - 0.009f, z));
                }
            }

            int row = columns + 1;
            for (int j = 0; j < lines; j++)
            {
                for (int i = 0; i < columns; i++)
                {
                    int a = j * row + i, b = a + row;
                    triangles.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            // 텍스처의 짙은 주황 지점 한 곳만 찍는다.
            var uvs = new Vector2[vertices.Count];
            System.Array.Fill(uvs, new Vector2(0.45f, 0.75f));
            mesh.uv = uvs;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            // Mesh API로 다시 채워야 GPU에 올라간 이전 모양도 함께 바뀐다.
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateBounds();
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
