using System;
using System.Linq;
using System.Text.RegularExpressions;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Game.MasterData.Generated;
using TFramework.Localization;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 補給のカード・商品を既存の共通アイコンで描画
    /// </summary>
    [Serializable]
    public sealed class BattleSupplyArtwork
    {
        [SerializeField] private BattlePresentationCatalog _catalog;

        private static readonly Regex NumberPattern = new Regex(@"\d+", RegexOptions.CultureInvariant);

        public void BindCard(CardIconView view, RuntimeCard card, ILocalizationService localization, Action onClick = null,
            bool isInteractable = true, bool isSelected = false, bool soldOut = false, RuntimeCard before = null)
        {
            string name = before == null ? card.DisplayName : $"<color=#E9D0FF>{card.DisplayName}</color>";
            string description = before == null ? card.Description : HighlightChanges(before.Description, card.Description);

            view.Bind(new MultiIconViewModel(
                MultiIconKind.Card, name, description, card.ImageId, card.Rarity, card.Cost,
                showCost: true, isInteractable: isInteractable, isSelected: isSelected, isAffordable: !soldOut), onClick);
            _catalog?.PresentCard(view, card, localization);
        }

        public void BindItem(MultiIconView view, BattleShopItemViewModel item)
        {
            if (item.Icon == null) return;

            MultiIconViewModel icon = item.Icon;
            view.Bind(new MultiIconViewModel(icon.IconKind, icon.DisplayName, icon.Description, icon.ImageId, icon.Rarity,
                isAffordable: !item.IsSoldOut), null);
            view.SetCompactLayout(true);
            view.SetArtSprite(_catalog?.FindItemArtwork(icon));
        }

        internal static void BindKeyword(KeywordTooltip view, (string Title, string Description, StatusType Status) keyword)
        {
            Color titleColor = keyword.Status switch
            {
                StatusType.Weak => new Color32(183, 225, 194, 255),
                StatusType.Vulnerable => new Color32(245, 182, 216, 255),
                _ => new Color32(215, 193, 255, 255)
            };
            view.Bind(keyword.Title, keyword.Description, titleColor);
        }

        internal static RectTransform SizeCard(CardIconView view, float width)
        {
            var rect = (RectTransform)view.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(400f, 562f);
            rect.localScale = Vector3.one * (width / 400f);
            return rect;
        }

        private static string HighlightChanges(string original, string upgraded)
        {
            if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(upgraded) ||
                !NumberPattern.Split(original).SequenceEqual(NumberPattern.Split(upgraded)))
                return upgraded;

            MatchCollection before = NumberPattern.Matches(original);
            int index = 0;
            return NumberPattern.Replace(upgraded, match =>
            {
                return before[index++].Value != match.Value
                    ? $"<color=#723A90><u>{match.Value}</u></color>"
                    : match.Value;
            });
        }
    }
}
