using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LayerLatte
{
    public class CoachMark : MonoBehaviour, ICanvasRaycastFilter, IPointerClickHandler
    {
        [SerializeField] Shader spotlightShader;
        [SerializeField] Image[] silhouettes;
        [SerializeField] Image shade;
        [SerializeField] Image[] edges;
        [SerializeField] Image clearStencil;
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text label;

        readonly Vector3[] corners = new Vector3[4];
        Image[] targets;
        Material maskMaterial, shadeMaterial, edgeMaterial, clearMaterial;
        Action onClose;
        bool tapAnywhere;

        public bool Visible => gameObject.activeSelf;

        public void Show(string text, Image[] focus, bool anywhere, Action closed)
        {
            targets = focus;
            tapAnywhere = anywhere;
            onClose = closed;
            label.text = text;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PrepareMaterials();
            UpdateSpotlight();
        }

        void LateUpdate() => UpdateSpotlight();

        void PrepareMaterials()
        {
            if (maskMaterial != null) return;
            maskMaterial = BuildMaterial(0, CompareFunction.Always, StencilOp.Replace, true, false);
            shadeMaterial = BuildMaterial(1, CompareFunction.NotEqual, StencilOp.Keep, false, true);
            clearMaterial = BuildMaterial(2, CompareFunction.Always, StencilOp.Zero, true, false);
            edgeMaterial = BuildMaterial(3, CompareFunction.NotEqual, StencilOp.Keep, false, true);
            shade.material = shadeMaterial;
            clearStencil.material = clearMaterial;
            foreach (var image in silhouettes) image.material = maskMaterial;
            foreach (var image in edges) image.material = edgeMaterial;
        }

        Material BuildMaterial(int mode, CompareFunction compare, StencilOp pass, bool writeMask, bool showColor)
        {
            var material = new Material(spotlightShader);
            material.SetInt("_Mode", mode);
            material.SetInt("_Compare", (int)compare);
            material.SetInt("_Pass", (int)pass);
            material.SetInt("_WriteMask", writeMask ? 128 : 0);
            material.SetInt("_Channels", showColor ? (int)ColorWriteMask.All : 0);
            return material;
        }

        void UpdateSpotlight()
        {
            if (maskMaterial == null) return;
            var frame = (RectTransform)transform;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < silhouettes.Length; i++)
            {
                var source = targets != null && i < targets.Length ? targets[i] : null;
                bool visible = source != null && source.isActiveAndEnabled && source.overrideSprite != null;
                silhouettes[i].enabled = visible;
                edges[i].enabled = visible;
                if (!visible) continue;
                Align(silhouettes[i], source, frame.lossyScale);
                Align(edges[i], source, frame.lossyScale);
                source.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    float y = frame.InverseTransformPoint(corner).y;
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            float halfBubble = bubble.rect.height * 0.5f;
            float bottom = frame.rect.yMin + halfBubble + 36f;
            float top = frame.rect.yMax - halfBubble - 36f;
            float yBelow = minY - halfBubble - 24f;
            bool preferAbove = minY < frame.rect.height * -0.24f || yBelow < bottom;
            float wanted = float.IsPositiveInfinity(minY)
                ? frame.rect.height * -0.22f
                : preferAbove ? maxY + halfBubble + 24f : yBelow;
            bubble.anchoredPosition = new Vector2(0f, Mathf.Clamp(wanted, bottom, top));
        }

        static void Align(Image copy, Image source, Vector3 parentScale)
        {
            var rect = source.rectTransform;
            var target = copy.rectTransform;
            copy.sprite = source.overrideSprite;
            copy.type = source.type;
            copy.preserveAspect = source.preserveAspect;
            copy.fillCenter = source.fillCenter;
            copy.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            target.pivot = rect.pivot;
            target.sizeDelta = rect.rect.size;
            target.SetPositionAndRotation(rect.position, rect.rotation);
            Vector3 scale = rect.lossyScale;
            target.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, 1f);
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (tapAnywhere || targets == null) return true;
            foreach (var target in targets)
            {
                if (target != null && target.isActiveAndEnabled && target.raycastTarget &&
                    RectTransformUtility.RectangleContainsScreenPoint(target.rectTransform, screenPoint, eventCamera))
                    return false;
            }
            return true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (tapAnywhere) Hide();
        }

        public void Hide()
        {
            var closed = onClose;
            Dismiss();
            closed?.Invoke();
        }

        public void Dismiss()
        {
            gameObject.SetActive(false);
            targets = null;
            onClose = null;
        }

        void OnDestroy()
        {
            foreach (var material in new[] { maskMaterial, shadeMaterial, edgeMaterial, clearMaterial })
            {
                if (material == null) continue;
                if (Application.isPlaying) Destroy(material);
                else DestroyImmediate(material);
            }
        }
    }
}
