using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Game.MasterData.Generated;
using TFramework.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 戦闘報酬の候補一覧と拡大プレビューを表示
    /// </summary>
    public sealed class CardPickDialog : UIDialogBase<RuntimeRewardEntry>
    {
        [SerializeField] private RectTransform _cardContainer;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private ScrollRect _cardScroll;
        [SerializeField] private CanvasGroup _choicesGroup;
        [SerializeField] private RectTransform _flightLayer;
        [SerializeField] private RectTransform _focusAnchor;
        [SerializeField] private RectTransform _headingRoot;
        [SerializeField] private TFTextUGUI _heading;
        [SerializeField] private CanvasGroup _overviewActions;
        [SerializeField] private CanvasGroup _detailActions;
        [SerializeField] private CanvasGroup _keywordGroup;
        [SerializeField] private KeywordTooltip _keywordTemplate;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _reselectButton;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TFTextUGUI _backLabel;
        [SerializeField] private TFTextUGUI _reselectLabel;
        [SerializeField] private TFTextUGUI _confirmLabel;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private Sprite _multiHitArtwork;
        [SerializeField] private Sprite _guardArtwork;
        [SerializeField] private Sprite _attackArtwork;

        private const int CardsPerRow = 3;
        private const float CardScale = .78f;
        private const float CardWidth = 400f;
        private const float CardHeight = 562f;
        private const float ColumnGap = 29f;
        private const float RowGap = 22f;
        private const float ViewportPadding = 8f;
        private const float TitleLift = 249f;

        private readonly List<Choice> _choices = new();
        private readonly List<KeywordTooltip> _keywords = new();
        private BattleCardPickDialogParam _param;
        private Choice _selected;
        private Flight _flight;
        private Vector2 _overviewHeadingPosition;
        private bool _inspecting;
        private bool _submitted;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleCardPickDialogParam;
            _submitted = false;
            _inspecting = false;
            _overviewHeadingPosition = _headingRoot.anchoredPosition;
            _heading.text = Localize("battle.reward.card", "カードを選ぶ");
            _backLabel.text = Localize("battle.reward.return", "報酬に戻る");
            _reselectLabel.text = Localize("battle.reward.reselect", "選び直す");
            _confirmLabel.text = Localize("battle.reward.add_card", "デッキに加える");
            BuildChoices();
            FinishFlight();
            WireButtons(true);
            return UniTask.CompletedTask;
        }

        protected override UniTask OnPreCloseAsync(CancellationToken ct)
        {
            _submitted = true;
            _flight = null;
            return UniTask.CompletedTask;
        }

        protected override void OnClosed() => Clear();
        protected override void OnTerminate() => Clear();

        private void Update()
        {
            if (_submitted) return;
            if (_inspecting && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                StartFlight(false);

            if (_flight == null) return;
            Flight flight = _flight;
            flight.Time += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(flight.Time / flight.Duration);
            float eased = Ease(progress);
            _selected.Rect.localPosition = Vector3.LerpUnclamped(flight.CardStart, flight.CardEnd, eased);
            _selected.Rect.localScale = Vector3.one * Mathf.LerpUnclamped(flight.ScaleStart, flight.ScaleEnd, eased);
            _headingRoot.anchoredPosition = Vector2.LerpUnclamped(flight.HeadingStart, HeadingTarget, Ease(Mathf.Clamp01(progress * 1.16f)));
            SetFlightOpacity(flight);
            if (progress >= 1f) FinishFlight();
        }

        private void BuildChoices()
        {
            _cardTemplate.gameObject.SetActive(false);
            foreach (RuntimeRewardEntry entry in _param?.Snapshot?.RewardChoices ?? System.Array.Empty<RuntimeRewardEntry>())
            {
                if (entry?.Card == null) continue;

                RuntimeCard card = entry.Card;
                CardIconView view = Instantiate(_cardTemplate, _cardContainer);
                var choice = new Choice(entry, view);
                view.Bind(BattleIconViewModelFactory.CreateCard(card), () => OnCardClicked(choice));
                view.SetPresentation(FindArtwork(card),
                    BattleIconViewModelFactory.GetCardTypeLabel(card.CardType, _param.Localization), true,
                    card.CardType == CardType.Skill);
                view.gameObject.SetActive(true);
                _choices.Add(choice);
            }

            float width = CardWidth * CardScale;
            float height = CardHeight * CardScale;
            int rows = Mathf.Max(1, Mathf.CeilToInt(_choices.Count / (float)CardsPerRow));
            _cardContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                ViewportPadding * 2f + rows * height + (rows - 1) * RowGap);
            for (int i = 0; i < _choices.Count; i++)
            {
                int column = i % CardsPerRow;
                int row = i / CardsPerRow;
                int rowCount = Mathf.Min(CardsPerRow, _choices.Count - row * CardsPerRow);
                Choice choice = _choices[i];
                choice.Rect.anchorMin = choice.Rect.anchorMax = new Vector2(.5f, 1f);
                choice.Rect.pivot = new Vector2(.5f, .5f);
                choice.Rect.sizeDelta = new Vector2(CardWidth, CardHeight);
                choice.Home = new Vector2((column - (rowCount - 1) * .5f) * (width + ColumnGap),
                    -ViewportPadding - height * .5f - row * (height + RowGap));
                PlaceInOverview(choice);
            }

            _cardScroll.StopMovement();
            _cardContainer.anchoredPosition = Vector2.zero;
        }

        private Sprite FindArtwork(RuntimeCard card)
        {
            Sprite artwork = _presentationCatalog.FindArtwork(card.ImageId);
            if (artwork != null && artwork != _presentationCatalog.MissingArtwork) return artwork;

            if (card.Effects.Any(effect => effect?.EffectType == EffectType.DealDamage && effect.HitCount > 1))
                return _multiHitArtwork;
            if (card.CardType == CardType.Skill || card.Effects.Any(effect => effect?.EffectType == EffectType.GainBlock))
                return _guardArtwork;
            return _attackArtwork;
        }

        private void OnCardClicked(Choice choice)
        {
            if (_submitted || _flight != null) return;
            if (_inspecting)
            {
                if (_selected == choice) StartFlight(false);
                return;
            }

            _selected = choice;
            BuildKeywords(choice.Entry.Card);
            StartFlight(true);
        }

        private void BuildKeywords(RuntimeCard card)
        {
            ClearKeywords();
            foreach (var keyword in BattleIconViewModelFactory.GetCardKeywords(card, _param.Localization))
            {
                KeywordTooltip view = Instantiate(_keywordTemplate, _keywordTemplate.transform.parent);
                view.TitleText.text = keyword.Title;
                view.DescriptionText.text = keyword.Description;
                RectTransform title = view.TitleText.rectTransform;
                RectTransform description = view.DescriptionText.rectTransform;
                float extraWidth = Mathf.Clamp(view.TitleText.GetPreferredValues(keyword.Title).x + 8f - title.rect.width, 0f, 112f);
                title.sizeDelta += Vector2.right * extraWidth;
                description.anchoredPosition += Vector2.right * extraWidth;
                description.sizeDelta -= Vector2.right * extraWidth;
                view.TitleText.color = keyword.Status switch
                {
                    StatusType.Weak => new Color32(183, 225, 194, 255),
                    StatusType.Vulnerable => new Color32(245, 182, 216, 255),
                    _ => new Color32(215, 193, 255, 255)
                };
                view.gameObject.SetActive(true);
                _keywords.Add(view);
            }
            _keywordGroup.gameObject.SetActive(_keywords.Count > 0);
        }

        private Vector2 HeadingTarget => _overviewHeadingPosition + (_inspecting ? Vector2.up * TitleLift : Vector2.zero);

        private void StartFlight(bool inspect)
        {
            if (_selected == null || inspect == _inspecting) return;
            if (_flight == null && inspect)
            {
                _cardScroll.StopMovement();
                _cardScroll.enabled = false;
            }

            RectTransform card = _selected.Rect;
            Vector3 start = _flightLayer.InverseTransformPoint(card.position);
            float startScale = card.localScale.x;
            card.SetParent(_flightLayer, false);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.localPosition = start;
            card.localScale = Vector3.one * startScale;
            _inspecting = inspect;
            Vector3 target = inspect ? _focusAnchor.position : _cardContainer.TransformPoint(
                new Vector3(_selected.Home.x, _cardContainer.rect.yMax + _selected.Home.y, 0f));

            _flight = new Flight
            {
                Duration = inspect ? .4f : .325f,
                CardStart = start,
                CardEnd = _flightLayer.InverseTransformPoint(target),
                ScaleStart = startScale,
                ScaleEnd = inspect ? CardScale * 2f : CardScale,
                HeadingStart = _headingRoot.anchoredPosition,
                ChoicesAlpha = _choicesGroup.alpha,
                OverviewAlpha = _overviewActions.alpha,
                DetailAlpha = _detailActions.alpha,
                KeywordsAlpha = _keywordGroup.alpha
            };

            SetInput(_choicesGroup, false);
            SetInput(_overviewActions, false);
            SetInput(_detailActions, false);
        }

        private void SetFlightOpacity(Flight flight)
        {
            if (_inspecting)
            {
                _choicesGroup.alpha = Fade(flight.ChoicesAlpha, 0f, flight.Time, 0f, .13f);
                _overviewActions.alpha = Fade(flight.OverviewAlpha, 0f, flight.Time, 0f, .13f);
                _detailActions.alpha = Fade(flight.DetailAlpha, 1f, flight.Time, .23f, .155f);
                _keywordGroup.alpha = Fade(flight.KeywordsAlpha, 1f, flight.Time, .22f, .165f);
            }
            else
            {
                _choicesGroup.alpha = Fade(flight.ChoicesAlpha, 1f, flight.Time, .105f, .185f);
                _overviewActions.alpha = Fade(flight.OverviewAlpha, 1f, flight.Time, .135f, .155f);
                _detailActions.alpha = Fade(flight.DetailAlpha, 0f, flight.Time, 0f, .105f);
                _keywordGroup.alpha = Fade(flight.KeywordsAlpha, 0f, flight.Time, 0f, .105f);
            }
        }

        private void FinishFlight()
        {
            _flight = null;
            if (!_inspecting && _selected != null)
            {
                PlaceInOverview(_selected);
                _selected = null;
                ClearKeywords();
            }
            _headingRoot.anchoredPosition = HeadingTarget;
            _choicesGroup.alpha = _overviewActions.alpha = _inspecting ? 0f : 1f;
            _detailActions.alpha = _keywordGroup.alpha = _inspecting ? 1f : 0f;
            SetInput(_choicesGroup, !_inspecting);
            SetInput(_overviewActions, !_inspecting);
            SetInput(_detailActions, _inspecting);
            _cardScroll.enabled = !_inspecting && _choices.Count > CardsPerRow;
        }

        private void PlaceInOverview(Choice choice)
        {
            choice.Rect.SetParent(_cardContainer, false);
            choice.Rect.anchorMin = choice.Rect.anchorMax = new Vector2(.5f, 1f);
            choice.Rect.anchoredPosition3D = choice.Home;
            choice.Rect.localScale = Vector3.one * CardScale;
        }

        private void OnBackClicked()
        {
            if (_inspecting || _flight != null || _submitted) return;
            _submitted = true;
            CloseWithResult(null);
        }

        private void OnReselectClicked()
        {
            if (!_submitted && _flight == null) StartFlight(false);
        }

        private void OnConfirmClicked()
        {
            if (!_inspecting || _flight != null || _submitted) return;
            _submitted = true;
            CloseWithResult(_selected.Entry);
        }

        private void WireButtons(bool attach)
        {
            _backButton.onClick.RemoveListener(OnBackClicked);
            _reselectButton.onClick.RemoveListener(OnReselectClicked);
            _confirmButton.onClick.RemoveListener(OnConfirmClicked);
            if (!attach) return;
            _backButton.onClick.AddListener(OnBackClicked);
            _reselectButton.onClick.AddListener(OnReselectClicked);
            _confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        private void Clear()
        {
            WireButtons(false);
            _flight = null;
            _selected = null;
            _headingRoot.anchoredPosition = _overviewHeadingPosition;
            ClearKeywords();
            foreach (Choice choice in _choices)
            {
                if (choice.View == null) continue;
                choice.View.Clear();
                Remove(choice.View.gameObject);
            }
            _choices.Clear();
            _param = null;
        }

        private void ClearKeywords()
        {
            foreach (KeywordTooltip keyword in _keywords)
                if (keyword != null) Remove(keyword.gameObject);
            _keywords.Clear();
            _keywordGroup.gameObject.SetActive(false);
        }

        private static void Remove(GameObject item)
        {
            item.SetActive(false);
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        private string Localize(string key, string fallback) =>
            BattleIconViewModelFactory.Localize(_param?.Localization, key, fallback);

        private static void SetInput(CanvasGroup group, bool enabled) =>
            group.interactable = group.blocksRaycasts = enabled;

        private static float Fade(float start, float end, float time, float delay, float duration) =>
            Mathf.Lerp(start, end, Ease(Mathf.Clamp01((time - delay) / duration)));

        // HTMLプレビューと同じ三次ベジェの減速曲線
        private static float Ease(float time)
        {
            if (time <= 0f || time >= 1f) return time;
            float min = 0f;
            float max = 1f;
            for (int i = 0; i < 10; i++)
            {
                float mid = (min + max) * .5f;
                if (Bezier(mid, .21f, .25f) < time) min = mid;
                else max = mid;
            }
            return Bezier((min + max) * .5f, .72f, 1f);
        }

        private static float Bezier(float t, float first, float second)
        {
            float u = 1f - t;
            return 3f * u * u * t * first + 3f * u * t * t * second + t * t * t;
        }

        private sealed class Choice
        {
            public Choice(RuntimeRewardEntry entry, CardIconView view)
            {
                Entry = entry;
                View = view;
                Rect = (RectTransform)view.transform;
            }

            public RuntimeRewardEntry Entry { get; }
            public CardIconView View { get; }
            public RectTransform Rect { get; }
            public Vector2 Home { get; set; }
        }

        private sealed class Flight
        {
            public float Time;
            public float Duration;
            public Vector3 CardStart;
            public Vector3 CardEnd;
            public float ScaleStart;
            public float ScaleEnd;
            public Vector2 HeadingStart;
            public float ChoicesAlpha;
            public float OverviewAlpha;
            public float DetailAlpha;
            public float KeywordsAlpha;
        }
    }
}
