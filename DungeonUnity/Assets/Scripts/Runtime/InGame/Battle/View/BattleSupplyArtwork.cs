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
        [SerializeField] private Sprite _attackArtwork;
        [SerializeField] private Sprite _guardArtwork;
        [SerializeField] private Sprite _multiHitArtwork;
        [SerializeField] private Sprite _potionArtwork;
        [SerializeField] private Sprite _prismArtwork;
        [SerializeField] private Sprite _blockPotionArtwork;
        [SerializeField] private Sprite _protectiveBoxArtwork;
        [SerializeField] private Sprite _relicArtwork;

        private static readonly Regex NumberPattern = new Regex(@"\d+", RegexOptions.CultureInvariant);

        public void BindCard(CardIconView view, RuntimeCard card, ILocalizationService localization, Action onClick = null,
            bool isInteractable = true, bool isSelected = false, bool soldOut = false, RuntimeCard before = null)
        {
            string name = before == null ? card.DisplayName : $"<color=#E9D0FF>{card.DisplayName}</color>";
            string description = before == null ? card.Description : HighlightChanges(before.Description, card.Description);

            view.Bind(new MultiIconViewModel(
                MultiIconKind.Card, name, description, card.ImageId, card.Rarity, card.Cost,
                showCost: true, isInteractable: isInteractable, isSelected: isSelected, isAffordable: !soldOut), onClick);
            view.SetPresentation(CardArtwork(card),
                BattleIconViewModelFactory.GetCardTypeLabel(card.CardType, localization), true, card.CardType == CardType.Skill);
        }

        public void BindItem(MultiIconView view, BattleShopItemViewModel item)
        {
            if (item.Icon == null) return;

            MultiIconViewModel icon = item.Icon;
            view.Bind(new MultiIconViewModel(icon.IconKind, icon.DisplayName, icon.Description, icon.ImageId, icon.Rarity,
                isAffordable: !item.IsSoldOut), null);
            view.SetCompactLayout(true);
            Sprite sprite = _catalog?.FindArtwork(icon.ImageId);
            if (sprite == null || sprite == _catalog.MissingArtwork)
            {
                sprite = item.RewardType == RewardType.Relic
                    ? item.Relic?.Key == "relic_protective_box" ? _protectiveBoxArtwork : _relicArtwork
                    : item.Potion?.Key switch
                    {
                        "potion_prism_blast" => _prismArtwork,
                        "potion_block_potion" => _blockPotionArtwork,
                        _ => _potionArtwork
                    };
            }

            view.SetArtSprite(sprite);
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

        private Sprite CardArtwork(RuntimeCard card)
        {
            Sprite sprite = _catalog?.FindArtwork(card.ImageId);
            if (sprite != null && sprite != _catalog.MissingArtwork) return sprite;

            if (card.Effects.Any(effect => effect?.EffectType == EffectType.DealDamage && effect.HitCount > 1))
            {
                return _multiHitArtwork;
            }

            return card.CardType == CardType.Skill || card.Effects.Any(effect => effect?.EffectType == EffectType.GainBlock)
                ? _guardArtwork
                : _attackArtwork;
        }

        private static string HighlightChanges(string original, string upgraded)
        {
            MatchCollection before = NumberPattern.Matches(original);
            int index = 0;
            return NumberPattern.Replace(upgraded, match =>
            {
                int previous = index++;
                return previous >= before.Count || before[previous].Value != match.Value
                    ? $"<color=#723A90><u>{match.Value}</u></color>"
                    : match.Value;
            });
        }
    }
}
