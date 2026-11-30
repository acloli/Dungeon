using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 結果ダイアログクラス
    /// </summary>
    public sealed class ResultDialog : UIDialogBase, IResultDialogView
    {
        [SerializeField] private TFTextUGUI _resultText;
        [SerializeField] private Button _backButton;

        private Action _onBackClicked;

        /// <summary>
        /// 戻りボタン登録
        /// </summary>
        public void WireButtons(Action onBackClicked)
        {
            _onBackClicked = onBackClicked;
        }

        /// <summary>
        /// 戻りボタン解除
        /// </summary>
        public void UnwireButtons()
        {
            if (_backButton != null)
            {
                _backButton.onClick.RemoveAllListeners();
            }

            _onBackClicked = null;
        }

        /// <summary>
        /// 結果文言反映
        /// </summary>
        public void SetResultText(string message)
        {
            if (_resultText != null)
            {
                _resultText.text = message;
            }
        }

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            UnwireButtons();
            SetResultText(FormatResult(param as BattleResultDialogParam));
            if (_backButton != null)
            {
                _backButton.onClick.AddListener(OnBackPressedInternal);
            }

            return UniTask.CompletedTask;
        }

        private static string FormatResult(BattleResultDialogParam param)
        {
            BattleResultSnapshot result = param?.Snapshot;
            if (result?.Victory == null) return string.Empty;

            string format = result.Victory.Value
                ? BattleIconViewModelFactory.Localize(param.Localization, "battle.result.clear", BattleSceneConstants.ResultVictoryFormat)
                : BattleIconViewModelFactory.Localize(param.Localization, "battle.result.failed", BattleSceneConstants.RunFailedMessage);
            return result.Victory.Value
                ? string.Format(format.Replace("\\n", "\n"), result.Hp, result.MaxHp, result.Gold)
                : format;
        }

        protected override void OnClosed()
        {
            UnwireButtons();
        }

        private void OnBackPressedInternal()
        {
            _onBackClicked?.Invoke();
            Close();
        }
    }
}
