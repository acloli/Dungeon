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
using UnityEngine.EventSystems;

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

        [UnityTest]
        public IEnumerator AttackDrag_HighlightsTargetAndResolvesOnlyOnRelease()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            var card = FindCard(view, true);
            int cost = card.Model.Card.Cost;
            card.GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(card.Rect.localScale.x, Is.EqualTo(1).Within(.02f));
            Assert.That(card.Rect.anchoredPosition.y, Is.EqualTo(-1401).Within(8));
            yield return Capture("native-selected.png");
            var data = Pointer(view, new Vector2(540, 1401));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.beginDragHandler);
            var target = view.EnemyActors.First(actor => actor.IsTargetable);
            data.position = RectTransformUtility.WorldToScreenPoint(null, target.Rect.TransformPoint(target.Rect.rect.center));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.dragHandler);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(view.IsAiming, Is.True, "上部へドラッグしたカードが照準状態にならない");
            Assert.That(view.IsGuideVisible, Is.True, "単体カードのガイドが表示されない");
            Assert.That(view.AimedEnemyIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerEnergy, Is.EqualTo(before.PlayerEnergy));
            yield return Capture("native-aiming.png");
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.endDragHandler);
            yield return null;
            var after = _harness.QueryService.CreateSnapshot().Combat;
            Assert.That(after.PlayerEnergy, Is.EqualTo(before.PlayerEnergy - cost));
            Assert.That(after.Enemies[0].Hp, Is.LessThan(before.Enemies[0].Hp));
            Assert.That(view.IsGuideVisible, Is.False);
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.endDragHandler);
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerEnergy, Is.EqualTo(after.PlayerEnergy));
            yield return new WaitForSecondsRealtime(.35f);
            yield return Capture("native-after-play.png");
        }

        [UnityTest]
        public IEnumerator InvalidDrop_ReturnsCardAndDoesNotSpendEnergy()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            var card = FindCard(view, true);
            var data = Pointer(view, new Vector2(540, 1500));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.beginDragHandler);
            data.position = ScreenPoint(view, new Vector2(340, 600));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.dragHandler);
            Assert.That(view.AimedEnemyIndex, Is.EqualTo(-1));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.endDragHandler);
            yield return new WaitForSecondsRealtime(.3f);
            var after = _harness.QueryService.CreateSnapshot().Combat;
            Assert.That(after.PlayerEnergy, Is.EqualTo(before.PlayerEnergy));
            Assert.That(after.HandCount, Is.EqualTo(before.HandCount));
            Assert.That(after.SelectedCardIndex, Is.EqualTo(-1));
            Assert.That(view.IsGuideVisible, Is.False);
            Assert.That(card.Rect.localScale.x, Is.EqualTo(.65f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator SelfCardDrag_UsesNoEnemyGuideAndAddsBlockOnce()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            var card = FindCard(view, false);
            int cost = card.Model.Card.Cost;
            var data = Pointer(view, new Vector2(540, 1500));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.beginDragHandler);
            data.position = ScreenPoint(view, new Vector2(540, 1100));
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.dragHandler);
            Assert.That(view.IsGuideVisible, Is.False);
            ExecuteEvents.Execute(card.gameObject, data, ExecuteEvents.endDragHandler);
            yield return null;
            var after = _harness.QueryService.CreateSnapshot().Combat;
            Assert.That(after.PlayerEnergy, Is.EqualTo(before.PlayerEnergy - cost));
            Assert.That(after.PlayerBlock, Is.GreaterThan(before.PlayerBlock));
        }

        private static BattleHandCard FindCard(BattlePageView view, bool enemyTarget)
        {
            return view.PresentationRoot.GetComponentsInChildren<BattleHandCard>()
                .First(card => card.Model.Card.RequiresEnemyTarget == enemyTarget && card.Model.Icon.IsAffordable);
        }

        private static Vector2 ScreenPoint(BattlePageView view, Vector2 logical)
        {
            return RectTransformUtility.WorldToScreenPoint(null,
                view.PresentationRoot.TransformPoint(new Vector3(view.PresentationRoot.rect.xMin + logical.x,
                    view.PresentationRoot.rect.yMax - logical.y, 0)));
        }

        private static PointerEventData Pointer(BattlePageView view, Vector2 logical)
        {
            return new PointerEventData(UnityEngine.Object.FindFirstObjectByType<EventSystem>())
            {
                pointerId = 0, position = ScreenPoint(view, logical), eligibleForClick = true
            };
        }

        private static IEnumerator Capture(string filename)
        {
            Directory.CreateDirectory("Temp/BattleUiAcceptance");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/" + filename);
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
