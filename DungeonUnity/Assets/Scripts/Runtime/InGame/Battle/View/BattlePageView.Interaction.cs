using System;
using System.Collections.Generic;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.Common.UI.MultiIcon;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed partial class BattlePageView
    {
        private Action<int> _onCardInspected;
        private Func<int, int, bool> _onCardPlayRequested;
        private Action _onCardCanceled;
        private readonly List<BattleHandCardViewModel> _handModels = new List<BattleHandCardViewModel>();
        private readonly List<Image> _guideDots = new List<Image>();
        private Image _guideArrow;
        private BattleHandCard _draggedCard;
        private int _dragPointer;
        private int _aimedEnemy = -1;
        private bool _dragAboveHand;
        private float _inputCooldownUntil;
        private RectTransform _playedGhost;
        private CanvasGroup _ghostGroup;
        private float _ghostStarted;
        private Vector2 _ghostOrigin;
        private Vector3 _ghostScale;
        private Action<int> _onNativeCardClicked;

        public bool IsAiming => _draggedCard != null && _dragAboveHand;
        public int AimedEnemyIndex => _aimedEnemy;
        public bool IsGuideVisible => _guideArrow != null && _guideArrow.gameObject.activeSelf;

        public void WireCardInteractions(Action<int> onInspected, Func<int, int, bool> onPlay, Action onCanceled)
        {
            _onCardInspected = onInspected;
            _onCardPlayRequested = onPlay;
            _onCardCanceled = onCanceled;
        }

        private bool BuildNativeHand(IReadOnlyList<BattleHandCardViewModel> models, Action<int> onClicked)
        {
            if (_presentationRoot == null || _presentationCatalog == null || _handCardTemplate == null ||
                _handCardTemplate.GetComponent<BattleHandCard>() == null) return false;
            int count = models?.Count ?? 0;
            bool changed = count != _handModels.Count;
            for (int i = 0; !changed && i < count; i++) changed = !ReferenceEquals(_handModels[i].Card, models[i].Card);
            if (changed) CancelCardPresentation(false);
            _onNativeCardClicked = onClicked;
            bool redeal = _redealHand;
            _redealHand = false;
            _awaitingTurnSnapshot = false;
            var previous = _handCards.ToArray();
            var previousModels = _handModels.ToArray();
            var used = new bool[previous.Length];
            var next = new List<CardIconView>();
            var incoming = new List<BattleHandCard>();
            for (int i = 0; i < count; i++)
            {
                CardIconView icon = null;
                for (int old = 0; !redeal && old < previous.Length && old < previousModels.Length; old++)
                {
                    if (used[old] || !ReferenceEquals(previousModels[old].Card,models[i].Card)) continue;
                    used[old] = true;
                    icon = previous[old];
                    break;
                }
                if (icon == null)
                {
                    icon = Instantiate(_handCardTemplate,_handCardRoot);
                    incoming.Add(icon.GetComponent<BattleHandCard>());
                }
                icon.gameObject.SetActive(true);
                next.Add(icon);
            }
            for (int i = 0; i < previous.Length; i++)
            {
                if (used[i]) continue;
                previous[i].gameObject.SetActive(false);
                Destroy(previous[i].gameObject);
            }
            _handCards.Clear();
            _handCards.AddRange(next);
            _handModels.Clear();
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var model = models[i];
                _handModels.Add(model);
                var card = _handCards[i];
                card.Bind(model.Icon, () => ClickNativeCard(index));
                card.GetComponent<BattleHandCard>().Configure(this, i, model);
            }
            LayoutNativeHand(models);
            ApplyHandPoses();
            ScheduleHandDraw(incoming);
            return true;
        }

        private void ClickNativeEnemy(int index, Action<int> fallback)
        {
            if (IsHandTransitioning || _draggedCard != null || Time.unscaledTime < _inputCooldownUntil) return;
            int selected = _combatSnapshot?.SelectedCardIndex ?? -1;
            if (selected >= 0 && selected < _handCards.Count && _handModels[selected].Card.RequiresEnemyTarget)
                CommitCard(_handCards[selected].GetComponent<BattleHandCard>(), index);
            else fallback?.Invoke(index);
        }

        private void ClickNativeCard(int index)
        {
            if (IsHandTransitioning || _draggedCard != null || Time.unscaledTime < _inputCooldownUntil || index >= _handCards.Count) return;
            if (_combatSnapshot?.SelectedCardIndex == index && !_handModels[index].Card.RequiresEnemyTarget)
                CommitCard(_handCards[index].GetComponent<BattleHandCard>(), -1);
            else _onNativeCardClicked?.Invoke(index);
        }

        public void BeginCardDrag(BattleHandCard card, PointerEventData data)
        {
            if (IsHandTransitioning || _draggedCard != null || Time.unscaledTime < _inputCooldownUntil || !IsCurrentCard(card)) return;
            _draggedCard = card;
            _dragPointer = data.pointerId;
            data.eligibleForClick = false;
            _onCardInspected?.Invoke(card.HandIndex);
            MoveCardDrag(card, data);
        }

        public void MoveCardDrag(BattleHandCard card, PointerEventData data)
        {
            if (_draggedCard != card || data.pointerId != _dragPointer) return;
            data.eligibleForClick = false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_presentationRoot, data.position,
                    data.pressEventCamera, out var local)) return;
            Vector2 point = new Vector2(local.x - _presentationRoot.rect.xMin, _presentationRoot.rect.yMax - local.y);
            _dragAboveHand = point.y < 1250 && point.y >= 0 && point.x >= 0 && point.x <= 1080;
            _aimedEnemy = -1;
            bool targetsEnemy = card.Model.Card.RequiresEnemyTarget;
            for (int i = 0; i < _enemyActors.Count; i++)
            {
                var actor = _enemyActors[i];
                bool target = _dragAboveHand && targetsEnemy && actor.IsTargetable &&
                    RectTransformUtility.RectangleContainsScreenPoint(actor.Rect, data.position, data.pressEventCamera);
                if (target) _aimedEnemy = i;
                actor.SetTargeted(target);
            }
            if (_dragAboveHand && targetsEnemy)
            {
                Vector2 end = _aimedEnemy >= 0 ? _enemyActors[_aimedEnemy].AimPoint : point;
                DrawGuide(end, _aimedEnemy >= 0);
            }
            else HideGuide();
            ApplyHandPoses();
        }

        public void EndCardDrag(BattleHandCard card, PointerEventData data)
        {
            if (_draggedCard != card || data.pointerId != _dragPointer) return;
            MoveCardDrag(card, data);
            data.eligibleForClick = false;
            bool valid = _dragAboveHand && (!card.Model.Card.RequiresEnemyTarget || _aimedEnemy >= 0);
            int enemy = _aimedEnemy;
            _draggedCard = null;
            HideGuide();
            if (valid && IsCurrentCard(card)) CommitCard(card, enemy);
            else CancelCardPresentation(true);
            _inputCooldownUntil = Time.unscaledTime + .12f;
        }

        private bool IsCurrentCard(BattleHandCard card)
        {
            return !IsHandTransitioning && card != null && card.HandIndex >= 0 && card.HandIndex < _handModels.Count &&
                ReferenceEquals(_handModels[card.HandIndex], card.Model) && card.Model.Icon.IsInteractable &&
                card.Model.Icon.IsAffordable && _presentationRoot.gameObject.activeInHierarchy;
        }

        private void CommitCard(BattleHandCard card, int enemy)
        {
            if (_onCardPlayRequested == null) { CancelCardPresentation(true); return; }
            CreatePlayedGhost(card);
            bool played = _onCardPlayRequested(card.HandIndex, enemy);
            if (!played)
            {
                ClearGhost();
                CancelCardPresentation(true);
            }
            _inputCooldownUntil = Time.unscaledTime + .16f;
            ApplyHandPoses();
        }

        public void CancelCardPresentation(bool notify)
        {
            _draggedCard = null;
            _dragAboveHand = false;
            _aimedEnemy = -1;
            HideGuide();
            if (notify) _onCardCanceled?.Invoke();
            ApplyHandPoses();
        }

        private void ApplyHandPoses()
        {
            int selected = _combatSnapshot?.SelectedCardIndex ?? -1;
            if (_draggedCard != null) selected = _draggedCard.HandIndex;
            for (int i = 0; i < _handCards.Count; i++)
            {
                var card = _handCards[i].GetComponent<BattleHandCard>();
                if (card == null || card.IsTransferAnimating) continue;
                Vector2 position = BattleUiLayout.HandPosition(_handCards.Count, i);
                float scale = .65f;
                float angle = BattleUiLayout.HandAngle(_handCards.Count, i);
                float alpha = 1;
                if (selected >= 0 && selected < _handCards.Count)
                {
                    if (i == selected)
                    {
                        position = IsAiming ? new Vector2(540, 1417.5f) : new Vector2(500, 1401);
                        scale = IsAiming ? .65f : 1;
                        angle = 0;
                    }
                    else
                    {
                        int otherIndex = i < selected ? i : i - 1;
                        int leftCount = (_handCards.Count - 1) / 2;
                        int rightCount = _handCards.Count - 1 - leftCount;
                        float x = otherIndex < leftCount ? Mathf.Lerp(135, 250, leftCount <= 1 ? 0 : otherIndex / (float)(leftCount - 1)) :
                            Mathf.Lerp(750, 945, rightCount <= 1 ? 1 : (otherIndex - leftCount) / (float)(rightCount - 1));
                        position = new Vector2(x, 1600 + Mathf.Abs(x - 540) * .035f);
                        scale = .575f;
                        alpha = .86f;
                    }
                }
                card.SetPose(position, scale, angle, alpha);
                card.transform.SetSiblingIndex(i + 1);
            }
            if (selected >= 0 && selected < _handCards.Count) _handCards[selected].transform.SetAsLastSibling();
        }

        private void DrawGuide(Vector2 end, bool valid)
        {
            Transform parent = _presentationRoot.Find("Guidance");
            if (parent == null) return;
            while (_guideDots.Count < 25) _guideDots.Add(CreateGuideImage("GuideDot", parent, _presentationCatalog.GuideDot));
            if (_guideArrow == null) _guideArrow = CreateGuideImage("GuideArrow", parent, _presentationCatalog.GuideArrow);
            Vector2 start = new Vector2(540, 1223);
            Vector2 c1 = new Vector2(Mathf.Max(440, end.x - 130), 1110);
            Vector2 c2 = new Vector2(Mathf.Max(430, end.x - 150), Mathf.Min(1000, end.y + 100));
            Color color = valid ? new Color(.45f,.93f,.95f,1) : new Color(.78f,.79f,.9f,.8f);
            for (int i = 0; i < _guideDots.Count; i++)
            {
                float t = (i + 1) / 27f;
                var point = Curve(start, c1, c2, end, t);
                var dot = _guideDots[i];
                dot.gameObject.SetActive(true);
                dot.color = color;
                PlaceGuide(dot.rectTransform, point, Vector2.one * Mathf.Lerp(12,18,t));
            }
            _guideArrow.gameObject.SetActive(true);
            _guideArrow.color = color;
            PlaceGuide(_guideArrow.rectTransform, end, new Vector2(38,38));
            Vector2 direction = end - Curve(start,c1,c2,end,.96f);
            _guideArrow.rectTransform.localEulerAngles = new Vector3(0,0,Mathf.Atan2(-direction.y,direction.x)*Mathf.Rad2Deg + 180);
        }

        private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1-t;
            return u*u*u*a + 3*u*u*t*b + 3*u*t*t*c + t*t*t*d;
        }

        private static Image CreateGuideImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent,false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private static void PlaceGuide(RectTransform rect, Vector2 point, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = new Vector2(point.x,-point.y);
            rect.sizeDelta = size;
        }

        private void HideGuide()
        {
            foreach (var dot in _guideDots) if (dot != null) dot.gameObject.SetActive(false);
            if (_guideArrow != null) _guideArrow.gameObject.SetActive(false);
            foreach (var actor in _enemyActors) if (actor != null) actor.SetTargeted(false);
        }

        private void CreatePlayedGhost(BattleHandCard card)
        {
            ClearGhost();
            Transform parent = _presentationRoot.Find("CardEffects");
            if (parent == null) return;
            var ghost = Instantiate(card.gameObject, parent);
            var input = ghost.GetComponent<BattleHandCard>();
            input.enabled = false;
            var button = ghost.GetComponent<Button>();
            button.enabled = false;
            _playedGhost = (RectTransform)ghost.transform;
            _playedGhost.anchoredPosition = card.Rect.anchoredPosition;
            _playedGhost.localScale = card.Rect.localScale;
            _playedGhost.localRotation = card.Rect.localRotation;
            _ghostGroup = ghost.GetComponent<CanvasGroup>();
            if (_ghostGroup == null) _ghostGroup = ghost.AddComponent<CanvasGroup>();
            _ghostGroup.blocksRaycasts = false;
            _ghostGroup.interactable = false;
            _ghostGroup.alpha = 1;
            _ghostOrigin = _playedGhost.anchoredPosition;
            _ghostScale = _playedGhost.localScale;
            _ghostStarted = Time.unscaledTime;
        }

        private void ClearGhost()
        {
            if (_playedGhost != null) Destroy(_playedGhost.gameObject);
            _playedGhost = null;
        }

        private void Update()
        {
            UpdateHandTransitions();
            if (_draggedCard != null && (_presentationRoot == null || !_presentationRoot.gameObject.activeInHierarchy))
                CancelCardPresentation(false);
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true &&
                (_combatSnapshot?.SelectedCardIndex >= 0 || _draggedCard != null)) CancelCardPresentation(true);
            if (_playedGhost == null) return;
            if (_ghostGroup == null) { ClearGhost(); return; }
            float t = Mathf.Clamp01((Time.unscaledTime - _ghostStarted) / .28f);
            _playedGhost.anchoredPosition = _ghostOrigin + new Vector2(0,220*t);
            _playedGhost.localScale = _ghostScale * Mathf.Lerp(1,.78f,t);
            _ghostGroup.alpha = 1-t;
            if (t >= 1) ClearGhost();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && IsHandTransitioning) CancelHandTransitions(true);
            if (!focused && _draggedCard != null) CancelCardPresentation(true);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && IsHandTransitioning) CancelHandTransitions(true);
            if (paused && _draggedCard != null) CancelCardPresentation(true);
        }

        private void OnDisable()
        {
            CancelHandTransitions();
            CancelCardPresentation(false);
            ClearGhost();
        }
    }
}
