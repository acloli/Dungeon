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
        // 0 で局内の追加演出を省略する
        public static float Speed { get; set; } = 1f;

        public static async UniTask AnimateAsync(float duration, Action<float> apply, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            float elapsed = 0;
            while (Application.isPlaying && Speed > 0 && elapsed < duration)
            {
                apply(elapsed / duration);
                await UniTask.NextFrame(ct);
                elapsed += Time.unscaledDeltaTime * Speed;
            }
            apply(1);
        }

        /// <summary>
        /// レイアウトの座標を変えずに項目を順番に表示する
        /// </summary>
        public static async UniTask RevealAsync(Component item, int index, CancellationToken ct)
        {
            if (item == null || !item.TryGetComponent<CanvasGroup>(out var group)) return;
            var scale = item.transform.localScale;
            float delay = index * .032f;
            float duration = delay + .14f;
            try
            {
                await AnimateAsync(duration, t =>
                {
                    if (group == null) return;
                    float v = Mathf.Clamp01((t * duration - delay) / .14f);
                    group.alpha = v;
                    group.transform.localScale = scale * (1 - .08f * (1 - v) * (1 - v));
                }, ct);
            }
            finally
            {
                if (group != null)
                {
                    group.alpha = 1;
                    group.transform.localScale = scale;
                }
            }
        }

        public static async UniTask PulseAsync(Transform target, CancellationToken ct)
        {
            var home = target.localScale;
            try
            {
                await AnimateAsync(.22f, t =>
                {
                    if (target != null) target.localScale = home * (1 + .12f * Mathf.Sin(t * Mathf.PI));
                }, ct);
            }
            finally
            {
                if (target != null) target.localScale = home;
            }
        }

        /// <summary>
        /// 同じページ内の切り替え中は両方の入力を止め、終了時に基準位置へ戻す
        /// </summary>
        public static async UniTask SwitchAsync(CanvasGroup from, CanvasGroup to, int direction, CancellationToken ct)
        {
            var a = from != null ? (RectTransform)from.transform : null;
            var b = (RectTransform)to.transform;
            var start = a != null ? a.anchoredPosition : Vector2.zero;
            var end = b.anchoredPosition;
            Vector2 distance = Vector2.right * (48 * direction);
            if (from != null) from.interactable = false;
            to.interactable = false;
            try
            {
                await AnimateAsync(.2f, t =>
                {
                    float u = 1 - Mathf.Pow(1 - t, 3);
                    if (from != null)
                    {
                        a.anchoredPosition = start - distance * u;
                        from.alpha = 1 - u;
                    }
                    b.anchoredPosition = end + distance * (1 - u);
                    to.alpha = u;
                }, ct);
            }
            finally
            {
                if (from != null)
                {
                    from.gameObject.SetActive(false);
                    a.anchoredPosition = start;
                    from.alpha = 1;
                    from.interactable = true;
                }
                if (to != null)
                {
                    b.anchoredPosition = end;
                    to.alpha = 1;
                    to.interactable = true;
                }
            }
        }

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
            await AnimateAsync(duration, t =>
            {
                float v = showing ? 1 - t : t;
                float shade = Mathf.Clamp01(t * duration / Mathf.Min(.15f, duration));
                _apply(1 - v * v * v, showing ? shade : 1 - shade);
            }, ct);
            target.interactable = showing;
            target.blocksRaycasts = showing;
            target.alpha = showing ? 1 : 0;
        }
    }
}
