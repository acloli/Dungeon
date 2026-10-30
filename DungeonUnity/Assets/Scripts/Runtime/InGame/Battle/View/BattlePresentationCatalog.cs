using System;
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

        public ArtworkEntry[] Artwork = Array.Empty<ArtworkEntry>();
        public Sprite MissingArtwork;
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

        public Sprite FindEnemy(string imageId)
        {
            Sprite sprite = FindArtwork(imageId);
            return sprite != MissingArtwork && sprite != null ? sprite : EnemyPlaceholder;
        }
    }
}
