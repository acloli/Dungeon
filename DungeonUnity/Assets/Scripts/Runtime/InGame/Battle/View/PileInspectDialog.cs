using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Dungeon.Runtime.InGame.Domain;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// パイル確認ダイアログクラス
    /// </summary>
    public sealed class PileInspectDialog : UIDialogBase
    {
        [SerializeField] private TFTextUGUI _titleText;
        [SerializeField] private Transform _cardRoot;
        [SerializeField] private ScrollRect _cardScroll;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private Button _closeButton;
        [SerializeField] [UnityEngine.Serialization.FormerlySerializedAs("_backgroundButton")] private Button _backgroundAreaButton;

        [SerializeField] private Button _detailShade;
        [SerializeField] private CardIconView _detailCard;

        private readonly List<CardIconView> _cardViews = new List<CardIconView>();
        private CardIconView _selectedCard;
        private BattlePileInspectDialogParam _param;

        /// <summary>
        /// パラメータ受取
        /// </summary>
        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattlePileInspectDialogParam;
            BattlePileInspectSnapshot snapshot = _param?.Snapshot;
            if (snapshot == null) return UniTask.CompletedTask;

            bool deck = snapshot.PileType == BattlePileType.Deck;
            _titleText.gameObject.SetActive(!deck);
            if (!deck)
            {
                (string key, string fallback) = snapshot.PileType switch
                {
                    BattlePileType.Draw => ("battle.pile.draw", "山札"),
                    BattlePileType.Discard => ("battle.pile.discard", "捨て札"),
                    BattlePileType.Exhaust => ("battle.pile.exhaust", "廃棄札"),
                    _ => (string.Empty, string.Empty)
                };
                _titleText.text = string.IsNullOrEmpty(key) ? string.Empty
                    : BattleIconViewModelFactory.Localize(_param.Localization, key, fallback);
            }

            _closeButton.gameObject.SetActive(!deck);
            _cardScroll.GetComponent<RectTransform>().offsetMax = new Vector2(0, deck ? -200 : -315);
            _detailShade.gameObject.SetActive(false);
            BuildCards(snapshot.Cards);
            _cardScroll.StopMovement();
            _cardScroll.verticalNormalizedPosition = 1f;
            WireButtons();
            return UniTask.CompletedTask;
        }

        protected override void OnOpened()
        {
            _param?.BindClose?.Invoke(Close);
            if (_param?.Snapshot.PileType != BattlePileType.Deck) return;
            _cardScroll.onValueChanged.AddListener(RememberPosition);
        }

        public IUIAnimation CreateTransition()
        {
            if (_param.Snapshot.PileType == BattlePileType.Deck)
                _cardScroll.verticalNormalizedPosition = _param.ScrollPosition;
            var backdrop = GetComponent<Image>();
            var color = backdrop.color;
            var design = GetComponent<BattleViewportFitter>().Content;
            var home = design.anchoredPosition;
            return new RunTransition(.20f, .16f, (progress, shade) =>
            {
                backdrop.color = new Color(color.r, color.g, color.b, color.a * shade);
                design.anchoredPosition = home + Vector2.down * (48 * design.localScale.y * (1 - progress));
                CanvasGroup.alpha = progress;
            });
        }

        private void Update()
        {
            if (!CanvasGroup.interactable || UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (_detailShade.gameObject.activeSelf) OnBackgroundAreaClicked();
            else Close();
        }

        protected override void OnClosed()
        {
            _detailCard.Clear();
            _detailShade.gameObject.SetActive(false);
            ClearCards();
            UnwireButtons();
            _selectedCard = null;
        }

        /// <summary>
        /// カード一覧構築
        /// </summary>
        private void BuildCards(IReadOnlyList<RuntimeCard> cards)
        {
            ClearCards();
            if (_cardRoot == null || _cardTemplate == null || cards == null)
            {
                return;
            }

            _cardTemplate.gameObject.SetActive(false);

            for (int i = 0; i < cards.Count; i++)
            {
                RuntimeCard model = cards[i];
                if (model == null)
                {
                    continue;
                }

                CardIconView cardView = Instantiate(_cardTemplate, _cardRoot);
                cardView.gameObject.SetActive(true);
                cardView.Bind(BattleIconViewModelFactory.CreateCard(model),
                    () => OnCardClicked(cardView, model));
                _presentationCatalog?.PresentCard(cardView, model, _param.Localization);
                _cardViews.Add(cardView);
            }
        }

        /// <summary>
        /// 動的カード消去
        /// </summary>
        private void ClearCards()
        {
            for (int i = 0; i < _cardViews.Count; i++)
            {
                CardIconView cardView = _cardViews[i];
                if (cardView == null)
                {
                    continue;
                }

                cardView.Clear();
                cardView.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(cardView.gameObject);
                }
                else
                {
                    DestroyImmediate(cardView.gameObject);
                }
            }

            _cardViews.Clear();
        }

        /// <summary>
        /// カードクリック通知
        /// </summary>
        private void OnCardClicked(CardIconView card, RuntimeCard model)
        {
            var next = _selectedCard == card ? null : card;
            _selectedCard?.SetSelected(false);
            _selectedCard = next;
            _selectedCard?.SetSelected(true);
            _cardScroll.StopMovement();
            _detailShade.gameObject.SetActive(next != null);
            if (next == null) return;
            _detailCard.Bind(BattleIconViewModelFactory.CreateCard(model), OnBackgroundAreaClicked);
            _presentationCatalog?.PresentCard(_detailCard, model, _param.Localization);
        }

        /// <summary>
        /// ボタン登録
        /// </summary>
        private void WireButtons()
        {
            UnwireButtons();
            _detailShade.onClick.AddListener(OnBackgroundAreaClicked);

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }

            if (_backgroundAreaButton != null)
            {
                _backgroundAreaButton.onClick.AddListener(OnBackgroundAreaClicked);
            }
        }

        /// <summary>
        /// ボタン解除
        /// </summary>
        private void UnwireButtons()
        {
            _detailShade.onClick.RemoveListener(OnBackgroundAreaClicked);
            _cardScroll.onValueChanged.RemoveListener(RememberPosition);
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }

            if (_backgroundAreaButton != null)
            {
                _backgroundAreaButton.onClick.RemoveListener(OnBackgroundAreaClicked);
            }
        }

        private void RememberPosition(Vector2 position)
        {
            if (_param?.Snapshot.PileType == BattlePileType.Deck)
                _param.ScrollPosition = Mathf.Clamp01(position.y);
        }

        /// <summary>
        /// 閉じるボタン通知
        /// </summary>
        private void OnCloseClicked()
        {
            Close();
        }

        /// <summary>
        /// 背景クリック通知（カード選択時は選択解除）
        /// </summary>
        private void OnBackgroundAreaClicked()
        {
            _detailShade.gameObject.SetActive(false);
            _selectedCard?.SetSelected(false);
            _selectedCard = null;
        }

        protected override void OnBackgroundClicked() => OnBackgroundAreaClicked();
    }
}
