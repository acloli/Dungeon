using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Runtime.InGame.Save.Model;
using Dungeon.Tests.PlayMode.Support;
using Game.MasterData.Generated;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dungeon.Tests.PlayMode
{
    /// <summary>
    /// RestShopコンテンツの実シーン結合テストクラス
    /// </summary>
    public sealed class RestShopContentPlayModeTests
    {
        private const int RefiningPrismId = 5;
        private const int InitialSaveFrameLimit = 300;

        private BattleScenePlayModeHarness _harness;

        [UnityTest]
        public IEnumerator StationContinue_CoversStationBeforeReturningToMap()
        {
            _harness = new BattleScenePlayModeHarness(CreateRestShopNodes(), Enumerable.Range(0, 64).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();
            var setup = CloneSaveData(_harness.SavedRun);
            setup.PlayerHp = setup.PlayerMaxHp - 10;
            _harness.FlowService.InitializeFromSave(setup);
            _harness.Presenter.OnMapNodeClicked(0);
            yield return WaitForDialog<BattleSupplyPage>();
            var page = UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>();
            var station = page.GetComponentInChildren<BattleSupplyStationView>();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            Assert.That(station.Rest.interactable, Is.True);
            station.Rest.onClick.Invoke();
            Assert.That(station.Continue.interactable, Is.True);
            station.Continue.onClick.Invoke();
            Assert.That(page.CanvasGroup.interactable, Is.False);
            Assert.That(page.CanvasGroup.alpha, Is.EqualTo(1));
            yield return WaitForDialog<MapPage>();
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>(), Is.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
            Assert.That(hud.transform.Find("TravelShade").GetComponent<Image>().enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator RunMenu_ResumesMapStationAndShopWithoutReplacingThePage()
        {
            _harness = new BattleScenePlayModeHarness(CreateRestShopNodes(), Enumerable.Range(0, 64).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var gear = FindButton(hud, "MenuButton");
            var map = UnityEngine.Object.FindFirstObjectByType<MapPage>();
            yield return OpenAndClose(gear, BattleScenePage.Map);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<MapPage>(), Is.SameAs(map));
            _harness.Presenter.OnMapNodeClicked(0);
            yield return WaitForDialog<BattleSupplyPage>();
            var page = UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>();
            yield return OpenAndClose(gear, BattleScenePage.RestShop);
            Assert.That(page.CanvasGroup.interactable, Is.True);
            FindButton(page.GetComponentInChildren<BattleSupplyStationView>(), "ShopButton").onClick.Invoke();
            yield return WaitForSupplyContent<BattleShopView>(page);
            yield return OpenAndClose(gear, BattleScenePage.Shop);
            Assert.That(page.CanvasGroup.interactable, Is.True);
            Assert.That(page.GetComponentInChildren<BattleShopView>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator MapPreview_ReturnsToSameStationAndShopAfterDeckSwitch()
        {
            _harness = new BattleScenePlayModeHarness(CreateRestShopNodes(), Enumerable.Range(0, 64).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            var route = FindButton(hud, "Floor");
            var arrow = route.transform.Find("Next");
            var deck = FindButton(hud, "DeckButton");
            Assert.That(route.interactable, Is.False);
            Assert.That(arrow.gameObject.activeSelf, Is.False);
            _harness.Presenter.OnMapNodeClicked(0);
            yield return WaitForDialog<BattleSupplyPage>();
            var page = UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>();
            foreach (var state in new[] { BattleScenePage.RestShop, BattleScenePage.Shop })
            {
                if (state == BattleScenePage.Shop)
                {
                    FindButton(page.GetComponentInChildren<BattleSupplyStationView>(), "ShopButton").onClick.Invoke();
                    yield return WaitForSupplyContent<BattleShopView>(page);
                }
                Assert.That(route.interactable && arrow.gameObject.activeInHierarchy, Is.True);
                route.onClick.Invoke();
                yield return WaitForDialog<MapPage>();
                Assert.That(page.CanvasGroup.interactable, Is.False);
                Assert.That(Quaternion.Angle(arrow.localRotation, Quaternion.Euler(0, 0, -90)), Is.LessThan(1));
                deck.onClick.Invoke();
                yield return WaitForDialog<PileInspectDialog>();
                Assert.That(deck.transform.Find("Selected").gameObject.activeSelf, Is.True);
                route.onClick.Invoke();
                yield return WaitForDialog<MapPage>();
                route.onClick.Invoke();
                yield return WaitForDialog<BattleSupplyPage>();
                Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>(), Is.SameAs(page));
                Assert.That(UnityEngine.Object.FindFirstObjectByType<MapPage>(), Is.Null);
                Assert.That(_harness.QueryService.CreateSnapshot().CurrentPage, Is.EqualTo(state));
            }
        }

        private IEnumerator OpenAndClose(Button gear, BattleScenePage expected)
        {
            var save = _harness.SavedRun;
            Assert.That(gear.interactable, Is.True);
            gear.onClick.Invoke();
            yield return WaitForDialog<RunMenuDialog>();
            var dialog = UnityEngine.Object.FindFirstObjectByType<RunMenuDialog>();
            Assert.That(gear.interactable, Is.False);
            FindButton(dialog, "Backdrop").onClick.Invoke();
            for (int frame = 0; frame < InitialSaveFrameLimit && !gear.interactable; frame++)
                yield return null;
            Assert.That(gear.interactable, Is.True);
            Assert.That(_harness.QueryService.CreateSnapshot().CurrentPage, Is.EqualTo(expected));
            Assert.That(_harness.SavedRun, Is.SameAs(save));
        }

        [UnityTest]
        public IEnumerator RestShopVisit_RefreshesLineupAndKeepsReopenStable_WithOwnedRelicAndFreeUpgradeRules()
        {
            _harness = new BattleScenePlayModeHarness(
                CreateRestShopNodes(),
                Enumerable.Range(0, 64).ToArray());

            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();

            RunSaveData restShopReadySave = CloneSaveData(_harness.SavedRun);
            restShopReadySave.CurrentNodeIndex = -1;
            restShopReadySave.CurrentPage = (int)BattleScenePage.Map;
            restShopReadySave.PlayerHp = Math.Max(1, restShopReadySave.PlayerMaxHp - 10);
            restShopReadySave.MapRouteNodeIndices.Clear();
            restShopReadySave.ShopItems.Clear();
            if (!restShopReadySave.OwnedRelicIds.Contains(RefiningPrismId))
            {
                restShopReadySave.OwnedRelicIds.Add(RefiningPrismId);
            }

            _harness.FlowService.InitializeFromSave(restShopReadySave);
            _harness.FlowService.SelectMapNode(0);

            BattleSceneSnapshot enteredSnapshot = _harness.QueryService.CreateSnapshot();
            string firstVisitLineup = BuildLineupSignature(enteredSnapshot);
            Assert.That(enteredSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.RestShop));
            Assert.That(enteredSnapshot.Shop.ShopItems, Is.Not.Empty, "新しいvisitではlineupを生成する必要がある。");
            AssertOwnedRelicIsNotOffered(enteredSnapshot);
            Assert.That(_harness.SavedRun.RestShopFreeUpgradeCount, Is.EqualTo(1));

            _harness.FlowService.ApplyUpgrade();
            IReadOnlyDictionary<int, int> firstUpgradePrices = _harness.FlowService.GetCardSelectPrices();
            Assert.That(firstUpgradePrices, Is.Not.Empty, "強化可能なカード候補が必要である。");
            Assert.That(firstUpgradePrices.Values, Is.All.EqualTo(0), "visit最初の無料強化価格は0である必要がある。");
            _harness.FlowService.CancelCardSelect();

            _harness.FlowService.OpenShop();
            string openedLineup = BuildLineupSignature(_harness.QueryService.CreateSnapshot());
            _harness.FlowService.LeaveShop();
            _harness.FlowService.OpenShop();
            BattleSceneSnapshot reopenedSnapshot = _harness.QueryService.CreateSnapshot();

            Assert.That(BuildLineupSignature(reopenedSnapshot), Is.EqualTo(openedLineup));
            Assert.That(openedLineup, Is.EqualTo(firstVisitLineup));
            AssertOwnedRelicIsNotOffered(reopenedSnapshot);

            _harness.FlowService.LeaveShop();
            _harness.FlowService.ContinueFromRestShop();
            _harness.FlowService.SelectMapNode(1);
            BattleSceneSnapshot nextVisitSnapshot = _harness.QueryService.CreateSnapshot();

            Assert.That(nextVisitSnapshot.CurrentPage, Is.EqualTo(BattleScenePage.RestShop));
            Assert.That(nextVisitSnapshot.Shop.ShopItems, Is.Not.Empty);
            Assert.That(BuildLineupSignature(nextVisitSnapshot), Is.Not.EqualTo(firstVisitLineup));
            AssertOwnedRelicIsNotOffered(nextVisitSnapshot);
        }

        [UnityTest]
        public IEnumerator SupplyUi_RestsInPlaceThenConfirmsUpgradePurchaseAndRemoval()
        {
            _harness = new BattleScenePlayModeHarness(CreateRestShopNodes(), Enumerable.Range(0, 64).ToArray());
            yield return _harness.LoadAsync();
            yield return WaitForInitialSave();

            RunSaveData setup = CloneSaveData(_harness.SavedRun);
            setup.PlayerMaxHp = 80;
            setup.PlayerHp = 46;
            setup.Gold = 500;
            setup.OwnedRelicIds.Clear();
            _harness.FlowService.InitializeFromSave(setup);
            var hud = UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.transform.parent.name, Is.EqualTo("System"));
            _harness.Presenter.OnMapNodeClicked(0);
            yield return WaitForDialog<BattleSupplyPage>();

            var page = UnityEngine.Object.FindFirstObjectByType<BattleSupplyPage>();
            var station = page.GetComponentInChildren<BattleSupplyStationView>();
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
            Button rest = FindButton(station, "RestButton");
            rest.onClick.Invoke();
            rest.onClick.Invoke();
            Assert.That(rest.interactable, Is.False);
            Assert.That(_harness.SavedRun.PlayerHp, Is.EqualTo(70));
            Assert.That(_harness.SavedRun.RestedThisVisit, Is.True);
            Assert.That(station.gameObject.activeInHierarchy, Is.True);

            FindButton(station, "UpgradeButton").onClick.Invoke();
            yield return WaitForDialog<CardSelectDialog>();
            var selection = UnityEngine.Object.FindFirstObjectByType<CardSelectDialog>();
            Assert.That(station.gameObject.activeInHierarchy, Is.True);
            Assert.That(page.CanvasGroup.interactable, Is.False);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleSupplyHudView>(), Is.SameAs(hud));
            RuntimeCard candidate = _harness.QueryService.GetCardSelectCards().First();
            int upgradeFee = _harness.QueryService.GetCardSelectPrices()[candidate.Id];
            Assert.That(upgradeFee, Is.Positive);

            ClickFirstDeckCard(selection);
            yield return new WaitForSecondsRealtime(.36f);
            Assert.That(_harness.QueryService.CreateSnapshot().Shop.Gold, Is.EqualTo(500));
            FindButton(selection, "PreviewCancelButton").onClick.Invoke();
            Assert.That(FindButton(selection, "ConfirmButton").interactable, Is.False);
            yield return new WaitForSecondsRealtime(.26f);
            Assert.That(FindButton(selection, "CancelButton").gameObject.activeInHierarchy, Is.True);
            Assert.That(_harness.QueryService.CreateSnapshot().Shop.Gold, Is.EqualTo(500));
            ClickFirstDeckCard(selection);
            FindButton(selection, "ConfirmButton").onClick.Invoke();
            yield return WaitForDialog<BattleSupplyPage>();
            Assert.That(page.GetComponentInChildren<BattleSupplyStationView>(), Is.SameAs(station));
            Assert.That(FindButton(station, "UpgradeButton").interactable, Is.False);
            Assert.That(FindButton(station, "RestButton").interactable, Is.False);
            Assert.That(_harness.SavedRun.Gold, Is.EqualTo(500 - upgradeFee));
            Assert.That(_harness.SavedRun.UpgradedThisVisit, Is.True);

            FindButton(station, "ShopButton").onClick.Invoke();
            Assert.That(page.CanvasGroup.interactable, Is.False);
            var entering = page.GetComponentInChildren<BattleShopView>().GetComponent<CanvasGroup>();
            Assert.That(entering.interactable, Is.False);
            Assert.That(entering.alpha, Is.LessThan(1));
            yield return WaitForSupplyContent<BattleShopView>(page);
            Assert.That(entering.alpha, Is.EqualTo(1));
            Assert.That(entering.interactable, Is.True);
            Assert.That(station.gameObject.activeSelf, Is.False);
            var shop = page.GetComponentInChildren<BattleShopView>();
            BattleShopItemViewModel item = _harness.QueryService.CreateSnapshot().Shop.ShopItems
                .First(product => product.RewardType == RewardType.Card);
            int gold = _harness.SavedRun.Gold;
            shop.GetComponentsInChildren<BattleShopItemView>(false).First().GetComponent<Button>().onClick.Invoke();
            yield return WaitForDialog<ShopDialog>();
            var purchase = UnityEngine.Object.FindFirstObjectByType<ShopDialog>();
            Assert.That(shop.gameObject.activeInHierarchy, Is.True);
            Assert.That(entering.alpha, Is.Zero);
            Assert.That(page.CanvasGroup.interactable, Is.False);
            Assert.That(FindButton(purchase, "Buy").gameObject.activeInHierarchy, Is.True);
            Assert.That(_harness.QueryService.CreateSnapshot().Shop.Gold, Is.EqualTo(gold));
            FindButton(purchase, "Buy").onClick.Invoke();
            yield return WaitForSupplyContent<BattleShopView>(page);
            Assert.That(entering.alpha, Is.EqualTo(1));
            Assert.That(_harness.SavedRun.Gold, Is.EqualTo(gold - item.Price));
            Assert.That(_harness.QueryService.CreateSnapshot().Shop.ShopItems.Single(product => product.SlotIndex == item.SlotIndex).IsSoldOut, Is.True);
            Assert.That(shop.gameObject.activeInHierarchy, Is.True);

            FindButton(shop, "CardRemovalButton").onClick.Invoke();
            yield return WaitForDialog<CardSelectDialog>();
            selection = UnityEngine.Object.FindFirstObjectByType<CardSelectDialog>();
            Assert.That(shop.gameObject.activeInHierarchy, Is.True);
            Assert.That(entering.alpha, Is.Zero);
            Assert.That(page.CanvasGroup.interactable, Is.False);
            int count = _harness.FlowService.GetDeckCards().Count;
            ClickFirstDeckCard(selection);
            Assert.That(_harness.FlowService.GetDeckCards(), Has.Count.EqualTo(count));
            FindButton(selection, "ConfirmButton").onClick.Invoke();
            yield return WaitForSupplyContent<BattleShopView>(page);
            Assert.That(page.GetComponentInChildren<BattleShopView>(), Is.SameAs(shop));
            Assert.That(UnityEngine.Object.FindObjectsByType<BattleSupplyHudView>(FindObjectsSortMode.None), Is.EqualTo(new[] { hud }));
            Assert.That(_harness.FlowService.GetDeckCards(), Has.Count.EqualTo(count - 1));
            Assert.That(_harness.QueryService.CreateSnapshot().Shop.IsCardRemovalSoldOut, Is.True);
        }

        private static IEnumerator WaitForDialog<T>() where T : Component
        {
            for (int frame = 0; frame < InitialSaveFrameLimit; frame++)
            {
                T dialog = UnityEngine.Object.FindFirstObjectByType<T>();
                if (dialog != null && dialog.GetComponent<CanvasGroup>()?.interactable == true)
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail(typeof(T).Name + " did not become interactive.");
        }

        private static IEnumerator WaitForSupplyContent<T>(BattleSupplyPage page) where T : Component
        {
            for (int frame = 0; frame < InitialSaveFrameLimit; frame++)
            {
                if (page.CanvasGroup.interactable && page.GetComponentInChildren<T>() != null)
                    yield break;
                yield return null;
            }

            Assert.Fail(typeof(T).Name + " did not become interactive.");
        }

        private static Button FindButton(Component root, string name) =>
            root.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private static void ClickFirstDeckCard(CardSelectDialog dialog)
        {
            var card = dialog.GetComponentsInChildren<CardIconView>(false).First();
            card.GetComponent<Button>().onClick.Invoke();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_harness == null)
            {
                yield break;
            }

            yield return _harness.UnloadAsync();
            _harness.Dispose();
            _harness = null;
        }

        private IEnumerator WaitForInitialSave()
        {
            int waitedFrames = 0;
            while (_harness.SavedRun == null && waitedFrames++ < InitialSaveFrameLimit)
            {
                yield return null;
            }

            Assert.That(_harness.SavedRun, Is.Not.Null, "BattleScene初期checkpointが生成されなかった。");
        }

        private static IReadOnlyList<RuntimeMapNode> CreateRestShopNodes()
        {
            return new[]
            {
                new RuntimeMapNode(
                    5301,
                    "playmode_rest_shop_01",
                    1,
                    InGameNodeType.RestShop,
                    "Rest Shop 1",
                    string.Empty,
                    new[] { 1 }),
                new RuntimeMapNode(
                    5302,
                    "playmode_rest_shop_02",
                    2,
                    InGameNodeType.RestShop,
                    "Rest Shop 2",
                    string.Empty,
                    Array.Empty<int>())
            };
        }

        private static RunSaveData CloneSaveData(RunSaveData source)
        {
            return new RunSaveData
            {
                RunProfileId = source.RunProfileId,
                PlayerMaxHp = source.PlayerMaxHp,
                PlayerHp = source.PlayerHp,
                PlayerEnergy = source.PlayerEnergy,
                MaxPotionCount = source.MaxPotionCount,
                Gold = source.Gold,
                CurrentNodeIndex = source.CurrentNodeIndex,
                CurrentPage = source.CurrentPage,
                MasterSeed = source.MasterSeed,
                MapSeed = source.MapSeed,
                MapLayoutVersion = source.MapLayoutVersion,
                RandomCounter = source.RandomCounter,
                DeckCardIds = new List<int>(source.DeckCardIds),
                MapRouteNodeIndices = new List<int>(source.MapRouteNodeIndices),
                OwnedRelicIds = new List<int>(source.OwnedRelicIds),
                OwnedPotionIds = new List<int>(source.OwnedPotionIds),
                ActivatedRelicEffectIdsThisRun = new List<int>(source.ActivatedRelicEffectIdsThisRun),
                ShopItems = new List<SaveShopItem>(source.ShopItems),
                IsCardRemovalSoldOut = source.IsCardRemovalSoldOut,
                CardRemovalCount = source.CardRemovalCount,
                RestShopFreeUpgradeCount = source.RestShopFreeUpgradeCount
            };
        }

        private static string BuildLineupSignature(BattleSceneSnapshot snapshot)
        {
            return string.Join(
                "|",
                snapshot.Shop.ShopItems.Select(item => $"{item.SlotIndex}:{item.RewardType}:{item.ItemId}:{item.Price}"));
        }

        private static void AssertOwnedRelicIsNotOffered(BattleSceneSnapshot snapshot)
        {
            BattleShopItemViewModel[] relicItems = snapshot.Shop.ShopItems
                .Where(item => item.RewardType == RewardType.Relic)
                .ToArray();

            Assert.That(relicItems, Is.Not.Empty, "所持済み除外を確認できるRelic枠が必要である。");
            string refiningPrismItemId = RefiningPrismId.ToString(CultureInfo.InvariantCulture);
            Assert.That(relicItems.Select(item => item.ItemId), Does.Not.Contain(refiningPrismItemId));
            Assert.That(relicItems.Select(item => item.ItemId).Distinct().Count(), Is.EqualTo(relicItems.Length));
        }
    }
}
