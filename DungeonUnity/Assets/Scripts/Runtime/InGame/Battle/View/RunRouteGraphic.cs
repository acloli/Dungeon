using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 分岐を同じ階にまとめたヘッダーの経路
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RunRouteGraphic : MaskableGraphic
    {
        private static readonly Color32 Passed = new Color32(72, 232, 221, 255);
        private static readonly Color32 Ahead = new Color32(133, 121, 170, 255);
        private static readonly Color32 Hollow = new Color32(17, 12, 44, 255);
        private int _count = 6;
        private int _position = 2;

        private bool _highlighted;

        public void SetHighlighted(bool highlighted)
        {
            if (_highlighted == highlighted) return;
            _highlighted = highlighted;
            SetVerticesDirty();
        }

        public int Count => _count;
        public bool AtBoss => _position == _count - 1;
        public Vector2 CurrentPoint => Point(Progress(_position));

        public void SetFloor(int floor, int total)
        {
            total = Mathf.Max(1, total);
            int count = Mathf.Min(10, total);
            int position = (Mathf.Clamp(floor, 1, total) - 1) * (count - 1) / Mathf.Max(1, total - 1);
            if (_count == count && _position == position) return;
            _count = count;
            _position = position;
            SetVerticesDirty();
        }

        private float Progress(int i)
        {
            if (i == _count - 1) return 1f;
            return Mathf.Min((float)i / (_count - 1), .835f * i / Mathf.Max(1, _count - 2));
        }

        private Vector2 Point(float t)
        {
            float x = Mathf.Lerp(16f, rectTransform.rect.width - 17f, t);
            return new Vector2(x, 14f * Mathf.Sin(t * 4f * Mathf.PI - .7f));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_count < 2) return;
            float end = Progress(_position);
            Color32 ahead = _highlighted ? new Color32(184, 165, 240, 255) : Ahead;
            for (int i = 0; i < 100 && i * .01f < end; i++)
            {
                var start = Point(i * .01f);
                var finish = Point(Mathf.Min(end, (i + 1) * .01f));
                int index = mesh.currentVertCount;
                Vector2 offset = Vector2.up * 3.3f;
                mesh.AddVert(start - offset, Passed, Vector2.zero);
                mesh.AddVert(start + offset, Passed, Vector2.zero);
                mesh.AddVert(finish + offset, Passed, Vector2.zero);
                mesh.AddVert(finish - offset, Passed, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
            for (float t = end + .034f; t < 1f; t += .034f)
                Disc(mesh, Point(t), 3.6f, ahead);
            for (int i = 0; i < _count - 1; i++)
            {
                if (i == _position) continue;
                Vector2 center = Point(Progress(i));
                Disc(mesh, center, 10, i < _position ? Passed : ahead);
                if (i > _position) Disc(mesh, center, 5.5f, Hollow);
            }
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= 20; i++)
            {
                float angle = -i * Mathf.PI / 10;
                mesh.AddVert(center + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}
