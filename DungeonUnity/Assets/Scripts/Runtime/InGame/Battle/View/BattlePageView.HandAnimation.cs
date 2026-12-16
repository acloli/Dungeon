using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed partial class BattlePageView
    {
        private sealed class HandMotion
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public BattleHandCard Card;
            public Vector2 Origin;
            public float OriginScale;
            public float OriginAngle;
            public float StartsAt;
            public float Duration;
        }

        private readonly List<HandMotion> _drawMotions = new List<HandMotion>();
        private readonly List<HandMotion> _discardMotions = new List<HandMotion>();
        private CancellationTokenSource _turnEndCts;
        private bool _endingTurn;
        private bool _awaitingTurnSnapshot;
        private bool _redealHand;
        private CanvasGroup _handAnimationInputGroup;
        private bool _handAnimationInputLocked;
        private bool _previousInteractable;

        public bool IsHandTransitioning => _endingTurn || _drawMotions.Count > 0 || _discardMotions.Count > 0;
        public bool IsDiscardingHand => _discardMotions.Count > 0;
        public bool IsDrawingHand => _drawMotions.Count > 0;

        private void RequestAnimatedEndTurn(Action onEndTurn)
        {
            if (onEndTurn == null || IsHandTransitioning) return;
            if (_presentationRoot == null || _handCardTemplate == null ||
                _handCardTemplate.GetComponent<BattleHandCard>() == null)
            {
                onEndTurn?.Invoke();
                return;
            }
            AnimateEndTurnAsync(onEndTurn, this.GetCancellationTokenOnDestroy()).Forget();
        }

        /// <summary>
        /// 旧手札の回収完了後に終了入力を通知し新しい手札の配布を待つ
        /// </summary>
        private async UniTask AnimateEndTurnAsync(Action onEndTurn, CancellationToken ct)
        {
            var cycle = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _turnEndCts = cycle;
            _endingTurn = true;
            RefreshHandAnimationInput();
            CancelCardPresentation(false);
            ClearGhost();
            try
            {
                Transform effects = _presentationRoot.Find("CardEffects");
                for (int i = 0; i < _handCards.Count; i++)
                {
                    var icon = _handCards[i];
                    var ghost = Instantiate(icon.gameObject, effects);
                    ghost.name = "TurnDiscardCard";
                    ghost.GetComponent<BattleHandCard>().enabled = false;
                    ghost.GetComponent<Button>().enabled = false;
                    var rect = (RectTransform)ghost.transform;
                    rect.anchoredPosition = ((RectTransform)icon.transform).anchoredPosition;
                    rect.localScale = icon.transform.localScale;
                    rect.localRotation = icon.transform.localRotation;
                    var group = ghost.GetComponent<CanvasGroup>();
                    if (group == null) group = ghost.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.interactable = false;
                    group.alpha = 1;
                    _discardMotions.Add(new HandMotion
                    {
                        Rect = rect, Group = group, Origin = rect.anchoredPosition,
                        OriginScale = rect.localScale.x, OriginAngle = rect.localEulerAngles.z,
                        StartsAt = Time.unscaledTime + i * .035f, Duration = .3f
                    });
                    icon.gameObject.SetActive(false);
                }
                await UniTask.WaitUntil(() => _discardMotions.Count == 0, cancellationToken: cycle.Token);
                cycle.Token.ThrowIfCancellationRequested();
                _redealHand = true;
                _awaitingTurnSnapshot = true;
                onEndTurn?.Invoke();
                await UniTask.WaitUntil(() => !_awaitingTurnSnapshot, cancellationToken: cycle.Token);
                await UniTask.WaitUntil(() => _drawMotions.Count == 0, cancellationToken: cycle.Token);
            }
            finally
            {
                if (ReferenceEquals(_turnEndCts, cycle))
                {
                    _turnEndCts = null;
                    _endingTurn = false;
                    _awaitingTurnSnapshot = false;
                    _redealHand = false;
                    RestoreHandAfterTransfer();
                    RefreshHandAnimationInput();
                }
                cycle.Dispose();
            }
        }

        private void ScheduleHandDraw(IReadOnlyList<BattleHandCard> cards)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                card.SetTransferAnimating(true);
                card.SetTransferPose(new Vector2(150,1834), .2f, 18, 0);
                _drawMotions.Add(new HandMotion
                {
                    Rect = card.Rect, Card = card, Origin = new Vector2(150,-1834), OriginScale = .2f,
                    OriginAngle = 18, StartsAt = Time.unscaledTime + i * .045f, Duration = .34f
                });
            }
            RefreshHandAnimationInput();
        }

        private void UpdateHandTransitions()
        {
            if (IsHandTransitioning && (_presentationRoot == null || !_presentationRoot.gameObject.activeInHierarchy))
            {
                CancelHandTransitions();
                return;
            }
            for (int i = _discardMotions.Count - 1; i >= 0; i--)
            {
                var motion = _discardMotions[i];
                float t = Mathf.Clamp01((Time.unscaledTime - motion.StartsAt) / motion.Duration);
                if (motion.Rect != null && motion.Group != null)
                {
                    float eased = t*t*(3-2*t);
                    motion.Rect.anchoredPosition = Vector2.Lerp(motion.Origin,new Vector2(900,-1834),eased)
                        + Vector2.up * (Mathf.Sin(t*Mathf.PI)*90);
                    motion.Rect.localScale = Vector3.one * Mathf.Lerp(motion.OriginScale,.18f,eased);
                    motion.Rect.localEulerAngles = new Vector3(0,0,Mathf.LerpAngle(motion.OriginAngle,-18,eased));
                    motion.Group.alpha = 1-Mathf.InverseLerp(.6f,1,t);
                }
                if (t < 1 && motion.Rect != null) continue;
                if (motion.Rect != null) Destroy(motion.Rect.gameObject);
                _discardMotions.RemoveAt(i);
            }
            for (int i = _drawMotions.Count - 1; i >= 0; i--)
            {
                var motion = _drawMotions[i];
                int index = motion.Card != null ? _handCards.IndexOf(motion.Card.Icon) : -1;
                if (index < 0)
                {
                    _drawMotions.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01((Time.unscaledTime - motion.StartsAt) / motion.Duration);
                float eased = 1-Mathf.Pow(1-t,3);
                Vector2 target = BattleUiLayout.HandPosition(_handCards.Count,index);
                Vector2 targetAnchored = new Vector2(target.x,-target.y);
                Vector2 point = Vector2.Lerp(motion.Origin,targetAnchored,eased)
                    + Vector2.up * (Mathf.Sin(t*Mathf.PI)*65);
                motion.Card.SetTransferPose(new Vector2(point.x,-point.y),Mathf.Lerp(.2f,.65f,eased),
                    Mathf.LerpAngle(18,BattleUiLayout.HandAngle(_handCards.Count,index),eased),Mathf.Clamp01(t*5));
                if (t < 1) continue;
                motion.Card.SetTransferAnimating(false);
                motion.Card.SetPose(target,.65f,BattleUiLayout.HandAngle(_handCards.Count,index),1,true);
                _drawMotions.RemoveAt(i);
            }
            RefreshHandAnimationInput();
        }

        private void RefreshHandAnimationInput()
        {
            bool locked = IsHandTransitioning;
            if (locked == _handAnimationInputLocked) return;
            if (_handAnimationInputGroup == null) _handAnimationInputGroup = GetComponent<CanvasGroup>();
            if (_handAnimationInputGroup == null) _handAnimationInputGroup = gameObject.AddComponent<CanvasGroup>();
            if (locked)
            {
                _previousInteractable = _handAnimationInputGroup.interactable;
                _handAnimationInputGroup.interactable = false;
            }
            else _handAnimationInputGroup.interactable = _previousInteractable;
            _handAnimationInputLocked = locked;
        }

        private void RestoreHandAfterTransfer()
        {
            for (int i = 0; i < _handCards.Count; i++)
            {
                if (_handCards[i] == null) continue;
                _handCards[i].gameObject.SetActive(true);
                var card = _handCards[i].GetComponent<BattleHandCard>();
                if (card == null) continue;
                card.SetTransferAnimating(false);
                card.SetPose(BattleUiLayout.HandPosition(_handCards.Count,i),.65f,
                    BattleUiLayout.HandAngle(_handCards.Count,i),1,true);
            }
        }

        private void CancelHandTransitions(bool clearSelection = false)
        {
            var cycle = _turnEndCts;
            _turnEndCts = null;
            cycle?.Cancel();
            foreach (var motion in _discardMotions)
                if (motion.Rect != null) Destroy(motion.Rect.gameObject);
            _discardMotions.Clear();
            _drawMotions.Clear();
            _endingTurn = false;
            _awaitingTurnSnapshot = false;
            _redealHand = false;
            RestoreHandAfterTransfer();
            RefreshHandAnimationInput();
            if (clearSelection) _onCardCanceled?.Invoke();
        }
    }
}
