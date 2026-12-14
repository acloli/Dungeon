using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 一覧の下端に残りのスクロール量に応じた影を描く
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PileEdgeFade : MaskableGraphic
    {
        [SerializeField] private ScrollRect _scroll;

        private void LateUpdate()
        {
            if (_scroll == null) return;
            float range = _scroll.content.rect.height - _scroll.viewport.rect.height;
            float remaining = range > 0 ? range * _scroll.verticalNormalizedPosition : 0;
            canvasRenderer.SetAlpha(Mathf.Clamp01(remaining / rectTransform.rect.height));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            AddRow(mesh, area, 0, 209);
            AddRow(mesh, area, .55f, 59);
            AddRow(mesh, area, 1, 0);
            for (int i = 0; i <= 2; i += 2)
            {
                mesh.AddTriangle(i, i + 2, i + 1);
                mesh.AddTriangle(i + 1, i + 2, i + 3);
            }
        }

        private static void AddRow(VertexHelper mesh, Rect area, float t, byte alpha)
        {
            float y = Mathf.Lerp(area.yMin, area.yMax, t);
            Color32 tint = new Color32(12, 9, 26, alpha);
            mesh.AddVert(new Vector2(area.xMin, y), tint, Vector2.zero);
            mesh.AddVert(new Vector2(area.xMax, y), tint, Vector2.zero);
        }
    }
}
