using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 共通フェードの進行に合わせて本体だけを動かし、暗幕を先に表示する
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class RunWindowMotion : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private bool _popup;
        private CanvasGroup _group;
        private Image _shade;
        private Color _color;
        private Vector2 _home;
        private Vector3 _scale;
        private bool _moving;
        private float _previous;
        private bool _closing;
        private bool _fadeInPlace;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _fadeInPlace = TryGetComponent<EventDialog>(out _) || TryGetComponent<TreasureDialog>(out _) || TryGetComponent<RewardDialog>(out _);
            _shade = GetComponent<Image>();
            if (_shade != null) _color = _shade.color;
        }

        private void OnEnable()
        {
            _previous = 0;
            _closing = false;
        }

        private void LateUpdate()
        {
            float alpha = _group.alpha;
            if (alpha >= 1 || RunTransition.Speed <= 0)
            {
                Restore();
                _previous = alpha;
                return;
            }
            if (!_moving)
            {
                _home = _panel.anchoredPosition;
                _scale = _panel.localScale;
                _moving = true;
            }

            if (alpha != _previous) _closing = alpha < _previous;
            bool opening = !_closing;
            _previous = alpha;
            float seconds = UISettings.Instance.DefaultTransitionDuration;
            float duration = _popup ? (opening ? .16f : .12f) : (opening ? .2f : .16f);
            float t = Mathf.Clamp01((opening ? alpha : 1 - alpha) * seconds * RunTransition.Speed / duration);
            float remaining = opening ? 1 - t : t;
            float offset = _closing && _fadeInPlace ? 0 : remaining * remaining * remaining;
            if (_popup) _panel.localScale = _scale * (1 - .06f * offset);
            else _panel.anchoredPosition = _home + Vector2.down * (48 * _scale.y * offset);

            if (_shade != null && _color.a < 1)
            {
                var tint = _color;
                tint.a = Mathf.Min(1, _color.a * (2 - alpha));
                _shade.color = tint;
            }
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (!_moving) return;
            _moving = false;
            _panel.anchoredPosition = _home;
            _panel.localScale = _scale;
            if (_shade != null) _shade.color = _color;
        }
    }
}
