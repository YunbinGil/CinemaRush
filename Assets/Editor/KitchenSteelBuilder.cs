using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CinemaRush.EditorTools
{
    /// <summary>
    /// 주방 설비의 회색 부분을 스테인리스로 바꾼다. 외부 에셋은 색 팔레트 텍스처를 공유하므로,
    /// 팔레트의 회색 칸만 금속으로 바꾼 텍스처·재질을 만들어 씬의 주방 설비에만 입힌다.
    /// </summary>
    public static class KitchenSteelBuilder
    {
        private const string Generated = "Assets/Imported/0Selected/props/Generated";
        private const float SteelSmoothness = 0.62f;

        // 원본 재질 이름 → 스테인리스 재질 이름
        private static readonly Dictionary<string, string> Sources = new Dictionary<string, string>
        {
            { "Panda Mat", "Steel_Pandazole" },
            { "PandaMat_URP", "Steel_Pandazole" },
            { "PolygonOffice_01_A", "Steel_Office" },
            { "T_", "Steel_BurgerShop" },
        };

        private static readonly string[] Targets =
        {
            "Lobby/Storage/WestShelf_03",
            "Lobby/Kitchen/Prop_Fridge_02", "Lobby/Kitchen/Prop_Fridge_03",
            "Lobby/Kitchen/KitchenCabinet_01", "Lobby/Kitchen/KitchenCabinet_02", "Lobby/Kitchen/KitchenCabinet_03",
            "Lobby/Kitchen/KitchenCabinet_04", "Lobby/Kitchen/KitchenCabinet_05", "Lobby/Kitchen/KitchenCabinet_06",
            "Lobby/Kitchen/PopperSet/Prop_KitchenCabinet_01",
            "Lobby/Kitchen/Fryer", "Lobby/Kitchen/WorkBench_Right", "Lobby/Kitchen/CupDispenserTable",
            "Lobby/Kitchen/Prop_KitchenTable_04", "Lobby/Kitchen/Prop_KitchenTable_05", "Lobby/Kitchen/Prop_Griller",
            "Lobby/Kitchen/SM_mini_warmer", "Lobby/Kitchen/Microwave", "Lobby/Kitchen/TrashBin",
        };

        // 설비에 딸려 있지만 스테인리스가 아닌 것: 튀김기 거름망, 컵, 쓰레기
        private static readonly string[] Excluded = { "Prop_Frier_p02", "Prop_Frier_p03", "Cup_03", "Rubbish" };

        [MenuItem("CinemaRush/주방 설비 스테인리스 적용")]
        public static void Build()
        {
            var materials = new Dictionary<string, Material>();
            var scene = EditorSceneManager.GetActiveScene();

            foreach (string path in Targets)
            {
                GameObject target = GameObject.Find(path);
                if (target == null)
                {
                    Debug.LogWarning($"스테인리스 대상이 씬에 없습니다: {path}");
                    continue;
                }

                foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (Excluded.Any(renderer.name.Contains)) continue;

                    Material[] slots = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        if (slots[i] == null || !Sources.TryGetValue(slots[i].name, out string steelName)) continue;
                        if (!materials.TryGetValue(steelName, out Material steel))
                            materials[steelName] = steel = BuildMaterial(steelName, slots[i]);
                        slots[i] = steel;
                        changed = true;
                    }

                    if (!changed) continue;
                    renderer.sharedMaterials = slots;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }

            // 디스펜서는 이미 단색 금속 재질이라 값만 같은 느낌으로 맞춘다.
            var dispenser = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Dispenser_Steel.mat");
            dispenser.SetFloat("_Metallic", 1f);
            dispenser.SetFloat("_Smoothness", SteelSmoothness);
            EditorUtility.SetDirty(dispenser);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Material BuildMaterial(string name, Material source)
        {
            var original = (Texture2D)BaseTexture(source);
            Directory.CreateDirectory(Generated);

            Color32[] pixels = ReadPixels(original);
            var albedo = new Color32[pixels.Length];
            var mask = new Color32[pixels.Length];
            float plain = source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : 0.2f;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color color = pixels[i];
                Color.RGBToHSV(color, out _, out float saturation, out float value);
                // 채도가 낮은 중간 밝기만 회색으로 본다. 흰색과 검정은 그대로 둔다.
                bool steel = saturation < 0.18f && value > 0.24f && value < 0.76f;
                if (steel)
                {
                    float light = 0.12f + value * 0.95f;
                    color = new Color(light * 0.99f, light, light * 1.02f, color.a);
                }
                albedo[i] = color;
                mask[i] = new Color(steel ? 1f : 0f, 0f, 0f, steel ? SteelSmoothness : plain);
            }

            Texture2D baseMap = Save(albedo, original, $"{name}_Albedo", true);
            Texture2D maskMap = Save(mask, original, $"{name}_MetallicSmoothness", false);

            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", baseMap);
            material.SetTexture("_MainTex", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_MetallicGlossMap", maskMap);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture BaseTexture(Material material)
        {
            foreach (string property in material.GetTexturePropertyNames())
            {
                string lower = property.ToLowerInvariant();
                if ((property == "_BaseMap" || lower.Contains("albedo")) && material.GetTexture(property) != null)
                    return material.GetTexture(property);
            }
            throw new System.InvalidOperationException($"{material.name}: 기본 텍스처를 찾지 못했습니다.");
        }

        private static Color32[] ReadPixels(Texture2D source)
        {
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, target);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Color32[] pixels = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return pixels;
        }

        private static Texture2D Save(Color32[] pixels, Texture2D original, string name, bool color)
        {
            var texture = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            string path = $"{Generated}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = color;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            // 팔레트 칸의 경계 색이 섞이지 않게 원본의 필터를 따르고 압축하지 않는다.
            importer.filterMode = original.filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
