using UnityEditor;
using UnityEngine;

namespace LostSalvage
{
    // 가구 편집 도구에서 공통으로 사용하는 기본 도형과 재질 생성이다.
    public static class EditorModeling
    {
        public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool solid = false) => Part(parent, name, position, size, material, PrimitiveType.Cube, solid);

        public static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, PrimitiveType shape, bool solid = false)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        public static Material LoadMaterial(string folder, string name, Color color, float metallic, float smoothness)
        {
            string path = folder + "/" + name.Replace(' ', '_') + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
