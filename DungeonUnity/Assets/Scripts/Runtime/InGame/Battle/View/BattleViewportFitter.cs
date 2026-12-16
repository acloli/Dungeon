using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// セーフエリア内へ基準解像度の戦闘レイアウトを収める
    /// </summary>
    [ExecuteAlways]
    public sealed class BattleViewportFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform _safeArea;
        [SerializeField] private RectTransform _content;
        private Rect _lastSafeArea;
        private Vector2 _lastSize;

        public RectTransform Content => _content;

        private void OnEnable() => Apply();

        private void LateUpdate()
        {
            var rect = transform as RectTransform;
            if (rect != null && (_lastSize != rect.rect.size || _lastSafeArea != Screen.safeArea))
                Apply();
        }

        public void Apply()
        {
            var rect = transform as RectTransform;
            if (rect == null || _safeArea == null || _content == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            Vector2 size = rect.rect.size;
            if (size.x <= 0 || size.y <= 0)
                return;

            _lastSize = size;
            _lastSafeArea = Screen.safeArea;
            _safeArea.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
            _safeArea.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
            Vector2 available = Vector2.Scale(_lastSize, _safeArea.anchorMax - _safeArea.anchorMin);
            float scale = Mathf.Max(0.001f, Mathf.Min(available.x / 1080f, available.y / 1920f));
            _content.sizeDelta = new Vector2(1080, 1920);
            _content.localScale = Vector3.one * scale;
            _content.anchoredPosition = Vector2.zero;
        }
    }
}
