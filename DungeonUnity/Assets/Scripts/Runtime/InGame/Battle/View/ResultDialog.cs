using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 冒険結果と終了時の所持品を表示する
    /// </summary>
    public sealed class ResultDialog : UIDialogBase, IResultDialogView
    {
        [SerializeField] private TFTextUGUI _resultText;
        [SerializeField] private TFTextUGUI _floorText;
        [SerializeField] private TFTextUGUI _normalWinsText;
        [SerializeField] private TFTextUGUI _eliteWinsText;
        [SerializeField] private TFTextUGUI _bossWinsText;
        [SerializeField] private TFTextUGUI _hpText;
        [SerializeField] private TFTextUGUI _goldText;
        [SerializeField] private Image _retreatShade;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _inventoryButton;
        [SerializeField] private Button _returnToResultButton;
        [SerializeField] private GameObject _summary;
        [SerializeField] private GameObject _inventory;
        [SerializeField] private ScrollRect _inventoryScroll;
        [SerializeField] private Transform _cards;
        [SerializeField] private Transform _relics;
        [SerializeField] private GameObject _emptyCards;
        [SerializeField] private GameObject _emptyRelics;
        [SerializeField] private MultiIconView _inventoryRow;
        [SerializeField] private BattlePresentationCatalog _catalog;

        private readonly List<MultiIconView> _rows = new List<MultiIconView>();
        private Action _onBackClicked;
        private BattleResultSnapshot _snapshot;
        private bool _inventoryBuilt;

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
            _backButton.onClick.RemoveListener(OnBackPressedInternal);
            _inventoryButton.onClick.RemoveListener(OpenInventory);
            _returnToResultButton.onClick.RemoveListener(ShowSummary);
            _onBackClicked = null;
        }

        /// <summary>
        /// 結果文言反映
        /// </summary>
        public void SetResultText(string message)
        {
            _resultText.text = message;
        }

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var payload = param as BattleResultDialogParam;
            _snapshot = payload?.Snapshot ?? new BattleResultSnapshot();
            ApplySummary(payload);
            ShowSummary();
            var stats = new[] { _floorText, _normalWinsText, _eliteWinsText, _bossWinsText, _hpText, _goldText };
            for (int i = 0; i < stats.Length; i++)
                RunTransition.RevealAsync(stats[i], i, DialogToken).Forget();
            _backButton.onClick.AddListener(OnBackPressedInternal);
            _inventoryButton.onClick.AddListener(OpenInventory);
            _returnToResultButton.onClick.AddListener(ShowSummary);

            return UniTask.CompletedTask;
        }

        private void ApplySummary(BattleResultDialogParam param)
        {
            string Localize(string key, string fallback) => BattleIconViewModelFactory.Localize(param?.Localization, key, fallback);
            SetResultText(_snapshot.Victory switch
            {
                true => Localize("battle.result.clear", "Victory…?"),
                false => Localize("battle.result.failed", BattleSceneConstants.RunFailedMessage),
                _ => string.Empty
            });

            bool retreat = _snapshot.Victory == false;
            var highlight = retreat ? new Color32(233, 222, 250, 255) : new Color32(255, 240, 206, 255);
            _retreatShade.enabled = retreat;
            _resultText.color = _floorText.color = highlight;
            _floorText.text = $"{_snapshot.ReachedFloor}<size=45> {Localize("battle.floor_suffix", "階")}</size>";

            string unit = Localize("battle.result.win_unit", "勝");
            ShowWins(_normalWinsText, _snapshot.NormalWins, unit, highlight);
            ShowWins(_eliteWinsText, _snapshot.EliteWins, unit, highlight);
            ShowWins(_bossWinsText, _snapshot.BossWins, unit, highlight);
            _hpText.text = $"{_snapshot.Hp} / {_snapshot.MaxHp}";
            _goldText.text = _snapshot.Gold.ToString();
        }

        private static void ShowWins(TFTextUGUI text, int wins, string unit, Color highlight)
        {
            text.color = highlight;
            text.text = $"{wins}<size=32><color=#CBB8DF> {unit}</color></size>";
        }

        private void OpenInventory()
        {
            _summary.SetActive(false);
            _inventory.SetActive(true);
            EnterPanel(_inventory, 1);
            if (_inventoryBuilt) return;

            foreach (RuntimeCard card in _snapshot.Cards)
            {
                if (card != null)
                    AddInventoryRow(_cards, BattleIconViewModelFactory.CreateCard(card), _catalog.FindCardArtwork(card));
            }

            foreach (MultiIconViewModel relic in _snapshot.Relics)
            {
                AddInventoryRow(_relics, relic, _catalog.FindItemArtwork(relic));
            }

            _emptyCards.SetActive(_snapshot.Cards.Count == 0);
            _emptyRelics.SetActive(_snapshot.Relics.Count == 0);
            Canvas.ForceUpdateCanvases();
            _inventoryScroll.verticalNormalizedPosition = 1f;
            _inventoryBuilt = true;
        }

        private void AddInventoryRow(Transform root, MultiIconViewModel item, Sprite sprite)
        {
            MultiIconView row = Instantiate(_inventoryRow, root);
            row.Bind(item, null);
            row.SetArtSprite(sprite);
            row.gameObject.SetActive(true);
            _rows.Add(row);
        }

        private void ShowSummary()
        {
            _inventory.SetActive(false);
            _summary.SetActive(true);
            if (_inventoryBuilt) EnterPanel(_summary, -1);
        }

        private void EnterPanel(GameObject panel, int direction)
        {
            RunTransition.SwitchAsync(null, panel.GetComponent<CanvasGroup>(), direction, DialogToken).Forget();
        }

        protected override void OnClosed()
        {
            UnwireButtons();
            foreach (MultiIconView row in _rows)
            {
                row.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(row.gameObject);
                else DestroyImmediate(row.gameObject);
            }
            _rows.Clear();
            _snapshot = null;
            _inventoryBuilt = false;
        }

        private void OnBackPressedInternal()
        {
            _onBackClicked?.Invoke();
            Close();
        }
    }
}
