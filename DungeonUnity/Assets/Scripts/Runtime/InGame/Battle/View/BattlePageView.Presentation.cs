using System;
using System.Collections.Generic;
using Dungeon.Runtime.InGame.Battle.Model;
using Game.MasterData.Generated;
using TFramework.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    public sealed partial class BattlePageView
    {
        [Header("Battle presentation")]
        [SerializeField] private RectTransform _presentationRoot;
        [SerializeField] private BattlePresentationCatalog _presentationCatalog;
        [SerializeField] private BattleEnemyActor _enemyActorTemplate;
        [SerializeField] private Image _playerPortrait;
        [SerializeField] private Image _playerHpFill;
        [SerializeField] private TFTextUGUI _playerHpValue;
        [SerializeField] private TFTextUGUI _playerBlockValue;
        [SerializeField] private TFTextUGUI _playerEnergyValue;
        [SerializeField] private TFTextUGUI _energyCapacityValue;
        [SerializeField] private TFTextUGUI _floorValue;
        [SerializeField] private TFTextUGUI _floorTotalValue;
        [SerializeField] private TFTextUGUI _goldValue;
        [SerializeField] private TFTextUGUI _nativePlayerStatuses;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _menuButton;
        private readonly List<BattleEnemyActor> _enemyActors = new List<BattleEnemyActor>();
        private BattleCombatSnapshot _combatSnapshot;

        public RectTransform PresentationRoot => _presentationRoot;
        public IReadOnlyList<BattleEnemyActor> EnemyActors => _enemyActors;

        public void WireHeaderButtons(Action onMap, Action onMenu)
        {
            if (_mapButton != null)
            {
                _mapButton.onClick.RemoveAllListeners();
                if (onMap != null) _mapButton.onClick.AddListener(() => { if (IsHandTransitioning) return; CancelCardPresentation(false); onMap(); });
            }
            if (_menuButton != null)
            {
                _menuButton.onClick.RemoveAllListeners();
                if (onMenu != null) _menuButton.onClick.AddListener(() => { if (IsHandTransitioning) return; CancelCardPresentation(false); onMenu(); });
            }
        }

        public void SetRunHeader(int currentFloor, int totalFloors, int gold)
        {
            SetText(_floorValue, currentFloor.ToString());
            SetText(_floorTotalValue, $"/ {totalFloors}");
            SetText(_goldValue, gold.ToString());
        }

        public void SetCombatSnapshot(BattleCombatSnapshot snapshot)
        {
            _combatSnapshot = snapshot;
            if (snapshot == null) return;
            SetText(_playerHpValue, $"{snapshot.PlayerHp} / {snapshot.PlayerMaxHp}");
            SetText(_playerBlockValue, snapshot.PlayerBlock > 0 ? snapshot.PlayerBlock.ToString() : string.Empty);
            SetText(_playerEnergyValue, snapshot.PlayerEnergy.ToString());
            SetText(_energyCapacityValue, $"/ {BattleSceneConstants.DefaultPlayerEnergy}");
            SetText(_nativePlayerStatuses, BattleEnemyActor.BuildStatuses(snapshot.PlayerStatuses, snapshot.PlayerBuffs));
            if (_nativePlayerStatuses != null)
            {
                _nativePlayerStatuses.textWrappingMode = TextWrappingModes.Normal;
                _nativePlayerStatuses.overflowMode = TextOverflowModes.Ellipsis;
                _nativePlayerStatuses.enableAutoSizing = true;
                _nativePlayerStatuses.fontSizeMin = 16;
                _nativePlayerStatuses.fontSizeMax = 20;
            }
            if (_playerHpFill != null)
                _playerHpFill.fillAmount = Mathf.Clamp01(snapshot.PlayerHp / (float)Math.Max(1, snapshot.PlayerMaxHp));
            if (_playerPortrait != null && _presentationCatalog != null)
                _playerPortrait.sprite = _presentationCatalog.PlayerPortrait;
        }

        private bool BuildNativeEnemies(IReadOnlyList<BattleEnemyViewModel> enemies, Action<int> onClicked)
        {
            if (_enemyActorTemplate == null || _presentationCatalog == null || _presentationRoot == null)
                return false;
            _enemyActorTemplate.gameObject.SetActive(false);
            int count = enemies?.Count ?? 0;
            while (_enemyActors.Count < count)
                _enemyActors.Add(Instantiate(_enemyActorTemplate, _enemyActorTemplate.transform.parent));
            for (int i = _enemyActors.Count - 1; i >= count; i--)
            {
                _enemyActors[i].gameObject.SetActive(false);
                Destroy(_enemyActors[i].gameObject);
                _enemyActors.RemoveAt(i);
            }
            int aliveCount = 0;
            for (int i = 0; i < count; i++)
                if (!enemies[i].IsDefeated) aliveCount++;
            int aliveIndex = 0;
            for (int i = 0; i < count; i++)
            {
                int enemyIndex = i;
                var model = enemies[i];
                Vector2 feet = BattleUiLayout.EnemyPosition(aliveCount, aliveIndex, model.IsBoss);
                _enemyActors[i].Bind(model, _presentationCatalog, feet, aliveCount, () => ClickNativeEnemy(enemyIndex, onClicked));
                if (!model.IsDefeated) aliveIndex++;
            }
            return true;
        }

        private void LayoutNativeHand(IReadOnlyList<BattleHandCardViewModel> models)
        {
            if (_presentationRoot == null || _presentationCatalog == null) return;
            for (int i = 0; i < _handCards.Count; i++)
            {
                var card = _handCards[i];
                var model = models[i];
                card.SetPresentation(_presentationCatalog.FindArtwork(model.Card.ImageId),
                    model.Card.CardType == CardType.Skill ? "スキル" : model.Card.CardType == CardType.Power ? "パワー" : "アタック", true);
                card.SetFrameColor(model.Card.Rarity == CardRarity.Rare ? new Color(.9f,.7f,.3f) :
                    model.Card.Rarity == CardRarity.Uncommon ? new Color(.3f,.63f,.91f) : new Color(.35f,.32f,.5f));

            }
        }

        private void ClearNativeEnemies()
        {
            foreach (var actor in _enemyActors)
            {
                if (actor == null) continue;
                actor.gameObject.SetActive(false);
                Destroy(actor.gameObject);
            }
            _enemyActors.Clear();
        }
    }
}
