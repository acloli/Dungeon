using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dungeon.Tests.EditMode
{
    /// <summary>
    /// 戦闘表示の配置範囲と素材参照を検証する
    /// </summary>
    public sealed class BattlePresentationTests
    {
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void EnemyFormation_UsesEqualSpacingInsideBoundedRightArea(int count)
        {
            Vector2 first = BattleUiLayout.EnemyPosition(count, 0, false);
            float spacing = BattleUiLayout.EnemyPosition(count, 1, false).x - first.x;
            for (int i = 0; i < count; i++)
            {
                Vector2 position = BattleUiLayout.EnemyPosition(count, i, false);
                Assert.That(position.x, Is.EqualTo(first.x + i * spacing).Within(.01f));
                Assert.That(position.y, Is.EqualTo(900));
                Assert.That(position.x - 77, Is.GreaterThanOrEqualTo(400));
                Assert.That(position.x + 77, Is.LessThanOrEqualTo(1080));
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(10)]
        public void HandFan_IsCenteredSymmetricAndKeepsCardsInsideViewport(int count)
        {
            var first = BattleUiLayout.HandPosition(count,0);
            var last = BattleUiLayout.HandPosition(count,count-1);
            Assert.That((first.x + last.x) / 2, Is.EqualTo(540).Within(.01f));
            for (int index = 0; index < count; index++)
            {
                var point = BattleUiLayout.HandPosition(count,index);
                var opposite = BattleUiLayout.HandPosition(count,count-index-1);
                Assert.That(point.y, Is.EqualTo(opposite.y).Within(.01f));
                Assert.That(BattleUiLayout.HandAngle(count,index),
                    Is.EqualTo(-BattleUiLayout.HandAngle(count,count-index-1)).Within(.01f));
                Assert.That(point.x, Is.InRange(150,930));
                if (index > 0)
                    Assert.That(point.x-BattleUiLayout.HandPosition(count,index-1).x, Is.InRange(0.01f,180.01f));
            }
            if (count < 5) Assert.That(last.x-first.x, Is.LessThan(600));
        }

        [Test]
        public void RolledEnemyMaxHp_RemainsStableAfterDamage()
        {
            var state = new BattleEnemyState(null, 0, 49);
            state.Hp = 12;
            Assert.That(state.MaxHp, Is.EqualTo(49));
        }

        [Test]
        public void NativePageAndHand_AreVariantsOfSharedPrefabs()
        {
            foreach (string name in new[] { "BattlePage", "BattleHandCard" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/InGame/UI/" + name + ".prefab");
                Assert.That(prefab, Is.Not.Null);
                Assert.That(PrefabUtility.GetPrefabAssetType(prefab), Is.EqualTo(PrefabAssetType.Variant));
            }
        }

        [Test]
        public void Catalog_HasExistingArtworkAndGuideSprites()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BattlePresentationCatalog>("Assets/Settings/InGame/BattlePresentationCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.FindArtwork("card_art_cinder_slash"), Is.Not.EqualTo(catalog.MissingArtwork));
            Assert.That(catalog.FindArtwork("card_art_ash_guard"), Is.Not.EqualTo(catalog.MissingArtwork));
            Assert.That(catalog.PlayerPortrait, Is.Not.Null);
            Assert.That(catalog.EnemyPlaceholder, Is.Not.Null);
            Assert.That(catalog.GuideDot, Is.Not.Null);
            Assert.That(catalog.GuideArrow, Is.Not.Null);
        }
    }
}
