using System;
using System.Collections.Generic;
using TFramework.Localization;
using TFramework.UI;

namespace Dungeon.Runtime.InGame.Battle.Model
{
    /// <summary>
    /// マップページ表示パラメータクラス
    /// </summary>
    public sealed class BattleMapPageParam
    {
        public BattleMapPageParam(BattleMapSnapshot snapshot, Action<int> onMapNodeClicked, Action onReturn = null,
            Action onSaveQuit = null, bool canTravelWithReturn = false, ILocalizationService localization = null)
        {
            Snapshot = snapshot;
            OnMapNodeClicked = onMapNodeClicked;
            OnReturn = onReturn;
            OnSaveQuit = onSaveQuit;
            IsReadOnly = onReturn != null && !canTravelWithReturn;
            Localization = localization;
        }

        public BattleMapSnapshot Snapshot { get; }
        public Action<int> OnMapNodeClicked { get; }
        public Action OnReturn { get; }
        public Action OnSaveQuit { get; }
        public bool IsReadOnly { get; }
        public ILocalizationService Localization { get; }
    }

    /// <summary>
    /// 報酬ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleRewardDialogParam
    {
        public BattleRewardDialogParam(BattleRewardSnapshot snapshot, ILocalizationService localization = null, Func<RewardDialogActionType, BattleRewardSnapshot> onRewardClaimed = null)
        {
            Snapshot = snapshot;
            Localization = localization;
            OnRewardClaimed = onRewardClaimed;
        }

        public BattleRewardSnapshot Snapshot { get; }
        public ILocalizationService Localization { get; }
        public Func<RewardDialogActionType, BattleRewardSnapshot> OnRewardClaimed { get; }
    }

    /// <summary>
    /// カード選択ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleCardPickDialogParam
    {
        public BattleCardPickDialogParam(BattleRewardSnapshot snapshot, ILocalizationService localization = null)
        {
            Snapshot = snapshot;
            Localization = localization;
        }

        public BattleRewardSnapshot Snapshot { get; }
        public ILocalizationService Localization { get; }
    }

    /// <summary>
    /// 結果ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleResultDialogParam
    {
        public BattleResultDialogParam(BattleResultSnapshot snapshot, ILocalizationService localization = null)
        {
            Snapshot = snapshot;
            Localization = localization;
        }

        public BattleResultSnapshot Snapshot { get; }
        public ILocalizationService Localization { get; }
    }

    /// <summary>
    /// 報酬ダイアログのアクション種別
    /// </summary>
    public enum RewardDialogActionType
    {
        PickCard,
        ClaimGold,
        ClaimPotion,
        ClaimRelic,
        Continue
    }

    public struct RewardDialogResult
    {
        public RewardDialogActionType Action;
    }

    /// <summary>
    /// ショップページのアクション種別
    /// </summary>
    public enum ShopDialogActionType
    {
        Leave,
        PurchaseItem,
        PurchaseCardRemoval
    }

    /// <summary>
    /// ショップページの返却結果
    /// </summary>
    public struct ShopDialogResult
    {
        public ShopDialogActionType Action;
        public int SlotIndex; // PurchaseItemの時に使用
        public bool PurchaseAlreadyApplied;
    }

    /// <summary>
    /// ショップダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleShopDialogParam
    {
        public BattleShopDialogParam(BattleShopItemViewModel item, int gold, ILocalizationService localization)
        {
            Item = item;
            Gold = gold;
            Localization = localization;
        }

        public BattleShopItemViewModel Item { get; }
        public int Gold { get; }
        public ILocalizationService Localization { get; }
    }

    /// <summary>
    /// カード選択ダイアログの返却結果
    /// </summary>
    public struct CardSelectDialogResult
    {
        public bool IsCanceled;
        public RuntimeCard SelectedCard;
        public bool UpgradeAlreadyApplied;
    }

    /// <summary>
    /// カード選択ダイアログの用途種別
    /// </summary>
    public enum CardSelectMode
    {
        CardRemoval,
        Upgrade
    }

    /// <summary>
    /// カード選択ダイアログ更新データクラス
    /// </summary>
    public sealed class BattleCardSelectDialogRefreshData
    {
        public BattleCardSelectDialogRefreshData(
            IReadOnlyList<RuntimeCard> deckCards,
            IReadOnlyDictionary<int, int> cardPrices,
            IReadOnlyDictionary<int, RuntimeCard> upgradedCards,
            int gold,
            string message,
            bool returnToStation = false)
        {
            ReturnToStation = returnToStation;
            DeckCards = deckCards ?? Array.Empty<RuntimeCard>();
            CardPrices = cardPrices ?? new Dictionary<int, int>();
            UpgradedCards = upgradedCards ?? new Dictionary<int, RuntimeCard>();
            Gold = gold;
            Message = message ?? string.Empty;
        }

        public IReadOnlyList<RuntimeCard> DeckCards { get; }
        public IReadOnlyDictionary<int, int> CardPrices { get; }
        public IReadOnlyDictionary<int, RuntimeCard> UpgradedCards { get; }
        public int Gold { get; }
        public string Message { get; }
        public bool ReturnToStation { get; }
    }

    /// <summary>
    /// カード選択ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleCardSelectDialogParam
    {
        public BattleCardSelectDialogParam(
            int gold,
            IReadOnlyList<RuntimeCard> deckCards,
            CardSelectMode mode,
            bool showPrice,
            IReadOnlyDictionary<int, int> cardPrices,
            IReadOnlyDictionary<int, RuntimeCard> upgradedCards,
            string message,
            Func<RuntimeCard, BattleCardSelectDialogRefreshData> onCardConfirmed,
            int removalPrice = 0,
            ILocalizationService localization = null)
        {
            Gold = gold;
            DeckCards = deckCards ?? Array.Empty<RuntimeCard>();
            Mode = mode;
            ShowPrice = showPrice;
            CardPrices = cardPrices ?? new Dictionary<int, int>();
            UpgradedCards = upgradedCards ?? new Dictionary<int, RuntimeCard>();
            Message = message ?? string.Empty;
            OnCardConfirmed = onCardConfirmed;
            RemovalPrice = removalPrice;
            Localization = localization;
        }

        public int Gold { get; }
        public IReadOnlyList<RuntimeCard> DeckCards { get; }
        public CardSelectMode Mode { get; }
        public bool ShowPrice { get; }
        public IReadOnlyDictionary<int, int> CardPrices { get; }
        public IReadOnlyDictionary<int, RuntimeCard> UpgradedCards { get; }
        public string Message { get; }
        public Func<RuntimeCard, BattleCardSelectDialogRefreshData> OnCardConfirmed { get; }
        public int RemovalPrice { get; }
        public ILocalizationService Localization { get; private set; }

        public void UseLocalization(ILocalizationService localization)
        {
            Localization ??= localization;
        }
    }

    /// <summary>
    /// 薬水交換ダイアログの返却結果
    /// </summary>
    public struct PotionReplaceDialogResult
    {
        public bool IsCanceled;
        public int SelectedPotionIndex;
    }

    /// <summary>
    /// 薬水交換ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattlePotionReplaceDialogParam
    {
        public BattlePotionReplaceDialogParam(BattlePotionReplaceSnapshot snapshot)
        {
            Snapshot = snapshot;
        }

        public BattlePotionReplaceSnapshot Snapshot { get; }
    }

    /// <summary>
    /// ダイアログ表示要求生成クラス
    /// </summary>
    public static class BattleDialogOpenParams
    {
        public static UIDialogOpenParam Cached(object payload)
        {
            return new UIDialogOpenParam(payload, true);
        }

        public static UIDialogOpenParam SingleUse(object payload)
        {
            return new UIDialogOpenParam(payload, false);
        }
    }

    /// <summary>
    /// イベントダイアログのアクション種別
    /// </summary>
    public enum EventDialogActionType
    {
        SelectChoice,
    }

    /// <summary>
    /// イベントダイアログの返却結果
    /// </summary>
    public struct EventDialogResult
    {
        public EventDialogActionType Action;
        public int ChoiceId;
    }

    /// <summary>
    /// イベントダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattleEventDialogParam
    {
        public BattleEventDialogParam(BattleEventSnapshot snapshot, ILocalizationService localization = null)
        {
            Snapshot = snapshot;
            Localization = localization;
        }

        public ILocalizationService Localization { get; }
        public BattleEventSnapshot Snapshot { get; }
    }

    /// <summary>
    /// パイル確認ダイアログ表示パラメータクラス
    /// </summary>
    public sealed class BattlePileInspectDialogParam
    {
        public Action<Action> BindClose { get; }
        public float ScrollPosition { get; set; } = 1f;

        public BattlePileInspectDialogParam(BattlePileInspectSnapshot snapshot, ILocalizationService localization = null,
            Action<Action> bindClose = null)
        {
            BindClose = bindClose;
            Snapshot = snapshot;
            Localization = localization;
        }

        public BattlePileInspectSnapshot Snapshot { get; }
        public ILocalizationService Localization { get; }
    }
}
