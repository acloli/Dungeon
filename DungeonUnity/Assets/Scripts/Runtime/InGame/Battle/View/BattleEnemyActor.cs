using System;
using System.Collections.Generic;
using System.Text;
using Dungeon.Runtime.InGame.Battle.Model;
using Game.MasterData.Generated;
using TFramework.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 敵の本体、HP、意図と状態だけを表示
    /// </summary>
    public sealed class BattleEnemyActor : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _art;
        [SerializeField] private Image _intentIcon;
        [SerializeField] private Image _secondaryIntent;
        [SerializeField] private TFTextUGUI _damageText;
        [SerializeField] private Image _hpFill;
        [SerializeField] private TFTextUGUI _hpText;
        [SerializeField] private TFTextUGUI _blockText;
        [SerializeField] private TFTextUGUI _nameText;
        [SerializeField] private TFTextUGUI _statusText;
        [SerializeField] private Image _targetGlow;
        private BattleEnemyViewModel _model;
        private BattlePresentationCatalog _catalog;

        public RectTransform Rect => (RectTransform)transform;
        public bool IsTargetable => _model != null && !_model.IsDefeated;
        public Vector2 AimPoint { get; private set; }

        public void Bind(BattleEnemyViewModel model, BattlePresentationCatalog catalog, Vector2 feet, int count,
            Action onClicked)
        {
            _model = model;
            _catalog = catalog;
            gameObject.SetActive(!model.IsDefeated);
            _button.onClick.RemoveAllListeners();
            _button.interactable = !model.IsDefeated;
            _button.onClick.AddListener(() => onClicked?.Invoke());
            float height = count > 4 ? 150 : model.IsBoss ? 270 : 200;
            Rect.anchorMin = Rect.anchorMax = new Vector2(0, 1);
            Rect.pivot = new Vector2(0, 1);
            Rect.sizeDelta = new Vector2(160, height + 140);
            Rect.anchoredPosition = new Vector2(feet.x - 80, -(feet.y - height - 70));
            SetBox(_art.rectTransform, 3, 70, 154, height);
            _art.sprite = catalog.FindEnemy(model.ArtworkKey);
            _art.preserveAspect = true;
            _art.color = new Color(.67f, .64f, .79f);
            SetBox(_hpText.rectTransform.parent as RectTransform, 6, height + 85, 148, 34);
            _hpText.text = $"{model.Hp} / {model.MaxHp}";
            _hpFill.fillAmount = Mathf.Clamp01(model.Hp / (float)model.MaxHp);
            _blockText.text = model.Block > 0 ? $"+{model.Block}" : string.Empty;
            SetBox(_blockText.rectTransform, 12, height + 118, 136, 28);
            _nameText.gameObject.SetActive(count == 1);
            _nameText.text = model.DisplayName;
            SetBox(_nameText.rectTransform, -40, height + 140, 240, 36);
            _statusText.text = BuildStatuses(model.Statuses, model.Buffs);
            SetBox(_statusText.rectTransform, 6, height + (count == 1 ? 180 : 144), 148, 64);
            _statusText.textWrappingMode = TextWrappingModes.Normal;
            _statusText.overflowMode = TextOverflowModes.Ellipsis;
            _statusText.enableAutoSizing = true;
            _statusText.fontSizeMin = 14;
            _statusText.fontSizeMax = 20;
            SetBox(_targetGlow.rectTransform, -15, height + 43, 190, 54);
            SetTargeted(false);
            AimPoint = new Vector2(feet.x - 64, feet.y - height * .45f);
            ApplyIntent(model.Intent);
        }

        public void SetTargeted(bool targeted)
        {
            _targetGlow.gameObject.SetActive(targeted);
            if (_art != null)
                _art.color = targeted ? new Color(.46f, .85f, .89f) : new Color(.67f, .64f, .79f);
        }

        private void ApplyIntent(BattleIntentViewModel intent)
        {
            _intentIcon.gameObject.SetActive(intent != null);
            bool attack = intent != null && (intent.Damage > 0 || intent.IntentType == IntentType.Attack ||
                                             intent.IntentType == IntentType.AttackDebuff ||
                                             intent.IntentType == IntentType.AttackDefend);
            _damageText.gameObject.SetActive(attack);
            _secondaryIntent.gameObject.SetActive(false);
            if (intent == null) return;
            bool buff = intent.IntentType == IntentType.Buff;
            bool debuff = intent.StatusType != StatusType.None;
            _intentIcon.sprite = attack ? _catalog.AttackIntent :
                buff || debuff ? _catalog.DirectionIntent : _catalog.SpecialIntent;
            _intentIcon.rectTransform.localEulerAngles = new Vector3(0, 0, !attack && buff ? 180 : 0);
            _intentIcon.color = !attack && buff ? new Color(.7f, .88f, .79f) : Color.white;
            SetBox(_intentIcon.rectTransform, attack ? 12 : 56, 0, 50, 50);
            _damageText.text = intent.HitCount > 1 ? $"{intent.Damage}×{intent.HitCount}" : intent.Damage.ToString();
            if (attack && (debuff || intent.Block > 0))
            {
                _secondaryIntent.gameObject.SetActive(true);
                _secondaryIntent.sprite = _catalog.DirectionIntent;
                _secondaryIntent.rectTransform.localEulerAngles =
                    new Vector3(0, 0, intent.Block > 0 && !debuff ? 180 : 0);
            }
        }

        public static string BuildStatuses(IReadOnlyList<BattleStatusViewModel> statuses,
            IReadOnlyList<BattleStatusViewModel> buffs)
        {
            var text = new StringBuilder();
            Append(text, statuses);
            Append(text, buffs);
            return text.ToString();
        }

        private static void Append(StringBuilder text, IReadOnlyList<BattleStatusViewModel> values)
        {
            if (values == null) return;
            foreach (var value in values)
            {
                if (text.Length > 0) text.Append("  ");
                text.Append(value.Name).Append(' ').Append(value.Value);
            }
        }

        private static void SetBox(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
