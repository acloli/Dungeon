using System;
using System.Collections.Generic;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Domain;
using Game.MasterData.Generated;

namespace Dungeon.Runtime.InGame.Battle.Services
{
    /// <summary>
    /// UI表示用スナップショット構築クラス
    /// </summary>
    public sealed class BattleSnapshotFactory : IBattleSnapshotFactory
    {
        private readonly IBattleDisplayTextService _displayTextService;
        private readonly IBattleShopService _shopService;
        private readonly IBattleEnemyActionSelector _enemyActionSelector;
        private readonly IBattlePileOrderService _pileOrderService;

        public BattleSnapshotFactory(IBattleDisplayTextService displayTextService, IBattleShopService shopService, IBattleEnemyActionSelector enemyActionSelector, IBattlePileOrderService pileOrderService)
        {
            _displayTextService = displayTextService;
            _shopService = shopService;
            _enemyActionSelector = enemyActionSelector;
            _pileOrderService = pileOrderService;
        }

        public BattleSceneSnapshot CreateSnapshot(BattleSceneState state)
        {
            if (state == null)
            {
                return null;
            }

            return new BattleSceneSnapshotBuilder(state.CurrentPage)
            {
                HostChrome = BuildHostChromeSnapshot(state),
                Map = BuildMapSnapshot(state),
                Combat = BuildCombatSnapshot(state),
                Reward = BuildRewardSnapshot(state),
                RestShop = BuildRestShopSnapshot(state),
                Shop = BuildShopSnapshot(state),
                Event = BuildEventSnapshot(state),
                Result = BuildResultSnapshot(state),
                PotionReplace = BuildPotionReplaceSnapshot(state),
                PileInspect = BuildPileInspectSnapshot(state)
            }.Build();
        }

        private BattleHostChromeSnapshot BuildHostChromeSnapshot(BattleSceneState state)
        {
            return new BattleHostChromeSnapshot(
                BuildOwnedRelicViews(state),
                BuildOwnedPotionViews(state),
                state.SelectedOwnedRelicIndex,
                state.SelectedOwnedPotionIndex,
                state.OwnedRelicHintMessage,
                state.OwnedPotionHintMessage,
                CanUseSelectedPotion(state));
        }

        private BattleMapSnapshot BuildMapSnapshot(BattleSceneState state)
        {
            int currentFloor = GetCurrentFloor(state);
            int totalFloors = GetTotalFloors(state);

            return new BattleMapSnapshot(
                state.Nodes,
                BuildAvailableNodeIndices(state),
                state.MapMessage,
                currentFloor,
                totalFloors,
                state.CurrentNodeIndex,
                state.MapRouteNodeIndices,
                BuildMapNodeLayouts(state),
                state.PlayerHp,
                state.PlayerMaxHp,
                state.Gold,
                state.IsRewardMapOpen);
        }

        private static int GetCurrentFloor(BattleSceneState state)
        {
            if (state == null ||
                state.CurrentNodeIndex < 0 ||
                state.Nodes == null ||
                state.CurrentNodeIndex >= state.Nodes.Count)
            {
                return 1;
            }

            return GetNodeFloor(state.Nodes[state.CurrentNodeIndex]);
        }

        private static int GetTotalFloors(BattleSceneState state)
        {
            int totalFloors = 1;
            if (state == null || state.Nodes == null)
            {
                return totalFloors;
            }

            for (int i = 0; i < state.Nodes.Count; i++)
            {
                int floor = GetNodeFloor(state.Nodes[i]);
                if (floor > totalFloors)
                {
                    totalFloors = floor;
                }
            }

            return totalFloors;
        }

        private static IReadOnlyList<MapNodeLayout> BuildMapNodeLayouts(BattleSceneState state)
        {
            List<MapNodeLayout> layouts = new List<MapNodeLayout>();
            if (state == null || state.Nodes == null)
            {
                return layouts;
            }

            Dictionary<int, int> floorNodeCounts = BuildFloorNodeCounts(state.Nodes);
            Dictionary<int, int> floorSlotCounts = new Dictionary<int, int>();
            for (int i = 0; i < state.Nodes.Count; i++)
            {
                int floor = GetNodeFloor(state.Nodes[i]);
                floorNodeCounts.TryGetValue(floor, out int nodeCount);
                floorSlotCounts.TryGetValue(floor, out int slotIndex);

                float x = slotIndex - ((nodeCount - 1) * 0.5f);
                float y = floor - 1;
                layouts.Add(new MapNodeLayout(i, x, y, floor));

                floorSlotCounts[floor] = slotIndex + 1;
            }

            return layouts;
        }

        private static Dictionary<int, int> BuildFloorNodeCounts(IReadOnlyList<RuntimeMapNode> nodes)
        {
            Dictionary<int, int> floorNodeCounts = new Dictionary<int, int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                int floor = GetNodeFloor(nodes[i]);
                floorNodeCounts.TryGetValue(floor, out int count);
                floorNodeCounts[floor] = count + 1;
            }

            return floorNodeCounts;
        }

        private static int GetNodeFloor(RuntimeMapNode node)
        {
            if (node == null || node.Floor < 1)
            {
                return 1;
            }

            return node.Floor;
        }

        private BattleCombatSnapshot BuildCombatSnapshot(BattleSceneState state)
        {
            Dictionary<BattleEnemyState, int> predictedDamagePerHit = BattleEnemyIntentPredictor.PredictDamagePerHit(state);
            return new BattleCombatSnapshot(
                state.PlayerMaxHp,
                state.PlayerHp,
                state.PlayerEnergy,
                state.PlayerBlock,
                state.Gold,
                state.BattleHintMessage,
                BuildHandCardViews(state),
                BuildEnemyViews(state, predictedDamagePerHit),
                state.SelectedEnemyIndex,
                BuildEnemyIntent(state, predictedDamagePerHit),
                BuildStatusViews(state.PlayerStatuses),
                BuildStatusViews(state.EnemyStatuses),
                BuildBuffViews(state.PlayerBuffs),
                BuildBuffViews(state.EnemyBuffs),
                state.DrawPile.Count,
                state.DiscardPile.Count,
                state.ExhaustPile.Count,
                state.Hand.Count,
                BattleSceneConstants.MaxHandSize,
                state.CurrentEnemy,
                state.EnemyHp,
                state.EnemyBlock,
                state.SelectedCardIndex);
        }

        private BattleRewardSnapshot BuildRewardSnapshot(BattleSceneState state)
        {
            return new BattleRewardSnapshot(
                state.RewardChoices,
                state.GoldClaimed,
                state.PotionClaimed,
                state.RelicClaimed,
                state.CardRewardPicked,
                state.BattleGoldReward,
                state.PotionDropped,
                state.PendingRelicReward != null,
                state.PendingPotionReward,
                state.PendingRelicReward);
        }

        private BattleRestShopSnapshot BuildRestShopSnapshot(BattleSceneState state)
        {
            return new BattleRestShopSnapshot(
                state.RestShopMessage,
                state.IsRestShopContinueEnabled,
                BuildSupplyHud(state),
                BattleSceneRules.GetRestRecovery(state),
                state.RestedThisVisit,
                state.UpgradedThisVisit,
                state.Deck.Any(card => card != null && !card.IsUpgraded && card.UpgradeCardId > 0));
        }

        private BattleShopSnapshot BuildShopSnapshot(BattleSceneState state)
        {
            return new BattleShopSnapshot(
                state.Gold,
                BuildShopItemViews(state),
                state.IsCardRemovalSoldOut,
                _shopService.GetCardRemovalPrice(state),
                BuildSupplyHud(state),
                state.Deck.Count > 0);
        }

        private static BattleSupplyHudSnapshot BuildSupplyHud(BattleSceneState state)
        {
            return new BattleSupplyHudSnapshot(
                GetCurrentFloor(state), GetTotalFloors(state), state.PlayerHp, state.PlayerMaxHp, state.Gold);
        }

        private static BattleEventSnapshot BuildEventSnapshot(BattleSceneState state)
        {
            return new BattleEventSnapshot(state.CurrentEvent);
        }

        private static BattleResultSnapshot BuildResultSnapshot(BattleSceneState state)
        {
            return new BattleResultSnapshot(state.ResultMessage);
        }

        private BattlePotionReplaceSnapshot BuildPotionReplaceSnapshot(BattleSceneState state)
        {
            return new BattlePotionReplaceSnapshot(
                BuildOwnedPotionViews(state),
                state.PendingPotionOffer);
        }

        private BattleIntentViewModel BuildEnemyIntent(BattleSceneState state, IReadOnlyDictionary<BattleEnemyState, int> predictedDamagePerHit)
        {
            BattleEnemyState enemyState = _enemyActionSelector.GetSelectedEnemy(state);
            return BuildIntentView(state, enemyState, predictedDamagePerHit);
        }

        private IReadOnlyList<BattleEnemyViewModel> BuildEnemyViews(
            BattleSceneState state,
            IReadOnlyDictionary<BattleEnemyState, int> predictedDamagePerHit)
        {
            List<BattleEnemyViewModel> views = new List<BattleEnemyViewModel>();
            for (int i = 0; i < state.Enemies.Count; i++)
            {
                BattleEnemyState enemyState = state.Enemies[i];
                if (enemyState == null || enemyState.Enemy == null)
                {
                    continue;
                }

                views.Add(new BattleEnemyViewModel(
                    enemyState.SlotIndex,
                    enemyState.Enemy.DisplayName,
                    enemyState.Hp,
                    enemyState.Block,
                    enemyState.IsDefeated,
                    BuildIntentView(state, enemyState, predictedDamagePerHit),
                    BuildStatusViews(enemyState.Statuses),
                    BuildBuffViews(enemyState.Buffs),
                    enemyState.MaxHp,
                    enemyState.Enemy.EnemyTier == EnemyTier.Boss,
                    enemyState.Enemy.Key));
            }

            return views;
        }

        private BattleIntentViewModel BuildIntentView(
            BattleSceneState state,
            BattleEnemyState enemyState,
            IReadOnlyDictionary<BattleEnemyState, int> predictedDamagePerHit)
        {
            if (state.CurrentPage != BattleScenePage.Battle ||
                enemyState == null ||
                enemyState.Enemy == null ||
                enemyState.IsDefeated ||
                enemyState.PlannedAction == null)
            {
                return null;
            }

            RuntimeEnemyAction action = enemyState.PlannedAction;
            if (!predictedDamagePerHit.TryGetValue(enemyState, out int damagePerHit))
            {
                throw new InvalidOperationException($"Enemy {enemyState.Enemy.Id} has a planned action without an intent prediction.");
            }

            return BattleIntentViewModel.FromAction(
                action,
                damagePerHit,
                _displayTextService.GetIntentName(action.IntentType),
                _displayTextService.GetStatusName(action.StatusType),
                _displayTextService.GetBuffName(action.BuffType));
        }

        private IReadOnlyList<int> BuildAvailableNodeIndices(BattleSceneState state)
        {
            List<int> indices = new List<int>();
            if (state.CurrentPage != BattleScenePage.Map || state.Nodes == null)
            {
                return indices;
            }

            for (int i = 0; i < state.Nodes.Count; i++)
            {
                if (state.CanMoveToNode(i))
                {
                    indices.Add(i);
                }
            }

            return indices;
        }

        private static IReadOnlyList<MultiIconViewModel> BuildOwnedRelicViews(BattleSceneState state)
        {
            List<MultiIconViewModel> views = new List<MultiIconViewModel>();
            for (int i = 0; i < state.OwnedRelics.Count; i++)
            {
                RuntimeRelic relic = state.OwnedRelics[i];
                if (relic == null)
                {
                    continue;
                }

                views.Add(BattleIconViewModelFactory.CreateRelic(
                    relic,
                    isSelected: i == state.SelectedOwnedRelicIndex));
            }

            return views;
        }

        private static IReadOnlyList<MultiIconViewModel> BuildOwnedPotionViews(BattleSceneState state)
        {
            List<MultiIconViewModel> views = new List<MultiIconViewModel>();
            for (int i = 0; i < state.OwnedPotions.Count; i++)
            {
                RuntimePotion potion = state.OwnedPotions[i];
                if (potion == null)
                {
                    continue;
                }

                views.Add(BattleIconViewModelFactory.CreatePotion(
                    potion,
                    isSelected: i == state.SelectedOwnedPotionIndex));
            }

            return views;
        }

        private static bool CanUseSelectedPotion(BattleSceneState state)
        {
            if (state == null || state.SelectedOwnedPotionIndex < 0 || state.SelectedOwnedPotionIndex >= state.OwnedPotions.Count)
            {
                return false;
            }

            RuntimePotion potion = state.OwnedPotions[state.SelectedOwnedPotionIndex];
            if (potion == null)
            {
                return false;
            }

            if (potion.TargetMode == PotionTargetMode.AnyEnemy || potion.TargetMode == PotionTargetMode.AllEnemies)
            {
                return state.CurrentPage == BattleScenePage.Battle && HasAliveEnemy(state);
            }

            return state.CurrentPage switch
            {
                BattleScenePage.Battle => potion.UseContext == PotionUseContext.BattleOnly || potion.UseContext == PotionUseContext.Both,
                _ => potion.UseContext == PotionUseContext.OutOfBattleOnly || potion.UseContext == PotionUseContext.Both
            };
        }

        private static bool HasAliveEnemy(BattleSceneState state)
        {
            for (int i = 0; i < state.Enemies.Count; i++)
            {
                BattleEnemyState enemyState = state.Enemies[i];
                if (enemyState != null && !enemyState.IsDefeated && enemyState.Hp > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private IReadOnlyList<BattleHandCardViewModel> BuildHandCardViews(BattleSceneState state)
        {
            List<BattleHandCardViewModel> views = new List<BattleHandCardViewModel>();
            if (state.Hand == null)
            {
                return views;
            }

            for (int i = 0; i < state.Hand.Count; i++)
            {
                RuntimeCard card = state.Hand[i];
                if (card == null)
                {
                    continue;
                }

                views.Add(new BattleHandCardViewModel(
                    card,
                    BuildCardIconViewModel(
                        card,
                        state.PlayerEnergy >= card.Cost,
                        i == state.SelectedCardIndex,
                        true)));
            }

            return views;
        }

        private IReadOnlyList<BattleStatusViewModel> BuildStatusViews(IReadOnlyDictionary<StatusType, int> statuses)
        {
            List<BattleStatusViewModel> views = new List<BattleStatusViewModel>();
            if (statuses == null)
            {
                return views;
            }

            foreach (KeyValuePair<StatusType, int> status in statuses)
            {
                if (status.Key == StatusType.None || status.Value <= 0)
                {
                    continue;
                }

                views.Add(new BattleStatusViewModel(_displayTextService.GetStatusName(status.Key), status.Value, false));
            }

            return views;
        }

        private IReadOnlyList<BattleStatusViewModel> BuildBuffViews(IReadOnlyDictionary<BuffType, int> buffs)
        {
            List<BattleStatusViewModel> views = new List<BattleStatusViewModel>();
            if (buffs == null)
            {
                return views;
            }

            foreach (KeyValuePair<BuffType, int> buff in buffs)
            {
                if (buff.Key == BuffType.None || buff.Value <= 0)
                {
                    continue;
                }

                views.Add(new BattleStatusViewModel(_displayTextService.GetBuffName(buff.Key), buff.Value, true));
            }

            return views;
        }

        private IReadOnlyList<BattleShopItemViewModel> BuildShopItemViews(BattleSceneState state)
        {
            List<BattleShopItemViewModel> views = new List<BattleShopItemViewModel>();
            if (state.ShopItems == null)
            {
                return views;
            }

            for (int i = 0; i < state.ShopItems.Count; i++)
            {
                BattleShopItemState item = state.ShopItems[i];
                if (item == null)
                {
                    continue;
                }

                views.Add(new BattleShopItemViewModel(
                    item.SlotIndex,
                    item.RewardType,
                    BuildShopItemDisplayName(item),
                    item.Price,
                    item.IsSoldOut,
                    item.Card,
                    item.Relic,
                    item.Potion,
                    item.ItemId,
                    BuildShopItemIconViewModel(item, state.Gold)));
            }

            return views;
        }

        private string BuildShopItemDisplayName(BattleShopItemState item)
        {
            if (item.RewardType == RewardType.Card)
            {
                return item.Card != null ? item.Card.DisplayName : "Card";
            }
            if (item.RewardType == RewardType.Potion)
            {
                return item.Potion != null ? item.Potion.DisplayName : $"Potion {item.ItemId}";
            }
            if (item.RewardType == RewardType.Relic)
            {
                return item.Relic != null ? item.Relic.DisplayName : $"Relic {item.ItemId}";
            }
            return item.RewardType.ToString();
        }

        private MultiIconViewModel BuildShopItemIconViewModel(BattleShopItemState item, int currentGold)
        {
            bool isAffordable = !item.IsSoldOut && currentGold >= item.Price;
            bool isInteractable = !item.IsSoldOut && isAffordable;

            if (item.RewardType == RewardType.Card && item.Card != null)
            {
                return BuildCardIconViewModel(item.Card, isAffordable, false, isInteractable);
            }

            if (item.RewardType == RewardType.Relic && item.Relic != null)
            {
                return BattleIconViewModelFactory.CreateRelic(
                    item.Relic,
                    isInteractable: isInteractable,
                    isAffordable: isAffordable);
            }

            if (item.RewardType == RewardType.Potion && item.Potion != null)
            {
                return BattleIconViewModelFactory.CreatePotion(
                    item.Potion,
                    isInteractable: isInteractable,
                    isAffordable: isAffordable);
            }

            return BattleIconViewModelFactory.CreatePlaceholder(
                MultiIconKind.None,
                BuildShopItemDisplayName(item),
                CardRarity.Common,
                isInteractable,
                isAffordable);
        }

        private static MultiIconViewModel BuildCardIconViewModel(RuntimeCard card, bool isAffordable, bool isSelected, bool isInteractable)
        {
            return BattleIconViewModelFactory.CreateCard(card, isAffordable, isInteractable, isSelected);
        }

        /// <summary>
        /// パイル確認スナップショットを構築する
        /// </summary>
        private BattlePileInspectSnapshot BuildPileInspectSnapshot(BattleSceneState state)
        {
            BattlePileType? openedPileType = state.OpenedPileType;
            if (openedPileType == null)
            {
                return new BattlePileInspectSnapshot(isOpen: false);
            }

            IReadOnlyList<RuntimeCard> sourceCards = GetPileCards(state, openedPileType.Value);
            IReadOnlyList<RuntimeCard> orderedCards = _pileOrderService.Order(openedPileType.Value, sourceCards, state);

            List<MultiIconViewModel> cardViews = new List<MultiIconViewModel>(orderedCards.Count);
            for (int i = 0; i < orderedCards.Count; i++)
            {
                RuntimeCard card = orderedCards[i];
                if (card == null)
                {
                    continue;
                }

                cardViews.Add(BattleIconViewModelFactory.CreateCard(card, isInteractable: false));
            }

            string title = GetPileTitle(openedPileType.Value);

            return new BattlePileInspectSnapshot(
                openedPileType.Value,
                title,
                cardViews,
                isOpen: true);
        }

        /// <summary>
        /// パイル種別に対応するカードリストを取得する
        /// </summary>
        private static IReadOnlyList<RuntimeCard> GetPileCards(BattleSceneState state, BattlePileType pileType)
        {
            switch (pileType)
            {
                case BattlePileType.Draw:
                    return state.DrawPile;
                case BattlePileType.Discard:
                    return state.DiscardPile;
                case BattlePileType.Exhaust:
                    return state.ExhaustPile;
                default:
                    return System.Array.Empty<RuntimeCard>();
            }
        }

        /// <summary>
        /// パイル種別に対応するタイトルを取得する
        /// </summary>
        private static string GetPileTitle(BattlePileType pileType)
        {
            switch (pileType)
            {
                case BattlePileType.Draw:
                    return "山札";
                case BattlePileType.Discard:
                    return "捨て札";
                case BattlePileType.Exhaust:
                    return "廃棄札";
                default:
                    return string.Empty;
            }
        }
    }
}
