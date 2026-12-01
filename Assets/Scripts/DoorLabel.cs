using UnityEngine;

namespace LostSalvage
{
    // 저장된 3D 글자 재질에 현재 글꼴의 텍스처를 연결한다.
    // 편집 모드에서도 같은 방식으로 표시하며, 공유 재질 에셋은 변경하지 않는다.
    [ExecuteAlways]
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class DoorLabel : MonoBehaviour
    {
        private static readonly int FontTexture = Shader.PropertyToID("_MainTex");
        private TextMesh text;
        private MeshRenderer textRenderer;
        private MaterialPropertyBlock properties;

        private void OnEnable()
        {
            text = GetComponent<TextMesh>();
            textRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
            RefreshTexture();
            Font.textureRebuilt += OnFontTextureRebuilt;
        }

        private void OnFontTextureRebuilt(Font font)
        {
            if (text && text.font == font) RefreshTexture();
        }

        private void RefreshTexture()
        {
            if (!text || !text.font || !textRenderer) return;

            textRenderer.GetPropertyBlock(properties);
            properties.SetTexture(FontTexture, text.font.material.mainTexture);
            textRenderer.SetPropertyBlock(properties);
        }

        private void OnDisable()
        {
            Font.textureRebuilt -= OnFontTextureRebuilt;
        }
    }
}
