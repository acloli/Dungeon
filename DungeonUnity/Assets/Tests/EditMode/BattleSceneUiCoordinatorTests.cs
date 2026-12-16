using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Tests.EditMode.Support;
using Game.MasterData.Generated;
using NUnit.Framework;
using TFramework.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

namespace Dungeon.Tests.EditMode
{
    /// <summary>
    /// BattleSceneUiCoordinatorのEditorモードテストクラス
    /// </summary>
    [TestFixture]
    public sealed class BattleSceneUiCoordinatorTests
    {
        [Test]
        public void ShowReward_UsesCachedDialog_ResultUsesSingleUseDialog()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.Map);

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowRewardAsync(snapshot.Reward, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowResultAsync(snapshot.Result, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(uiService.ClearStackCallCount, Is.EqualTo(3));
            Assert.That(uiService.LastRewardDialogParam.CacheOnClose, Is.True);
            Assert.That(uiService.LastResultDialogParam.CacheOnClose, Is.False);
            Assert.That(hostView.IsBattleVisible, Is.False);
        }

        [Test]
        public void ShowRewardAsync_PassesOnRewardClaimedCallback()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.Reward);
            Func<RewardDialogActionType, BattleRewardSnapshot> onRewardClaimed = _ => snapshot.Reward;

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowRewardAsync(snapshot.Reward, CancellationToken.None, onRewardClaimed).GetAwaiter().GetResult();

            BattleRewardDialogParam payload = ExtractPayload<BattleRewardDialogParam>(uiService.LastRewardDialogParam);
            Assert.That(payload, Is.Not.Null);
            Assert.That(payload.Snapshot, Is.SameAs(snapshot.Reward));
            Assert.That(payload.OnRewardClaimed, Is.SameAs(onRewardClaimed));
        }

        [Test]
        public void SupplyStationAndShop_SharePageUntilPlayerLeaves()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/InGame/UI/BattleSupplyPage.prefab")?.GetComponent<BattleSupplyPage>();
            Assert.That(prefab, Is.Not.Null);
            BattleSupplyPage page = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var uiService = new FakeUIService { SupplyPage = page };
                var coordinator = new BattleSceneUiCoordinator(uiService);
                var host = new FakeBattleSceneHostView();
                var snapshot = CreateSnapshot(BattleScenePage.RestShop);

                coordinator.InitializeAsync(host, CancellationToken.None).GetAwaiter().GetResult();
                var stationInput = coordinator.ShowRestShopAsync(snapshot.RestShop, CancellationToken.None);
                page.GetComponentsInChildren<Button>().Single(button => button.name == "ShopButton").onClick.Invoke();
                Assert.That(stationInput.GetAwaiter().GetResult(), Is.EqualTo(RestShopDialogAction.Shop));

                var shopInput = coordinator.ShowShopAsync(snapshot.Shop, CancellationToken.None);
                Assert.That(uiService.ClearStackCallCount, Is.EqualTo(2));
                Assert.That(uiService.CurrentPage, Is.SameAs(page));
                Assert.That(page.GetComponentInChildren<BattleShopView>(), Is.Not.Null);
                Assert.That(uiService.LastShopDialogParam, Is.Null);
                page.GetComponentsInChildren<Button>().Single(button => button.name == "LeaveButton").onClick.Invoke();
                Assert.That(shopInput.GetAwaiter().GetResult().Action, Is.EqualTo(ShopDialogActionType.Leave));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(page.gameObject);
            }
        }

        [Test]
        public void ShowEventAsync_DispatchesCorrectDialog()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.Event);

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowEventAsync(snapshot.Event, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(uiService.ClearStackCallCount, Is.EqualTo(2));
            Assert.That(uiService.LastEventDialogParam, Is.Not.Null);
        }

        [Test]
        public void ShowMapAsync_PassesExtendedSnapshotToMapPageParam()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleMapSnapshot mapSnapshot = CreateExtendedMapSnapshot();
            int clickedNodeIndex = -1;

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowMapAsync(mapSnapshot, index => clickedNodeIndex = index, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(uiService.LastMapPageParam, Is.Not.Null);
            Assert.That(uiService.LastMapPageParam.Snapshot, Is.SameAs(mapSnapshot));
            Assert.That(uiService.LastMapPageParam.Snapshot.Nodes, Is.SameAs(mapSnapshot.Nodes));
            Assert.That(uiService.LastMapPageParam.Snapshot.AvailableNodeIndices, Is.SameAs(mapSnapshot.AvailableNodeIndices));
            Assert.That(uiService.LastMapPageParam.Snapshot.NodeLayouts, Is.SameAs(mapSnapshot.NodeLayouts));
            Assert.That(uiService.LastMapPageParam.Snapshot.MapRouteNodeIndices, Is.SameAs(mapSnapshot.MapRouteNodeIndices));
            Assert.That(uiService.LastMapPageParam.Snapshot.CurrentFloor, Is.EqualTo(2));
            Assert.That(uiService.LastMapPageParam.Snapshot.CurrentNodeIndex, Is.EqualTo(0));

            uiService.LastMapPageParam.OnMapNodeClicked?.Invoke(1);

            Assert.That(clickedNodeIndex, Is.EqualTo(1));
            Assert.That(hostView.IsBattleVisible, Is.False);
        }

        [Test]
        public void ShowCardSelectAsync_PassesUpgradeModePayload()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.CardSelect);
            Dictionary<int, int> cardPrices = new Dictionary<int, int> { { 1001, 25 } };
            Dictionary<int, RuntimeCard> upgradedCards = new Dictionary<int, RuntimeCard> { { 1001, CreateCard(1002, "Strike+", 1) } };
            Func<RuntimeCard, BattleCardSelectDialogRefreshData> onCardConfirmed =
                _ => new BattleCardSelectDialogRefreshData(
                    Array.Empty<RuntimeCard>(),
                    new Dictionary<int, int>(),
                    new Dictionary<int, RuntimeCard>(),
                    75,
                    "Upgraded.");

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowCardSelectAsync(
                new BattleCardSelectDialogParam(
                    snapshot.Shop.Gold,
                    Array.Empty<RuntimeCard>(),
                    CardSelectMode.Upgrade,
                    true,
                    cardPrices,
                    upgradedCards,
                    "Select a card.",
                    onCardConfirmed),
                CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(uiService.LastCardSelectDialogParam, Is.Not.Null);
            BattleCardSelectDialogParam payload = ExtractPayload<BattleCardSelectDialogParam>(uiService.LastCardSelectDialogParam);
            Assert.That(payload, Is.Not.Null);
            Assert.That(payload.Mode, Is.EqualTo(CardSelectMode.Upgrade));
            Assert.That(payload.ShowPrice, Is.True);
            Assert.That(payload.CardPrices[1001], Is.EqualTo(25));
            Assert.That(payload.UpgradedCards[1001].Id, Is.EqualTo(1002));
            Assert.That(payload.Message, Is.EqualTo("Select a card."));
            Assert.That(payload.OnCardConfirmed, Is.SameAs(onCardConfirmed));
        }

        [Test]
        public void ShowCardSelectAsync_PassesHiddenPriceForCardRemoval()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.CardSelect);

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowCardSelectAsync(
                new BattleCardSelectDialogParam(
                    snapshot.Shop.Gold,
                    Array.Empty<RuntimeCard>(),
                    CardSelectMode.CardRemoval,
                    false,
                    new Dictionary<int, int>(),
                    new Dictionary<int, RuntimeCard>(),
                    string.Empty,
                    null),
                CancellationToken.None).GetAwaiter().GetResult();

            BattleCardSelectDialogParam payload = ExtractPayload<BattleCardSelectDialogParam>(uiService.LastCardSelectDialogParam);
            Assert.That(payload, Is.Not.Null);
            Assert.That(payload.Mode, Is.EqualTo(CardSelectMode.CardRemoval));
            Assert.That(payload.ShowPrice, Is.False);
            Assert.That(payload.OnCardConfirmed, Is.Null);
        }

        [Test]
        public void HostChromeModalDialogs_ToggleHostInteractable()
        {
            FakeUIService uiService = new FakeUIService();
            BattleSceneUiCoordinator coordinator = new BattleSceneUiCoordinator(uiService);
            FakeBattleSceneHostView hostView = new FakeBattleSceneHostView();
            BattleSceneSnapshot snapshot = CreateSnapshot(BattleScenePage.Map);

            coordinator.InitializeAsync(hostView, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowCardPickAsync(snapshot.Reward, CancellationToken.None).GetAwaiter().GetResult();
            coordinator.ShowPotionReplaceAsync(snapshot.PotionReplace, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(hostView.SetHostChromeInteractableCallCount, Is.EqualTo(5));
            Assert.That(hostView.LastHostChromeInteractable, Is.True);
        }

        private static BattleSceneSnapshot CreateSnapshot(BattleScenePage page)
        {
            BattleSceneSnapshotBuilder builder = BattleTestData.Snapshot(page);
            return builder.Build();
        }

        private static RuntimeCard CreateCard(int id, string displayName, int cost)
        {
            RuntimeCardBuilder builder = BattleTestData.Card(id);
            builder.DisplayName = displayName;
            builder.Cost = cost;
            return builder.Build();
        }

        private static BattleMapSnapshot CreateExtendedMapSnapshot()
        {
            RuntimeMapNodeBuilder firstNodeBuilder = BattleTestData.MapNode(5301);
            firstNodeBuilder.NextNodeIndices = new[] { 1 };
            RuntimeMapNodeBuilder secondNodeBuilder = BattleTestData.MapNode(5302);
            secondNodeBuilder.Floor = 2;
            return new BattleMapSnapshot(
                nodes: new[] { firstNodeBuilder.Build(), secondNodeBuilder.Build() },
                availableNodeIndices: new[] { 1 },
                mapMessage: "extended map",
                currentFloor: 2,
                totalFloors: 4,
                currentNodeIndex: 0,
                mapRouteNodeIndices: new[] { 0 },
                nodeLayouts: new[]
                {
                    new MapNodeLayout(0, 0f, 0f, 1),
                    new MapNodeLayout(1, 0.5f, 1f, 2)
                });
        }

        private static T ExtractPayload<T>(UIDialogOpenParam param) where T : class
        {
            if (param == null)
            {
                return null;
            }

            System.Reflection.PropertyInfo property =
                typeof(UIDialogOpenParam).GetProperty("Payload")
                ?? typeof(UIDialogOpenParam).GetProperty("Param");
            if (property != null)
            {
                return property.GetValue(param) as T;
            }

            System.Reflection.FieldInfo field =
                typeof(UIDialogOpenParam).GetField("Payload")
                ?? typeof(UIDialogOpenParam).GetField("Param");
            return field?.GetValue(param) as T;
        }

        private sealed class FakeBattleSceneHostView : IBattleSceneHostView
        {
            public IBattlePageView BattlePageView => null;
            public bool IsBattleVisible { get; private set; }
            public bool IsSaveQuitVisible { get; private set; }
            public bool LastHostChromeInteractable { get; private set; } = true;
            public int SetHostChromeInteractableCallCount { get; private set; }

            public void BuildOwnedRelics(System.Collections.Generic.IReadOnlyList<MultiIconViewModel> relics, Action<int> onClicked)
            {
            }

            public void SetOwnedRelicHint(string message, int selectedIndex)
            {
            }

            public void ClearOwnedRelics()
            {
            }

            public void BuildOwnedPotions(System.Collections.Generic.IReadOnlyList<MultiIconViewModel> potions, int capacity, Action<int> onClicked)
            {
            }

            public void SetOwnedPotionHint(string message, int selectedIndex)
            {
            }

            public void SetOwnedPotionUseVisible(bool visible, Action onClicked)
            {
            }

            public void ClearOwnedPotions()
            {
            }

            public void RenderRunHud(BattleRunHudSnapshot snapshot, int recovery) { }

            public void BindRunHud(Action map, Action deck, Action menu) { }
            public void BindHudOverlay(Action close, Action switchView, bool mapOpen, bool deckOpen) { }
            public void SetRunHudBehindDialog(bool behindDialog, bool aboveDimmer = true) { }
            public void ReleaseRunHud() { }

            public void SetTravelShade(float opacity) { }

            public void SetHostChromeInteractable(bool interactable)
            {
                LastHostChromeInteractable = interactable;
                SetHostChromeInteractableCallCount++;
            }

            public void WireHostBackgroundClick(Action onClicked)
            {
            }

            public void UnwireHostBackgroundClick()
            {
            }

            public void SetBattleVisible(bool visible)
            {
                IsBattleVisible = visible;
            }

            public void ShowRewardBackdrop() => SetBattleVisible(true);

            public void SetSaveQuitVisible(bool visible)
            {
                IsSaveQuitVisible = visible;
            }

            public void WireSaveQuitButton(Action onSaveQuitClicked)
            {
            }

            public void UnwireSaveQuitButton()
            {
            }
        }

        private sealed class FakeUIService : IUIService
        {
            public int ClearStackCallCount { get; private set; }
            public UIDialogOpenParam LastRewardDialogParam { get; private set; }
            public UIDialogOpenParam LastResultDialogParam { get; private set; }
            public UIDialogOpenParam LastShopDialogParam { get; private set; }
            public UIDialogOpenParam LastEventDialogParam { get; private set; }
            public UIDialogOpenParam LastPotionReplaceDialogParam { get; private set; }
            public UIDialogOpenParam LastCardSelectDialogParam { get; private set; }
            public BattleMapPageParam LastMapPageParam { get; private set; }

            public BattleSupplyPage SupplyPage { get; set; }
            public UIPageBase CurrentPage { get; private set; }
            public int PageStackCount => 0;
            public bool IsLoading => false;

            public UniTask InitializeAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask ShowPageAsync<TPage>(object param = null, CancellationToken ct = default) where TPage : UIPageBase
            {
                if (typeof(TPage) == typeof(BattleSupplyPage))
                {
                    CurrentPage = SupplyPage;
                    ((Action<BattleSupplyPage>)param)(SupplyPage);
                }
                else if (typeof(TPage) == typeof(MapPage))
                {
                    LastMapPageParam = param as BattleMapPageParam;
                }

                return UniTask.CompletedTask;
            }

            public UniTask ShowPageAsync(string address, object param = null, CancellationToken ct = default) => UniTask.CompletedTask;
            public UniTask<bool> GoBackAsync(CancellationToken ct = default) => UniTask.FromResult(false);

            public UniTask ClearStackAsync(CancellationToken ct = default)
            {
                CurrentPage = null;
                ClearStackCallCount++;
                return UniTask.CompletedTask;
            }

            public UniTask ShowDialogAsync<TDialog>(object param = null, CancellationToken ct = default) where TDialog : UIDialogBase
            {
                LastResultDialogParam = param as UIDialogOpenParam;
                return UniTask.CompletedTask;
            }

            public UniTask<TResult> ShowDialogAsync<TDialog, TResult>(object param = null, CancellationToken ct = default) where TDialog : UIDialogBase<TResult>
            {
                // 型ごとの受け取り方だけを検証できれば十分なので、結果は常にdefaultを返す
                if (typeof(TDialog) == typeof(RewardDialog))
                {
                    LastRewardDialogParam = param as UIDialogOpenParam;
                }
                else if (typeof(TDialog) == typeof(ShopDialog))
                {
                    LastShopDialogParam = param as UIDialogOpenParam;
                }
                else if (typeof(TDialog) == typeof(EventDialog))
                {
                    LastEventDialogParam = param as UIDialogOpenParam;
                }
                else if (typeof(TDialog) == typeof(CardSelectDialog))
                {
                    LastCardSelectDialogParam = param as UIDialogOpenParam;
                }
                else if (typeof(TDialog) == typeof(PotionReplaceDialog))
                {
                    LastPotionReplaceDialogParam = param as UIDialogOpenParam;
                }

                return UniTask.FromResult(default(TResult));
            }

            public UniTask ShowDialogAsync(string address, object param = null, CancellationToken ct = default) => UniTask.CompletedTask;
            public void ShowToast(string message, float duration = 0f) { }
            public IDisposable ShowLoading(string message = null) => null;
            public void HideLoading() { }

            public void RegisterPageAddress<TPage>(string address) where TPage : UIPageBase { }

            public void RegisterDialogAddress<TDialog>(string address) where TDialog : UIDialogBase { }

            public void Dispose()
            {
            }
        }
    }
}
