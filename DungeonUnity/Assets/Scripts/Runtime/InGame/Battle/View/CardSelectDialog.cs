using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed class CardSelectDialog : UIDialogBase<CardSelectDialogResult>
    {
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _previewCancelButton;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TFTextUGUI _messageText;
        [SerializeField] private TFTextUGUI _title;
        [SerializeField] private TFTextUGUI _cancelLabel;
        [SerializeField] private TFTextUGUI _previewCancelLabel;
        [SerializeField] private TFTextUGUI _confirmLabel;
        [SerializeField] private TFTextUGUI _price;
        [SerializeField] private TFTextUGUI _beforeLabel;
        [SerializeField] private TFTextUGUI _afterLabel;
        [SerializeField] private Transform _cardContainer;
        [SerializeField] private Transform _previewContainer;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private ScrollRect _deckScroll;
        [SerializeField] private RectTransform _beforeSlot;
        [SerializeField] private RectTransform _afterSlot;
        [SerializeField] private GameObject _comparisonDecorations;
        [SerializeField] private KeywordTooltip _keywordTemplate;
        [SerializeField] private BattleSupplyArtwork _artwork;

        private readonly List<CardIconView> _cardViews = new();
        private readonly List<CardIconView> _previewCardViews = new();
        private readonly List<KeywordTooltip> _keywordViews = new();
        private BattleCardSelectDialogParam _param;
        private IReadOnlyList<RuntimeCard> _deckCards;
        private IReadOnlyDictionary<int, int> _cardPrices;
        private IReadOnlyDictionary<int, RuntimeCard> _upgradedCards;
        private RuntimeCard _selectedCard;
        private int _selectedCardIndex = -1;
        private int _gold;
        private float _scrollPosition;
        private RectTransform _flyingCard;
        private CanvasGroup _afterFade;
        private Vector3 _flightStart;
        private Vector3 _flightScale;
        private const float FlightDuration = .315f;
        private float _flightTime;
        private bool _returning;
        private Vector3 _flightEnd;
        private Vector3 _endScale;
        private bool _submitted;
        private bool IsUpgrade => _param?.Mode == CardSelectMode.Upgrade;
        private bool IsPreviewOpen => _selectedCard != null;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleCardSelectDialogParam;
            _deckCards = _param?.DeckCards ?? Array.Empty<RuntimeCard>();
            _cardPrices = _param?.CardPrices;
            _upgradedCards = _param?.UpgradedCards;
            _gold = _param?.Gold ?? 0;
            _submitted = false;
            _returning = false;
            _flightTime = 0;
            _selectedCard = null;
            _selectedCardIndex = -1;
            _scrollPosition = 1f;
            SetTitleAndLabels();
            SetMessage(_param?.Message);
            ApplyVisibility();
            BuildCardViews();
            RestoreScroll();
            WireButtons();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            ClearCards(_cardViews, true);
            ClearCards(_previewCardViews);
            ClearKeywords();
            _flyingCard = null;
            _afterFade = null;
            _param = null;
        }

        private void WireButtons()
        {
            UnwireButtons();
            _cancelButton.onClick.AddListener(OnCancelClicked);
            _previewCancelButton.onClick.AddListener(ReturnToDeck);
            _confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        private void UnwireButtons()
        {
            _cancelButton.onClick.RemoveListener(OnCancelClicked);
            _previewCancelButton.onClick.RemoveListener(ReturnToDeck);
            _confirmButton.onClick.RemoveListener(OnConfirmClicked);
        }

        private void BuildCardViews()
        {
            ClearCards(_cardViews, true);
            _cardTemplate.gameObject.SetActive(false);
            for (int i = 0; i < _deckCards.Count; i++)
            {
                RuntimeCard card = _deckCards[i];
                if (card == null || (IsUpgrade && _upgradedCards?.ContainsKey(card.Id) != true))
                {
                    continue;
                }

                int index = i;
                var slot = new GameObject("CardSlot", typeof(RectTransform)).GetComponent<RectTransform>();
                slot.SetParent(_cardContainer, false);
                CardIconView view = Instantiate(_cardTemplate, slot);
                BattleSupplyArtwork.SizeCard(view, 291f);
                _artwork.BindCard(view, card, _param.Localization, () => OnCardClicked(card, index, (RectTransform)view.transform),
                    isInteractable: !IsPreviewOpen, isSelected: _selectedCardIndex == index);
                view.gameObject.SetActive(true);
                _cardViews.Add(view);
            }
        }

        private void OnCancelClicked()
        {
            if (!_submitted && !IsPreviewOpen)
            {
                _submitted = true;
                CloseWithResult(new CardSelectDialogResult { IsCanceled = true });
            }
        }

        private void OnCardClicked(RuntimeCard card, int index, RectTransform source)
        {
            if (_submitted || IsPreviewOpen) return;

            _scrollPosition = _deckScroll.verticalNormalizedPosition;
            Vector3 startPosition = source.position;
            float sourceScale = source.localScale.x;
            _selectedCard = card;
            _selectedCardIndex = index;

            ApplyVisibility();
            BuildCardViews();
            BuildPreviewCards(card, startPosition, sourceScale);
            SetMessage(CanConfirm(card) ? null : InsufficientGold());
        }

        private void OnConfirmClicked()
        {
            if (_submitted || _returning || !CanConfirm(_selectedCard)) return;

            RuntimeCard chosen = _selectedCard;
            if (!IsUpgrade || _param.OnCardConfirmed == null)
            {
                _submitted = true;
                CloseWithResult(new CardSelectDialogResult { SelectedCard = chosen });
                return;
            }

            BattleCardSelectDialogRefreshData updated = _param.OnCardConfirmed(chosen);
            if (updated?.ReturnToStation == true)
            {
                _submitted = true;
                CloseWithResult(new CardSelectDialogResult { UpgradeAlreadyApplied = true });
                return;
            }

            if (updated != null)
            {
                _deckCards = updated.DeckCards;
                _cardPrices = updated.CardPrices;
                _upgradedCards = updated.UpgradedCards;
                _gold = updated.Gold;
            }

            ClosePreview();
            if (updated != null)
            {
                SetMessage(updated.Message);
            }
        }

        private bool CanConfirm(RuntimeCard card)
        {
            if (card == null) return false;
            return IsUpgrade
                ? _upgradedCards?.ContainsKey(card.Id) == true && _cardPrices != null
                  && _cardPrices.TryGetValue(card.Id, out int price) && _gold >= price
                : _gold >= _param.RemovalPrice;
        }

        private int SelectedPrice =>
            IsUpgrade && _selectedCard != null && _cardPrices != null && _cardPrices.TryGetValue(_selectedCard.Id, out int price)
                ? price
                : _param?.RemovalPrice ?? 0;

        private void ReturnToDeck()
        {
            if (_submitted || _returning || !IsPreviewOpen) return;
            if (_flightTime <= 0 || _previewCardViews.Count == 0)
            {
                ClosePreview();
                return;
            }
            _confirmButton.interactable = _previewCancelButton.interactable = false;
            _returning = true;
            _flyingCard = (RectTransform)_previewCardViews[0].transform;
        }

        protected override async UniTask OnPreCloseAsync(CancellationToken ct)
        {
            if (!IsPreviewOpen || _previewCardViews.Count == 0) return;
            CanvasGroup.interactable = false;
            if (_flyingCard != null) SetFlightTime(FlightDuration);
            if (IsUpgrade && _afterFade != null)
            {
                var upgraded = _previewCardViews[1];
                upgraded.SetSelected(true);
                try { await RunTransition.PulseAsync(_afterFade.transform, ct); }
                finally { if (upgraded != null) upgraded.SetSelected(false); }
            }
            else if (!IsUpgrade)
            {
                var card = _previewCardViews[0].transform;
                var scale = card.localScale;
                await RunTransition.AnimateAsync(.16f, t => card.localScale = scale * (1 - t * t), ct);
            }
        }

        private void ClosePreview()
        {
            if (!IsPreviewOpen) return;

            _selectedCard = null;
            _selectedCardIndex = -1;
            _returning = false;
            _flightTime = 0;
            _flyingCard = null;
            _afterFade = null;
            ClearCards(_previewCardViews);
            ClearKeywords();
            ApplyVisibility();
            SetMessage(_param?.Message);
            BuildCardViews();
            RestoreScroll();
        }

        private void ApplyVisibility()
        {
            bool preview = IsPreviewOpen;
            _deckScroll.gameObject.SetActive(!preview);
            _previewContainer.gameObject.SetActive(preview);
            _comparisonDecorations.SetActive(preview && IsUpgrade);
            _previewCancelButton.gameObject.SetActive(preview);
            _previewCancelButton.interactable = preview;
            _confirmButton.gameObject.SetActive(preview);
            _confirmButton.interactable = preview && CanConfirm(_selectedCard);
            _cancelButton.gameObject.SetActive(!preview);
            _cancelButton.interactable = !preview;
            _price.text = SelectedPrice.ToString();
            SetTitleAndLabels();
        }

        private void SetTitleAndLabels()
        {
            _title.gameObject.SetActive(!IsPreviewOpen);
            _title.text = IsUpgrade
                ? Text("restshop.choose_upgrade", "強化するカードを選ぶ")
                : Text("restshop.choose_removal", "削除するカードを選ぶ");
            _cancelLabel.text = IsUpgrade ? Text("restshop.back", "補給所に戻る") : Text("restshop.back_to_shop", "ショップに戻る");
            _previewCancelLabel.text = Text("battle.reward.reselect", "選び直す");
            _confirmLabel.text = IsUpgrade ? Text("restshop.confirm_upgrade", "強化する") : Text("restshop.confirm_removal", "削除する");
            _beforeLabel.text = Text("restshop.before_upgrade", "強化前");
            _afterLabel.text = Text("restshop.after_upgrade", "強化後");
        }

        private void BuildPreviewCards(RuntimeCard card, Vector3 start, float scale)
        {
            ClearCards(_previewCardViews);
            RectTransform before = CreatePreviewCard(card, _beforeSlot, IsUpgrade ? 426f : 626f, IsUpgrade ? -258f : 0f);
            _afterFade = null;
            RuntimeCard upgraded = null;
            if (IsUpgrade && _upgradedCards.TryGetValue(card.Id, out upgraded))
            {
                RectTransform after = CreatePreviewCard(upgraded, _afterSlot, 426f, 0f, card);
                _afterFade = after.gameObject.AddComponent<CanvasGroup>();
                _afterFade.blocksRaycasts = false;
            }

            BuildKeywords(card, upgraded);

            if (Application.isPlaying && RunTransition.Speed > 0)
            {
                _flyingCard = before;
                _flightTime = 0f;
                _flightEnd = before.localPosition;
                _endScale = before.localScale;
                _flightStart = _beforeSlot.InverseTransformPoint(start);
                _flightScale = Vector3.one * scale;
                before.localPosition = _flightStart;
                before.localScale = _flightScale;
                if (_afterFade != null)
                {
                    _afterFade.alpha = 0f;
                    _afterFade.transform.localPosition = Vector3.down * 22f;
                }
            }
        }

        private void BuildKeywords(RuntimeCard card, RuntimeCard upgraded)
        {
            ClearKeywords();
            if (_keywordTemplate == null) return;

            Transform parent = _keywordTemplate.transform.parent;
            var terms = BattleIconViewModelFactory.GetCardKeywords(card, _param.Localization)
                .Concat(BattleIconViewModelFactory.GetCardKeywords(upgraded, _param.Localization))
                .Distinct();
            foreach (var term in terms)
            {
                KeywordTooltip view = Instantiate(_keywordTemplate, parent);
                BattleSupplyArtwork.BindKeyword(view, term);
                view.gameObject.SetActive(true);
                _keywordViews.Add(view);
            }
            parent.gameObject.SetActive(_keywordViews.Count > 0);
        }

        private void ClearKeywords()
        {
            foreach (KeywordTooltip view in _keywordViews)
            {
                view.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(view.gameObject);
                else DestroyImmediate(view.gameObject);
            }
            _keywordViews.Clear();
        }

        private RectTransform CreatePreviewCard(RuntimeCard card, RectTransform slot, float width, float offset, RuntimeCard before = null)
        {
            CardIconView view = Instantiate(_cardTemplate, slot);
            RectTransform rect = BattleSupplyArtwork.SizeCard(view, width);
            rect.anchoredPosition = new Vector2(offset, 0f);
            _artwork.BindCard(view, card, _param.Localization, before: before);
            view.gameObject.SetActive(true);
            _previewCardViews.Add(view);
            return rect;
        }

        private void LateUpdate()
        {
            if (_flyingCard == null) return;

            float target = _returning ? 0 : FlightDuration;
            float step = Time.unscaledDeltaTime * RunTransition.Speed * (_returning ? 1.5f : 1);
            SetFlightTime(RunTransition.Speed <= 0 ? target : Mathf.MoveTowards(_flightTime, target, step));
        }

        private void SetFlightTime(float time)
        {
            _flightTime = time;
            float progress = time / FlightDuration;
            float eased = Ease(progress, .18f, .88f, .24f);
            _flyingCard.localPosition = Vector3.LerpUnclamped(_flightStart, _flightEnd, eased);
            _flyingCard.localScale = Vector3.LerpUnclamped(_flightScale, _endScale, eased);
            if (_afterFade != null)
            {
                _afterFade.alpha = Ease(Mathf.Clamp01((_flightTime - .07f) / .235f), .22f, .7f, .2f);
                _afterFade.transform.localPosition = Vector3.down * 22f * (1f - _afterFade.alpha);
            }
            if (_returning && time <= 0) ClosePreview();
            else if (progress >= 1f) _flyingCard = null;
        }

        private static float Ease(float time, float firstX, float firstY, float secondX)
        {
            if (time <= 0f || time >= 1f) return time;
            float lower = 0f;
            float upper = 1f;
            for (int i = 0; i < 10; i++)
            {
                float t = (lower + upper) * .5f;
                if (Bezier(t, firstX, secondX) < time) lower = t;
                else upper = t;
            }
            return Bezier((lower + upper) * .5f, firstY, 1f);
        }

        private static float Bezier(float t, float first, float second)
        {
            float u = 1f - t;
            return 3f * u * u * t * first + 3f * u * t * t * second + t * t * t;
        }

        private void RestoreScroll()
        {
            _deckScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            _deckScroll.verticalNormalizedPosition = _scrollPosition;
        }

        private string Text(string key, string fallback) => BattleIconViewModelFactory.Localize(_param?.Localization, key, fallback);
        private string InsufficientGold() => Text("restshop.insufficient_gold",
            BattleSceneConstants.NotEnoughGold);

        private void SetMessage(string message)
        {
            _messageText.text = message ?? string.Empty;
            _messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        private static void ClearCards(List<CardIconView> views, bool releaseSlot = false)
        {
            foreach (CardIconView view in views)
            {
                if (view == null) continue;
                view.Clear();
                GameObject target = releaseSlot ? view.transform.parent.gameObject : view.gameObject;
                target.SetActive(false);
                if (Application.isPlaying) Destroy(target);
                else DestroyImmediate(target);
            }
            views.Clear();
        }
    }
}
