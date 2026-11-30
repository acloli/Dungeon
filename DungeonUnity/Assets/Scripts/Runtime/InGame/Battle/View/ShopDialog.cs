using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Game.MasterData.Generated;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed class ShopDialog : UIDialogBase<ShopDialogResult>
    {
        [SerializeField] private Button _leaveButton;
        [SerializeField] private TFTextUGUI _goldText;
        [SerializeField] private Button _cardRemovalButton;
        [SerializeField] private TFTextUGUI _cardRemovalPriceText;
        [SerializeField] private Transform _shopItemsContainer;
        [SerializeField] private BattleShopItemView _shopItemTemplate;
        [SerializeField] private BattleSupplyHudView _hud;
        [SerializeField] private BattleSupplyArtwork _artwork;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private ScrollRect _shopScroll;
        [SerializeField] private RectTransform _cardsGrid;
        [SerializeField] private RectTransform _relicsGrid;
        [SerializeField] private RectTransform _potionsGrid;
        [SerializeField] private GameObject _overviewFooter;
        [SerializeField] private GameObject _details;
        [SerializeField] private Button _backToShop;
        [SerializeField] private Button _buy;
        [SerializeField] private TFTextUGUI _heading;
        [SerializeField] private TFTextUGUI _backLabel;
        [SerializeField] private TFTextUGUI _buyLabel;
        [SerializeField] private TFTextUGUI _leaveLabel;
        [SerializeField] private TFTextUGUI _removeLabel;
        [SerializeField] private TFTextUGUI _cardsHeading;
        [SerializeField] private TFTextUGUI _relicsHeading;
        [SerializeField] private TFTextUGUI _potionsHeading;
        [SerializeField] private TFTextUGUI _detailName;
        [SerializeField] private TFTextUGUI _detailDescription;
        [SerializeField] private TFTextUGUI _detailPrice;
        [SerializeField] private TFTextUGUI _detailMessage;
        [SerializeField] private RectTransform _detailCardRoot;
        [SerializeField] private MultiIconView _detailIcon;
        [SerializeField] private GameObject _removalCoin;

        private readonly List<BattleShopItemView> _itemViews = new();
        private BattleShopDialogParam _param;
        private BattleShopSnapshot _snapshot;
        private BattleShopItemViewModel _selected;
        private CardIconView _detailCard;
        private bool _submitted;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = param as BattleShopDialogParam;
            _submitted = false;
            Refresh(_param?.Snapshot, 1f);
            ShowOverview();
            WireButtons();
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            ClearDynamicItems();
            ClearDetailCard();
            _selected = null;
            _snapshot = null;
            _param = null;
        }

        private void Refresh(BattleShopSnapshot snapshot, float scrollPosition)
        {
            _snapshot = snapshot;
            _hud.Apply(snapshot?.Hud ?? default, _param?.Localization);
            _goldText.text = (snapshot?.Gold ?? 0).ToString();
            bool removalSold = snapshot?.IsCardRemovalSoldOut == true;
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
                    view.Bind(item, ShowDetails, _cardTemplate, _artwork, _param.Localization, Text("restshop.sold_out", "売り切れ"));
                    view.gameObject.SetActive(true);
                    _itemViews.Add(view);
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

        private void WireButtons()
        {
            UnwireButtons();
            _leaveButton.onClick.AddListener(OnLeaveClicked);
            _cardRemovalButton.onClick.AddListener(OnCardRemovalClicked);
            _backToShop.onClick.AddListener(ShowOverview);
            _buy.onClick.AddListener(OnBuyClicked);
        }

        private void UnwireButtons()
        {
            _leaveButton.onClick.RemoveListener(OnLeaveClicked);
            _cardRemovalButton.onClick.RemoveListener(OnCardRemovalClicked);
            _backToShop.onClick.RemoveListener(ShowOverview);
            _buy.onClick.RemoveListener(OnBuyClicked);
        }

        private void ShowOverview()
        {
            _selected = null;
            ClearDetailCard();
            _details.SetActive(false);
            _overviewFooter.SetActive(true);
            _heading.text = Text("restshop.shop_button", "ショップ");
            _leaveLabel.text = Text("restshop.back", "補給所に戻る");
            _removeLabel.text = Text("restshop.remove", "カード削除");
            _cardsHeading.text = Text("restshop.cards", "カード");
            _relicsHeading.text = Text("restshop.relics", "遺物");
            _potionsHeading.text = Text("restshop.potions", "ポーション");
        }

        private void ShowDetails(BattleShopItemViewModel item)
        {
            if (_submitted || item.IsSoldOut) return;

            _selected = item;
            _shopScroll.StopMovement();
            _overviewFooter.SetActive(false);
            _details.SetActive(true);
            _backLabel.text = Text("restshop.back_to_shop", "ショップに戻る");
            _buyLabel.text = Text("restshop.buy", "購入する");
            _detailPrice.text = item.Price.ToString();
            _buy.interactable = _snapshot.Gold >= item.Price;
            _detailMessage.text = _buy.interactable ? string.Empty : Text("restshop.insufficient_gold", "ゴールドが足りません");
            _heading.text = item.RewardType switch
            {
                RewardType.Card => Text("restshop.cards", "カード"),
                RewardType.Relic => Text("restshop.relics", "遺物"),
                _ => Text("restshop.potions", "ポーション")
            };

            bool isCard = item.Card != null;
            _detailIcon.gameObject.SetActive(!isCard);
            _detailName.gameObject.SetActive(!isCard);
            _detailDescription.gameObject.SetActive(!isCard);
            if (isCard)
            {
                ClearDetailCard();
                _detailCard = Instantiate(_cardTemplate, _detailCardRoot);
                BattleSupplyArtwork.SizeCard(_detailCard, 626f);
                _artwork.BindCard(_detailCard, item.Card, _param.Localization);
                _detailCard.gameObject.SetActive(true);
                BattleShopItemView.LockChildInput(_detailCard);
            }
            else
            {
                _artwork.BindItem(_detailIcon, item);
                _detailName.text = item.DisplayName;
                _detailDescription.text = item.Icon?.Description ?? string.Empty;
            }
        }

        private void OnBuyClicked()
        {
            if (_submitted || _selected == null || _snapshot.Gold < _selected.Price) return;

            int slotIndex = _selected.SlotIndex;
            if (_param.OnPurchase == null)
            {
                Submit(new ShopDialogResult { Action = ShopDialogActionType.PurchaseItem, SlotIndex = slotIndex });
                return;
            }

            BattleShopSnapshot updated = _param.OnPurchase(slotIndex);
            if (updated == null)
            {
                Submit(new ShopDialogResult
                {
                    Action = ShopDialogActionType.PurchaseItem, SlotIndex = slotIndex, PurchaseAlreadyApplied = true
                });
                return;
            }

            float scrollPosition = _shopScroll.verticalNormalizedPosition;
            ShowOverview();
            Refresh(updated, scrollPosition);
        }

        private void OnLeaveClicked() => Submit(new ShopDialogResult { Action = ShopDialogActionType.Leave });

        private void OnCardRemovalClicked()
        {
            if (_cardRemovalButton.interactable)
            {
                Submit(new ShopDialogResult { Action = ShopDialogActionType.PurchaseCardRemoval });
            }
        }

        private void Submit(ShopDialogResult result)
        {
            if (_submitted) return;
            _submitted = true;
            CloseWithResult(result);
        }

        private string Text(string key, string fallback) => BattleIconViewModelFactory.Localize(_param?.Localization, key, fallback);

        private void ClearDynamicItems()
        {
            foreach (BattleShopItemView view in _itemViews)
            {
                if (view == null) continue;
                view.Clear();
                Release(view.gameObject);
            }
            _itemViews.Clear();
        }

        private void ClearDetailCard()
        {
            if (_detailCard == null) return;

            _detailCard.Clear();
            Release(_detailCard.gameObject);
            _detailCard = null;
        }

        private static void Release(GameObject target)
        {
            target.SetActive(false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
