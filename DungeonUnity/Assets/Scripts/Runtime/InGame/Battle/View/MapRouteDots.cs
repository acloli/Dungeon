using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    [RequireComponent(typeof(Image))]
    public sealed class MapRouteDots : BaseMeshEffect
    {
        private const float EndpointInset = 67f;
        private const float DotSpacing = 23f;

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || !(graphic is Image image) || image.sprite == null)
            {
                return;
            }

            vertices.Clear();
            Rect rect = image.GetPixelAdjustedRect();
            float length = rect.width - 2f * EndpointInset;
            if (length <= 0f)
            {
                return;
            }

            Vector4 uv = DataUtility.GetOuterUV(image.sprite);
            Color32 tint = image.color;
            float radius = rect.height / 2f;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / DotSpacing));
            for (int i = 0; i < count; i++)
            {
                float x = rect.xMin + EndpointInset + (i + 0.5f) * length / count;
                int start = vertices.currentVertCount;
                vertices.AddVert(new Vector3(x - radius, -radius), tint, new Vector2(uv.x, uv.y));
                vertices.AddVert(new Vector3(x - radius, radius), tint, new Vector2(uv.x, uv.w));
                vertices.AddVert(new Vector3(x + radius, radius), tint, new Vector2(uv.z, uv.w));
                vertices.AddVert(new Vector3(x + radius, -radius), tint, new Vector2(uv.z, uv.y));
                vertices.AddTriangle(start, start + 1, start + 2);
                vertices.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
