using System.Collections.Generic;
using System.IO;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using Dungeon.Runtime.OutGame.Main.Dialog;
using Dungeon.Runtime.OutGame.Main.View;
using Dungeon.Tests.EditMode.Support;
using Game.MasterData.Generated;
using NUnit.Framework;
using TFramework.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dungeon.Tests.EditMode
{
    /// <summary>
    /// BattleUIprefab命名・継承・Addressables整合性テストクラス
    /// </summary>
    [TestFixture]
    public sealed class BattleUiPrefabConsistencyTests
    {
        [Test]
        public void TravelShade_CoversViewportBehindHeaderAndStartsHidden()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("BattleSupplyHudView"));
            var binding = new SerializedObject(hud.GetComponent<BattleSupplyHudView>());
            var shade = (UnityEngine.UI.Image)binding.FindProperty("_travelShade").objectReferenceValue;
            Assert.That(shade.enabled, Is.False);
            Assert.That(shade.raycastTarget, Is.True);
            Assert.That(shade.transform, Is.EqualTo(hud.transform.GetChild(0)));
            Assert.That(shade.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(shade.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(shade.rectTransform.sizeDelta, Is.EqualTo(Vector2.zero));
        }

        [TestCase("MapPage", false)]
        [TestCase("EventDialog", false)]
        [TestCase("TreasureDialog", false)]
        [TestCase("BattleSupplyPage", false)]
        [TestCase("CardSelectDialog", false)]
        [TestCase("ShopDialog", true)]
        [TestCase("RewardDialog", false)]
        [TestCase("CardPickDialog", false)]
        [TestCase("PotionReplaceDialog", false)]
        [TestCase("ResultDialog", false)]
        public void RunWindow_HasMotionTargetAndInputGroup(string name, bool popup)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name));
            var motion = prefab.GetComponent<RunWindowMotion>();
            Assert.That(motion, Is.Not.Null);
            Assert.That(prefab.GetComponent<CanvasGroup>(), Is.Not.Null);
            var settings = new SerializedObject(motion);
            Assert.That(settings.FindProperty("_panel").objectReferenceValue, Is.Not.Null);
            Assert.That(settings.FindProperty("_popup").boolValue, Is.EqualTo(popup));
        }

        private static string PrefabPath(string name)
        {
            if (name == "CommonDialog") return $"{CommonUiFolder}/Dialog/{name}.prefab";
            if (name == "CommonPage") return $"{CommonUiFolder}/Page/{name}.prefab";
            if (name == "MultiIcon" || name == "CardIcon" || name == "RelicIcon" || name == "PotionIcon" || name == "ResourceIcon")
                return $"{CommonUiFolder}/MultiIcon/{name}.prefab";
            return $"{UiFolder}/{name}.prefab";
        }

        private const string UiFolder = "Assets/Prefabs/InGame/UI";
        private const string CommonUiFolder = "Assets/Prefabs/Common/UI";
        private const string AddressGroupPath = "Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset";
        private const string RewardGold25Label = "+25 Gold";
        private const string PickCardLabel = "Pick a Card";
        private const string CardPickedLabel = "Card Picked";

        [TestCase("CommonPage", false, null)]
        [TestCase("CommonDialog", false, null)]
        [TestCase("MapPage", true, "CommonPage")]
        [TestCase("RewardDialog", true, "CommonDialog")]
        [TestCase("CardPickDialog", true, "CommonDialog")]
        [TestCase("BattleSupplyPage", true, "CommonPage")]
        [TestCase("ResultDialog", true, "CommonDialog")]
        [TestCase("ShopDialog", true, "CommonDialog")]
        [TestCase("CardSelectDialog", true, "CommonDialog")]
        [TestCase("PileInspectDialog", true, "CommonDialog")]
        [TestCase("PotionReplaceDialog", true, "CommonDialog")]
        [TestCase("RunMenuDialog", true, "CommonDialog")]
        [TestCase("MultiIcon", false, null)]
        [TestCase("CardIcon", true, "MultiIcon")]
        [TestCase("RelicIcon", true, "MultiIcon")]
        [TestCase("PotionIcon", true, "MultiIcon")]
        [TestCase("ResourceIcon", true, "MultiIcon")]
        public void Prefabs_FollowNamingAndVariantRules(string prefabName, bool shouldBeVariant, string parentPrefabName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName));

            Assert.That(prefab, Is.Not.Null, $"{prefabName}.prefab is missing.");
            Assert.That(prefab.name, Is.EqualTo(prefabName));
            Assert.That(prefab.name.EndsWith("View"), Is.False);
            Assert.That(PrefabUtility.IsPartOfPrefabAsset(prefab), Is.True);
            Assert.That(PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant, Is.EqualTo(shouldBeVariant));

            if (!shouldBeVariant)
            {
                return;
            }

            Object parentPrefab = PrefabUtility.GetCorrespondingObjectFromSource(prefab);
            Assert.That(parentPrefab, Is.Not.Null, $"{prefabName} should inherit from {parentPrefabName}.");
            Assert.That(AssetDatabase.GetAssetPath(parentPrefab), Is.EqualTo(PrefabPath(parentPrefabName)));
        }

        [Test]
        public void BattleUiPrefabs_HaveExpectedComponentsAndAddresses()
        {
            AssertPrefabContainsComponent<MapPage>("MapPage");
            AssertPrefabContainsComponent<RewardDialog>("RewardDialog");
            AssertPrefabContainsComponent<CardPickDialog>("CardPickDialog");
            AssertPrefabContainsComponent<BattleSupplyPage>("BattleSupplyPage");
            AssertPrefabContainsComponent<ResultDialog>("ResultDialog");
            AssertPrefabContainsComponent<ShopDialog>("ShopDialog");
            AssertPrefabContainsComponent<CardSelectDialog>("CardSelectDialog");
            AssertPrefabContainsComponent<PileInspectDialog>("PileInspectDialog");
            AssertPrefabContainsComponent<PotionReplaceDialog>("PotionReplaceDialog");
            AssertPrefabContainsComponent<RunMenuDialog>("RunMenuDialog");

            GameObject mapPagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/MapPage.prefab");
            MapPage mapPageComponent = mapPagePrefab.GetComponent<MapPage>();
            SerializedObject serialized = new SerializedObject(mapPageComponent);
            Assert.That(serialized.FindProperty("_pageAddress").stringValue, Is.EqualTo(BattleUiAddressCatalog.MapPage));
            Assert.That(serialized.FindProperty("_nodeRoot").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_battleNodeButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_eliteNodeButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_eventNodeButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_restNodeButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_bossNodeButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_stateText").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void RewardDialog_HasGoldRewardIconReference()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            RewardDialog rewardDialog = prefab.GetComponent<RewardDialog>();

            SerializedObject serialized = new SerializedObject(rewardDialog);
            Assert.That(serialized.FindProperty("_rewardRoot").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_rewardButtonTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_continueButton").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void RewardDialog_HidesCardPickedWhenNoCardChoicesExist()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                BattleRewardSnapshot snapshot = new BattleRewardSnapshot(
                    rewardChoices: System.Array.Empty<RuntimeRewardEntry>(),
                    cardRewardPicked: true,
                    battleGoldReward: 25);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(new BattleRewardDialogParam(snapshot), System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                List<string> labels = GetRewardRowLabels(dialog);
                Assert.That(labels, Does.Contain(RewardGold25Label));
                Assert.That(labels, Does.Not.Contain(CardPickedLabel));
                Assert.That(labels, Does.Not.Contain(PickCardLabel));
                AssertFixedRewardViewport(dialog, overflows: false);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void RewardDialog_KeepsFullPanelAfterAllRewardsAreClaimed()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                RuntimeCard card = CreateCard(1001, "Strike", 1);
                RuntimeRewardEntry rewardEntry = new RuntimeRewardEntry(
                    RewardType.Card,
                    card.Id,
                    card,
                    null,
                    null,
                    10,
                    1,
                    99);
                BattleRewardSnapshot snapshot = new BattleRewardSnapshot(
                    rewardChoices: new[] { rewardEntry },
                    cardRewardPicked: true,
                    goldClaimed: true);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(new BattleRewardDialogParam(snapshot), System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                List<string> labels = GetRewardRowLabels(dialog);
                Assert.That(labels, Is.Empty);
                Assert.That(ReadText(GetSerializedReference<Component>(dialog, "_continueLabel")), Is.EqualTo("Proceed"));
                AssertFixedRewardViewport(dialog, overflows: false);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void RewardDialog_RefreshesInPlaceForClaimsAndClosesForCardPick()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                RuntimeCard card = CreateCard(1001, "Strike", 1);
                RuntimeRewardEntry choice = new RuntimeRewardEntry(RewardType.Card, card.Id, card, null, null, 10, 1, 99);
                RuntimePotion potion = new RuntimePotion(7, "potion_prism_blast", "Prism Blast", "", "", "", "",
                    CardRarity.Rare, default, default, null);
                RuntimeRelic relic = new RuntimeRelic(1, "echo", "Echo Bell", "", "", "", "relic_art_echo_vessel", CardRarity.Uncommon);
                bool goldClaimed = false;
                bool potionClaimed = false;
                bool relicClaimed = false;
                List<RewardDialogActionType> claimedActions = new List<RewardDialogActionType>();

                BattleRewardSnapshot BuildSnapshot() => new BattleRewardSnapshot(
                    rewardChoices: new[] { choice },
                    goldClaimed: goldClaimed,
                    battleGoldReward: goldClaimed ? 0 : 25,
                    potionDropped: true,
                    potionClaimed: potionClaimed,
                    pendingPotionReward: potionClaimed ? null : potion,
                    relicDropped: true,
                    relicClaimed: relicClaimed,
                    pendingRelicReward: relicClaimed ? null : relic);

                BattleRewardDialogParam param = new BattleRewardDialogParam(
                    BuildSnapshot(),
                    onRewardClaimed: action =>
                    {
                        claimedActions.Add(action);
                        switch (action)
                        {
                            case RewardDialogActionType.ClaimGold:
                                goldClaimed = true;
                                break;
                            case RewardDialogActionType.ClaimPotion:
                                potionClaimed = true;
                                break;
                            case RewardDialogActionType.ClaimRelic:
                                relicClaimed = true;
                                break;
                        }

                        return BuildSnapshot();
                    });

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();
                Cysharp.Threading.Tasks.UniTask<RewardDialogResult> resultTask =
                    dialog.WaitForResultAsync(System.Threading.CancellationToken.None);

                Assert.That(GetRewardRowLabels(dialog), Is.EqualTo(new[] { "+25 Gold", "Pick a Card", "Prism Blast", "Echo Bell" }));

                InvokeRewardRow(dialog, "+25 Gold");
                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Pending));
                Assert.That(GetRewardRowLabels(dialog), Is.EqualTo(new[] { "Pick a Card", "Prism Blast", "Echo Bell" }));

                InvokeRewardRow(dialog, "Prism Blast");
                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Pending));
                Assert.That(GetRewardRowLabels(dialog), Is.EqualTo(new[] { "Pick a Card", "Echo Bell" }));

                InvokeRewardRow(dialog, "Echo Bell");
                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Pending));
                Assert.That(GetRewardRowLabels(dialog), Is.EqualTo(new[] { "Pick a Card" }));
                Assert.That(claimedActions, Is.EqualTo(new[]
                {
                    RewardDialogActionType.ClaimGold,
                    RewardDialogActionType.ClaimPotion,
                    RewardDialogActionType.ClaimRelic
                }));

                InvokeRewardRow(dialog, "Pick a Card");
                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Succeeded));
                Assert.That(resultTask.GetAwaiter().GetResult().Action, Is.EqualTo(RewardDialogActionType.PickCard));
                Assert.That(claimedActions, Has.Count.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void RewardDialog_UpdatesContinueToProceedAfterLastRewardClaimedInPlace()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                BattleRewardSnapshot initial = new BattleRewardSnapshot(
                    rewardChoices: System.Array.Empty<RuntimeRewardEntry>(),
                    battleGoldReward: 25);
                BattleRewardDialogParam param = new BattleRewardDialogParam(
                    initial,
                    onRewardClaimed: _ => new BattleRewardSnapshot(
                        rewardChoices: System.Array.Empty<RuntimeRewardEntry>(),
                        goldClaimed: true));

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();
                Cysharp.Threading.Tasks.UniTask<RewardDialogResult> resultTask =
                    dialog.WaitForResultAsync(System.Threading.CancellationToken.None);

                Component continueLabel = GetSerializedReference<Component>(dialog, "_continueLabel");
                Assert.That(ReadText(continueLabel), Is.EqualTo("Skip Rewards"));

                InvokeRewardRow(dialog, "+25 Gold");

                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Pending));
                Assert.That(GetRewardRowLabels(dialog), Is.Empty);
                Assert.That(ReadText(continueLabel), Is.EqualTo("Proceed"));

                InvokeButton(GetSerializedReference<Button>(dialog, "_continueButton"));
                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Succeeded));
                Assert.That(resultTask.GetAwaiter().GetResult().Action, Is.EqualTo(RewardDialogActionType.Continue));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void RewardDialog_ClosesWhenClaimCallbackReturnsNull()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                RuntimePotion potion = new RuntimePotion(7, "potion_prism_blast", "Prism Blast", "", "", "", "",
                    CardRarity.Rare, default, default, null);
                BattleRewardSnapshot snapshot = new BattleRewardSnapshot(
                    rewardChoices: System.Array.Empty<RuntimeRewardEntry>(),
                    potionDropped: true,
                    pendingPotionReward: potion);
                BattleRewardDialogParam param = new BattleRewardDialogParam(snapshot, onRewardClaimed: _ => null);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();
                Cysharp.Threading.Tasks.UniTask<RewardDialogResult> resultTask =
                    dialog.WaitForResultAsync(System.Threading.CancellationToken.None);

                InvokeRewardRow(dialog, "Prism Blast");

                Assert.That(resultTask.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Succeeded));
                Assert.That(resultTask.GetAwaiter().GetResult().Action, Is.EqualTo(RewardDialogActionType.ClaimPotion));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RewardDialog_EnablesScrollOnlyPastFourRows(bool withExtraRow)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/RewardDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RewardDialog dialog = instance.GetComponent<RewardDialog>();
                RuntimeCard card = CreateCard(1001, "Strike", 1);
                var choice = new RuntimeRewardEntry(RewardType.Card, card.Id, card, null, null, 10, 1, 99);
                var potion = new RuntimePotion(7, "potion_prism_blast", "Prism Blast", "", "", "", "",
                    CardRarity.Rare, default, default, null);
                var relic = new RuntimeRelic(1, "echo", "Echo Bell", "", "", "", "relic_art_echo_vessel", CardRarity.Uncommon);
                var reward = new BattleRewardSnapshot(new[] { choice }, battleGoldReward: 14,
                    pendingPotionReward: potion, pendingRelicReward: relic);
                var scroll = GetSerializedReference<ScrollRect>(dialog, "_rewardScroll");
                if (withExtraRow)
                {
                    var template = GetSerializedReference<BattleOptionButtonView>(dialog, "_rewardButtonTemplate");
                    var extra = Object.Instantiate(template, scroll.content);
                    extra.gameObject.SetActive(true);
                }

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(new BattleRewardDialogParam(reward), System.Threading.CancellationToken.None)
                    .GetAwaiter().GetResult();

                var rows = dialog.GetComponentsInChildren<BattleOptionButtonView>();
                Assert.That(rows, Has.Length.EqualTo(withExtraRow ? 5 : 4));
                Assert.That(dialog.CanvasGroup.alpha, Is.Zero);
                Assert.That(dialog.CanvasGroup.blocksRaycasts, Is.False);
                AssertFixedRewardViewport(dialog, withExtraRow);
                for (int i = 0; i < rows.Length; i++)
                {
                    var rect = (RectTransform)rows[i].transform;
                    Assert.That(rect.rect.height, Is.EqualTo(100).Within(.01));
                    Assert.That(rect.anchoredPosition.y, Is.EqualTo(-8 - 118 * i).Within(.01));
                }
                for (int i = withExtraRow ? 1 : 0; i < rows.Length; i++)
                {
                    MultiIconView badge = rows[i].GetComponentInChildren<MultiIconView>();
                    Assert.That(badge != null, Is.EqualTo(i >= rows.Length - 2));
                    Image icon = badge != null ? GetSerializedReference<Image>(badge, "_artImage")
                        : rows[i].transform.Find("Icon").GetComponent<Image>();
                    Assert.That(icon.sprite, Is.Not.Null);
                }

                Assert.That(scroll.content.anchoredPosition.y, Is.Zero.Within(.01));
                scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down });
                Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(withExtraRow ? 118 : 0).Within(.01));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void AssertFixedRewardViewport(RewardDialog dialog, bool overflows)
        {
            var scroll = GetSerializedReference<ScrollRect>(dialog, "_rewardScroll");
            Assert.That(((RectTransform)scroll.viewport.parent).rect.height, Is.EqualTo(581).Within(.01));
            Assert.That(scroll.viewport.rect.height, Is.EqualTo(470).Within(.01));
            Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(scroll.enabled, Is.EqualTo(overflows));
            Assert.That(scroll.verticalScrollbar.gameObject.activeSelf, Is.EqualTo(overflows));
        }

        [Test]
        public void ShopPageAndDialog_KeepStockAndPurchaseContentsSeparate()
        {
            GameObject page = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/BattleSupplyPage.prefab");
            var shop = page.GetComponentInChildren<BattleShopView>(true);
            var shopView = new SerializedObject(shop);
            foreach (string field in new[] { "_leaveButton", "_cardRemovalButton", "_cardRemovalPriceText",
                         "_shopItemsContainer", "_shopItemTemplate" })
                Assert.That(shopView.FindProperty(field).objectReferenceValue, Is.Not.Null, field);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/ShopDialog.prefab");
            var dialog = new SerializedObject(prefab.GetComponent<ShopDialog>());
            foreach (string field in new[] { "_buy", "_backToShop", "_detailCardRoot", "_detailIcon", "_detailPrice" })
                Assert.That(dialog.FindProperty(field).objectReferenceValue, Is.Not.Null, field);

            Assert.That(prefab.GetComponentInChildren<BattleShopView>(true), Is.Null);
            Assert.That(prefab.GetComponentInChildren<BattleSupplyHudView>(true), Is.Null);
            Assert.That(prefab.GetComponent<Image>().color.a, Is.InRange(0.1f, 0.95f));
            Assert.That(page.GetComponentInChildren<BattleSupplyHudView>(true), Is.Null);
        }

        [Test]
        public void BattleShopItemViewPrefab_HasSerializedViewReferences()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/BattleShopItemView.prefab");
            BattleShopItemView shopItemView = prefab.GetComponent<BattleShopItemView>();

            Assert.That(shopItemView, Is.Not.Null);

            SerializedObject serialized = new SerializedObject(shopItemView);
            Assert.That(serialized.FindProperty("_button").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_iconView").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_priceText").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void CardSelectDialog_HasSerializedViewReferences()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/CardSelectDialog.prefab");
            CardSelectDialog cardSelectDialog = prefab.GetComponent<CardSelectDialog>();
            Assert.That(prefab.GetComponentInChildren<BattleSupplyStationView>(true), Is.Null);
            Assert.That(prefab.GetComponentInChildren<BattleSupplyHudView>(true), Is.Null);
            Assert.That(prefab.GetComponent<Image>().color.a, Is.InRange(0.1f, 0.95f));

            SerializedObject serialized = new SerializedObject(cardSelectDialog);
            Assert.That(serialized.FindProperty("_cancelButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_previewCancelButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_confirmButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_messageText").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_cardContainer").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_previewContainer").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_cardTemplate").objectReferenceValue, Is.Not.Null);
        }

        [TestCase(1, 1, 1, true)]
        [TestCase(3, 6, 6, false)]
        [TestCase(9, 10, 10, false)]
        [TestCase(10, 10, 10, true)]
        [TestCase(14, 15, 10, false)]
        public void RunHud_ShowsOneStopPerFloorAndReservesBoss(int floor, int total, int count, bool boss)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("BattleSupplyHudView"));
            var instance = Object.Instantiate(prefab);
            try
            {
                var hud = instance.GetComponent<BattleSupplyHudView>();
                hud.Apply(new BattleRunHudSnapshot(floor, total, 64, 80, 99, 12));
                var route = instance.GetComponentInChildren<RunRouteGraphic>();
                Assert.That(route.Count, Is.EqualTo(count));
                Assert.That(route.AtBoss, Is.EqualTo(boss));
                Assert.That(route.transform.Find("Current").gameObject.activeSelf, Is.EqualTo(!boss));
                Assert.That(ReadText(GetSerializedReference<Component>(hud, "_deckCount")), Is.EqualTo("12"));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(62)]
        [TestCase(80)]
        public void RunHud_HealthUsesRoundedLeftAnchoredWidth(int hp)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("BattleSupplyHudView")));
            try
            {
                var hud = instance.GetComponent<BattleSupplyHudView>();
                hud.Apply(new BattleRunHudSnapshot(1, 8, hp, 80, 0, 12));
                var fill = GetSerializedReference<Image>(hud, "_healthFill");
                var track = (RectTransform)fill.transform.parent;
                Assert.That(fill.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(fill.rectTransform.pivot.x, Is.Zero);
                Assert.That(fill.rectTransform.anchoredPosition.x, Is.Zero);
                Assert.That(fill.enabled, Is.EqualTo(hp > 0));
                Assert.That(fill.rectTransform.rect.width, Is.EqualTo(track.rect.width * hp / 80f).Within(.01f));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void PileInspectDialog_HasSerializedViewReferences()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/PileInspectDialog.prefab");
            PileInspectDialog pileInspectDialog = prefab.GetComponent<PileInspectDialog>();

            SerializedObject serialized = new SerializedObject(pileInspectDialog);
            Assert.That(serialized.FindProperty("_titleText").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_cardRoot").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_cardTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_closeButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("_backgroundAreaButton").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void PotionReplaceDialog_HasSerializedViewReferences()
        {
            GameObject replacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/PotionReplaceDialog.prefab");
            PotionReplaceDialog replaceDialog = replacePrefab.GetComponent<PotionReplaceDialog>();
            SerializedObject replaceSerialized = new SerializedObject(replaceDialog);
            Assert.That(replaceSerialized.FindProperty("_ownedPotionRoot").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_ownedPotionTemplate").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_offeredPotionView").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_ownedPotionScroll").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_detailPanel").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_detailText").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_cancelButton").objectReferenceValue, Is.Not.Null);
            Assert.That(replaceSerialized.FindProperty("_confirmButton").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void CardIconPrefabs_HaveExpectedComponents()
        {
            AssertPrefabContainsComponent<MultiIconView>("MultiIcon");
            AssertPrefabContainsComponent<CardIconView>("CardIcon");
            AssertPrefabContainsComponent<MultiIconView>("RelicIcon");
            AssertPrefabContainsComponent<MultiIconView>("PotionIcon");
            AssertPrefabContainsComponent<MultiIconView>("ResourceIcon");
        }

        [Test]
        public void CardIcon_PriceFooter_RespondsToVisibilityFlag()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("CardIcon"));
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                CardIconView cardIcon = instance.GetComponent<CardIconView>();
                SerializedObject serialized = new SerializedObject(cardIcon);
                Component footerText = serialized.FindProperty("_quantityText").objectReferenceValue as Component;
                RuntimeCard card = new RuntimeCard(
                    1001,
                    "strike",
                    "Strike",
                    string.Empty,
                    "Deal damage.",
                    string.Empty,
                    string.Empty,
                    1,
                    CardType.Attack,
                    CardRarity.Common,
                    CharacterArchetype.MeleeExplorer,
                    System.Array.Empty<RuntimeCardEffect>());

                Assert.That(footerText, Is.Not.Null);

                cardIcon.Bind(
                    BattleIconViewModelFactory.CreateCard(card, true, true, false, 25, true),
                    null);
                SerializedObject footerSerialized = new SerializedObject(footerText);
                footerSerialized.Update();
                Assert.That(footerText.gameObject.activeSelf, Is.True);
                Assert.That(footerSerialized.FindProperty("m_text").stringValue, Is.EqualTo("25"));

                cardIcon.Bind(
                    BattleIconViewModelFactory.CreateCard(card, true, true, false, 0, false),
                    null);
                footerSerialized.Update();
                Assert.That(footerText.gameObject.activeSelf, Is.False);
                Assert.That(footerSerialized.FindProperty("m_text").stringValue, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CardSelectDialog_UpgradeSelectionPreviewsBeforeConfirming()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/CardSelectDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RuntimeCard strike = CreateCard(1001, "Strike", 1, 1002);
                var strikePlus = new RuntimeCard(1002, "strike_plus", "Strike+", "", "", "", "", 1,
                    CardType.Attack, CardRarity.Basic, default, null, isUpgraded: true, exhaustsOnPlay: true);
                RuntimeCard guard = CreateCard(1003, "Guard", 1, 1004);
                RuntimeCard guardPlus = CreateCard(1004, "Guard+", 1);
                CardSelectDialog dialog = instance.GetComponent<CardSelectDialog>();
                int confirmCount = 0;
                BattleCardSelectDialogParam param = new BattleCardSelectDialogParam(
                    100,
                    new[] { strike, guard },
                    CardSelectMode.Upgrade,
                    true,
                    new System.Collections.Generic.Dictionary<int, int> { { strike.Id, 25 }, { guard.Id, 25 } },
                    new System.Collections.Generic.Dictionary<int, RuntimeCard> { { strike.Id, strikePlus }, { guard.Id, guardPlus } },
                    string.Empty,
                    card =>
                    {
                        confirmCount++;
                        Assert.That(card.Id, Is.EqualTo(strike.Id));
                        return new BattleCardSelectDialogRefreshData(
                            new[] { guard },
                            new System.Collections.Generic.Dictionary<int, int> { { guard.Id, 25 } },
                            new System.Collections.Generic.Dictionary<int, RuntimeCard> { { guard.Id, guardPlus } },
                            75,
                            "Upgrade done. Strike -> Strike+ (-25 Gold). Gold 75");
                    });

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                System.Collections.IList beforeViews = GetCardViews(dialog);
                Button cancelButton = GetSerializedReference<Button>(dialog, "_cancelButton");
                Button previewCancelButton = GetSerializedReference<Button>(dialog, "_previewCancelButton");
                Button confirmButton = GetSerializedReference<Button>(dialog, "_confirmButton");
                Assert.That(beforeViews.Count, Is.EqualTo(2));
                Assert.That(confirmButton.interactable, Is.False);
                Assert.That(confirmButton.gameObject.activeSelf, Is.False);
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.False);
                Assert.That(cancelButton.interactable, Is.True);

                InvokeButton((Component)beforeViews[0]);

                var keywords = dialog.GetComponentsInChildren<KeywordTooltip>();
                Assert.That(keywords, Has.Length.EqualTo(1));
                Assert.That(ReadText(GetSerializedReference<Component>(keywords[0], "_titleText")), Is.EqualTo("廃棄"));

                Assert.That(confirmCount, Is.EqualTo(0));
                Assert.That(GetCardViews(dialog).Count, Is.EqualTo(2));
                Assert.That(GetPreviewCardViews(dialog).Count, Is.EqualTo(2));
                Assert.That(cancelButton.interactable, Is.False);
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.True);
                Assert.That(previewCancelButton.interactable, Is.True);
                Assert.That(confirmButton.gameObject.activeSelf, Is.True);
                Assert.That(confirmButton.interactable, Is.True);

                InvokeButton(confirmButton);

                System.Collections.IList afterViews = GetCardViews(dialog);
                Component messageText = GetSerializedReference<Component>(dialog, "_messageText");

                Assert.That(confirmCount, Is.EqualTo(1));
                Assert.That(afterViews.Count, Is.EqualTo(1));
                Assert.That(GetPreviewCardViews(dialog).Count, Is.EqualTo(0));
                Assert.That(cancelButton.interactable, Is.True);
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.False);
                Assert.That(confirmButton.gameObject.activeSelf, Is.False);
                Assert.That(confirmButton.interactable, Is.False);
                Assert.That(ReadText(messageText), Does.Contain("Strike -> Strike+"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CardSelectDialog_UpgradePreviewLocksBackgroundSelection()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/CardSelectDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RuntimeCard firstStrike = CreateCard(1001, "Strike", 1, 1002);
                RuntimeCard secondStrike = CreateCard(1001, "Strike", 1, 1002);
                RuntimeCard guard = CreateCard(1003, "Guard", 1, 1004);
                RuntimeCard strikePlus = CreateCard(1002, "Strike+", 1);
                RuntimeCard guardPlus = CreateCard(1004, "Guard+", 1);
                CardSelectDialog dialog = instance.GetComponent<CardSelectDialog>();
                BattleCardSelectDialogParam param = new BattleCardSelectDialogParam(
                    100,
                    new[] { firstStrike, secondStrike, guard },
                    CardSelectMode.Upgrade,
                    true,
                    new System.Collections.Generic.Dictionary<int, int> { { firstStrike.Id, 25 }, { guard.Id, 25 } },
                    new System.Collections.Generic.Dictionary<int, RuntimeCard> { { firstStrike.Id, strikePlus }, { guard.Id, guardPlus } },
                    "Select a card to upgrade.",
                    _ => null);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                System.Collections.IList beforeViews = GetCardViews(dialog);
                Assert.That(beforeViews.Count, Is.EqualTo(3));

                InvokeButton((Component)beforeViews[1]);

                System.Collections.IList previewViews = GetCardViews(dialog);
                Assert.That(IsCardSelected((Component)previewViews[0]), Is.False);
                Assert.That(IsCardSelected((Component)previewViews[1]), Is.True);
                Assert.That(IsCardSelected((Component)previewViews[2]), Is.False);
                Assert.That(IsButtonInteractable((Component)previewViews[0]), Is.False);
                Assert.That(IsButtonInteractable((Component)previewViews[1]), Is.False);
                Assert.That(IsButtonInteractable((Component)previewViews[2]), Is.False);

                InvokeButton((Component)previewViews[2]);

                System.Collections.IList lockedViews = GetCardViews(dialog);
                Assert.That(IsCardSelected((Component)lockedViews[0]), Is.False);
                Assert.That(IsCardSelected((Component)lockedViews[1]), Is.True);
                Assert.That(IsCardSelected((Component)lockedViews[2]), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CardSelectDialog_PreviewCancelClosesPreviewBeforeDialog()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/CardSelectDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RuntimeCard strike = CreateCard(1001, "Strike", 1, 1002);
                RuntimeCard strikePlus = CreateCard(1002, "Strike+", 1);
                CardSelectDialog dialog = instance.GetComponent<CardSelectDialog>();
                BattleCardSelectDialogParam param = new BattleCardSelectDialogParam(
                    100,
                    new[] { strike },
                    CardSelectMode.Upgrade,
                    true,
                    new System.Collections.Generic.Dictionary<int, int> { { strike.Id, 25 } },
                    new System.Collections.Generic.Dictionary<int, RuntimeCard> { { strike.Id, strikePlus } },
                    "Select a card to upgrade.",
                    _ => null);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                System.Collections.IList beforeViews = GetCardViews(dialog);
                Button cancelButton = GetSerializedReference<Button>(dialog, "_cancelButton");
                Button previewCancelButton = GetSerializedReference<Button>(dialog, "_previewCancelButton");
                Button confirmButton = GetSerializedReference<Button>(dialog, "_confirmButton");
                Component messageText = GetSerializedReference<Component>(dialog, "_messageText");

                InvokeButton((Component)beforeViews[0]);
                Assert.That(GetPreviewCardViews(dialog).Count, Is.EqualTo(2));
                Assert.That(IsButtonInteractable((Component)GetCardViews(dialog)[0]), Is.False);
                Assert.That(cancelButton.interactable, Is.False);
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.True);

                InvokeButton(previewCancelButton);

                System.Collections.IList afterCancelViews = GetCardViews(dialog);
                Assert.That(GetPreviewCardViews(dialog).Count, Is.EqualTo(0));
                Assert.That(afterCancelViews.Count, Is.EqualTo(1));
                Assert.That(IsCardSelected((Component)afterCancelViews[0]), Is.False);
                Assert.That(IsButtonInteractable((Component)afterCancelViews[0]), Is.True);
                Assert.That(cancelButton.interactable, Is.True);
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.False);
                Assert.That(confirmButton.gameObject.activeSelf, Is.False);
                Assert.That(confirmButton.interactable, Is.False);
                Assert.That(ReadText(messageText), Is.EqualTo("Select a card to upgrade."));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CardSelectDialog_InsufficientGoldShowsPreviewButDisablesConfirm()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/CardSelectDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RuntimeCard strike = CreateCard(1001, "Strike", 1, 1002);
                RuntimeCard strikePlus = CreateCard(1002, "Strike+", 1);
                CardSelectDialog dialog = instance.GetComponent<CardSelectDialog>();
                int confirmCount = 0;
                BattleCardSelectDialogParam param = new BattleCardSelectDialogParam(
                    20,
                    new[] { strike },
                    CardSelectMode.Upgrade,
                    true,
                    new System.Collections.Generic.Dictionary<int, int> { { strike.Id, 25 } },
                    new System.Collections.Generic.Dictionary<int, RuntimeCard> { { strike.Id, strikePlus } },
                    "Select a card to upgrade.",
                    _ =>
                    {
                        confirmCount++;
                        return null;
                    });

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                lifecycle.OnOpened();

                System.Collections.IList beforeViews = GetCardViews(dialog);
                Button confirmButton = GetSerializedReference<Button>(dialog, "_confirmButton");
                Button previewCancelButton = GetSerializedReference<Button>(dialog, "_previewCancelButton");
                Component messageText = GetSerializedReference<Component>(dialog, "_messageText");
                Assert.That(beforeViews.Count, Is.EqualTo(1));

                InvokeButton((Component)beforeViews[0]);

                Assert.That(GetCardViews(dialog).Count, Is.EqualTo(1));
                Assert.That(GetPreviewCardViews(dialog).Count, Is.EqualTo(2));
                Assert.That(previewCancelButton.gameObject.activeSelf, Is.True);
                Assert.That(confirmButton.gameObject.activeSelf, Is.True);
                Assert.That(confirmButton.interactable, Is.False);
                Assert.That(ReadText(GetSerializedReference<Component>(dialog, "_price")), Is.EqualTo("25"));
                Assert.That(ReadText(messageText), Is.EqualTo("Not enough gold."));

                InvokeButton(confirmButton);

                Assert.That(confirmCount, Is.EqualTo(0));
                Assert.That(GetCardViews(dialog).Count, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase("Suspend", RunMenuAction.Suspend)]
        [TestCase("Abandon", RunMenuAction.Abandon)]
        public void RunMenu_RequiresConfirmationAndKeepsAudioChanges(string button, RunMenuAction expected)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("RunMenuDialog")));
            var dialog = instance.GetComponent<RunMenuDialog>();
            IUIDialog lifecycle = dialog;
            try
            {
                int musicChanges = 0;
                int soundChanges = 0;
                var param = new RunMenuParam(null, true, false, on => musicChanges++, on => soundChanges++);
                lifecycle.OnPreOpenAsync(param, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                var result = dialog.WaitForResultAsync();
                var content = dialog.GetComponent<BattleViewportFitter>().Content;
                var sheet = content.Find("Sheet");
                var confirm = content.Find("Confirmation");
                var music = sheet.Find("Audio/BgmToggle").GetComponent<Toggle>();
                var sound = sheet.Find("Audio/SoundEffectToggle").GetComponent<Toggle>();
                music.isOn = false;
                sound.isOn = true;
                sheet.Find(button).GetComponent<Button>().onClick.Invoke();
                Assert.That(result.Status, Is.EqualTo(Cysharp.Threading.Tasks.UniTaskStatus.Pending));
                confirm.Find("Back").GetComponent<Button>().onClick.Invoke();
                Assert.That(music.isOn, Is.False);
                Assert.That(sound.isOn, Is.True);
                Assert.That(musicChanges, Is.EqualTo(1));
                Assert.That(soundChanges, Is.EqualTo(1));
                sheet.Find(button).GetComponent<Button>().onClick.Invoke();
                confirm.Find("Accept").GetComponent<Button>().onClick.Invoke();
                Assert.That(result.GetAwaiter().GetResult(), Is.EqualTo(expected));
            }
            finally
            {
                lifecycle.OnClosed();
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase("EventDialog")]
        [TestCase("ResultDialog")]
        [TestCase("PotionReplaceDialog")]
        public void Dialog_FirstFrameHasSnapshotContent(string name)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name)));
            try
            {
                IUIDialog lifecycle = instance.GetComponent<IUIDialog>();
                var token = System.Threading.CancellationToken.None;
                if (lifecycle is EventDialog evt)
                {
                    var snapshot = new BattleEventSnapshot(new RuntimeEvent(1, "Fountain", "", "", "",
                        new[] { new RuntimeEventChoice(1, "Drink", EffectType.GainGold, 1) }));
                    lifecycle.OnPreOpenAsync(new BattleEventDialogParam(snapshot), token).GetAwaiter().GetResult();
                    Transform choices = GetSerializedReference<Transform>(evt, "_choicesContainer");
                    Assert.That(choices.GetComponentsInChildren<Button>(), Has.Length.EqualTo(1));
                    Assert.That(ReadText(choices.GetComponentsInChildren<Button>()[0].transform.Find("Label").GetComponent("TFTextUGUI")), Is.EqualTo("Drink"));
                }
                else if (lifecycle is ResultDialog result)
                {
                    lifecycle.OnPreOpenAsync(new BattleResultDialogParam(new BattleResultSnapshot(victory: false)), token)
                        .GetAwaiter().GetResult();
                    Assert.That(ReadText(GetSerializedReference<Component>(result, "_resultText")), Is.EqualTo("Run Failed"));
                }
                else
                {
                    var replace = (PotionReplaceDialog)lifecycle;
                    var held = new RuntimePotion(2, "potion_block_potion", "Block Potion", "", "", "", "",
                        CardRarity.Common, default, default, null);
                    var offered = new RuntimePotion(7, "potion_prism_blast", "Prism Blast", "", "", "", "",
                        CardRarity.Rare, default, default, null);
                    MultiIconViewModel heldModel = BattleIconViewModelFactory.CreatePotion(held);
                    var snapshot = new BattlePotionReplaceSnapshot(new[] { heldModel },
                        new PendingPotionOffer(offered, PotionOfferSource.Reward));
                    lifecycle.OnPreOpenAsync(new BattlePotionReplaceDialogParam(snapshot), token).GetAwaiter().GetResult();
                    MultiIconView[] heldViews = GetSerializedReference<Transform>(replace, "_ownedPotionRoot")
                        .GetComponentsInChildren<MultiIconView>();
                    Assert.That(heldViews, Has.Length.EqualTo(1));
                    var catalog = GetSerializedReference<BattlePresentationCatalog>(replace, "_presentationCatalog");
                    Assert.That(catalog, Is.Not.Null);
                    Sprite heldArt = GetSerializedReference<Image>(heldViews[0], "_artImage").sprite;
                    Assert.That(heldArt, Is.SameAs(catalog.FindItemArtwork(heldModel)));
                    var offeredView = GetSerializedReference<MultiIconView>(replace, "_offeredPotionView");
                    Sprite offeredArt = GetSerializedReference<Image>(offeredView, "_artImage").sprite;
                    Assert.That(offeredArt, Is.SameAs(catalog.FindItemArtwork(BattleIconViewModelFactory.CreatePotion(offered))));
                    Assert.That(offeredArt, Is.Not.SameAs(heldArt));
                    Assert.That(GetSerializedReference<GameObject>(replace, "_detailPanel").activeSelf, Is.False);
                    Assert.That(GetSerializedReference<Button>(replace, "_confirmButton").interactable, Is.False);
                    Assert.That(GetSerializedReference<Component>(heldViews[0], "_nameText").gameObject.activeSelf, Is.False);
                    Assert.That(GetSerializedReference<Component>(offeredView, "_nameText").gameObject.activeSelf, Is.False);
                }
                lifecycle.OnClosed();
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void PileInspectDialog_ClickingCardHighlightsAndBackgroundClearsSelection()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiFolder}/PileInspectDialog.prefab");
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                RuntimeCard strike = CreateCard(1001, "Strike", 1);
                RuntimeCard guard = CreateCard(1002, "Guard", 1);
                PileInspectDialog dialog = instance.GetComponent<PileInspectDialog>();
                BattlePileInspectSnapshot snapshot = new BattlePileInspectSnapshot(
                    BattlePileType.Exhaust,
                    new[] { strike, guard },
                    isOpen: true);

                IUIDialog lifecycle = dialog;
                lifecycle.OnPreOpenAsync(new BattlePileInspectDialogParam(snapshot), System.Threading.CancellationToken.None).GetAwaiter().GetResult();

                System.Collections.IList cardViews = GetPileInspectCardViews(dialog);
                Button backgroundButton = GetSerializedReference<Button>(dialog, "_backgroundAreaButton");

                Assert.That(cardViews.Count, Is.EqualTo(2));
                Assert.That(ReadText(GetSerializedReference<Component>(dialog, "_titleText")), Is.EqualTo("廃棄札"));
                var catalog = GetSerializedReference<BattlePresentationCatalog>(dialog, "_presentationCatalog");
                Assert.That(catalog, Is.Not.Null);
                Assert.That(GetSerializedReference<Image>((Component)cardViews[0], "_artImage").sprite,
                    Is.SameAs(catalog.FindCardArtwork(strike)));
                lifecycle.OnOpened();
                Assert.That(IsCardSelected((Component)cardViews[0]), Is.False);
                Assert.That(IsCardSelected((Component)cardViews[1]), Is.False);

                InvokeButton((Component)cardViews[0]);

                cardViews = GetPileInspectCardViews(dialog);
                Assert.That(IsCardSelected((Component)cardViews[0]), Is.True);
                Assert.That(IsCardSelected((Component)cardViews[1]), Is.False);

                InvokeButton(backgroundButton);

                cardViews = GetPileInspectCardViews(dialog);
                Assert.That(cardViews.Count, Is.EqualTo(2));
                Assert.That(IsCardSelected((Component)cardViews[0]), Is.False);
                Assert.That(IsCardSelected((Component)cardViews[1]), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void AddressableGroup_UsesPrefabNamesAsKeys()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string yaml = File.ReadAllText(Path.Combine(projectRoot, AddressGroupPath));

            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.MapPage}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.RewardDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.CardPickDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.BattleSupplyPage}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.ResultDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.ShopDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.CardSelectDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.PileInspectDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.PotionReplaceDialog}", yaml);
            StringAssert.Contains($"m_Address: {BattleUiAddressCatalog.RunMenuDialog}", yaml);
            StringAssert.DoesNotContain("m_Address: MapPageView", yaml);
            StringAssert.DoesNotContain("m_Address: RewardDialogView", yaml);
            StringAssert.DoesNotContain("m_Address: RestShopDialogView", yaml);
            StringAssert.DoesNotContain("m_Address: ResultDialogView", yaml);
        }

        [Test]
        public void AddressableGroup_UsesSceneNamesAsKeys()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string yaml = File.ReadAllText(Path.Combine(projectRoot, AddressGroupPath));

            StringAssert.Contains("m_Address: TitleScene", yaml);
            StringAssert.Contains("m_Address: MainScene", yaml);
            StringAssert.Contains("m_Address: BattleScene", yaml);
        }

        [Test]
        public void BattleScene_HasDedicatedHudReferences()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string yaml = File.ReadAllText(Path.Combine(projectRoot, "Assets/Scenes/BattleScene.unity"));

            StringAssert.Contains("_battlePanelBackgroundImage: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicRoot: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicTemplate: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicHintRoot: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicHintText: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicCanvasGroup: {fileID:", yaml);
            StringAssert.Contains("_ownedRelicHintCanvasGroup: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionRoot: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionTemplate: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionHintRoot: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionHintText: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionUseButton: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionCanvasGroup: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionHintCanvasGroup: {fileID:", yaml);
            StringAssert.Contains("_ownedPotionUseCanvasGroup: {fileID:", yaml);
            StringAssert.Contains("_hostBackgroundButton: {fileID:", yaml);
            StringAssert.Contains("_playerSummaryText: {fileID:", yaml);
            StringAssert.Contains("_enemySummaryText: {fileID:", yaml);
            StringAssert.Contains("_intentText: {fileID:", yaml);
            StringAssert.Contains("_playerStatusText: {fileID:", yaml);
            StringAssert.Contains("_playerBuffText: {fileID:", yaml);
            StringAssert.Contains("_enemyStatusText: {fileID:", yaml);
            StringAssert.Contains("_enemyBuffText: {fileID:", yaml);
            StringAssert.Contains("_drawPileCountText: {fileID:", yaml);
            StringAssert.Contains("_discardPileCountText: {fileID:", yaml);
            StringAssert.Contains("_exhaustPileCountText: {fileID:", yaml);
            StringAssert.Contains("_handCountText: {fileID:", yaml);
            StringAssert.Contains("_handCardTemplate: {fileID:", yaml);
            StringAssert.Contains("_drawPileButton: {fileID:", yaml);
            StringAssert.Contains("_discardPileButton: {fileID:", yaml);
            StringAssert.Contains("_exhaustPileButton: {fileID:", yaml);
            StringAssert.Contains("m_Name: IntentPanel", yaml);
            StringAssert.Contains("m_Name: PlayerStatusPanel", yaml);
            StringAssert.Contains("m_Name: EnemyBuffPanel", yaml);
            StringAssert.Contains("m_Name: DrawPilePanel", yaml);
            StringAssert.Contains("m_Name: DiscardPilePanel", yaml);
            StringAssert.Contains("m_Name: ExhaustPilePanel", yaml);
            StringAssert.Contains("m_Name: HandCountPanel", yaml);
            StringAssert.Contains("m_Name: RelicStrip", yaml);
            StringAssert.Contains("m_Name: OwnedRelicHintPanel", yaml);
            StringAssert.Contains("m_Name: PotionStrip", yaml);
            StringAssert.Contains("m_Name: OwnedPotionHintPanel", yaml);
            StringAssert.Contains("m_Name: UsePotionButton", yaml);
        }

        [Test]
        public void BattleScene_BattlePageView_DoesNotSerializeRelicStripFields()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string yaml = File.ReadAllText(Path.Combine(projectRoot, "Assets/Scenes/BattleScene.unity"));

            StringAssert.DoesNotContain("_relicRoot: {fileID:", yaml);
            StringAssert.DoesNotContain("_relicTemplate: {fileID:", yaml);
        }

        [Test]
        public void BattleScene_RelicStrip_IsChildOfBattlePanel()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleScene.unity", OpenSceneMode.Single);
            Assert.That(scene.IsValid(), Is.True);

            GameObject relicStrip = null;
            foreach (GameObject gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (gameObject.scene == scene && gameObject.name == "RelicStrip")
                {
                    relicStrip = gameObject;
                    break;
                }
            }

            Assert.That(relicStrip, Is.Not.Null);
            Assert.That(relicStrip.transform.parent, Is.Not.Null);
            Assert.That(relicStrip.transform.parent.name, Is.EqualTo("BattlePanel"));
        }

        [Test]
        public void BattleScene_PileLabels_UseExpectedLocalizationKeys()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleScene.unity", OpenSceneMode.Single);
            Assert.That(scene.IsValid(), Is.True);

            AssertLabelLocalizationKey(scene, "DrawPilePanel", "battle.pile.draw");
            AssertLabelLocalizationKey(scene, "DiscardPilePanel", "battle.pile.discard");
            AssertLabelLocalizationKey(scene, "ExhaustPilePanel", "battle.pile.exhaust");
            AssertLabelLocalizationKey(scene, "HandCountPanel", "battle.hand.count");
        }

        [Test]
        public void BattleScene_PilePanels_HaveExpectedInteractivity()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleScene.unity", OpenSceneMode.Single);
            Assert.That(scene.IsValid(), Is.True);

            Assert.That(FindSceneGameObject(scene, "DrawPilePanel").GetComponent<Button>(), Is.Not.Null);
            Assert.That(FindSceneGameObject(scene, "DiscardPilePanel").GetComponent<Button>(), Is.Not.Null);
            Assert.That(FindSceneGameObject(scene, "ExhaustPilePanel").GetComponent<Button>(), Is.Not.Null);

            GameObject handCountPanel = FindSceneGameObject(scene, "HandCountPanel");
            Assert.That(handCountPanel.GetComponent<Button>(), Is.Null);

            Image handCountImage = handCountPanel.GetComponent<Image>();
            Assert.That(handCountImage, Is.Not.Null);
            Assert.That(handCountImage.raycastTarget, Is.False);
        }

        [Test]
        public void LocalizationCsv_ContainsBattlePileKeys()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string csv = File.ReadAllText(Path.Combine(projectRoot, "Assets/Localization/localization.csv"));

            StringAssert.Contains("battle.pile.draw,", csv);
            StringAssert.Contains("battle.pile.discard,", csv);
            StringAssert.Contains("battle.pile.exhaust,", csv);
            StringAssert.Contains("battle.hand.count,", csv);
        }

        [Test]
        public void RunSaveScenes_HaveEntryAndQuitReferences()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            var mainScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainScene.unity");
            try
            {
                MainSceneView view = FindSceneGameObject(mainScene, "MainSceneController").GetComponent<MainSceneView>();
                Assert.That(view, Is.Not.Null);
                Assert.That(view.AdventureButton, Is.Not.Null);
                Assert.That(view.AdventureButton.gameObject.activeInHierarchy, Is.True);
                Assert.That(view.AdventureButton.name, Is.EqualTo("NewRunButton"));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(mainScene);
            }

            GameObject resumePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/OutGame/Main/Dialog/ResumeDialog.prefab");
            Assert.That(resumePrefab, Is.Not.Null);
            ResumeDialog resume = resumePrefab.GetComponent<ResumeDialog>();
            Assert.That(resume, Is.Not.Null);
            Assert.That(resume.ContinueButton, Is.Not.Null);
            Assert.That(resume.NewAdventureButton, Is.Not.Null);
            Assert.That(resume.ContinueButton, Is.Not.SameAs(resume.NewAdventureButton));
            string battleSceneYaml = File.ReadAllText(Path.Combine(projectRoot, "Assets/Scenes/BattleScene.unity"));
            StringAssert.Contains("_saveQuitButton: {fileID:", battleSceneYaml);
            StringAssert.Contains("m_Name: SaveQuitButton", battleSceneYaml);
        }

        [Test]
        public void SceneUiRoot_UsesLowerSortingThanFrameworkUiRoot()
        {
            GameObject sceneUiRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CommonUiFolder}/SceneUIRoot.prefab");
            GameObject uiRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CommonUiFolder}/UIRoot.prefab");

            Assert.That(sceneUiRootPrefab, Is.Not.Null);
            Assert.That(uiRootPrefab, Is.Not.Null);

            Canvas sceneCanvas = sceneUiRootPrefab.GetComponent<Canvas>();
            Canvas uiRootCanvas = uiRootPrefab.GetComponent<Canvas>();

            Assert.That(sceneCanvas, Is.Not.Null);
            Assert.That(uiRootCanvas, Is.Not.Null);
            Assert.That(sceneCanvas.overrideSorting, Is.True);
            Assert.That(sceneCanvas.sortingOrder, Is.LessThan(0));
            Assert.That(sceneCanvas.sortingOrder, Is.LessThan(uiRootCanvas.sortingOrder));
            Assert.That(uiRootCanvas.sortingOrder, Is.EqualTo(0));
        }

        private static void AssertPrefabContainsComponent<T>(string prefabName) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName));
            Assert.That(prefab.GetComponent<T>(), Is.Not.Null, $"{prefabName}.prefab is missing {typeof(T).Name}.");
        }

        private static RuntimeCard CreateCard(int id, string displayName, int cost, int upgradeCardId = 0)
        {
            RuntimeCardBuilder builder = BattleTestData.Card(id);
            builder.DisplayName = displayName;
            builder.Description = "Deal damage.";
            builder.Cost = cost;
            builder.UpgradeCardId = upgradeCardId;
            return builder.Build();
        }

        private static void AssertLabelLocalizationKey(UnityEngine.SceneManagement.Scene scene, string panelName, string expectedKey)
        {
            GameObject panel = FindSceneGameObject(scene, panelName);
            Transform labelTransform = panel.transform.Find("Label");
            Assert.That(labelTransform, Is.Not.Null, $"{panelName}/Label is missing.");

            Component label = labelTransform.GetComponent("TFTextUGUI");
            Assert.That(label, Is.Not.Null, $"{panelName}/Label is missing TFTextUGUI.");

            SerializedObject serialized = new SerializedObject(label);
            Assert.That(serialized.FindProperty("_useLocalization").boolValue, Is.True, $"{panelName}/Label should enable localization.");
            Assert.That(serialized.FindProperty("_localizationKey").stringValue, Is.EqualTo(expectedKey));
        }

        private static GameObject FindSceneGameObject(UnityEngine.SceneManagement.Scene scene, string gameObjectName)
        {
            foreach (GameObject gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (gameObject.scene == scene && gameObject.name == gameObjectName)
                {
                    return gameObject;
                }
            }

            Assert.Fail($"{gameObjectName} was not found in scene '{scene.path}'.");
            return null;
        }

        private static BattleSceneSnapshot CreateSnapshot(BattleScenePage page, int gold = 100)
        {
            BattleSceneSnapshotBuilder builder = BattleTestData.Snapshot(page);
            builder.Combat = new BattleCombatSnapshot(
                playerMaxHp: 40,
                playerHp: 40,
                playerEnergy: 3,
                playerBlock: 0,
                gold: gold,
                battleHintMessage: "battle");
            builder.Shop = new BattleShopSnapshot(gold: gold);
            return builder.Build();
        }

        private static System.Collections.IList GetCardViews(CardSelectDialog dialog)
        {
            System.Reflection.FieldInfo field = typeof(CardSelectDialog).GetField(
                "_cardViews",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return field?.GetValue(dialog) as System.Collections.IList;
        }

        private static System.Collections.IList GetPreviewCardViews(CardSelectDialog dialog)
        {
            System.Reflection.FieldInfo field = typeof(CardSelectDialog).GetField(
                "_previewCardViews",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return field?.GetValue(dialog) as System.Collections.IList;
        }

        private static System.Collections.IList GetPileInspectCardViews(PileInspectDialog dialog)
        {
            System.Reflection.FieldInfo field = typeof(PileInspectDialog).GetField(
                "_cardViews",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return field?.GetValue(dialog) as System.Collections.IList;
        }

        private static T GetSerializedReference<T>(UnityEngine.Object target, string propertyName) where T : UnityEngine.Object
        {
            SerializedObject serialized = new SerializedObject(target);
            return serialized.FindProperty(propertyName).objectReferenceValue as T;
        }

        private static List<string> GetRewardRowLabels(RewardDialog dialog)
        {
            List<string> labels = new List<string>();
            BattleOptionButtonView[] rows = dialog.GetComponentsInChildren<BattleOptionButtonView>(false);
            for (int i = 0; i < rows.Length; i++)
            {
                Component labelText = GetSerializedReference<Component>(rows[i], "_labelText");
                labels.Add(ReadText(labelText));
            }

            return labels;
        }

        private static void InvokeRewardRow(RewardDialog dialog, string expectedLabel)
        {
            BattleOptionButtonView[] rows = dialog.GetComponentsInChildren<BattleOptionButtonView>(false);
            for (int i = 0; i < rows.Length; i++)
            {
                Component labelText = GetSerializedReference<Component>(rows[i], "_labelText");
                if (ReadText(labelText) == expectedLabel)
                {
                    InvokeButton(rows[i]);
                    return;
                }
            }

            Assert.Fail($"Reward row '{expectedLabel}' was not found.");
        }

        private static string ReadText(Component textComponent)
        {
            SerializedObject serialized = new SerializedObject(textComponent);
            serialized.Update();
            return serialized.FindProperty("m_text").stringValue;
        }

        private static bool IsCardSelected(Component cardView)
        {
            SerializedObject serialized = new SerializedObject(cardView);
            Component selectionHighlight = serialized.FindProperty("_selectionHighlight").objectReferenceValue as Component;
            return selectionHighlight != null && selectionHighlight.gameObject.activeSelf;
        }

        private static bool IsButtonInteractable(Component component)
        {
            Button button = FindButton(component);
            return button != null && button.interactable;
        }

        private static void InvokeButton(Component component)
        {
            Button button = FindButton(component);
            if (button != null)
            {
                button.onClick.Invoke();
                return;
            }

            Assert.Fail("Card view button is missing.");
        }

        private static Button FindButton(Component component)
        {
            return component.GetComponentInChildren<Button>(true);
        }
    }
}
