using System;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed class BattleShopItemView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private MultiIconView _iconView;
        [SerializeField] private TFTextUGUI _priceText;
        [SerializeField] private RectTransform _visualRoot;
        [SerializeField] private RectTransform _priceRow;
        [SerializeField] private GameObject _coin;

        private static readonly Color GoldText = new Color32(255, 235, 185, 255);
        private static readonly Color UnavailableText = new Color32(255, 180, 199, 255);
        private static readonly Color SoldText = new Color32(214, 200, 230, 255);

        public void Bind(BattleShopItemViewModel item, Action<BattleShopItemViewModel> onInspect,
            CardIconView cardTemplate, BattleSupplyArtwork artwork, ILocalizationService localization, string soldOutLabel)
        {
            bool isCard = item.Card != null;
            _visualRoot.anchoredPosition = new Vector2(0f, isCard ? -161f : -60f);
            _priceRow.anchoredPosition = new Vector2(0f, isCard ? -345f : -144f);
            _iconView.gameObject.SetActive(!isCard);

            if (isCard)
            {
                CardIconView cardView = Instantiate(cardTemplate, _visualRoot);
                BattleSupplyArtwork.SizeCard(cardView, 227f);
                artwork.BindCard(cardView, item.Card, localization, soldOut: item.IsSoldOut);
                cardView.gameObject.SetActive(true);
                LockChildInput(cardView);
            }
            else
            {
                artwork.BindItem(_iconView, item);
                LockChildInput(_iconView);
            }

            _coin.SetActive(!item.IsSoldOut);
            _priceText.text = item.IsSoldOut ? soldOutLabel : item.Price.ToString();
            _priceText.color = item.IsSoldOut ? SoldText : item.Icon?.IsAffordable == false ? UnavailableText : GoldText;
            _button.onClick.RemoveAllListeners();
            _button.interactable = !item.IsSoldOut;
            if (!item.IsSoldOut)
            {
                _button.onClick.AddListener(() => onInspect(item));
            }
        }

        public void Clear()
        {
            _button.onClick.RemoveAllListeners();
            _iconView.Clear();
        }

        internal static void LockChildInput(Component view)
        {
            foreach (Graphic graphic in view.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
            }
        }
    }
}
