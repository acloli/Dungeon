using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Runtime.InGame.Save.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Tests.PlayMode.Support;
using Game.MasterData.Generated;
using NUnit.Framework;
using TFramework.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dungeon.Tests.PlayMode
{
    /// <summary>
    /// 実シーンで敵行動予告と解決結果の一致を確認するクラス
    /// </summary>
    public sealed class BattleIntentPlayModeTests
    {
        private const int SceneInitializationFrameLimit = 300;
        private BattleScenePlayModeHarness _harness;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_harness == null)
            {
                yield break;
            }

            yield return _harness.UnloadAsync();
            _harness = null;
        }

        [UnityTest]
        public IEnumerator EnemyIntentBeforeTurn_MatchesDamageAndNextTurnRemainsPlanned()
        {
            _harness = new BattleScenePlayModeHarness(
                new[] { CreateNode(9501, InGameNodeType.Battle) },
                Enumerable.Range(0, 64).ToArray());
            yield return _harness.LoadAsync();

            int waitedFrames = 0;
            while (_harness.SavedRun == null && waitedFrames++ < SceneInitializationFrameLimit)
            {
                yield return null;
            }

            Assert.That(_harness.SavedRun, Is.Not.Null);
            BattleSceneView host = FindSceneComponent<BattleSceneView>();
            var diagnostics = typeof(BattleSceneView).GetField("_showDiagnosticHud",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            diagnostics.SetValue(host, true);
            ClickFirstAvailableMapNode();
            yield return WaitForDisplayedIntent();

            BattleSceneSnapshot openingSnapshot = _harness.QueryService.CreateSnapshot();
            Assert.That(openingSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(openingSnapshot.Combat.Enemies, Is.Not.Empty);
            AssertVisibleIntent(openingSnapshot.Combat.EnemyIntent);
            int expectedFirstTurnDamage = CalculateExpectedHpLoss(openingSnapshot.Combat);
            int hpBeforeFirstTurn = openingSnapshot.Combat.PlayerHp;

            ClickEndTurn();
            yield return WaitForDisplayedIntent();

            BattleSceneSnapshot nextTurnSnapshot = _harness.QueryService.CreateSnapshot();
            Assert.That(nextTurnSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(nextTurnSnapshot.Combat.PlayerHp, Is.EqualTo(hpBeforeFirstTurn - expectedFirstTurnDamage));
            Assert.That(nextTurnSnapshot.Combat.Enemies.Where(enemy => !enemy.IsDefeated).All(enemy => enemy.Intent != null), Is.True);
            AssertVisibleIntent(nextTurnSnapshot.Combat.EnemyIntent);

            int expectedSecondTurnDamage = CalculateExpectedHpLoss(nextTurnSnapshot.Combat);
            int hpBeforeSecondTurn = nextTurnSnapshot.Combat.PlayerHp;
            ClickEndTurn();
            yield return WaitForDisplayedIntent();

            BattleSceneSnapshot followingTurnSnapshot = _harness.QueryService.CreateSnapshot();
            Assert.That(followingTurnSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(
                followingTurnSnapshot.Combat.PlayerHp,
                Is.EqualTo(hpBeforeSecondTurn - expectedSecondTurnDamage));
            Assert.That(
                followingTurnSnapshot.Combat.Enemies.Where(enemy => !enemy.IsDefeated).All(enemy => enemy.Intent != null),
                Is.True);
            AssertVisibleIntent(followingTurnSnapshot.Combat.EnemyIntent);
        }

        [UnityTest]
        public IEnumerator BattleVictory_ContinueStartsBattleWithFreshEnemyPlans()
        {
            _harness = new BattleScenePlayModeHarness(
                new[]
                {
                    CreateNode(9501, InGameNodeType.Battle, 1, 1),
                    CreateNode(9502, InGameNodeType.Battle, 2)
                },
                Enumerable.Range(0, 256).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();

            RunSaveData durableCheckpoint = _harness.SavedRun;
            durableCheckpoint.PlayerMaxHp = 5000;
            durableCheckpoint.PlayerHp = 5000;
            _harness.FlowService.InitializeFromSave(durableCheckpoint);
            _harness.Presenter.OnMapNodeClicked(0);
            yield return WaitForOpenWindow<BattlePage>();
            RuntimeEnemy firstEnemy = _harness.QueryService.CreateSnapshot().Combat.CurrentEnemy;

            int battleTurns = 0;
            while (_harness.QueryService.CreateSnapshot().CurrentPage == BattleScenePage.Battle
                   && battleTurns++ < 150)
            {
                PlayAffordableAttackCards();
                if (_harness.QueryService.CreateSnapshot().CurrentPage == BattleScenePage.Battle)
                {
                    _harness.FlowService.EndTurn();
                }
            }

            BattleSceneSnapshot rewardSnapshot = _harness.QueryService.CreateSnapshot();
            Assert.That(battleTurns, Is.LessThan(150), "実シーンの敵を所定ターン内に倒せなかった。");
            Assert.That(rewardSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Reward));
            Assert.That(rewardSnapshot.Combat.Enemies.All(enemy => enemy.Intent == null), Is.True);

            yield return VerifyRewardRoundTrip(rewardSnapshot);
            BattleSceneSnapshot nextBattleSnapshot = _harness.QueryService.CreateSnapshot();
            int randomCounterAfterNextBattlePreparation = _harness.RandomCounter;
            BattleSceneSnapshot repeatedNextBattleSnapshot = _harness.QueryService.CreateSnapshot();

            Assert.That(nextBattleSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(nextBattleSnapshot.Combat.CurrentEnemy, Is.Not.SameAs(firstEnemy));
            Assert.That(
                nextBattleSnapshot.Combat.Enemies.Where(enemy => !enemy.IsDefeated).All(enemy => enemy.Intent != null),
                Is.True);
            Assert.That(
                repeatedNextBattleSnapshot.Combat.Enemies.Select(enemy => enemy.Intent?.ActionOrder),
                Is.EqualTo(nextBattleSnapshot.Combat.Enemies.Select(enemy => enemy.Intent?.ActionOrder)));
            Assert.That(_harness.RandomCounter, Is.EqualTo(randomCounterAfterNextBattlePreparation));
        }

        private IEnumerator VerifyRewardRoundTrip(BattleSceneSnapshot victory)
        {
            _harness.Presenter.OnHandCardSelectionCanceled();
            yield return WaitForVisibleRewardRows(victory.Reward);
            yield return WaitForOpenWindow<RewardDialog>();
            var reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
            var board = UnityEngine.Object.FindFirstObjectByType<BattlePage>();
            var content = board.GetComponent<BattleViewportFitter>().Content;
            Assert.That(board.CanvasGroup.blocksRaycasts, Is.False);
            Assert.That(board.CanvasGroup.alpha, Is.EqualTo(1));
            Assert.That(content.localScale.x, Is.GreaterThan(.1f));
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.transform.parent.name, Is.EqualTo("System"));
            Assert.That(hud.isActiveAndEnabled, Is.True);
            Assert.That(content.Find("PlayerPortrait").gameObject.activeInHierarchy, Is.True);
            Assert.That(content.Find("Hand").gameObject.activeInHierarchy, Is.False);
            Assert.That(content.Find("EndTurnButton").gameObject.activeInHierarchy, Is.False);
            Assert.That(reward.GetComponent<Image>().color.a, Is.EqualTo(.64f).Within(.001f));
            Assert.That(RaycastAt((RectTransform)content.Find("MapButton")).gameObject, Is.EqualTo(reward.gameObject));
            Assert.That(victory.Reward.CanPickCard, Is.True);
            Assert.That(victory.Reward.CanClaimGold, Is.True);

            System.IO.Directory.CreateDirectory("Temp/BattleUiAcceptance");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/native-reward.png");
            yield return null;

            Tap(reward.GetComponentsInChildren<Button>().Single(button => button.name == "ContinueButton"));
            yield return WaitForOpenWindow<MapPage>();
            var map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
            var back = map.transform.Find("ReturnToBattleButton").GetComponent<Button>();
            Assert.That(back.GetComponentInChildren<TFTextUGUI>().LocalizationKey, Is.EqualTo("battle.reward.return"));
            Assert.That(map.GetComponentsInChildren<BattleOptionButtonView>()
                .Any(node => node.GetComponent<Button>().interactable), Is.True);
            int randomBeforeReturn = _harness.RandomCounter;
            Tap(back);
            yield return WaitForVisibleRewardRows(victory.Reward);
            yield return WaitForOpenWindow<RewardDialog>();
            reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
            Assert.That(_harness.RandomCounter, Is.EqualTo(randomBeforeReturn));
            Assert.That(_harness.QueryService.CreateSnapshot().Reward.RewardChoices, Is.EqualTo(victory.Reward.RewardChoices));

            Tap(RewardRow(reward, "ItemIcon_Money_Bill"));
            yield return WaitForOpenWindow<RewardDialog>();
            reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
            int claimedGold = victory.Map.Gold + victory.Reward.BattleGoldReward;
            Assert.That(_harness.QueryService.CreateSnapshot().Map.Gold, Is.EqualTo(claimedGold));
            Assert.That(hud.GetComponent<BattleViewportFitter>().Content.Find("Wallet/GoldText")
                .GetComponent<TFTextUGUI>().text, Is.EqualTo(claimedGold.ToString()));
            Assert.That(reward.GetComponentsInChildren<BattleOptionButtonView>()
                .Any(row => HasRewardActionIcon(row, "ItemIcon_Money_Bill")), Is.False);

            Tap(RewardRow(reward, "ItemIcon_Card_Hologram"));
            yield return WaitForOpenWindow<CardPickDialog>();
            var cardPick = UnityEngine.Object.FindFirstObjectByType<CardPickDialog>();
            Tap(CardPickButton(cardPick, "BackButton"));
            yield return WaitForOpenWindow<RewardDialog>();
            reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
            Assert.That(_harness.QueryService.CreateSnapshot().Reward.CanPickCard, Is.True);
            Tap(RewardRow(reward, "ItemIcon_Card_Hologram"));
            yield return WaitForOpenWindow<CardPickDialog>();
            cardPick = UnityEngine.Object.FindFirstObjectByType<CardPickDialog>();
            var choices = cardPick.GetComponentsInChildren<CardIconView>();
            Assert.That(choices, Has.Length.EqualTo(victory.Reward.RewardChoices.Count));
            int chosenCardId = victory.Reward.RewardChoices[0].Card.Id;
            int savedCopiesBefore = _harness.SavedRun.DeckCardIds.Count(id => id == chosenCardId);
            var confirm = CardPickButton(cardPick, "ConfirmButton");
            var reselect = CardPickButton(cardPick, "ReselectButton");
            var detailInputs = confirm.GetComponentInParent<CanvasGroup>();
            var confirmRect = (RectTransform)confirm.transform;
            var reselectRect = (RectTransform)reselect.transform;
            Assert.That(confirmRect.rect.size, Is.EqualTo(reselectRect.rect.size));
            foreach (RectTransform button in new[] { confirmRect, reselectRect })
            {
                var label = (RectTransform)button.Find("Label");
                Assert.That(Vector3.Distance(label.TransformPoint(label.rect.center),
                    button.TransformPoint(button.rect.center)), Is.LessThan(.01f));
            }

            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/native-reward-card-choices.png");
            yield return null;
            for (int i = 0; i < choices.Length; i++)
            {
                var rect = (RectTransform)choices[i].transform;
                Vector3 home = rect.position;
                Vector3 originalScale = rect.localScale;
                Sprite art = rect.Find("CardFace/Artwork").GetComponent<Image>().sprite;
                Assert.That(art, Is.Not.Null);
                Assert.That(art.name, Is.Not.EqualTo("Icon_Dot3_"));

                Tap(choices[i].GetComponentInChildren<Button>());
                Assert.That(_harness.QueryService.CreateSnapshot().Reward.CanPickCard, Is.True);
                Assert.That(_harness.SavedRun.DeckCardIds.Count(id => id == chosenCardId), Is.EqualTo(savedCopiesBefore));
                Assert.That(detailInputs.interactable, Is.False);
                Assert.That(rect.parent.name, Is.EqualTo("CardFlight"));
                Assert.That(Vector3.Distance(rect.position, home), Is.LessThan(.01f));
                yield return new WaitForSecondsRealtime(.45f);
                Assert.That(detailInputs.interactable, Is.True);
                Assert.That(rect.localScale.x, Is.EqualTo(originalScale.x * 2f).Within(.001f));
                Assert.That(rect.position.x, Is.EqualTo(rect.parent.position.x).Within(.01f));

                RuntimeCard selectedCard = victory.Reward.RewardChoices[i].Card;
                int expectedTerms = selectedCard.Effects
                    .Where(effect => effect.EffectType == EffectType.ApplyStatus &&
                        (effect.StatusType == StatusType.Weak || effect.StatusType == StatusType.Vulnerable))
                    .Select(effect => effect.StatusType).Distinct().Count() + (selectedCard.ExhaustsOnPlay ? 1 : 0);
                Assert.That(cardPick.GetComponentsInChildren<KeywordTooltip>(), Has.Length.EqualTo(expectedTerms));
                if (expectedTerms > 0)
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/native-reward-card-detail.png");
                    yield return null;
                }

                Tap(reselect);
                yield return new WaitForSecondsRealtime(.375f);
                Assert.That(Vector3.Distance(rect.position, home), Is.LessThan(.01f));
                Assert.That(rect.localScale, Is.EqualTo(originalScale));
            }
            Assert.That(_harness.QueryService.CreateSnapshot().Reward.CanPickCard, Is.True);
            Tap(choices[0].GetComponentInChildren<Button>());
            yield return new WaitForSecondsRealtime(.45f);
            Tap(confirm);
            yield return WaitForOpenWindow<RewardDialog>();
            reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
            Assert.That(_harness.QueryService.CreateSnapshot().Reward.CardRewardPicked, Is.True);
            Assert.That(reward.GetComponentsInChildren<BattleOptionButtonView>()
                .Any(row => HasRewardActionIcon(row, "ItemIcon_Card_Hologram")), Is.False);
            Tap(reward.GetComponentsInChildren<Button>().Single(button => button.name == "ContinueButton"));
            yield return WaitForOpenWindow<MapPage>();
            map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
            map.GetComponentsInChildren<BattleOptionButtonView>().Select(node => node.GetComponent<Button>())
                .Single(button => button.interactable).onClick.Invoke();
            Assert.That(_harness.QueryService.CreateSnapshot().Reward.HasPendingRewards, Is.False);
            Assert.That(_harness.SavedRun.DeckCardIds.Count(id => id == chosenCardId), Is.EqualTo(savedCopiesBefore + 1));
        }

        private static IEnumerator WaitForVisibleRewardRows(BattleRewardSnapshot snapshot)
        {
            int expectedCount = (snapshot.CanClaimGold ? 1 : 0) + (snapshot.CanPickCard ? 1 : 0)
                + (snapshot.CanClaimPotion ? 1 : 0) + (snapshot.CanClaimRelic ? 1 : 0);
            for (int frame = 0; frame < SceneInitializationFrameLimit; frame++)
            {
                var dialog = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
                if (dialog != null && dialog.CanvasGroup.alpha > 0)
                {
                    var rows = dialog.GetComponentsInChildren<BattleOptionButtonView>();
                    Assert.That(rows, Has.Length.EqualTo(expectedCount), "報酬の表示開始時に一覧が揃っていない");
                    Assert.That(rows.All(row => ((RectTransform)row.transform).rect.height > 0), Is.True);
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("報酬の表示が開始されなかった");
        }

        private static IEnumerator WaitForOpenWindow<T>() where T : MonoBehaviour
        {
            for (int frame = 0; frame < SceneInitializationFrameLimit; frame++)
            {
                var view = UnityEngine.Object.FindFirstObjectByType<T>();
                if (view != null && view.GetComponent<CanvasGroup>().interactable)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail(typeof(T).Name + "の表示が完了しなかった");
        }

        private static Button RewardRow(RewardDialog dialog, string spriteName) => dialog
            .GetComponentsInChildren<BattleOptionButtonView>()
            .Single(row => HasRewardActionIcon(row, spriteName))
            .GetComponent<Button>();

        private static bool HasRewardActionIcon(BattleOptionButtonView row, string spriteName)
        {
            Transform icon = row.transform.Find("Icon");
            return icon.gameObject.activeSelf && icon.GetComponent<Image>().sprite is Sprite sprite && sprite.name == spriteName;
        }

        private static Button CardPickButton(CardPickDialog dialog, string name) =>
            dialog.GetComponentsInChildren<Button>().Single(button => button.name == name);

        private static void Tap(Button button)
        {
            RaycastResult hit = RaycastAt((RectTransform)button.transform);
            Assert.That(hit.gameObject?.GetComponentInParent<Button>(), Is.SameAs(button),
                button.name + "への入力が " + (hit.gameObject != null ? hit.gameObject.name : "なし") + " に当たった");
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }

        private static RaycastResult RaycastAt(RectTransform rect)
        {
            var rootCanvas = rect.GetComponentInParent<Canvas>()?.rootCanvas;
            var camera = rootCanvas?.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas?.worldCamera;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.FirstOrDefault();
        }

        [UnityTest]
        public IEnumerator BattleDefeat_EntersResultAndDoesNotResolveAnotherEnemyPlan()
        {
            _harness = new BattleScenePlayModeHarness(
                new[] { CreateNode(9501, InGameNodeType.Battle) },
                Enumerable.Range(0, 256).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();

            RunSaveData fragileCheckpoint = _harness.SavedRun;
            fragileCheckpoint.PlayerHp = 1;
            _harness.FlowService.InitializeFromSave(fragileCheckpoint);
            _harness.FlowService.SelectMapNode(0);

            int enemyTurns = 0;
            while (_harness.QueryService.CreateSnapshot().CurrentPage == BattleScenePage.Battle
                   && enemyTurns++ < 100)
            {
                _harness.FlowService.EndTurn();
            }

            BattleSceneSnapshot resultSnapshot = _harness.QueryService.CreateSnapshot();
            int randomCounterAfterDefeat = _harness.RandomCounter;
            Assert.That(enemyTurns, Is.LessThan(100), "実シーンでプレイヤーが敗北しなかった。");
            Assert.That(resultSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Result));
            Assert.That(resultSnapshot.Combat.Enemies.All(enemy => enemy.Intent == null), Is.True);

            _harness.FlowService.EndTurn();
            BattleSceneSnapshot afterRejectedTurnSnapshot = _harness.QueryService.CreateSnapshot();

            Assert.That(afterRejectedTurnSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.Result));
            Assert.That(_harness.RandomCounter, Is.EqualTo(randomCounterAfterDefeat));
        }

        private IEnumerator WaitForInitialSave()
        {
            int waitedFrames = 0;
            while (_harness.SavedRun == null && waitedFrames++ < SceneInitializationFrameLimit)
            {
                yield return null;
            }

            Assert.That(_harness.SavedRun, Is.Not.Null);
        }

        private void PlayAffordableAttackCards()
        {
            for (int cardCountGuard = 0; cardCountGuard < 12; cardCountGuard++)
            {
                BattleSceneSnapshot snapshot = _harness.QueryService.CreateSnapshot();
                if (snapshot.CurrentPage != BattleScenePage.Battle)
                {
                    return;
                }

                int selectedCardIndex = -1;
                for (int handIndex = snapshot.Combat.HandCards.Count - 1; handIndex >= 0; handIndex--)
                {
                    RuntimeCard card = snapshot.Combat.HandCards[handIndex].Card;
                    if (card.Cost <= snapshot.Combat.PlayerEnergy
                        && card.Effects.Any(effect => effect.EffectType == EffectType.DealDamage && effect.Value > 0))
                    {
                        selectedCardIndex = handIndex;
                        break;
                    }
                }

                if (selectedCardIndex < 0)
                {
                    return;
                }

                _harness.FlowService.SelectHandCard(selectedCardIndex);
                _harness.FlowService.TryPlaySelectedCard();
            }
        }

        private IEnumerator WaitForDisplayedIntent()
        {
            int waitedFrames = 0;
            while (waitedFrames++ < SceneInitializationFrameLimit)
            {
                BattleSceneSnapshot snapshot = _harness.QueryService.CreateSnapshot();
                BattleIntentViewModel intent = snapshot.Combat.EnemyIntent;
                string displayedIntent = GetDisplayedIntentText();
                string displayedPlayerSummary = GetDisplayedPlayerSummaryText();
                if (snapshot.CurrentPage == BattleScenePage.Battle
                    && !(FindSceneComponent<BattlePageView>()?.IsHandTransitioning ?? false)
                    && intent != null
                    && !string.IsNullOrEmpty(displayedIntent)
                    && displayedIntent.Contains(intent.IntentName)
                    && (intent.Damage <= 0 || displayedIntent.Contains(intent.Damage.ToString()))
                    && displayedPlayerSummary.Contains($"Player HP {snapshot.Combat.PlayerHp}/{snapshot.Combat.PlayerMaxHp}"))
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("BattleSceneのIntent表示が最新Snapshotへ更新されなかった。");
        }

        private static void ClickFirstAvailableMapNode()
        {
            GameObject mapPage = GameObject.Find("MapPage") ?? GameObject.Find("MapPage(Clone)");
            Assert.That(mapPage, Is.Not.Null, "MapPageが表示されていない。");
            BattleOptionButtonView nodeButtonView = mapPage
                .GetComponentsInChildren<BattleOptionButtonView>(true)
                .FirstOrDefault(view => view.gameObject.activeInHierarchy);
            Assert.That(nodeButtonView, Is.Not.Null, "利用可能なマップノードボタンがない。");

            Button button = nodeButtonView.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
        }

        private static void ClickEndTurn()
        {
            GameObject buttonObject = GameObject.Find("EndTurnButton");
            Assert.That(buttonObject, Is.Not.Null, "EndTurnButtonが表示されていない。");
            Button button = buttonObject.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
        }

        private static TComponent FindSceneComponent<TComponent>() where TComponent : Component
        {
            return UnityEngine.Object.FindObjectsByType<TComponent>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None)
                .FirstOrDefault(component => component.gameObject.activeInHierarchy);
        }

        private static string GetDisplayedIntentText()
        {
            return GetDisplayedBattlePageText("_intentText");
        }

        private static string GetDisplayedPlayerSummaryText()
        {
            return GetDisplayedBattlePageText("_playerSummaryText");
        }

        private static string GetDisplayedBattlePageText(string fieldName)
        {
            BattlePageView view = FindSceneComponent<BattlePageView>();
            if (view == null)
            {
                return string.Empty;
            }

            System.Reflection.FieldInfo field = typeof(BattlePageView).GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            object component = field?.GetValue(view);
            System.Reflection.PropertyInfo textProperty = component?.GetType().GetProperty("text");
            return textProperty?.GetValue(component) as string ?? string.Empty;
        }

        private static void AssertVisibleIntent(BattleIntentViewModel intent)
        {
            Assert.That(intent, Is.Not.Null);
            string displayedIntent = GetDisplayedIntentText();
            Assert.That(displayedIntent, Does.Contain(intent.IntentName));
            if (intent.Damage > 0)
            {
                Assert.That(displayedIntent, Does.Contain(intent.Damage.ToString()));
                Assert.That(displayedIntent, Does.Contain(Math.Max(1, intent.HitCount).ToString()));
            }
        }

        private static int CalculateExpectedHpLoss(BattleCombatSnapshot combat)
        {
            int playerBlock = combat.PlayerBlock;
            int totalHpLoss = 0;
            IEnumerable<BattleEnemyViewModel> orderedEnemies = combat.Enemies
                .Where(enemy => !enemy.IsDefeated)
                .OrderBy(enemy => enemy.SlotIndex);
            foreach (BattleEnemyViewModel enemy in orderedEnemies)
            {
                BattleIntentViewModel intent = enemy.Intent;
                Assert.That(intent, Is.Not.Null);
                int hitCount = Math.Max(1, intent.HitCount);
                for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
                {
                    int damage = Math.Max(0, intent.Damage);
                    totalHpLoss += Math.Max(0, damage - playerBlock);
                    playerBlock = Math.Max(0, playerBlock - damage);
                }
            }

            return totalHpLoss;
        }

        private static RuntimeMapNode CreateNode(
            int id,
            InGameNodeType nodeType,
            int floor = 1,
            int nextNodeIndex = -1)
        {
            return new RuntimeMapNode(
                id,
                $"node_{id}",
                floor,
                nodeType,
                $"Node {id}",
                string.Empty,
                nextNodeIndex >= 0 ? new[] { nextNodeIndex } : Array.Empty<int>());
        }
    }
}
