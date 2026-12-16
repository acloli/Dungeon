using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Tests.PlayMode.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TFramework.Localization;
using VContainer;
using VContainer.Unity;

namespace Dungeon.Tests.PlayMode
{
    /// <summary>
    /// 保存データを変更せず実Sceneの戦闘表示と入力を検証する
    /// </summary>
    public sealed class BattlePresentationPlayModeTests
    {
        private BattleScenePlayModeHarness _harness;

        [Inject] private ILocalizationService _localization;
        private LanguageCode? _originalLanguage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_originalLanguage.HasValue)
            {
                yield return _localization.LoadLanguageAsync(_originalLanguage.Value, CancellationToken.None).ToCoroutine();
                _originalLanguage = null;
            }
            if (_harness != null) yield return _harness.UnloadAsync();
            _harness = null;
        }

        [UnityTest]
        public IEnumerator RunHeader_DenseRouteKeepsPawClearOfBoss()
        {
            yield return OpenBattle();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            UnityEngine.Object.FindFirstObjectByType<BattleSceneView>()
                .RenderRunHud(new BattleRunHudSnapshot(9, 10, 64, 80, 99, 12), 0);
            yield return null;
            var route = hud.GetComponentInChildren<RunRouteGraphic>();
            var paw = (RectTransform)route.transform.Find("Current");
            var boss = (RectTransform)route.transform.Find("Boss");
            Assert.That(route.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(0));
            Assert.That(paw.localPosition.x + paw.rect.width / 2, Is.LessThan(boss.localPosition.x - boss.rect.width / 2));
            yield return Capture("native-header-ten.png");
        }

        [UnityTest]
        public IEnumerator RunHeader_DeckShowsPermanentCardsAndTogglesWithoutChangingHand()
        {
            yield return OpenBattle();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var header = hud.GetComponent<BattleViewportFitter>().Content;
            var deck = header.Find("DeckButton").GetComponent<Button>();
            var before = _harness.FlowService.GetDeckCards().ToArray();
            var hand = _harness.QueryService.CreateSnapshot().Combat.HandCount;
            deck.onClick.Invoke();
            for (int i = 0; i < 300; i++)
            {
                var opening = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
                if (opening != null && opening.CanvasGroup.alpha > 0)
                {
                    Assert.That(deck.transform.Find("Selected").gameObject.activeSelf, Is.True);
                    break;
                }
                yield return null;
            }
            yield return WaitForPileDialog();
            var dialog = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
            var root = dialog.GetComponent<BattleViewportFitter>().Content;
            Assert.That(root.Find("TitleText").gameObject.activeSelf, Is.False);
            Assert.That(root.Find("CloseButton").gameObject.activeSelf, Is.False);
            Assert.That(deck.transform.Find("Selected").gameObject.activeSelf, Is.True);
            var scroll = dialog.GetComponentInChildren<ScrollRect>();
            Assert.That(scroll.content.GetComponentsInChildren<CardIconView>().Length, Is.EqualTo(before.Length));
            yield return Capture("native-deck.png");
            AssertHeaderHit(deck);
            var fade = root.Find("BottomFade").GetComponent<PileEdgeFade>();
            Assert.That(fade.canvasRenderer.GetAlpha(), Is.GreaterThan(.9f));
            scroll.verticalNormalizedPosition = .25f;
            yield return null;
            scroll.content.GetComponentsInChildren<CardIconView>()[4].GetComponent<Button>().onClick.Invoke();
            yield return null;
            var detail = root.Find("DetailShade/DetailCard");
            Assert.That(detail.gameObject.activeInHierarchy, Is.True);
            yield return Capture("native-deck-detail.png");
            detail.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(detail.gameObject.activeInHierarchy, Is.False);
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(.25f).Within(.01f));

            var route = header.Find("Floor").GetComponent<Button>();
            AssertHeaderHit(route);
            route.onClick.Invoke();
            for (int i = 0; i < 300; i++)
            {
                var preview = UnityEngine.Object.FindFirstObjectByType<MapPage>();
                if (preview != null && preview.CanvasGroup.interactable && deck.interactable) break;
                yield return null;
            }
            Assert.That(UnityEngine.Object.FindFirstObjectByType<MapPage>(), Is.Not.Null);
            yield return null;
            AssertHeaderHit(deck);
            deck.onClick.Invoke();
            yield return WaitForPileDialog();
            dialog = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
            scroll = dialog.GetComponentInChildren<ScrollRect>();
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(.25f).Within(.01f));
            scroll.verticalNormalizedPosition = 0;
            yield return null;
            yield return null;
            Assert.That(dialog.GetComponentInChildren<PileEdgeFade>().canvasRenderer.GetAlpha(), Is.LessThan(.01f));
            deck.onClick.Invoke();
            for (int i = 0; i < 300 && dialog != null && dialog.gameObject.activeInHierarchy; i++) yield return null;
            Assert.That(dialog == null || !dialog.gameObject.activeInHierarchy, Is.True);
            CollectionAssert.AreEqual(before, _harness.FlowService.GetDeckCards());
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.HandCount, Is.EqualTo(hand));
        }

        private static void AssertHeaderHit(Button button)
        {
            var rect = (RectTransform)button.transform;
            var system = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            var results = new System.Collections.Generic.List<RaycastResult>();
            system.RaycastAll(new PointerEventData(system)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            }, results);
            Assert.That(results, Is.Not.Empty);
            Assert.That(results[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), results[0].gameObject.name);
            Assert.That(button.IsInteractable(), Is.True);
        }

        [UnityTest]
        public IEnumerator PileButtons_OpenTheirOwnCardsAndCloseBackToBattle()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            foreach (var (button, pile) in new[]
            {
                ("DrawPilePanel", BattlePileType.Draw), ("DiscardPilePanel", BattlePileType.Discard),
                ("ExhaustPilePanel", BattlePileType.Exhaust)
            })
            {
                view.PresentationRoot.GetComponentsInChildren<Button>().Single(item => item.name == button).onClick.Invoke();
                yield return WaitForPileDialog();
                var dialog = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
                var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
                Assert.That(hud.transform.parent.name, Is.EqualTo("Popup"));
                var snapshot = _harness.QueryService.CreateSnapshot().PileInspect;
                Assert.That(snapshot.PileType, Is.EqualTo(pile));
                var scroll = dialog.GetComponentInChildren<ScrollRect>();
                Assert.That(scroll.content.GetComponentsInChildren<CardIconView>().Length, Is.EqualTo(snapshot.Cards.Count));
                Assert.That(scroll.verticalScrollbar.gameObject.activeSelf, Is.False);
                if (pile == BattlePileType.Draw) yield return Capture("native-pile-inspect.png");
                dialog.GetComponent<BattleViewportFitter>().Content.Find("CloseButton").GetComponent<Button>().onClick.Invoke();
                for (int frame = 0; frame < 300 && _harness.QueryService.CreateSnapshot().PileInspect.IsOpen; frame++)
                    yield return null;
                Assert.That(_harness.QueryService.CreateSnapshot().PileInspect.IsOpen, Is.False);
                Assert.That(hud.transform.parent.name, Is.EqualTo("System"));
            }
        }

        [UnityTest]
        public IEnumerator LongPile_ScrollbarReachesLastRowAndSelectionKeepsPosition()
        {
            yield return OpenBattle();
            var deck = _harness.FlowService.GetDeckCards().ToArray();
            var cards = Enumerable.Range(0, 18).Select(i => deck[i % deck.Length]).ToArray();
            var snapshot = new BattlePileInspectSnapshot(BattlePileType.Draw, cards, true);
            var showing = _harness.UiCoordinator.ShowPileInspectAsync(snapshot, CancellationToken.None);
            yield return WaitForPileDialog();
            var dialog = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
            var scroll = dialog.GetComponentInChildren<ScrollRect>();
            var icons = scroll.content.GetComponentsInChildren<CardIconView>();
            Assert.That(icons.Length, Is.EqualTo(cards.Length));
            Assert.That(scroll.content.GetComponent<GridLayoutGroup>().constraintCount, Is.EqualTo(3));
            Assert.That(scroll.verticalScrollbar.gameObject.activeInHierarchy, Is.True);
            Assert.That(scroll.verticalScrollbar.size, Is.InRange(.01f, .99f));
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1f).Within(.01f));
            yield return Capture("native-pile-inspect-overflow.png");

            scroll.verticalScrollbar.value = 0f;
            yield return null;
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(.01f));
            var last = icons.Last();
            var cardBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, last.transform);
            Assert.That(cardBounds.min.y, Is.GreaterThanOrEqualTo(scroll.viewport.rect.yMin - 1f));
            last.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(last != null && last.transform.Find("SelectionHighlight").gameObject.activeSelf, Is.True);
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(.01f));
            dialog.GetComponent<BattleViewportFitter>().Content.Find("CloseButton").GetComponent<Button>().onClick.Invoke();
            yield return showing.ToCoroutine();
        }

        private static IEnumerator WaitForPileDialog()
        {
            for (int frame = 0; frame < 300; frame++)
            {
                var dialog = UnityEngine.Object.FindFirstObjectByType<PileInspectDialog>();
                if (dialog != null && dialog.CanvasGroup.interactable)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("札の確認画面が開かなかった");
        }

        [UnityTest]
        public IEnumerator RunResult_ReviewsFinalInventoryAndReturnsThroughHome()
        {
            _harness = new BattleScenePlayModeHarness();
            yield return _harness.LoadAsync();
            RuntimeCard[] deck = _harness.FlowService.GetDeckCards().ToArray();
            var relic = new MultiIconViewModel(MultiIconKind.Relic, "こだまの鈴", "冒険で使ったレリック",
                "relic_art_echo_bell", Game.MasterData.Generated.CardRarity.Common);
            var snapshot = new BattleResultSnapshot(true, 28, 80, 146, 8, 4, 1, 1, deck, new[] { relic });
            UniTask result = _harness.UiCoordinator.ShowResultAsync(snapshot, CancellationToken.None);
            ResultDialog dialog = null;
            for (int frame = 0; frame < 300; frame++)
            {
                dialog = UnityEngine.Object.FindFirstObjectByType<ResultDialog>();
                if (dialog != null && dialog.CanvasGroup.interactable) break;
                yield return null;
            }
            Assert.That(dialog, Is.Not.Null);
            Assert.That(dialog.CanvasGroup.interactable, Is.True);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.Null);
            Transform content = dialog.GetComponent<BattleViewportFitter>().Content;
            Transform summary = content.Find("Summary");
            var home = summary.Find("ResultBackButton").GetComponent<Button>();
            Assert.That(home.GetComponentInChildren<TMPro.TMP_Text>().color, Is.EqualTo(Color.white));
            Assert.That(summary.Find("Floor").GetComponent<TMPro.TMP_Text>().text, Does.StartWith("8"));
            Assert.That(summary.Find("NormalWins").GetComponent<TMPro.TMP_Text>().text, Does.StartWith("4"));
            Assert.That(summary.Find("Gold").GetComponent<TMPro.TMP_Text>().text, Is.EqualTo("146"));
            yield return new WaitForSecondsRealtime(home.colors.fadeDuration + .05f);
            yield return Capture("native-run-result.png");

            summary.Find("InventoryButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(summary.gameObject.activeSelf, Is.False);
            Transform inventory = content.Find("Inventory");
            Assert.That(inventory.gameObject.activeSelf, Is.True);
            var scroll = inventory.GetComponentInChildren<ScrollRect>();
            Assert.That(scroll.content.Find("Cards/Items").GetComponentsInChildren<MultiIconView>(), Has.Length.EqualTo(deck.Length));
            var relicRows = scroll.content.Find("Relics/Items").GetComponentsInChildren<MultiIconView>();
            Assert.That(relicRows, Has.Length.EqualTo(1));
            Assert.That(relicRows[0].GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo(relic.DisplayName));
            var inventoryGroup = inventory.GetComponent<CanvasGroup>();
            Assert.That(inventoryGroup.interactable, Is.False);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(inventoryGroup.interactable, Is.True);
            Assert.That(inventoryGroup.alpha, Is.EqualTo(1));
            yield return Capture("native-run-inventory.png");

            inventory.Find("ReturnToResultButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(summary.gameObject.activeSelf, Is.True);
            Assert.That(result.Status, Is.EqualTo(UniTaskStatus.Pending));
            home.onClick.Invoke();
            yield return result.ToCoroutine();
        }

        [UnityTest]
        public IEnumerator TreasureNodes_LeaveThenOpenAndReturnToMap()
        {
            _harness = new BattleScenePlayModeHarness(new[]
            {
                new RuntimeMapNode(9511, "leave", 1, InGameNodeType.Treasure, "宝箱", string.Empty, new[] { 1 }),
                new RuntimeMapNode(9512, "open", 2, InGameNodeType.Treasure, "宝箱", string.Empty, new[] { 2 }),
                new RuntimeMapNode(9513, "next", 3, InGameNodeType.Battle, "戦闘", string.Empty, Array.Empty<int>())
            });
            using (LifetimeScope.Enqueue(builder => builder.RegisterBuildCallback(scope => scope.Inject(this))))
                yield return _harness.LoadAsync();
            _originalLanguage = _localization.CurrentLanguage;
            yield return _localization.LoadLanguageAsync(LanguageCode.Japanese, CancellationToken.None).ToCoroutine();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var gold = _harness.QueryService.CreateSnapshot().RunHud.Gold;
            foreach (string action in new[] { "LeaveButton", "OpenButton" })
            {
                var map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
                map.GetComponentsInChildren<MapNodeMarker>().Single(n => n.GetComponent<Button>().interactable)
                    .GetComponent<Button>().onClick.Invoke();
                TreasureDialog dialog = null;
                for (int i = 0; i < 400; i++)
                {
                    dialog = UnityEngine.Object.FindFirstObjectByType<TreasureDialog>();
                    if (dialog != null && dialog.CanvasGroup.interactable) break;
                    yield return null;
                }
                Assert.That(dialog, Is.Not.Null);
                Assert.That(dialog.CanvasGroup.interactable, Is.True);
                Assert.That(_harness.QueryService.CreateSnapshot().CurrentPage, Is.EqualTo(BattleScenePage.Treasure));
                var buttons = dialog.GetComponentsInChildren<Button>();
                Assert.That(buttons, Has.Length.EqualTo(2));
                Assert.That(buttons.Single(b => b.name == "LeaveButton").GetComponentInChildren<TMPro.TMP_Text>().text,
                    Is.EqualTo("開けずに立ち去る"));
                yield return new WaitForSecondsRealtime(.2f);
                yield return Capture("native-treasure.png");
                buttons.Single(b => b.name == action).onClick.Invoke();
                if (action == "OpenButton")
                {
                    RewardDialog reward = null;
                    for (int i = 0; i < 400; i++)
                    {
                        reward = UnityEngine.Object.FindFirstObjectByType<RewardDialog>();
                        if (reward != null && reward.CanvasGroup.interactable) break;
                        yield return null;
                    }
                    Assert.That(reward, Is.Not.Null);
                    Assert.That(_harness.QueryService.CreateSnapshot().Reward.IsTreasure, Is.True);
                    Assert.That(reward.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == "宝箱の中身"), Is.True);
                    yield return new WaitForSecondsRealtime(.3f);
                    yield return Capture("native-treasure-reward.png");
                    reward.GetComponentsInChildren<Button>().Single(b => b.name == "ContinueButton").onClick.Invoke();
                }

                for (int i = 0; i < 400; i++)
                {
                    map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
                    if (map != null && map.CanvasGroup.interactable) break;
                    yield return null;
                }
                Assert.That(map, Is.Not.Null);
                var snapshot = _harness.QueryService.CreateSnapshot();
                Assert.That(snapshot.CurrentPage, Is.EqualTo(BattleScenePage.Map));
                Assert.That(snapshot.RunHud.Gold, Is.EqualTo(gold));
                Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
            }
        }

        [UnityTest]
        public IEnumerator EventNode_ClaimGoldReturnsToMapWithSameHud()
        {
            _harness = new BattleScenePlayModeHarness(new[]
            {
                new RuntimeMapNode(9502, "event_ui_test", 1, InGameNodeType.Event,
                    "イベント", string.Empty, new[] { 1 }),
                new RuntimeMapNode(9503, "battle_ui_test", 2, InGameNodeType.Battle,
                    "戦闘", string.Empty, Array.Empty<int>())
            });
            yield return _harness.LoadAsync();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var before = _harness.QueryService.CreateSnapshot().RunHud;
            var map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
            var content = (RectTransform)map.GetComponentsInChildren<Image>().First(image => image.name == "MapBackground").transform.parent;
            var home = content.anchoredPosition;
            var shade = hud.transform.Find("TravelShade").GetComponent<Image>();
            var node = map.GetComponentsInChildren<MapNodeMarker>().Single(n => n.GetComponent<Button>().interactable);
            node.GetComponent<Button>().onClick.Invoke();
            Assert.That(map.CanvasGroup.interactable, Is.False);
            bool capturedShade = false;
            EventDialog dialog = null;
            for (int frame = 0; frame < 300 && dialog == null; frame++)
            {
                yield return null;
                dialog = UnityEngine.Object.FindFirstObjectByType<EventDialog>();
                if (map == null || !map.gameObject.activeInHierarchy) continue;
                Assert.That(map.CanvasGroup.alpha, Is.EqualTo(1));
                Assert.That(content.anchoredPosition, Is.EqualTo(home));
                if (!capturedShade && shade.enabled && shade.color.a >= .45f)
                {
                    Assert.That(node.transform.localScale.x, Is.GreaterThan(1));
                    capturedShade = true;
                    yield return Capture("native-travel-shade.png");
                }
            }
            Assert.That(dialog, Is.Not.Null);
            Assert.That(shade.enabled, Is.False);
            var panel = dialog.GetComponent<BattleViewportFitter>().Content;
            for (int i = 0; i < 300 && !dialog.CanvasGroup.interactable; i++)
            {
                if (panel.anchoredPosition.y < -1 && dialog.CanvasGroup.alpha > .1f)
                {
                    yield return Capture("native-event-enter.png");
                    break;
                }
                yield return null;
            }
            for (int i = 0; i < 300 && !dialog.CanvasGroup.interactable; i++) yield return null;
            Assert.That(dialog.CanvasGroup.interactable, Is.True);
            Assert.That(panel.anchoredPosition.y, Is.EqualTo(0).Within(.01f));
            yield return Capture("native-event.png");
            var rows = dialog.GetComponentsInChildren<Button>();
            Button gold = rows.Single(button => button.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("100"));
            Assert.That(gold.GetComponentInChildren<TMPro.TMP_Text>().text, Does.Contain("<color="));
            gold.onClick.Invoke();
            for (int frame = 0; frame < 300; frame++)
            {
                if (dialog != null && dialog.gameObject.activeInHierarchy)
                    Assert.That(panel.anchoredPosition.y, Is.EqualTo(0).Within(.01f));
                map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
                if (map != null && map.CanvasGroup.interactable) break;
                yield return null;
            }
            Assert.That(map, Is.Not.Null);
            Assert.That(map.CanvasGroup.interactable, Is.True);
            Assert.That(shade.enabled, Is.False);
            var after = _harness.QueryService.CreateSnapshot();
            Assert.That(after.CurrentPage, Is.EqualTo(BattleScenePage.Map));
            Assert.That(after.RunHud.Gold, Is.EqualTo(before.Gold + 100));
            Assert.That(after.RunHud.Hp, Is.EqualTo(before.Hp));
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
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
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.transform.parent.name, Is.EqualTo("System"));
            var hudContent = hud.GetComponent<BattleViewportFitter>().Content;
            foreach (Transform label in new[]
                     {
                         hudContent.Find("Floor/CurrentFloor"),
                         hudContent.Find("HP/HpText"),
                         hudContent.Find("Wallet/GoldText"),
                         view.PresentationRoot.Find("EnergyValue"),
                         view.PresentationRoot.Find("PlayerHp/Value")
                     })
            {
                Assert.That(label, Is.Not.Null);
                var text = label.GetComponent<TMPro.TMP_Text>();
                text.ForceMeshUpdate();
                Assert.That(text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(item => item.isVisible),
                    Is.True, label.name + "の数値が描画されていない");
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
            yield return new WaitForSecondsRealtime(.08f);
            var effects = view.PresentationRoot.Find("CardEffects");
            Assert.That(effects.childCount, Is.EqualTo(1), "使用カードの残像が表示されていない");
            var fade = effects.GetChild(0).GetComponent<CanvasGroup>();
            Assert.That(fade, Is.Not.Null);
            Assert.That(fade.alpha, Is.InRange(.01f,.99f));
            yield return Capture("native-playing.png");
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(effects.childCount, Is.Zero);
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

        [UnityTest]
        public IEnumerator PotionStrip_UsesCapacityAndKeepsExistingSlotInstances()
        {
            yield return OpenBattle();
            var host = UnityEngine.Object.FindFirstObjectByType<BattleSceneView>();
            var strip = GameObject.Find("PotionStrip");
            Assert.That(strip, Is.Not.Null);
            var initial = strip.GetComponentsInChildren<MultiIconView>();
            Assert.That(initial, Has.Length.EqualTo(_harness.QueryService.CreateSnapshot().HostChrome.PotionCapacity));

            host.BuildOwnedPotions(Array.Empty<MultiIconViewModel>(), 5, null);
            var enlarged = strip.GetComponentsInChildren<MultiIconView>();
            Assert.That(enlarged, Has.Length.EqualTo(5));
            Assert.That(enlarged[0], Is.SameAs(initial[0]));
            Assert.That(enlarged.All(slot => !slot.GetComponent<Button>().interactable), Is.True);
            Assert.That(enlarged.All(slot => slot.transform.Find("SlotBackground") != null), Is.True);

            var potion = new MultiIconViewModel(MultiIconKind.Potion, "Potion", "", "",
                Game.MasterData.Generated.CardRarity.Common);
            int clicks = 0;
            host.BuildOwnedPotions(new[] { potion }, 5, _ => clicks++);
            enlarged[0].GetComponent<Button>().onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1));

            host.BuildOwnedPotions(Array.Empty<MultiIconViewModel>(), 1, null);
            var reduced = strip.GetComponentsInChildren<MultiIconView>();
            Assert.That(reduced, Has.Length.EqualTo(1));
            Assert.That(reduced[0], Is.SameAs(initial[0]));
            reduced[0].GetComponent<Button>().onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator BattleMapPreview_DisablesTravelAndReturnsWithoutChangingCombat()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.transform.parent.name, Is.EqualTo("System"));
            view.PresentationRoot.Find("MapButton").GetComponent<Button>().onClick.Invoke();
            MapPage map = null;
            bool captured = false;
            for (int frame = 0; frame < 300; frame++)
            {
                map = UnityEngine.Object.FindObjectsByType<MapPage>(FindObjectsSortMode.None)
                    .FirstOrDefault(page => page.gameObject.activeInHierarchy && page.CanvasGroup.interactable);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
                if (map != null) break;
                Assert.That(view.PresentationRoot.gameObject.activeInHierarchy, Is.True);
                var sliding = UnityEngine.Object.FindFirstObjectByType<MapPage>();
                if (sliding != null && sliding.CanvasGroup.alpha > 0)
                {
                    Assert.That(sliding.CanvasGroup.blocksRaycasts, Is.True);
                    var rect = (RectTransform)sliding.transform;
                    float distance = 48f * Mathf.Min(rect.rect.width / 1080f, rect.rect.height / 1920f);
                    Assert.That(rect.anchoredPosition.x, Is.EqualTo(0).Within(.01f));
                    Assert.That(rect.anchoredPosition.y, Is.EqualTo(-distance * (1 - sliding.CanvasGroup.alpha)).Within(.01f));
                    if (sliding.CanvasGroup.alpha > .25f && sliding.CanvasGroup.alpha < .95f && !captured)
                    {
                        captured = true;
                        yield return Capture("native-map-enter.png");
                    }
                }
                yield return null;
            }
            Assert.That(map, Is.Not.Null);
            Assert.That(map.CanvasGroup.alpha, Is.EqualTo(1));
            Assert.That(((RectTransform)map.transform).anchoredPosition, Is.EqualTo(Vector2.zero));
            yield return Capture("native-map-preview.png");
            Assert.That(map.GetComponentsInChildren<BattleOptionButtonView>()
                .All(node => !node.GetComponent<Button>().interactable), Is.True);
            var back = map.transform.Find("ReturnToBattleButton").GetComponent<Button>();
            Assert.That(back.gameObject.activeInHierarchy, Is.True);
            back.onClick.Invoke();
            for (int frame = 0; frame < 300 && !view.PresentationRoot.gameObject.activeInHierarchy; frame++)
            {
                Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
                yield return null;
            }
            Assert.That(view.PresentationRoot.gameObject.activeInHierarchy, Is.True);
            var after = _harness.QueryService.CreateSnapshot();
            Assert.That(after.CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(after.Combat.PlayerHp, Is.EqualTo(before.PlayerHp));
            Assert.That(after.Combat.PlayerEnergy, Is.EqualTo(before.PlayerEnergy));
            Assert.That(after.Combat.HandCount, Is.EqualTo(before.HandCount));
        }

        [UnityTest]
        public IEnumerator SceneUnload_DuringMapExitDoesNotRecreateHeader()
        {
            yield return OpenBattle();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var route = hud.GetComponent<BattleViewportFitter>().Content.Find("Floor").GetComponent<Button>();
            route.onClick.Invoke();
            for (int i = 0; i < 300 && !route.interactable; i++) yield return null;
            var map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
            Assert.That(map, Is.Not.Null);
            Assert.That(map.CanvasGroup.interactable, Is.True);
            route.onClick.Invoke();
            yield return _harness.UnloadAsync();
            _harness = null;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<MapPage>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator BattleMenu_CancelPreservesBattleAndShowsOnlyApprovedCopy()
        {
            using (LifetimeScope.Enqueue(builder => builder.RegisterBuildCallback(scope => scope.Inject(this))))
                yield return OpenBattle();
            _originalLanguage = _localization.CurrentLanguage;
            yield return _localization.LoadLanguageAsync(LanguageCode.Japanese, CancellationToken.None).ToCoroutine();
            Assert.That(_localization.CurrentLanguage, Is.EqualTo(LanguageCode.Japanese));
            int energy = _harness.QueryService.CreateSnapshot().Combat.PlayerEnergy;
            var checkpoint = _harness.SavedRun;
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var gear = hud.GetComponent<BattleViewportFitter>().Content.Find("MenuButton").GetComponent<Button>();
            Assert.That(gear.interactable, Is.True);
            gear.onClick.Invoke();
            RunMenuDialog dialog = null;
            bool captured = false;
            for (int frame = 0; frame < 300; frame++)
            {
                dialog = UnityEngine.Object.FindFirstObjectByType<RunMenuDialog>();
                if (dialog != null && dialog.CanvasGroup.interactable) break;
                if (dialog != null && dialog.CanvasGroup.alpha > 0)
                {
                    Assert.That(dialog.CanvasGroup.alpha, Is.EqualTo(1));
                    Assert.That(dialog.CanvasGroup.blocksRaycasts, Is.True);
                    var panel = (RectTransform)dialog.GetComponent<BattleViewportFitter>().Content.Find("Sheet");
                    if (!captured && panel.anchoredPosition.y < -80 && panel.anchoredPosition.y > -900)
                    {
                        captured = true;
                        yield return Capture("native-menu-enter.png");
                    }
                }
                yield return null;
            }
            Assert.That(dialog, Is.Not.Null);
            Assert.That(gear.interactable, Is.False);
            var root = dialog.GetComponent<BattleViewportFitter>().Content;
            var sheet = root.Find("Sheet");
            var confirm = root.Find("Confirmation");
            Assert.That(sheet.gameObject.activeInHierarchy, Is.True);
            Assert.That(confirm.gameObject.activeSelf, Is.False);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Capture("native-menu.png");
            sheet.Find("Suspend").GetComponent<Button>().onClick.Invoke();
            var message = confirm.Find("BodyText").GetComponent<TMPro.TMP_Text>();
            Assert.That(message.text, Is.EqualTo("冒険を中断しますか？"));
            Assert.That(confirm.Find("Accept").GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("中断する"));
            Assert.That(sheet.gameObject.activeSelf, Is.False);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(confirm.localScale, Is.EqualTo(Vector3.one));
            yield return Capture("native-menu-suspend.png");
            confirm.Find("Back").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.14f);
            Assert.That(sheet.gameObject.activeInHierarchy, Is.True);
            sheet.Find("Abandon").GetComponent<Button>().onClick.Invoke();
            Assert.That(message.text, Is.EqualTo("冒険をあきらめますか？\n再開できません。"));
            Assert.That(confirm.Find("Accept").GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("あきらめる"));
            yield return new WaitForSecondsRealtime(.18f);
            yield return Capture("native-menu-abandon.png");
            confirm.Find("Back").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.14f);
            sheet.Find("Resume").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(gear.interactable, Is.True);
            Assert.That(_harness.SavedRun, Is.SameAs(checkpoint));
            Assert.That(_harness.QueryService.CreateSnapshot().CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerEnergy, Is.EqualTo(energy));
        }

        [UnityTest]
        public IEnumerator NativeFormations_SupportIdenticalEnemiesAndBossWithThreeMinions()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var sample = _harness.QueryService.CreateSnapshot().Combat.Enemies[0];
            for (int count = 1; count <= 4; count++)
            {
                var models = Enumerable.Range(0,count).Select(index => new BattleEnemyViewModel(index,
                    sample.DisplayName, sample.Hp, sample.Block, false, sample.Intent, sample.Statuses, sample.Buffs,
                    sample.MaxHp, false, sample.ArtworkKey)).ToArray();
                view.BuildEnemyButtons(models, 0, null);
                yield return null;
                foreach (var actor in view.EnemyActors)
                {
                    var art = actor.Rect.Find("EnemyArt") as RectTransform;
                    Assert.That(art.rect.size, Is.EqualTo(new Vector2(154,200)));
                }
                if (count >= 3) yield return Capture("native-formation-" + count + ".png");
            }
            var bossParty = Enumerable.Range(0,4).Select(index => new BattleEnemyViewModel(index,
                sample.DisplayName, sample.Hp, sample.Block, false, sample.Intent, sample.Statuses, sample.Buffs,
                sample.MaxHp, index == 0, sample.ArtworkKey)).ToArray();
            view.BuildEnemyButtons(bossParty,0,null);
            yield return Capture("native-formation-boss.png");
            Assert.That(((RectTransform)view.EnemyActors[0].Rect.Find("EnemyArt")).rect.height, Is.EqualTo(270));
            Assert.That(((RectTransform)view.EnemyActors[1].Rect.Find("EnemyArt")).rect.height, Is.EqualTo(200));
        }

        [UnityTest]
        public IEnumerator RelicStrip_ClipsAndScrollsOverflowWithoutCoveringPotions()
        {
            yield return OpenBattle();
            var host = UnityEngine.Object.FindFirstObjectByType<BattleSceneView>();
            var relics = Enumerable.Range(0,8).Select(index => new Dungeon.Runtime.Common.UI.MultiIcon.MultiIconViewModel(
                Dungeon.Runtime.Common.UI.MultiIcon.MultiIconKind.Relic, "Relic " + index, "Test",
                "relic_art_cracked_crystal_core", Game.MasterData.Generated.CardRarity.Common)).ToArray();
            host.BuildOwnedRelics(relics, null);
            yield return null;
            var scroll = GameObject.Find("RelicStrip").GetComponent<ScrollRect>();
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(scroll.content.rect.width, Is.GreaterThan(scroll.viewport.rect.width));
            Assert.That(scroll.content.GetComponentsInChildren<UnityEngine.UI.Image>()
                .Any(image => image.sprite != null), Is.True);
            yield return Capture("native-relic-overflow.png");
            scroll.horizontalNormalizedPosition = 1;
            yield return null;
            Assert.That(scroll.content.anchoredPosition.x, Is.LessThan(0));
        }

        [UnityTest]
        public IEnumerator NativeRaycasts_ReachCardsEnemiesAndHeaderControls()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var results = new System.Collections.Generic.List<RaycastResult>();
            var system = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            var card = view.PresentationRoot.GetComponentsInChildren<BattleHandCard>().Last();
            var pointer = new PointerEventData(system)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, card.Rect.TransformPoint(card.Rect.rect.center))
            };
            system.RaycastAll(pointer, results);
            Assert.That(results, Is.Not.Empty);
            Assert.That(results[0].gameObject.GetComponentInParent<BattleHandCard>(), Is.SameAs(card),
                results[0].gameObject.name + "が手札への入力を遮っている");
            results.Clear();
            var target = view.EnemyActors.First(actor => actor.IsTargetable);
            pointer.position = RectTransformUtility.WorldToScreenPoint(null,target.Rect.TransformPoint(target.Rect.rect.center));
            system.RaycastAll(pointer,results);
            Assert.That(results[0].gameObject.GetComponentInParent<BattleEnemyActor>(), Is.SameAs(target));
            results.Clear();
            pointer.position = ScreenPoint(view,new Vector2(990,114));
            system.RaycastAll(pointer,results);
            Assert.That(results[0].gameObject.GetComponentInParent<Button>().name, Is.EqualTo("MenuButton"));
        }

        [UnityTest]
        public IEnumerator DifferentPointerAndCancel_DoNotCommitDraggedCard()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            int energy = _harness.QueryService.CreateSnapshot().Combat.PlayerEnergy;
            var card = FindCard(view,true);
            var data = Pointer(view,new Vector2(540,1500));
            ExecuteEvents.Execute(card.gameObject,data,ExecuteEvents.beginDragHandler);
            var actor = view.EnemyActors.First(item => item.IsTargetable);
            data.position = RectTransformUtility.WorldToScreenPoint(null,actor.Rect.TransformPoint(actor.Rect.rect.center));
            ExecuteEvents.Execute(card.gameObject,data,ExecuteEvents.dragHandler);
            data.pointerId = 1;
            ExecuteEvents.Execute(card.gameObject,data,ExecuteEvents.endDragHandler);
            Assert.That(view.IsAiming, Is.True);
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerEnergy, Is.EqualTo(energy));
            ExecuteEvents.Execute(card.gameObject,new BaseEventData(UnityEngine.Object.FindFirstObjectByType<EventSystem>()),ExecuteEvents.cancelHandler);
            yield return null;
            Assert.That(view.IsAiming, Is.False);
            Assert.That(view.IsGuideVisible, Is.False);
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.SelectedCardIndex, Is.EqualTo(-1));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerEnergy, Is.EqualTo(energy));
        }

        [UnityTest]
        public IEnumerator FewerCards_ReflowIntoCompactCenteredFan()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var sample = _harness.QueryService.CreateSnapshot().Combat.HandCards;
            for (int count = 4; count >= 1; count--)
            {
                view.BuildHandCards(sample.Take(count).ToArray(),null);
                yield return new WaitForSecondsRealtime(.35f);
                var cards = view.PresentationRoot.GetComponentsInChildren<BattleHandCard>()
                    .OrderBy(card => card.HandIndex).ToArray();
                Assert.That(cards.Length, Is.EqualTo(count));
                Assert.That((cards.First().Rect.anchoredPosition.x + cards.Last().Rect.anchoredPosition.x)/2,
                    Is.EqualTo(540).Within(2));
                Assert.That(cards.Last().Rect.anchoredPosition.x-cards.First().Rect.anchoredPosition.x,
                    Is.LessThan(600));
                for (int i = 0; i < count; i++)
                    Assert.That(cards[i].Rect.anchoredPosition.x, Is.EqualTo(BattleUiLayout.HandPosition(count,i).x).Within(2));
                yield return Capture("native-hand-" + count + ".png");
            }
        }

        [UnityTest]
        public IEnumerator OpeningDraw_FliesFromPileThenUnlocksCompleteFan()
        {
            yield return OpenBattle(false);
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            Assert.That(view.IsDrawingHand, Is.True);
            Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.False);
            var cards = view.PresentationRoot.GetComponentsInChildren<BattleHandCard>();
            Assert.That(cards.Any(card => card.Rect.localScale.x < .6f), Is.True);
            yield return Capture("native-opening-draw.png");
            yield return WaitForHandReady(view);
            Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.True);
            Assert.That(cards.All(card => !card.IsTransferAnimating), Is.True);
            Assert.That(cards.All(card => Mathf.Abs(card.Rect.localScale.x-.65f)<.01f), Is.True);
        }

        [UnityTest]
        public IEnumerator EndTurn_CollectsOldHandThenDealsOnceAndBlocksOtherInput()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            var card = FindCard(view,true);
            var endTurn = GameObject.Find("EndTurnButton").GetComponent<Button>();
            endTurn.onClick.Invoke();
            Assert.That(view.IsDiscardingHand, Is.True);
            Assert.That(view.IsDrawingHand, Is.False);
            Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.False);
            endTurn.onClick.Invoke();
            card.GetComponent<Button>().onClick.Invoke();
            view.PresentationRoot.Find("MapButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerHp, Is.EqualTo(before.PlayerHp));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.SelectedCardIndex, Is.EqualTo(-1));
            Assert.That(_harness.QueryService.CreateSnapshot().CurrentPage, Is.EqualTo(BattleScenePage.Battle));
            Directory.CreateDirectory("Temp/BattleUiAcceptance/turn-motion");
            var timings = new System.Collections.Generic.List<string>();
            bool sawDraw = false;
            bool capturedCollect = false;
            int drawRandomCounter = -1;
            BattleCombatSnapshot afterResolution = null;
            int recordedFrames = 0;
            string collectFrame = null;
            string dealFrame = null;
            for (int frame=0; frame<300 && view.IsHandTransitioning; frame++)
            {
                if (view.IsDrawingHand && !sawDraw)
                {
                    sawDraw = true;
                    afterResolution = _harness.QueryService.CreateSnapshot().Combat;
                    drawRandomCounter = _harness.RandomCounter;
                    dealFrame = "frame-" + frame.ToString("D3") + ".png";
                }
                if (frame >= 4 && view.IsDiscardingHand && !capturedCollect)
                {
                    capturedCollect = true;
                    collectFrame = "frame-" + frame.ToString("D3") + ".png";
                }
                if (view.IsHandTransitioning)
                {
                    endTurn.onClick.Invoke();
                    Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.False);
                }
                yield return new WaitForEndOfFrame();
                string filename = "frame-" + frame.ToString("D3") + ".png";
                ScreenCapture.CaptureScreenshot("Temp/BattleUiAcceptance/turn-motion/" + filename);
                timings.Add(filename + "," + Time.unscaledTime.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)
                    + "," + (view.IsDiscardingHand ? "collect" : view.IsDrawingHand ? "draw" : "ready"));
                recordedFrames++;
                yield return null;
            }
            File.WriteAllLines("Temp/BattleUiAcceptance/turn-motion/timing.csv",timings);
            Assert.That(recordedFrames, Is.GreaterThan(5));
            Assert.That(view.IsHandTransitioning, Is.False);
            Assert.That(sawDraw, Is.True);
            Assert.That(capturedCollect, Is.True);
            File.Copy("Temp/BattleUiAcceptance/turn-motion/" + collectFrame,"Temp/BattleUiAcceptance/native-turn-collect.png",true);
            File.Copy("Temp/BattleUiAcceptance/turn-motion/" + dealFrame,"Temp/BattleUiAcceptance/native-turn-deal.png",true);
            Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.True);
            var after = _harness.QueryService.CreateSnapshot().Combat;
            Assert.That(after.PlayerHp, Is.EqualTo(afterResolution.PlayerHp));
            Assert.That(after.PlayerEnergy, Is.EqualTo(afterResolution.PlayerEnergy));
            Assert.That(after.HandCount, Is.EqualTo(afterResolution.HandCount));
            Assert.That(_harness.RandomCounter, Is.EqualTo(drawRandomCounter));
            Assert.That(view.PresentationRoot.Find("CardEffects").childCount, Is.Zero);
            Assert.That(view.PresentationRoot.GetComponentsInChildren<BattleHandCard>().Length, Is.EqualTo(after.HandCount));
            yield return Capture("native-turn-ready.png");
        }

        [UnityTest]
        public IEnumerator PausingDuringCollection_CancelsPendingEndTurnWithoutSpendingTurn()
        {
            yield return OpenBattle();
            var view = UnityEngine.Object.FindFirstObjectByType<BattlePageView>();
            var before = _harness.QueryService.CreateSnapshot().Combat;
            int random = _harness.RandomCounter;
            FindCard(view,false).GetComponent<Button>().onClick.Invoke();
            GameObject.Find("EndTurnButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(view.IsDiscardingHand, Is.True);
            view.SendMessage("OnApplicationPause",true);
            yield return null;
            Assert.That(view.IsHandTransitioning, Is.False);
            Assert.That(view.GetComponent<CanvasGroup>().interactable, Is.True);
            Assert.That(_harness.RandomCounter, Is.EqualTo(random));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.SelectedCardIndex, Is.EqualTo(-1));
            Assert.That(_harness.QueryService.CreateSnapshot().Combat.PlayerHp, Is.EqualTo(before.PlayerHp));
            Assert.That(view.PresentationRoot.GetComponentsInChildren<BattleHandCard>().Length, Is.EqualTo(before.HandCount));
            Assert.That(view.PresentationRoot.Find("CardEffects").childCount, Is.Zero);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(_harness.RandomCounter, Is.EqualTo(random));
        }

        private static IEnumerator WaitForHandReady(BattlePageView view)
        {
            for (int frame=0;frame<300;frame++)
            {
                if (!view.IsHandTransitioning) yield break;
                yield return null;
            }
            Assert.Fail("手札アニメーションの完了を待機できなかった");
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

        private IEnumerator OpenBattle(bool waitForHand = true)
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
                    && view != null && view.EnemyActors.Count > 0 && view.PresentationRoot.gameObject.activeInHierarchy
                    && (!waitForHand || !view.IsHandTransitioning))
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
