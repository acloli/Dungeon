using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// 暗幕の濃さと本体の移動を分離し、遷移中も背面への入力を遮断する
    /// </summary>
    public sealed class RunTransition : IUIAnimation
    {
        private readonly float _enter;
        private readonly float _exit;
        private readonly Action<float, float> _apply;

        public RunTransition(float enter, float exit, Action<float, float> apply)
        {
            _enter = enter;
            _exit = exit;
            _apply = apply;
        }

        /// <summary>
        /// 地図とカード一覧を同じ距離だけ下から浮かせる
        /// </summary>
        public static RunTransition Preview(CanvasGroup group, RectTransform content, float scale)
        {
            var backdrop = group.GetComponent<Image>();
            var color = backdrop.color;
            var home = content.anchoredPosition;
            return new RunTransition(.20f, .16f, (progress, shade) =>
            {
                backdrop.color = new Color(color.r, color.g, color.b, color.a * shade);
                content.anchoredPosition = home + Vector2.down * (48 * scale * (1 - progress));
                group.alpha = progress;
            });
        }

        public UniTask PlayShowAsync(CanvasGroup target, CancellationToken ct) => PlayAsync(target, true, ct);
        public UniTask PlayHideAsync(CanvasGroup target, CancellationToken ct) => PlayAsync(target, false, ct);

        private async UniTask PlayAsync(CanvasGroup target, bool showing, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            target.interactable = false;
            target.blocksRaycasts = true;
            target.alpha = 1;
            float duration = showing ? _enter : _exit;
            float start = Time.unscaledTime;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                float elapsed = Time.unscaledTime - start;
                float t = Mathf.Clamp01(elapsed / duration);
                float v = showing ? 1 - t : t;
                float shade = Mathf.Clamp01(elapsed / Mathf.Min(.15f, duration));
                _apply(1 - v * v * v, showing ? shade : 1 - shade);
                if (t >= 1) break;
                await UniTask.NextFrame(ct);
            }
            target.interactable = showing;
            target.blocksRaycasts = showing;
            target.alpha = showing ? 1 : 0;
        }
    }
}
