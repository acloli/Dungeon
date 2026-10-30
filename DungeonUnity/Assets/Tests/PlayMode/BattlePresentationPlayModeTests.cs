using System;
using System.Collections;
using System.IO;
using System.Linq;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Tests.PlayMode.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dungeon.Tests.PlayMode
{
    /// <summary>
    /// 保存データを変更せず実Sceneの戦闘表示と入力を検証する
    /// </summary>
    public sealed class BattlePresentationPlayModeTests
    {
        private BattleScenePlayModeHarness _harness;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_harness != null) yield return _harness.UnloadAsync();
            _harness = null;
        }

        [UnityTest]
        public IEnumerator NativeBattle_ShowsBoundArtworkAndCompactEnemyHud()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            Assert.That(view.PresentationRoot, Is.Not.Null);
            Assert.That(view.PresentationRoot.gameObject.activeInHierarchy, Is.True);
            Assert.That(view.EnemyActors.Count, Is.GreaterThan(0));
            Assert.That(view.EnemyActors.All(actor => !actor.IsTargetable || actor.Rect.rect.width <= 160), Is.True);
            var cards = view.PresentationRoot.GetComponentsInChildren<BattleHandCard>();
            Assert.That(cards.Length, Is.EqualTo(_harness.QueryService.CreateSnapshot().Combat.HandCount));
            Assert.That(cards.All(card => card.Icon != null), Is.True);
            Assert.That(GameObject.Find("EndTurnButton").GetComponent<Button>().interactable, Is.True);
            foreach (string name in new[] { "FloorValue", "EnergyValue", "PlayerHp/Value", "Enemies" })
            {
                if (name == "Enemies") continue;
                var text = view.PresentationRoot.Find(name).GetComponent<TMPro.TMP_Text>();
                text.ForceMeshUpdate();
                Assert.That(text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(item => item.isVisible),
                    Is.True, name + "の数値が描画されていない");
            }
            Directory.CreateDirectory("Temp/BattleUiAcceptance");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/native-battle.png");
            yield return null;
        }

        private IEnumerator OpenBattle()
        {
            _harness = new BattleScenePlayModeHarness(new[]
            {
                new RuntimeMapNode(9501, "battle_ui_test", 1, InGameNodeType.Battle,
                    "Battle", string.Empty, Array.Empty<int>())
            }, Enumerable.Range(0, 128).ToArray());
            yield return _harness.LoadAsync();
            var map = GameObject.Find("MapPage") ?? GameObject.Find("MapPage(Clone)");
            var node = map.GetComponentsInChildren<BattleOptionButtonView>()
                .First(item => item.gameObject.activeInHierarchy);
            node.GetComponent<Button>().onClick.Invoke();
            for (int frame = 0; frame < 300; frame++)
            {
                var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
                if (_harness.QueryService.CreateSnapshot().CurrentPage == BattleScenePage.Battle
                    && view != null && view.EnemyActors.Count > 0 && view.PresentationRoot.gameObject.activeInHierarchy)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("戦闘画面の表示が完了しなかった");
        }
    }
}
