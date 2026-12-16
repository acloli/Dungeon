using System;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Game.MasterData.Generated;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed class BattleShopView : MonoBehaviour
    {
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _cardRemovalButton;
        [SerializeField] private TFTextUGUI _cardRemovalPriceText;
        [SerializeField] private Transform _shopItemsContainer;
        [SerializeField] private BattleShopItemView _shopItemTemplate;
        [SerializeField] private BattleSupplyArtwork _artwork;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private ScrollRect _shopScroll;
        [SerializeField] private RectTransform _cardsGrid;
        [SerializeField] private RectTransform _relicsGrid;
        [SerializeField] private RectTransform _potionsGrid;
        [SerializeField] private TFTextUGUI _heading;
        [SerializeField] private TFTextUGUI _leaveLabel;
        [SerializeField] private TFTextUGUI _removeLabel;
        [SerializeField] private TFTextUGUI _cardsHeading;
        [SerializeField] private TFTextUGUI _relicsHeading;
        [SerializeField] private TFTextUGUI _potionsHeading;
        [SerializeField] private GameObject _removalCoin;

        private readonly List<BattleShopItemView> _itemViews = new();
        private ILocalizationService _localization;
        private Action<ShopDialogResult, BattleShopItemViewModel> _onAction;

        public void WireActions(Action<ShopDialogResult, BattleShopItemViewModel> onAction)
        {
            _onAction = onAction;
            _leaveButton.onClick.RemoveListener(OnLeaveClicked);
            _cardRemovalButton.onClick.RemoveListener(OnCardRemovalClicked);
            if (onAction == null) return;
            _leaveButton.onClick.AddListener(OnLeaveClicked);
            _cardRemovalButton.onClick.AddListener(OnCardRemovalClicked);
        }

        public void StopScrolling() => _shopScroll.StopMovement();

        private void OnItemClicked(BattleShopItemViewModel item)
        {
            if (item.IsSoldOut) return;

            _shopScroll.StopMovement();
            _onAction?.Invoke(new ShopDialogResult
            {
                Action = ShopDialogActionType.PurchaseItem,
                SlotIndex = item.SlotIndex
            }, item);
        }

        private void OnLeaveClicked() =>
            _onAction?.Invoke(new ShopDialogResult { Action = ShopDialogActionType.Leave }, null);

        private void OnCardRemovalClicked()
        {
            if (_cardRemovalButton.interactable)
                _onAction?.Invoke(new ShopDialogResult { Action = ShopDialogActionType.PurchaseCardRemoval }, null);
        }

        public void Apply(BattleShopSnapshot snapshot, ILocalizationService localization, bool keepScroll, int purchasedSlot = -1)
        {
            float scrollPosition = keepScroll ? _shopScroll.verticalNormalizedPosition : 1f;
            _localization = localization;
            _heading.text = Text("restshop.shop_button", "ショップ");
            _leaveLabel.text = Text("restshop.back", "補給所に戻る");
            _removeLabel.text = Text("restshop.remove", "カード削除");
            _cardsHeading.text = Text("restshop.cards", "カード");
            _relicsHeading.text = Text("restshop.relics", "遺物");
            _potionsHeading.text = Text("restshop.potions", "ポーション");
            bool removalSold = snapshot?.IsCardRemovalSoldOut == true;
            if (keepScroll && removalSold && _removalCoin.activeSelf && Application.isPlaying)
                RunTransition.PulseAsync(_cardRemovalPriceText.transform, destroyCancellationToken).Forget();
            _removalCoin.SetActive(!removalSold);
            _cardRemovalPriceText.text = removalSold
                ? Text("restshop.sold_out", "売り切れ")
                : (snapshot?.CardRemovalPrice ?? 0).ToString();
            _cardRemovalPriceText.color = !removalSold && snapshot?.Gold < snapshot?.CardRemovalPrice
                ? new Color32(255, 208, 223, 255)
                : Color.white;
            _cardRemovalButton.interactable = snapshot?.HasRemovableCards == true && !removalSold;

            ClearDynamicItems();
            _shopItemTemplate.gameObject.SetActive(false);
            if (snapshot != null)
            {
                foreach (BattleShopItemViewModel item in snapshot.ShopItems)
                {
                    if (item == null) continue;
                    RectTransform shelf = item.RewardType switch
                    {
                        RewardType.Card => _cardsGrid,
                        RewardType.Relic => _relicsGrid,
                        RewardType.Potion => _potionsGrid,
                        _ => null
                    };
                    if (shelf == null) continue;

                    BattleShopItemView view = Instantiate(_shopItemTemplate, shelf);
                    view.Bind(item, OnItemClicked, _cardTemplate, _artwork, _localization, Text("restshop.sold_out", "売り切れ"));
                    view.gameObject.SetActive(true);
                    _itemViews.Add(view);
                    if (Application.isPlaying && item.SlotIndex == purchasedSlot && item.IsSoldOut)
                        RunTransition.PulseAsync(view.transform, view.destroyCancellationToken).Forget();
                }
            }

            SizeShelf(_cardsGrid);
            SizeShelf(_relicsGrid);
            SizeShelf(_potionsGrid);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_shopItemsContainer);
            _shopScroll.StopMovement();
            _shopScroll.verticalNormalizedPosition = scrollPosition;
        }

        private static void SizeShelf(RectTransform shelf)
        {
            int count = 0;
            for (int i = 0; i < shelf.childCount; i++)
            {
                if (shelf.GetChild(i).gameObject.activeSelf) count++;
            }

            GridLayoutGroup grid = shelf.GetComponent<GridLayoutGroup>();
            int rows = Mathf.CeilToInt(count / (float)grid.constraintCount);
            shelf.GetComponent<LayoutElement>().preferredHeight =
                rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y;
            shelf.parent.gameObject.SetActive(count > 0);
        }

        private string Text(string key, string fallback) =>
            BattleIconViewModelFactory.Localize(_localization, key, fallback);

        private void ClearDynamicItems()
        {
            foreach (BattleShopItemView view in _itemViews)
            {
                if (view == null) continue;
                view.Clear();
                view.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(view.gameObject);
                else DestroyImmediate(view.gameObject);
            }
            _itemViews.Clear();
        }
    }
}
