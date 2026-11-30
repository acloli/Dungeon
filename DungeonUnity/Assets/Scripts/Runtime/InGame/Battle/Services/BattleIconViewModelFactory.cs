using System.Collections.Generic;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Game.MasterData.Generated;
using TFramework.Localization;

namespace Dungeon.Runtime.InGame.Battle.Services
{
    /// <summary>
    /// 戦闘データを共通アイコンの表示情報へ変換
    /// </summary>
    public static class BattleIconViewModelFactory
    {
        public static MultiIconViewModel CreateCard(
            RuntimeCard card,
            bool isAffordable = true,
            bool isInteractable = true,
            bool isSelected = false,
            int price = 0,
            bool showPrice = false)
        {
            if (card == null)
            {
                return null;
            }

            return new MultiIconViewModel(
                MultiIconKind.Card,
                card.DisplayName,
                card.Description,
                card.ImageId,
                card.Rarity,
                cost: card.Cost,
                showCost: true,
                isInteractable: isInteractable,
                isSelected: isSelected,
                isAffordable: isAffordable,
                footerLabel: showPrice ? price.ToString() : string.Empty,
                showFooterLabel: showPrice);
        }

        public static string GetCardTypeLabel(CardType type, ILocalizationService localization) => type switch
        {
            CardType.Attack => Localize(localization, "battle.card.type.attack", "アタック"),
            CardType.Skill => Localize(localization, "battle.card.type.skill", "スキル"),
            CardType.Power => Localize(localization, "battle.card.type.power", "パワー"),
            _ => string.Empty
        };

        public static IEnumerable<(string Title, string Description, StatusType Status)> GetCardKeywords(RuntimeCard card, ILocalizationService localization)
        {
            if (card == null) yield break;

            if (card.Effects.Any(effect => effect?.EffectType == EffectType.ApplyStatus && effect.StatusType == StatusType.Vulnerable))
                yield return (Localize(localization, "battle.status.vulnerable", "脆弱"),
                    Localize(localization, "battle.keyword.vulnerable", "受けるダメージが50%増える。"), StatusType.Vulnerable);
            if (card.Effects.Any(effect => effect?.EffectType == EffectType.ApplyStatus && effect.StatusType == StatusType.Weak))
                yield return (Localize(localization, "battle.status.weak", "脱力"),
                    Localize(localization, "battle.keyword.weak", "与えるダメージが25%減る。"), StatusType.Weak);
            if (card.ExhaustsOnPlay)
                yield return (Localize(localization, "battle.keyword.exhaust.title", "廃棄"),
                    Localize(localization, "battle.keyword.exhaust", "使用後、この戦闘中は使えない。"), StatusType.None);
        }

        public static string Localize(ILocalizationService localization, string key, string fallback)
        {
            string value = localization?.Get(key);
            return string.IsNullOrEmpty(value) || value == key ? fallback : value;
        }

        public static MultiIconViewModel CreateRelic(RuntimeRelic relic, bool isInteractable = true, bool isSelected = false, bool isAffordable = true)
        {
            if (relic == null)
            {
                return null;
            }

            return new MultiIconViewModel(
                MultiIconKind.Relic,
                relic.DisplayName,
                relic.Description,
                relic.ImageId,
                relic.Rarity,
                isInteractable: isInteractable,
                isSelected: isSelected,
                isAffordable: isAffordable,
                contentKey: relic.Key);
        }

        public static MultiIconViewModel CreatePotion(RuntimePotion potion, bool isInteractable = true, bool isSelected = false, bool isAffordable = true)
        {
            if (potion == null)
            {
                return null;
            }

            return new MultiIconViewModel(
                MultiIconKind.Potion,
                potion.DisplayName,
                potion.Description,
                potion.ImageId,
                potion.Rarity,
                isInteractable: isInteractable,
                isSelected: isSelected,
                isAffordable: isAffordable,
                contentKey: potion.Key);
        }

        public static MultiIconViewModel CreatePlaceholder(
            MultiIconKind iconKind,
            string displayName,
            CardRarity rarity,
            bool isInteractable = true,
            bool isAffordable = true)
        {
            return new MultiIconViewModel(
                iconKind,
                displayName,
                string.Empty,
                string.Empty,
                rarity,
                isInteractable: isInteractable,
                isAffordable: isAffordable);
        }
    }
}
