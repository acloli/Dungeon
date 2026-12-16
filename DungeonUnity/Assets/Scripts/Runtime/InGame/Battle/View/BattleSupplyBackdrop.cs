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
        [SerializeField] private Color _shopTop;
        [SerializeField] private Color _shopBottom;
        private bool _showShop;

        public void ShowShop(bool showShop)
        {
            if (_showShop == showShop) return;
            _showShop = showShop;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            Color top = _showShop ? _shopTop : _top;
            Color bottom = _showShop ? _shopBottom : _bottom;
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.color = Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y));
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
