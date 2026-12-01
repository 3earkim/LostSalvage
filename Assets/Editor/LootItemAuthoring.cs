using UnityEditor;
using UnityEngine;

namespace LostSalvage
{
    // 원본 모델은 유지하고, 게임에서 공통으로 사용할 재질과 프리팹을 만든다.
    public static class LootItemAuthoring
    {
        private const string Folder = "Assets/Art/LootItem";
        private const string Textures = "Assets/item/textures 1/DefaultMaterial_";

        [MenuItem("Lost Salvage/Build Loot Item Prefab")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "LootItem");
            ImportTexture(Textures + "albedo.jpeg", true, false);
            ImportTexture(Textures + "AO.jpeg", false, false);
            ImportTexture(Textures + "normal.png", false, true);
            ImportTexture(Textures + "metallic.jpeg", false, false);
            ImportTexture(Textures + "roughness.jpeg", false, false);

            Material material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/SalvageItem.mat");
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, Folder + "/SalvageItem.mat");
            }
            material.color = Color.white;
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "albedo.jpeg");
            material.SetTexture("_EmissionMap", null);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "normal.png"));
            material.SetFloat("_BumpScale", .8f);
            material.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "AO.jpeg"));
            material.SetFloat("_OcclusionStrength", 1f);
            material.SetTexture("_MetallicGlossMap", BuildMetallicSmoothness());
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);

            GameObject root = new GameObject("Salvage Item");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/item/model.dae");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            model.name = "Model";
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            Bounds bounds = ModelBounds(model);
            model.transform.localScale *= .55f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = ModelBounds(model);
            model.transform.localPosition += new Vector3(-bounds.center.x, .005f - bounds.min.y, -bounds.center.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            bounds = ModelBounds(model);
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            root.AddComponent<LootItem>();
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/LootItem.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }

        private static Bounds ModelBounds(GameObject model)
        {
            Bounds bounds = new Bounds();
            bool first = true;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { bounds = renderer.bounds; first = false; }
                else bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        private static void ImportTexture(string path, bool color, bool normal)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = color;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static Texture2D BuildMetallicSmoothness()
        {
            string path = Folder + "/MetallicSmoothness.asset";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var metalImporter = (TextureImporter)AssetImporter.GetAtPath(Textures + "metallic.jpeg");
            var roughImporter = (TextureImporter)AssetImporter.GetAtPath(Textures + "roughness.jpeg");
            bool metalReadable = metalImporter.isReadable, roughReadable = roughImporter.isReadable;
            try
            {
                metalImporter.isReadable = true; metalImporter.SaveAndReimport();
                roughImporter.isReadable = true; roughImporter.SaveAndReimport();
                Texture2D metal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "metallic.jpeg");
                Texture2D rough = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "roughness.jpeg");
                var packed = new Texture2D(1024, 1024, TextureFormat.RGBA32, true, true);
                packed.name = "Item metallic and smoothness";
                // URP는 R에 금속성, A에 매끄러움을 사용한다. 거칠기는 반전해서 넣는다.
                for (int y = 0; y < packed.height; y++)
                    for (int x = 0; x < packed.width; x++)
                    {
                        float u = x / 1023f, v = y / 1023f;
                        packed.SetPixel(x, y, new Color(metal.GetPixelBilinear(u, v).r, 0f, 0f, 1f - rough.GetPixelBilinear(u, v).r));
                    }
                packed.Apply();
                AssetDatabase.CreateAsset(packed, path);
                return packed;
            }
            finally
            {
                metalImporter.isReadable = metalReadable; metalImporter.SaveAndReimport();
                roughImporter.isReadable = roughReadable; roughImporter.SaveAndReimport();
            }
        }
    }
}
