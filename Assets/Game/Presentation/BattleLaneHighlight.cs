using UnityEngine;
using UnityEngine.UI;

namespace MergeDefense
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BattleLaneHighlight : Graphic
    {
        private float leftTop;
        private float rightTop;
        private float leftBottom;
        private float rightBottom;

        public void SetShape(float leftTop, float rightTop, float leftBottom, float rightBottom)
        {
            this.leftTop = leftTop;
            this.rightTop = rightTop;
            this.leftBottom = leftBottom;
            this.rightBottom = rightBottom;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (color.a == 0f)
                return;

            float bottom = -rectTransform.rect.height;
            vertices.AddVert(new Vector3(leftTop, 0f), color, Vector2.zero);
            vertices.AddVert(new Vector3(rightTop, 0f), color, Vector2.zero);
            vertices.AddVert(new Vector3(rightBottom, bottom), color, Vector2.zero);
            vertices.AddVert(new Vector3(leftBottom, bottom), color, Vector2.zero);
            vertices.AddTriangle(0, 1, 2);
            vertices.AddTriangle(2, 3, 0);
        }
    }
}
