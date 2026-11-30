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
    public sealed class ShopDialog : UIDialogBase<bool>
    {
        [SerializeField] private BattleSupplyArtwork _artwork;
        [SerializeField] private CardIconView _cardTemplate;
        [SerializeField] private Button _backToShop;
        [SerializeField] private Button _buy;
        [SerializeField] private TFTextUGUI _backLabel;
        [SerializeField] private TFTextUGUI _buyLabel;
        [SerializeField] private TFTextUGUI _detailName;
        [SerializeField] private TFTextUGUI _detailDescription;
        [SerializeField] private TFTextUGUI _detailPrice;
        [SerializeField] private TFTextUGUI _detailMessage;
        [SerializeField] private RectTransform _detailCardRoot;
        [SerializeField] private MultiIconView _detailIcon;
        private CardIconView _detailCard;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var data = (BattleShopDialogParam)param;
            BattleShopItemViewModel item = data.Item;
            _backLabel.text = BattleIconViewModelFactory.Localize(data.Localization, "restshop.back_to_shop", "ショップに戻る");
            _buyLabel.text = BattleIconViewModelFactory.Localize(data.Localization, "restshop.buy", "購入する");
            _detailPrice.text = item.Price.ToString();
            _buy.interactable = !item.IsSoldOut && data.Gold >= item.Price;
            _detailMessage.gameObject.SetActive(!_buy.interactable);
            _detailMessage.text = BattleIconViewModelFactory.Localize(
                data.Localization, "restshop.insufficient_gold", "ゴールドが足りません");

            bool isCard = item.Card != null;
            _detailIcon.gameObject.SetActive(!isCard);
            _detailName.gameObject.SetActive(!isCard);
            _detailDescription.gameObject.SetActive(!isCard);
            if (isCard)
            {
                _detailCard = Instantiate(_cardTemplate, _detailCardRoot);
                BattleSupplyArtwork.SizeCard(_detailCard, 626f);
                _artwork.BindCard(_detailCard, item.Card, data.Localization);
                _detailCard.gameObject.SetActive(true);
                BattleShopItemView.LockChildInput(_detailCard);
            }
            else
            {
                _artwork.BindItem(_detailIcon, item);
                _detailName.text = item.DisplayName;
                _detailDescription.text = item.Icon?.Description ?? string.Empty;
            }

            _backToShop.onClick.AddListener(Cancel);
            _buy.onClick.AddListener(Confirm);
            return UniTask.CompletedTask;
        }

        protected override void OnClosed()
        {
            _backToShop.onClick.RemoveListener(Cancel);
            _buy.onClick.RemoveListener(Confirm);
            if (_detailCard == null) return;

            _detailCard.Clear();
            _detailCard.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(_detailCard.gameObject);
            else DestroyImmediate(_detailCard.gameObject);
            _detailCard = null;
        }

        private void Cancel() => CloseWithResult(false);

        private void Confirm()
        {
            if (_buy.interactable) CloseWithResult(true);
        }
    }
}
