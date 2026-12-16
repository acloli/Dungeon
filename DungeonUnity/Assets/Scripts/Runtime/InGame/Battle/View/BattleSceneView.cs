using System;
using System.Collections.Generic;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// BattleScene基底Viewクラス
    /// </summary>
    public sealed class BattleSceneView : MonoBehaviour, IBattleSceneHostView
    {
        [Header("Battle Base")]
        [SerializeField] private GameObject _battlePanel;
        [SerializeField] private Image _battlePanelBackgroundImage;
        [SerializeField] private BattlePageView _battlePageView;
        [SerializeField] private BattleSupplyHudView _runHudPrefab;
        [SerializeField] private Transform _ownedRelicRoot;
        [SerializeField] private MultiIconView _ownedRelicTemplate;
        [SerializeField] private GameObject _ownedRelicHintRoot;
        [SerializeField] private TFTextUGUI _ownedRelicHintText;
        [SerializeField] private CanvasGroup _ownedRelicCanvasGroup;
        [SerializeField] private CanvasGroup _ownedRelicHintCanvasGroup;
        [SerializeField] private Transform _ownedPotionRoot;
        [SerializeField] private MultiIconView _ownedPotionTemplate;
        [SerializeField] private GameObject _ownedPotionHintRoot;
        [SerializeField] private TFTextUGUI _ownedPotionHintText;
        [SerializeField] private Button _ownedPotionUseButton;
        [SerializeField] private CanvasGroup _ownedPotionCanvasGroup;
        [SerializeField] private CanvasGroup _ownedPotionHintCanvasGroup;
        [SerializeField] private CanvasGroup _ownedPotionUseCanvasGroup;
        [SerializeField] private Button _hostBackgroundButton;
        [SerializeField] private Button _saveQuitButton;
        [SerializeField] private GameObject _diagnosticHud;
        [SerializeField] private bool _showDiagnosticHud;
        [SerializeField] private Transform _hostChromeRoot;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;

        [SerializeField] private RectTransform _ownedRelicContent;
        private bool _localizationInitialized;
        private ILocalizationService _localization;
        private BattleSupplyHudView _runHud;
        private bool _showBattleHud;
        private int _visiblePotionCount;

        private Action _openMap;
        private Action _openDeck;
        private Action _openMenu;
        private bool _chromeEnabled = true;

        public void BindRunHud(Action map, Action deck, Action menu)
        {
            _openMap = map;
            _openDeck = deck;
            _openMenu = menu;
            RefreshHeader();
        }

        private void RefreshHeader()
        {
            if (_runHud == null) return;
            _runHud.Bind(_chromeEnabled && _openMap != null ? () => InvokeHeader(_openMap) : null,
                _chromeEnabled && _openDeck != null ? () => InvokeHeader(_openDeck) : null,
                _chromeEnabled && _openMenu != null ? () => InvokeHeader(_openMenu) : null, false, showRoute: _openMap != null);
        }

        private void InvokeHeader(Action action)
        {
            if (_showBattleHud && _battlePageView != null)
            {
                if (_battlePageView.IsHandTransitioning) return;
                _battlePageView.CancelCardPresentation(false);
            }
            action?.Invoke();
        }

        public void BindHudOverlay(Action close, Action switchView, bool mapOpen, bool deckOpen)
        {
            if (_runHud == null) return;
            if (close == null)
            {
                _runHud.Bind(null, null, null, deckOpen, mapOpen, _openMap != null);
                return;
            }
            Action map = mapOpen ? close : _openMap == null ? null : () => { _openMap(); switchView(); };
            Action deck = deckOpen ? close : () => { _openDeck?.Invoke(); switchView(); };
            _runHud.Bind(map, deck, null, deckOpen, mapOpen, map != null);
        }

        public void RenderRunHud(BattleRunHudSnapshot snapshot, int recovery)
        {
            if (_runHud == null)
            {
                if (_runHudPrefab == null) return;

                UIRoot root = FindFirstObjectByType<UIRoot>();
                RectTransform parent = root != null ? root.GetLayerContainer(UILayer.System) : null;
                if (parent == null) return;

                _runHud = Instantiate(_runHudPrefab, parent, false);
            }

            _runHud.Apply(snapshot, _localization, recovery);
        }

        /// <summary>
        /// 札の確認中はポップアップ層でヘッダーだけを暗幕より前に描画する
        /// </summary>
        public void SetRunHudBehindDialog(bool behindDialog, bool aboveDimmer = true)
        {
            if (_runHud == null) return;
            var root = _runHud.GetComponentInParent<UIRoot>();
            if (root != null)
                root.SetParent((RectTransform)_runHud.transform, behindDialog ? UILayer.Popup : UILayer.System);
            var canvas = _runHud.GetComponent<Canvas>();
            canvas.overrideSorting = behindDialog && aboveDimmer;
            if (canvas.overrideSorting) canvas.sortingOrder = (int)UILayer.System;
        }

        public void ReleaseRunHud()
        {
            if (_runHud == null) return;

            _runHud.gameObject.SetActive(false);
            Destroy(_runHud.gameObject);
            _runHud = null;
        }

        private void OnDestroy() => ReleaseRunHud();

        public void InitializeLocalization(ILocalizationService localization)
        {
            if (_localizationInitialized || localization == null) return;
            _localizationInitialized = true;
            _localization = localization;
            _battlePageView?.SetLocalization(localization);
            foreach (var text in GetComponentsInChildren<TFTextUGUI>(true))
                if (!string.IsNullOrEmpty(text.LocalizationKey)) text.Construct(localization);
        }

        private readonly List<MultiIconView> _ownedRelicViews = new List<MultiIconView>();
        private readonly List<MultiIconView> _ownedPotionViews = new List<MultiIconView>();

        /// <summary>
        /// 戦闘画面View取得
        /// </summary>
        public bool IsBattleVisible => _showBattleHud;
        public IBattlePageView BattlePageView => _battlePageView;

        public void BuildOwnedRelics(IReadOnlyList<MultiIconViewModel> relics, Action<int> onClicked)
        {
            if (_ownedRelicRoot == null || _ownedRelicTemplate == null) return;

            int count = relics?.Count ?? 0;
            _ownedRelicRoot.gameObject.SetActive(count > 0);
            Transform parent = _ownedRelicContent != null ? _ownedRelicContent : _ownedRelicRoot;
            var layout = parent.GetComponent<HorizontalLayoutGroup>();
            if (_ownedRelicContent != null && layout != null)
            {
                float width = ((RectTransform)_ownedRelicTemplate.transform).rect.width;
                float contentWidth = count * width + Mathf.Max(0, count - 1) * layout.spacing;
                _ownedRelicContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Max(((RectTransform)_ownedRelicRoot).rect.width, contentWidth));
            }

            RefreshOwnedIcons(_ownedRelicViews, _ownedRelicTemplate, parent, relics, count, onClicked);
        }

        public void BuildOwnedPotions(IReadOnlyList<MultiIconViewModel> potions, int capacity, Action<int> onClicked)
        {
            if (_ownedPotionRoot == null || _ownedPotionTemplate == null) return;

            _visiblePotionCount = Mathf.Max(capacity, potions?.Count ?? 0);
            bool visibility = _showBattleHud && _visiblePotionCount > 0;
            _ownedPotionRoot.gameObject.SetActive(visibility);
            RefreshOwnedIcons(_ownedPotionViews, _ownedPotionTemplate, _ownedPotionRoot, potions, _visiblePotionCount, onClicked);
            if (_visiblePotionCount == 0) return;

            var row = _ownedPotionRoot.GetComponent<HorizontalLayoutGroup>();
            var root = (RectTransform)_ownedPotionRoot;
            var slot = (RectTransform)_ownedPotionTemplate.transform;
            float spacing = _visiblePotionCount > Model.BattleSceneConstants.DefaultMaxPotionCount
                ? root.rect.width * .12f / _visiblePotionCount
                : Mathf.Max(0f, (root.rect.width - slot.rect.width * Model.BattleSceneConstants.DefaultMaxPotionCount) /
                    (Model.BattleSceneConstants.DefaultMaxPotionCount - 1));
            if (row != null) row.spacing = spacing;
            float size = Mathf.Max(0, Mathf.Min(slot.rect.width, (root.rect.width - spacing * (_visiblePotionCount - 1)) / _visiblePotionCount));
            for (int i = 0; i < _visiblePotionCount; i++)
                ((RectTransform)_ownedPotionViews[i].transform).sizeDelta = new Vector2(size, size);
        }

        private void RefreshOwnedIcons(List<MultiIconView> views, MultiIconView template, Transform parent,
            IReadOnlyList<MultiIconViewModel> models, int count, Action<int> onClicked)
        {
            template.gameObject.SetActive(false);
            while (views.Count < count)
                views.Add(Instantiate(template, parent));

            for (int i = 0; i < views.Count; i++)
            {
                MultiIconView view = views[i];
                if (i >= count)
                {
                    view.Clear();
                    view.gameObject.SetActive(false);
                    continue;
                }

                int index = i;
                MultiIconViewModel model = i < (models?.Count ?? 0) ? models[i] : null;
                view.Bind(model, model == null ? null : () => onClicked?.Invoke(index));
                view.SetCompactLayout(true);
                view.SetArtSprite(_presentationCatalog?.FindItemArtwork(model));
                view.SetArtVisible(model != null);
                view.gameObject.SetActive(true);
            }
        }

        public void SetOwnedRelicHint(string message, int selectedIndex)
        {
            bool visible = selectedIndex >= 0 && !string.IsNullOrEmpty(message);
            if (_ownedRelicHintRoot != null)
            {
                _ownedRelicHintRoot.SetActive(visible);
            }

            if (_ownedRelicHintText != null)
            {
                _ownedRelicHintText.text = visible ? message : string.Empty;
            }
        }

        public void SetOwnedPotionHint(string message, int selectedIndex)
        {
            bool visible = selectedIndex >= 0 && !string.IsNullOrEmpty(message);
            if (_ownedPotionHintRoot != null)
            {
                _ownedPotionHintRoot.SetActive(visible);
            }

            if (_ownedPotionHintText != null)
            {
                _ownedPotionHintText.text = visible ? message : string.Empty;
            }
        }

        public void SetOwnedPotionUseVisible(bool visible, Action onClicked)
        {
            if (_ownedPotionUseButton == null)
            {
                return;
            }

            _ownedPotionUseButton.onClick.RemoveAllListeners();
            _ownedPotionUseButton.gameObject.SetActive(visible);
            _ownedPotionUseButton.interactable = visible;
            if (visible)
            {
                _ownedPotionUseButton.onClick.AddListener(() => onClicked?.Invoke());
            }
        }

        public void ClearOwnedRelics()
        {
            for (int i = 0; i < _ownedRelicViews.Count; i++)
            {
                MultiIconView relicView = _ownedRelicViews[i];
                if (relicView == null)
                {
                    continue;
                }

                relicView.Clear();
                relicView.gameObject.SetActive(false);
                Destroy(relicView.gameObject);
            }

            _ownedRelicViews.Clear();

            if (_ownedRelicRoot != null)
            {
                _ownedRelicRoot.gameObject.SetActive(false);
            }
        }

        public void ClearOwnedPotions()
        {
            _visiblePotionCount = 0;
            for (int i = 0; i < _ownedPotionViews.Count; i++)
            {
                MultiIconView potionView = _ownedPotionViews[i];
                if (potionView == null)
                {
                    continue;
                }

                potionView.Clear();
                potionView.gameObject.SetActive(false);
                Destroy(potionView.gameObject);
            }

            _ownedPotionViews.Clear();

            if (_ownedPotionRoot != null)
            {
                _ownedPotionRoot.gameObject.SetActive(false);
            }

            SetOwnedPotionUseVisible(false, null);
        }

        internal static readonly Color TravelColor = new Color32(13, 9, 35, 255);

        public void SetTravelShade(float opacity)
        {
            if (_runHud != null) _runHud.SetTravelShade(opacity);
        }

        public void SetHostChromeInteractable(bool interactable)
        {
            _chromeEnabled = interactable;
            RefreshHeader();
            ApplyCanvasGroupState(_ownedRelicCanvasGroup, interactable);
            ApplyCanvasGroupState(_ownedRelicHintCanvasGroup, interactable);
            ApplyCanvasGroupState(_ownedPotionCanvasGroup, interactable);
            ApplyCanvasGroupState(_ownedPotionHintCanvasGroup, interactable);
            ApplyCanvasGroupState(_ownedPotionUseCanvasGroup, interactable);

            if (_hostBackgroundButton != null)
            {
                _hostBackgroundButton.interactable = interactable;
            }
        }

        public void WireHostBackgroundClick(Action onClicked)
        {
            UnwireHostBackgroundClick();
            if (_hostBackgroundButton != null)
            {
                _hostBackgroundButton.onClick.AddListener(() => onClicked?.Invoke());
            }
        }

        public void UnwireHostBackgroundClick()
        {
            if (_hostBackgroundButton != null)
            {
                _hostBackgroundButton.onClick.RemoveAllListeners();
            }
        }

        /// <summary>
        /// 戦闘基底表示切り替え
        /// </summary>
        public void SetBattleVisible(bool visible)
        {
            SetBattlePresentation(visible, false);
        }

        public void ShowRewardBackdrop()
        {
            SetBattlePresentation(true, true);
        }

        private void SetBattlePresentation(bool visible, bool rewardBackdrop)
        {
            _showBattleHud = visible;
            if (_ownedPotionRoot != null)
                _ownedPotionRoot.gameObject.SetActive(visible && _visiblePotionCount > 0);
            if (_battlePanel != null)
            {
                if (!_battlePanel.activeSelf)
                {
                    _battlePanel.SetActive(true);
                }

                if (_battlePanelBackgroundImage != null)
                {
                    // ページを読み込む間もカメラのクリア色が見えないようにする
                    _battlePanelBackgroundImage.enabled = true;
                    _battlePanelBackgroundImage.color = TravelColor;
                    _battlePanelBackgroundImage.raycastTarget = visible && !rewardBackdrop;
                }

                for (int i = 0; i < _battlePanel.transform.childCount; i++)
                {
                    Transform child = _battlePanel.transform.GetChild(i);
                    if (child == null)
                    {
                        continue;
                    }

                    if (_diagnosticHud != null && child.gameObject == _diagnosticHud)
                    {
                        child.gameObject.SetActive(_showDiagnosticHud && visible && !rewardBackdrop);
                        continue;
                    }

                    if ((_hostChromeRoot != null && child == _hostChromeRoot) ||
                        (_ownedRelicRoot != null && child == _ownedRelicRoot) ||
                        (_ownedRelicHintRoot != null && child.gameObject == _ownedRelicHintRoot) ||
                        (_ownedPotionRoot != null && child == _ownedPotionRoot) ||
                        (_ownedPotionHintRoot != null && child.gameObject == _ownedPotionHintRoot) ||
                        (_ownedPotionUseButton != null && child.gameObject == _ownedPotionUseButton.gameObject) ||
                        (_hostBackgroundButton != null && child.gameObject == _hostBackgroundButton.gameObject))
                    {
                        continue;
                    }

                    if (visible && child.TryGetComponent(out BattlePage battlePage))
                    {
                        battlePage.SetRewardBackdrop(rewardBackdrop);
                    }

                    child.gameObject.SetActive(visible);
                }
            }
        }

        /// <summary>
        /// 中断ボタン表示切り替え
        /// </summary>
        public void SetSaveQuitVisible(bool visible)
        {
            if (_saveQuitButton != null)
            {
                _saveQuitButton.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// 中断ボタン登録
        /// </summary>
        public void WireSaveQuitButton(Action onSaveQuitClicked)
        {
            UnwireSaveQuitButton();
            if (_saveQuitButton != null)
            {
                _saveQuitButton.onClick.AddListener(() => onSaveQuitClicked?.Invoke());
            }
        }

        /// <summary>
        /// 中断ボタン解除
        /// </summary>
        public void UnwireSaveQuitButton()
        {
            if (_saveQuitButton != null)
            {
                _saveQuitButton.onClick.RemoveAllListeners();
            }
        }

        private static void ApplyCanvasGroupState(CanvasGroup canvasGroup, bool interactable)
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = interactable;
        }
    }
}
