using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 手札の入力と表示補間を担当し使用の判定は戦闘サービスへ委譲する
    /// </summary>
    public sealed class BattleHandCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        [SerializeField] private CardIconView _icon;
        private BattlePageView _owner;
        private CanvasGroup _group;
        private Vector2 _targetPosition;
        private float _targetScale;
        private float _targetAngle;
        private float _targetAlpha = 1;
        private bool _hasPose;

        public bool IsTransferAnimating { get; private set; }

        public CardIconView Icon => _icon;
        public RectTransform Rect => (RectTransform)transform;
        public int HandIndex { get; private set; }
        public BattleHandCardViewModel Model { get; private set; }

        public void Configure(BattlePageView owner, int handIndex, BattleHandCardViewModel model)
        {
            _owner = owner;
            HandIndex = handIndex;
            Model = model;
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        }

        public void SetPose(Vector2 center, float scale, float angle, float alpha, bool immediate = false)
        {
            Rect.anchorMin = Rect.anchorMax = new Vector2(0, 1);
            Rect.pivot = new Vector2(.5f, .5f);
            Rect.sizeDelta = new Vector2(400, 562);
            _targetPosition = new Vector2(center.x, -center.y);
            _targetScale = scale;
            _targetAngle = angle;
            _targetAlpha = alpha;
            if (!_hasPose || immediate)
            {
                Rect.anchoredPosition = _targetPosition;
                Rect.localScale = Vector3.one * scale;
                Rect.localEulerAngles = new Vector3(0, 0, angle);
                if (_group != null) _group.alpha = alpha;
            }
            _hasPose = true;
        }

        public void SetTransferAnimating(bool active) => IsTransferAnimating = active;

        public void SetTransferPose(Vector2 center, float scale, float angle, float alpha)
        {
            Rect.anchoredPosition = new Vector2(center.x,-center.y);
            Rect.localScale = Vector3.one * scale;
            Rect.localEulerAngles = new Vector3(0,0,angle);
            if (_group != null) _group.alpha = alpha;
        }

        public void OnBeginDrag(PointerEventData eventData) => _owner?.BeginCardDrag(this, eventData);
        public void OnDrag(PointerEventData eventData) => _owner?.MoveCardDrag(this, eventData);
        public void OnEndDrag(PointerEventData eventData) => _owner?.EndCardDrag(this, eventData);

        public void OnCancel(BaseEventData eventData) => _owner?.CancelCardPresentation(true);

        private void LateUpdate()
        {
            if (!_hasPose || IsTransferAnimating) return;
            float blend = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22);
            Rect.anchoredPosition = Vector2.Lerp(Rect.anchoredPosition, _targetPosition, blend);
            Rect.localScale = Vector3.Lerp(Rect.localScale, Vector3.one * _targetScale, blend);
            float angle = Mathf.LerpAngle(Rect.localEulerAngles.z, _targetAngle, blend);
            Rect.localEulerAngles = new Vector3(0, 0, angle);
            if (_group != null) _group.alpha = Mathf.Lerp(_group.alpha, _targetAlpha, blend);
        }
    }
}
