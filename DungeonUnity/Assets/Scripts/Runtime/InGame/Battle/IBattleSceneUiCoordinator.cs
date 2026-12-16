using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;

namespace Dungeon.Runtime.InGame.Battle
{
    /// <summary>
    /// BattleScene UI遷移調整インターフェース
    /// </summary>
    public interface IBattleSceneUiCoordinator
    {
        UniTask InitializeAsync(IBattleSceneHostView hostView, CancellationToken ct);
        UniTask ShowMapAsync(BattleMapSnapshot snapshot, Action<int> onMapNodeClicked, CancellationToken ct,
            Action onSaveQuit = null, Action onReturnToReward = null);
        UniTask ShowBattleMapAsync(BattleMapSnapshot snapshot, CancellationToken ct);
        UniTask<RunMenuAction> ShowBattleMenuAsync(CancellationToken ct);
        UniTask ShowBattleAsync(CancellationToken ct);
        UniTask<RewardDialogResult> ShowRewardAsync(BattleRewardSnapshot snapshot, CancellationToken ct, Func<RewardDialogActionType, BattleRewardSnapshot> onRewardClaimed = null);
        UniTask<RestShopDialogAction> ShowRestShopAsync(BattleRestShopSnapshot snapshot, CancellationToken ct, Func<BattleRestShopSnapshot> onRest = null);
        UniTask ShowResultAsync(BattleResultSnapshot snapshot, CancellationToken ct);
        UniTask<ShopDialogResult> ShowShopAsync(BattleShopSnapshot snapshot, CancellationToken ct, Func<int, BattleShopSnapshot> onPurchase = null);
        UniTask<CardSelectDialogResult> ShowCardSelectAsync(BattleCardSelectDialogParam param, CancellationToken ct, BattleSceneSnapshot snapshot = null);
        UniTask<bool> ShowTreasureAsync(CancellationToken ct);
        UniTask<EventDialogResult> ShowEventAsync(BattleEventSnapshot snapshot, CancellationToken ct);
        UniTask<RuntimeRewardEntry> ShowCardPickAsync(BattleRewardSnapshot snapshot, CancellationToken ct);
        UniTask<PotionReplaceDialogResult> ShowPotionReplaceAsync(BattlePotionReplaceSnapshot snapshot, CancellationToken ct);
        UniTask ShowPileInspectAsync(BattlePileInspectSnapshot snapshot, CancellationToken ct);
        void Dispose();
    }
}
