using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProceduralMascotGraphic : MaskableGraphic
    {
        [SerializeField] [Range(0f, 1f)] private float morphT = 0.5f;

        public float MorphT
        {
            get { return morphT; }
        }

        public void SetMorphState(float normalizedT, Color faceColor)
        {
            float clamped = Mathf.Clamp01(normalizedT);
            bool changed = Mathf.Abs(morphT - clamped) > 0.0001f || color != faceColor;
            morphT = clamped;
            if (color != faceColor)
            {
                color = faceColor;
            }
            if (changed)
            {
                SetVerticesDirty();
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureCanvasTexCoord1();
            SetVerticesDirty();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            EnsureCanvasTexCoord1();
        }

        private void EnsureCanvasTexCoord1()
        {
            Canvas rootCanvas = canvas;
            if (rootCanvas != null && (rootCanvas.additionalShaderChannels & AdditionalCanvasShaderChannels.TexCoord1) == 0)
            {
                rootCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f) return;

            Color32 vertColor = color;
            Vector4 uv1 = new Vector4(Mathf.Clamp01(morphT), 0f, 0f, 0f);

            UIVertex v0 = UIVertex.simpleVert;
            v0.position = new Vector3(rect.xMin, rect.yMin, 0f);
            v0.color = vertColor;
            v0.uv0 = new Vector4(0f, 0f, 0f, 0f);
            v0.uv1 = uv1;

            UIVertex v1 = UIVertex.simpleVert;
            v1.position = new Vector3(rect.xMin, rect.yMax, 0f);
            v1.color = vertColor;
            v1.uv0 = new Vector4(0f, 1f, 0f, 0f);
            v1.uv1 = uv1;

            UIVertex v2 = UIVertex.simpleVert;
            v2.position = new Vector3(rect.xMax, rect.yMax, 0f);
            v2.color = vertColor;
            v2.uv0 = new Vector4(1f, 1f, 0f, 0f);
            v2.uv1 = uv1;

            UIVertex v3 = UIVertex.simpleVert;
            v3.position = new Vector3(rect.xMax, rect.yMin, 0f);
            v3.color = vertColor;
            v3.uv0 = new Vector4(1f, 0f, 0f, 0f);
            v3.uv1 = uv1;

            vh.AddVert(v0);
            vh.AddVert(v1);
            vh.AddVert(v2);
            vh.AddVert(v3);

            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
