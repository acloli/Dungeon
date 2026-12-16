using System;
using System.Collections.Generic;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Domain;

namespace Dungeon.Runtime.InGame.Battle.Model
{
    /// <summary>
    /// BattleScene表示用状態スナップショットクラス
    /// </summary>
    public sealed class BattleSceneSnapshot
    {
        public BattleSceneSnapshot(
            BattleScenePage currentPage,
            BattleHostChromeSnapshot hostChrome = null,
            BattleMapSnapshot map = null,
            BattleCombatSnapshot combat = null,
            BattleRewardSnapshot reward = null,
            BattleRestShopSnapshot restShop = null,
            BattleShopSnapshot shop = null,
            BattleEventSnapshot battleEvent = null,
            BattleResultSnapshot result = null,
            BattlePotionReplaceSnapshot potionReplace = null,
            BattlePileInspectSnapshot pileInspect = null,
            int deckCount = 0)
        {
            CurrentPage = currentPage;
            HostChrome = hostChrome ?? new BattleHostChromeSnapshot();
            Map = map ?? new BattleMapSnapshot();
            RunHud = new BattleRunHudSnapshot(Map.CurrentFloor, Map.TotalFloors, Map.PlayerHp, Map.PlayerMaxHp, Map.Gold, deckCount);
            Combat = combat ?? new BattleCombatSnapshot();
            Reward = reward ?? new BattleRewardSnapshot();
            RestShop = restShop ?? new BattleRestShopSnapshot();
            Shop = shop ?? new BattleShopSnapshot();
            Event = battleEvent ?? new BattleEventSnapshot();
            Result = result ?? new BattleResultSnapshot();
            PotionReplace = potionReplace ?? new BattlePotionReplaceSnapshot();
            PileInspect = pileInspect ?? new BattlePileInspectSnapshot();
        }

        public BattleScenePage CurrentPage { get; }
        public BattleHostChromeSnapshot HostChrome { get; }
        public BattleMapSnapshot Map { get; }
        public BattleRunHudSnapshot RunHud { get; }
        public BattleCombatSnapshot Combat { get; }
        public BattleRewardSnapshot Reward { get; }
        public BattleRestShopSnapshot RestShop { get; }
        public BattleShopSnapshot Shop { get; }
        public BattleEventSnapshot Event { get; }
        public BattleResultSnapshot Result { get; }
        public BattlePotionReplaceSnapshot PotionReplace { get; }
        public BattlePileInspectSnapshot PileInspect { get; }
    }

    public sealed class BattleHostChromeSnapshot
    {
        public BattleHostChromeSnapshot(
            IReadOnlyList<MultiIconViewModel> ownedRelics = null,
            IReadOnlyList<MultiIconViewModel> ownedPotions = null,
            int selectedOwnedRelicIndex = BattleSceneConstants.UnselectedCardIndex,
            int selectedOwnedPotionIndex = BattleSceneConstants.UnselectedCardIndex,
            string ownedRelicHintMessage = null,
            string ownedPotionHintMessage = null,
            bool canUseSelectedPotion = false,
            int potionCapacity = BattleSceneConstants.DefaultMaxPotionCount)
        {
            OwnedRelics = ownedRelics ?? Array.Empty<MultiIconViewModel>();
            OwnedPotions = ownedPotions ?? Array.Empty<MultiIconViewModel>();
            SelectedOwnedRelicIndex = selectedOwnedRelicIndex;
            SelectedOwnedPotionIndex = selectedOwnedPotionIndex;
            OwnedRelicHintMessage = ownedRelicHintMessage ?? string.Empty;
            OwnedPotionHintMessage = ownedPotionHintMessage ?? string.Empty;
            CanUseSelectedPotion = canUseSelectedPotion;
            PotionCapacity = Math.Max(0, potionCapacity);
        }

        public IReadOnlyList<MultiIconViewModel> OwnedRelics { get; }
        public IReadOnlyList<MultiIconViewModel> OwnedPotions { get; }
        public int SelectedOwnedRelicIndex { get; }
        public int SelectedOwnedPotionIndex { get; }
        public string OwnedRelicHintMessage { get; }
        public string OwnedPotionHintMessage { get; }
        public bool CanUseSelectedPotion { get; }
        public int PotionCapacity { get; }
    }

    public sealed class BattleMapSnapshot
    {
        public BattleMapSnapshot(
            IReadOnlyList<RuntimeMapNode> nodes = null,
            IReadOnlyList<int> availableNodeIndices = null,
            string mapMessage = null,
            int currentFloor = 1,
            int totalFloors = 8,
            int currentNodeIndex = -1,
            IReadOnlyList<int> mapRouteNodeIndices = null,
            IReadOnlyList<MapNodeLayout> nodeLayouts = null,
            int playerHp = 0,
            int playerMaxHp = 0,
            int gold = 0,
            bool canReturnToReward = false)
        {
            Nodes = nodes ?? Array.Empty<RuntimeMapNode>();
            AvailableNodeIndices = availableNodeIndices ?? Array.Empty<int>();
            MapMessage = mapMessage ?? string.Empty;
            CurrentFloor = currentFloor;
            TotalFloors = totalFloors;
            CurrentNodeIndex = currentNodeIndex;
            MapRouteNodeIndices = mapRouteNodeIndices ?? Array.Empty<int>();
            NodeLayouts = nodeLayouts ?? Array.Empty<MapNodeLayout>();
            PlayerHp = playerHp;
            PlayerMaxHp = playerMaxHp;
            Gold = gold;
            CanReturnToReward = canReturnToReward;
        }

        public IReadOnlyList<RuntimeMapNode> Nodes { get; }
        public IReadOnlyList<int> AvailableNodeIndices { get; }
        public string MapMessage { get; }
        public int CurrentFloor { get; }
        public int TotalFloors { get; }
        public int CurrentNodeIndex { get; }
        public IReadOnlyList<int> MapRouteNodeIndices { get; }
        public IReadOnlyList<MapNodeLayout> NodeLayouts { get; }
        public int PlayerHp { get; }
        public int PlayerMaxHp { get; }
        public int Gold { get; }
        public bool CanReturnToReward { get; }
    }

    /// <summary>
    /// マップノードのレイアウト情報（View用）
    /// </summary>
    public sealed class MapNodeLayout
    {
        public MapNodeLayout(int nodeIndex, float x, float y, int floor)
        {
            NodeIndex = nodeIndex;
            X = x;
            Y = y;
            Floor = floor;
        }

        public int NodeIndex { get; }
        public float X { get; }
        public float Y { get; }
        public int Floor { get; }
    }

    public sealed class BattleCombatSnapshot
    {
        public BattleCombatSnapshot(
            int playerMaxHp = 40,
            int playerHp = 40,
            int playerEnergy = 3,
            int playerBlock = 0,
            int gold = 100,
            string battleHintMessage = null,
            IReadOnlyList<BattleHandCardViewModel> handCards = null,
            IReadOnlyList<BattleEnemyViewModel> enemies = null,
            int selectedEnemyIndex = BattleSceneConstants.DefaultEnemyTargetIndex,
            BattleIntentViewModel enemyIntent = null,
            IReadOnlyList<BattleStatusViewModel> playerStatuses = null,
            IReadOnlyList<BattleStatusViewModel> enemyStatuses = null,
            IReadOnlyList<BattleStatusViewModel> playerBuffs = null,
            IReadOnlyList<BattleStatusViewModel> enemyBuffs = null,
            int drawPileCount = 0,
            int discardPileCount = 0,
            int exhaustPileCount = 0,
            int handCount = 0,
            int maxHandCount = 0,
            RuntimeEnemy currentEnemy = null,
            int enemyHp = 0,
            int enemyBlock = 0,
            int selectedCardIndex = BattleSceneConstants.UnselectedCardIndex)
        {
            PlayerMaxHp = playerMaxHp;
            PlayerHp = playerHp;
            PlayerEnergy = playerEnergy;
            PlayerBlock = playerBlock;
            Gold = gold;
            BattleHintMessage = battleHintMessage ?? string.Empty;
            HandCards = handCards ?? Array.Empty<BattleHandCardViewModel>();
            Enemies = enemies ?? Array.Empty<BattleEnemyViewModel>();
            SelectedEnemyIndex = selectedEnemyIndex;
            EnemyIntent = enemyIntent;
            PlayerStatuses = playerStatuses ?? Array.Empty<BattleStatusViewModel>();
            EnemyStatuses = enemyStatuses ?? Array.Empty<BattleStatusViewModel>();
            PlayerBuffs = playerBuffs ?? Array.Empty<BattleStatusViewModel>();
            EnemyBuffs = enemyBuffs ?? Array.Empty<BattleStatusViewModel>();
            DrawPileCount = drawPileCount;
            DiscardPileCount = discardPileCount;
            ExhaustPileCount = exhaustPileCount;
            HandCount = handCount;
            MaxHandCount = maxHandCount;
            CurrentEnemy = currentEnemy;
            EnemyHp = enemyHp;
            EnemyBlock = enemyBlock;
            SelectedCardIndex = selectedCardIndex;
        }

        public int PlayerMaxHp { get; }
        public int PlayerHp { get; }
        public int PlayerEnergy { get; }
        public int PlayerBlock { get; }
        public int Gold { get; }
        public string BattleHintMessage { get; }
        public IReadOnlyList<BattleHandCardViewModel> HandCards { get; }
        public IReadOnlyList<BattleEnemyViewModel> Enemies { get; }
        public int SelectedEnemyIndex { get; }
        public BattleIntentViewModel EnemyIntent { get; }
        public IReadOnlyList<BattleStatusViewModel> PlayerStatuses { get; }
        public IReadOnlyList<BattleStatusViewModel> EnemyStatuses { get; }
        public IReadOnlyList<BattleStatusViewModel> PlayerBuffs { get; }
        public IReadOnlyList<BattleStatusViewModel> EnemyBuffs { get; }
        public int DrawPileCount { get; }
        public int DiscardPileCount { get; }
        public int ExhaustPileCount { get; }
        public int HandCount { get; }
        public int MaxHandCount { get; }
        public RuntimeEnemy CurrentEnemy { get; }
        public int EnemyHp { get; }
        public int EnemyBlock { get; }
        public int SelectedCardIndex { get; }
    }

    public sealed class BattleRewardSnapshot
    {
        public BattleRewardSnapshot(
            IReadOnlyList<RuntimeRewardEntry> rewardChoices = null,
            bool goldClaimed = false,
            bool potionClaimed = false,
            bool relicClaimed = false,
            bool cardRewardPicked = false,
            int battleGoldReward = 0,
            bool potionDropped = false,
            bool relicDropped = false,
            RuntimePotion pendingPotionReward = null,
            RuntimeRelic pendingRelicReward = null,
            bool isTreasure = false)
        {
            RewardChoices = rewardChoices ?? Array.Empty<RuntimeRewardEntry>();
            GoldClaimed = goldClaimed;
            PotionClaimed = potionClaimed;
            RelicClaimed = relicClaimed;
            CardRewardPicked = cardRewardPicked;
            BattleGoldReward = battleGoldReward;
            PotionDropped = potionDropped;
            RelicDropped = relicDropped;
            PendingPotionReward = pendingPotionReward;
            PendingRelicReward = pendingRelicReward;
            IsTreasure = isTreasure;
        }

        public IReadOnlyList<RuntimeRewardEntry> RewardChoices { get; }
        public bool GoldClaimed { get; }
        public bool PotionClaimed { get; }
        public bool RelicClaimed { get; }
        public bool CardRewardPicked { get; }
        public int BattleGoldReward { get; }
        public bool PotionDropped { get; }
        public bool RelicDropped { get; }
        public RuntimePotion PendingPotionReward { get; }
        public RuntimeRelic PendingRelicReward { get; }

        public bool IsTreasure { get; }
        public bool CanClaimGold => !GoldClaimed && BattleGoldReward > 0;
        public bool CanPickCard => !CardRewardPicked && RewardChoices.Count > 0;
        public bool CanClaimPotion => !PotionClaimed && PendingPotionReward != null;
        public bool CanClaimRelic => !RelicClaimed && PendingRelicReward != null;
        public bool HasPendingRewards => CanClaimGold || CanPickCard || CanClaimPotion || CanClaimRelic;
    }

    public readonly struct BattleRunHudSnapshot
    {
        public BattleRunHudSnapshot(int floor, int totalFloors, int hp, int maxHp, int gold, int deckCount = 0)
        {
            Floor = floor;
            TotalFloors = totalFloors;
            DeckCount = deckCount;
            Hp = hp;
            MaxHp = maxHp;
            Gold = gold;
        }

        public int DeckCount { get; }
        public int Floor { get; }
        public int TotalFloors { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Gold { get; }
    }

    public sealed class BattleRestShopSnapshot
    {
        public BattleRestShopSnapshot(
            string restShopMessage = null,
            bool isRestShopContinueEnabled = false,
            int recovery = 0,
            bool rested = false,
            bool upgraded = false,
            bool hasUpgradeableCards = true)
        {
            RestShopMessage = restShopMessage ?? string.Empty;
            IsRestShopContinueEnabled = isRestShopContinueEnabled;
            Recovery = recovery;
            Rested = rested;
            Upgraded = upgraded;
            HasUpgradeableCards = hasUpgradeableCards;
        }

        public string RestShopMessage { get; }
        public bool IsRestShopContinueEnabled { get; }
        public int Recovery { get; }
        public bool Rested { get; }
        public bool Upgraded { get; }
        public bool HasUpgradeableCards { get; }
    }

    public sealed class BattleShopSnapshot
    {
        public BattleShopSnapshot(
            int gold = 100,
            IReadOnlyList<BattleShopItemViewModel> shopItems = null,
            bool isCardRemovalSoldOut = false,
            int cardRemovalPrice = 0,
            bool hasRemovableCards = true)
        {
            Gold = gold;
            ShopItems = shopItems ?? Array.Empty<BattleShopItemViewModel>();
            IsCardRemovalSoldOut = isCardRemovalSoldOut;
            CardRemovalPrice = cardRemovalPrice;
            HasRemovableCards = hasRemovableCards;
        }

        public int Gold { get; }
        public IReadOnlyList<BattleShopItemViewModel> ShopItems { get; }
        public bool IsCardRemovalSoldOut { get; }
        public int CardRemovalPrice { get; }
        public bool HasRemovableCards { get; }
    }

    public sealed class BattleEventSnapshot
    {
        public BattleEventSnapshot(RuntimeEvent currentEvent = null)
        {
            CurrentEvent = currentEvent;
        }

        public RuntimeEvent CurrentEvent { get; }
    }

    public sealed class BattleResultSnapshot
    {
        public BattleResultSnapshot(bool? victory = null, int hp = 0, int maxHp = 0, int gold = 0,
            int reachedFloor = 0, int normalWins = 0, int eliteWins = 0, int bossWins = 0,
            IReadOnlyList<RuntimeCard> cards = null, IReadOnlyList<MultiIconViewModel> relics = null)
        {
            Victory = victory;
            Hp = hp;
            MaxHp = maxHp;
            Gold = gold;
            ReachedFloor = reachedFloor;
            NormalWins = normalWins;
            EliteWins = eliteWins;
            BossWins = bossWins;
            Cards = cards ?? Array.Empty<RuntimeCard>();
            Relics = relics ?? Array.Empty<MultiIconViewModel>();
        }

        public bool? Victory { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Gold { get; }
        public int ReachedFloor { get; }
        public int NormalWins { get; }
        public int EliteWins { get; }
        public int BossWins { get; }
        public IReadOnlyList<RuntimeCard> Cards { get; }
        public IReadOnlyList<MultiIconViewModel> Relics { get; }
    }

    public sealed class BattlePotionReplaceSnapshot
    {
        public BattlePotionReplaceSnapshot(
            IReadOnlyList<MultiIconViewModel> ownedPotions = null,
            PendingPotionOffer pendingPotionOffer = null)
        {
            OwnedPotions = ownedPotions ?? Array.Empty<MultiIconViewModel>();
            PendingPotionOffer = pendingPotionOffer;
        }

        public IReadOnlyList<MultiIconViewModel> OwnedPotions { get; }
        public PendingPotionOffer PendingPotionOffer { get; }
    }

    /// <summary>
    /// パイル確認用スナップショットクラス
    /// </summary>
    public sealed class BattlePileInspectSnapshot
    {
        public BattlePileInspectSnapshot(
            BattlePileType pileType = BattlePileType.Draw,
            IReadOnlyList<RuntimeCard> cards = null,
            bool isOpen = false)
        {
            PileType = pileType;
            Cards = cards ?? Array.Empty<RuntimeCard>();
            IsOpen = isOpen;
        }

        public BattlePileType PileType { get; }
        public IReadOnlyList<RuntimeCard> Cards { get; }
        public bool IsOpen { get; }
    }
}
