using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 補給画面の背景色を画面全体に補間
    /// </summary>
    public sealed class BattleSupplyBackdrop : BaseMeshEffect
    {
        [SerializeField] private Color _top;
        [SerializeField] private Color _bottom;

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.color = Color.Lerp(_bottom, _top, Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y));
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
