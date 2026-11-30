using System;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Game.MasterData.Generated;
using TFramework.Localization;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 戦闘表示で使用する既存素材の参照
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon/UI/Battle Presentation Catalog")]
    public sealed class BattlePresentationCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class ArtworkEntry
        {
            public string ImageId;
            public Sprite Sprite;
        }

        [Serializable]
        public sealed class ItemArtworkEntry
        {
            public string ItemKey;
            public Sprite Sprite;
        }

        public ItemArtworkEntry[] ItemArtwork = Array.Empty<ItemArtworkEntry>();
        public ArtworkEntry[] Artwork = Array.Empty<ArtworkEntry>();
        public Sprite MissingArtwork;
        public Sprite AttackCardArtwork;
        public Sprite GuardCardArtwork;
        public Sprite MultiHitCardArtwork;
        public Sprite EnemyPlaceholder;
        public Sprite PlayerPortrait;
        public Sprite AttackIntent;
        public Sprite DirectionIntent;
        public Sprite SpecialIntent;
        public Sprite GuideDot;
        public Sprite GuideArrow;

        public Sprite FindArtwork(string imageId)
        {
            if (!string.IsNullOrEmpty(imageId))
            {
                for (int i = 0; i < Artwork.Length; i++)
                    if (Artwork[i].ImageId == imageId && Artwork[i].Sprite != null)
                        return Artwork[i].Sprite;
            }
            return MissingArtwork;
        }

        public void PresentCard(CardIconView view, RuntimeCard card, ILocalizationService localization)
        {
            view.SetPresentation(FindCardArtwork(card),
                BattleIconViewModelFactory.GetCardTypeLabel(card.CardType, localization), true, card.CardType == CardType.Skill);
            view.SetFrameColor(card.Rarity switch
            {
                CardRarity.Rare => new Color(.9f, .7f, .3f),
                CardRarity.Uncommon => new Color(.3f, .63f, .91f),
                _ => new Color(.35f, .32f, .5f)
            });
        }

        public Sprite FindCardArtwork(RuntimeCard card)
        {
            Sprite sprite = FindArtwork(card.ImageId);
            if (sprite != null && sprite != MissingArtwork) return sprite;

            if (card.Effects.Any(effect => effect?.EffectType == EffectType.DealDamage && effect.HitCount > 1))
                return MultiHitCardArtwork != null ? MultiHitCardArtwork : MissingArtwork;
            if (card.CardType == CardType.Skill || card.Effects.Any(effect => effect?.EffectType == EffectType.GainBlock))
                return GuardCardArtwork != null ? GuardCardArtwork : MissingArtwork;
            return AttackCardArtwork != null ? AttackCardArtwork : MissingArtwork;
        }

        public Sprite FindItemArtwork(MultiIconViewModel icon)
        {
            if (icon == null) return null;
            foreach (ItemArtworkEntry entry in ItemArtwork)
            {
                if (entry.ItemKey == icon.ContentKey && entry.Sprite != null)
                    return entry.Sprite;
            }

            return FindArtwork(icon.ImageId);
        }

        public Sprite FindEnemy(string imageId)
        {
            Sprite sprite = FindArtwork(imageId);
            return sprite != MissingArtwork && sprite != null ? sprite : EnemyPlaceholder;
        }
    }
}
