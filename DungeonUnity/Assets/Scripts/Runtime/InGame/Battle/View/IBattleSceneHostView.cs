using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;

namespace Dungeon.Runtime.InGame.Battle.View
{
    using System;

    /// <summary>
    /// BattleScene基底表示インターフェース
    /// </summary>
    public interface IBattleSceneHostView
    {
        bool IsBattleVisible { get; }
        IBattlePageView BattlePageView { get; }
        void BuildOwnedRelics(System.Collections.Generic.IReadOnlyList<MultiIconViewModel> relics, Action<int> onClicked);
        void SetOwnedRelicHint(string message, int selectedIndex);
        void ClearOwnedRelics();
        void BuildOwnedPotions(System.Collections.Generic.IReadOnlyList<MultiIconViewModel> potions, int capacity, Action<int> onClicked);
        void SetOwnedPotionHint(string message, int selectedIndex);
        void SetOwnedPotionUseVisible(bool visible, Action onClicked);
        void ClearOwnedPotions();
        void SetTravelShade(float opacity);
        void SetHostChromeInteractable(bool interactable);
        void RenderRunHud(BattleRunHudSnapshot snapshot, int recovery);
        void SetRunHudBehindDialog(bool behindDialog, bool aboveDimmer = true);
        void BindRunHud(Action map, Action deck, Action menu);
        void BindHudOverlay(Action close, Action switchView, bool mapOpen, bool deckOpen);
        void ReleaseRunHud();
        void WireHostBackgroundClick(Action onClicked);
        void UnwireHostBackgroundClick();

        /// <summary>
        /// 戦闘基底表示切り替え
        /// </summary>
        void SetBattleVisible(bool visible);
        void ShowRewardBackdrop();

        /// <summary>
        /// 中断ボタン表示切り替え
        /// </summary>
        void SetSaveQuitVisible(bool visible);

        /// <summary>
        /// 中断ボタン登録
        /// </summary>
        void WireSaveQuitButton(Action onSaveQuitClicked);

        /// <summary>
        /// 中断ボタン解除
        /// </summary>
        void UnwireSaveQuitButton();
    }
}
