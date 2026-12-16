using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.Common.UI.Binding;
using Dungeon.Runtime.InGame.Battle.Model;
using TFramework.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 冒険メニューと確認画面を同じ暗幕の上で切り替える
    /// </summary>
    public sealed class RunMenuDialog : UIDialogBase<RunMenuAction>
    {
        [SerializeField] private GameObject _sheet;
        [SerializeField] private RectTransform _confirmation;
        [SerializeField] private Toggle _music;
        [SerializeField] private Toggle _sound;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _suspend;
        [SerializeField] private Button _abandon;
        [SerializeField] private Button _back;
        [SerializeField] private Button _accept;
        [SerializeField] private TFTextUGUI _heading;
        [SerializeField] private TFTextUGUI _musicLabel;
        [SerializeField] private TFTextUGUI _soundLabel;
        [SerializeField] private TFTextUGUI _message;
        private ScreenInputBindings _controls;
        private RunMenuAction _pending;
        private RunMenuParam _param;
        private CanvasGroup _confirmationGroup;
        private float _confirmationTime;
        private bool _returning;

        public IUIAnimation CreateTransition()
        {
            var backdrop = GetComponent<Image>();
            var color = backdrop.color;
            var sheet = (RectTransform)_sheet.transform;
            var home = sheet.anchoredPosition;
            var bottom = sheet.InverseTransformPoint(((RectTransform)transform).TransformPoint(
                new Vector3(0, ((RectTransform)transform).rect.yMin, 0)));
            float distance = sheet.rect.yMax - bottom.y;
            return new RunTransition(.22f, .18f, (progress, shade) =>
            {
                backdrop.color = new Color(color.r, color.g, color.b, color.a * shade);
                sheet.anchoredPosition = home + Vector2.down * (distance * (1 - progress));
                if (_confirmation.gameObject.activeSelf) SetConfirmationProgress(progress);
            });
        }

        private void SetConfirmationProgress(float progress)
        {
            _confirmationGroup.interactable = progress >= 1 && !_returning;
            _confirmationGroup.alpha = progress;
            _confirmation.localScale = Vector3.one * Mathf.Lerp(.94f, 1, progress);
        }

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _param = (RunMenuParam)param;
            _confirmationGroup = _confirmation.GetComponent<CanvasGroup>();
            _heading.text = _param.Text("title", "メニュー");
            _musicLabel.text = _param.Text("music", "BGM");
            _soundLabel.text = _param.Text("sound", "効果音");
            Label(_resume, _param.Text("resume", "続ける"));
            Label(_suspend, _param.Text("suspend", "中断する"));
            Label(_abandon, _param.Text("abandon", "あきらめる"));
            Label(_back, _param.Text("back", "戻る"));
            _music.isOn = _param.MusicEnabled;
            _sound.isOn = _param.SoundEnabled;
            _controls = new ScreenInputBindings();
            _controls.Add(_music, _param.SetMusic);
            _controls.Add(_sound, _param.SetSound);
            _controls.Add(_resume, Back);
            _controls.Add(_suspend, () => Ask(RunMenuAction.Suspend));
            _controls.Add(_abandon, () => Ask(RunMenuAction.Abandon));
            _controls.Add(_back, Back);
            _controls.Add(_accept, Confirm);
            ShowSheet();
            return UniTask.CompletedTask;
        }

        private static void Label(Button button, string text)
        {
            button.GetComponentInChildren<TFTextUGUI>(true).text = text;
        }

        private void Ask(RunMenuAction action)
        {
            _pending = action;
            bool abandon = action == RunMenuAction.Abandon;
            _message.text = abandon
                ? _param.Text("ask_abandon", "冒険をあきらめますか？\n再開できません。")
                : _param.Text("ask_suspend", "冒険を中断しますか？");
            Label(_accept, abandon ? _param.Text("abandon", "あきらめる") : _param.Text("suspend", "中断する"));
            _sheet.SetActive(false);
            _confirmation.sizeDelta = new Vector2(854, abandon ? 556 : 496);
            _returning = false;
            _confirmationTime = Time.unscaledTime;
            _confirmation.gameObject.SetActive(true);
            SetConfirmationProgress(0);
        }

        private void ShowSheet()
        {
            _pending = RunMenuAction.Resume;
            _confirmation.gameObject.SetActive(false);
            _sheet.SetActive(true);
        }

        private void Confirm()
        {
            if (!_returning && _pending != RunMenuAction.Resume) CloseWithResult(_pending);
        }

        private void Back()
        {
            if (_pending == RunMenuAction.Resume) CloseWithResult(RunMenuAction.Resume);
            else if (!Application.isPlaying) ShowSheet();
            else if (!_returning)
            {
                _returning = true;
                _confirmationTime = Time.unscaledTime;
            }
        }

        protected override void OnBackgroundClicked() => Back();

        private void Update()
        {
            if (_controls == null || !CanvasGroup.interactable) return;
            if (_confirmation.gameObject.activeSelf)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _confirmationTime) / (_returning ? .12f : .16f));
                float v = _returning ? t : 1 - t;
                SetConfirmationProgress(1 - v * v * v);
                if (_returning && t >= 1) ShowSheet();
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Back();
        }

        protected override void OnClosed() => Release();
        protected override void OnTerminate() => Release();

        private void Release()
        {
            _controls?.Dispose();
            _controls = null;
            _param = null;
        }
    }
}
