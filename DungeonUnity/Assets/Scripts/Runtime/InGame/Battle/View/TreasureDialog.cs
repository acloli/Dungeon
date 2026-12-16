using System.Threading;
using Cysharp.Threading.Tasks;
using TFramework.Localization;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 宝箱の開封と立ち去りを明示的な選択として返す
    /// </summary>
    public sealed class TreasureDialog : UIDialogBase<bool>
    {
        [SerializeField] private string _titleKey = "treasure.title";
        [SerializeField] private string _bodyKey = "treasure.body";
        [SerializeField] private TFTextUGUI _title;
        [SerializeField] private TFTextUGUI _body;
        [SerializeField] private Image _box;
        [SerializeField] private Image[] _stars;
        [SerializeField] private Button _open;
        [SerializeField] private Button _leave;
        private float _elapsed;
        private bool _submitted = true;
        private Vector2 _home;

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var language = param as ILocalizationService;
            string Text(string key, string fallback) =>
                language != null && language.HasKey(key) ? language.Get(key).Replace("\\n", "\n") : fallback;

            _title.text = Text(_titleKey, "迷宮の宝箱");
            _body.text = Text(_bodyKey, "石段の上に、肉球の印がついた箱がある。\n中には何が入っているのだろう？");
            _open.GetComponentInChildren<TFTextUGUI>().text = Text("treasure.open", "開ける");
            _leave.GetComponentInChildren<TFTextUGUI>().text = Text("treasure.leave", "開けずに立ち去る");
            var ribbon = (RectTransform)_title.transform.parent;
            ribbon.sizeDelta = new Vector2(Mathf.Clamp(_title.preferredWidth + 150, 475, 910), 95);
            _home = _box.rectTransform.anchoredPosition;
            _elapsed = 0;
            _submitted = false;
            _open.onClick.AddListener(Open);
            _leave.onClick.AddListener(Leave);
            return UniTask.CompletedTask;
        }

        private void Update()
        {
            if (_submitted || RunTransition.Speed <= 0) return;
            _elapsed += Time.unscaledDeltaTime * RunTransition.Speed;
            _box.rectTransform.anchoredPosition = _home + Vector2.up * (8 * (1 - Mathf.Cos(_elapsed * 2)));
            for (int i = 0; i < _stars.Length; i++)
                _stars[i].transform.localScale = Vector3.one * (.8f + .2f * Mathf.Sin(_elapsed * 3 + i));
        }

        private void Leave()
        {
            if (_submitted) return;
            _submitted = true;
            CloseWithResult(false);
        }

        private void Open()
        {
            if (_submitted) return;
            _submitted = true;
            OpenAsync(this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTask OpenAsync(CancellationToken ct)
        {
            await RunTransition.AnimateAsync(.34f, t =>
            {
                float scale = t < .4f ? 1 - .18f * t : .928f + (t - .4f) * .34f;
                _box.transform.localScale = Vector3.one * scale;
                _box.transform.localRotation = Quaternion.Euler(0, 0, 5 * Mathf.Sin(t * Mathf.PI));
                _box.canvasRenderer.SetAlpha(1 - Mathf.InverseLerp(.55f, 1, t));
            }, ct);
            ct.ThrowIfCancellationRequested();
            CloseWithResult(true);
        }

        protected override void OnBackgroundClicked() { }

        protected override void OnClosed()
        {
            _open.onClick.RemoveListener(Open);
            _leave.onClick.RemoveListener(Leave);
        }
    }
}
