using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.View;
using TFramework.Resource;
using TFramework.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Dungeon.Runtime.InGame.Battle
{
    /// <summary>
    /// ページスタックを維持したまま一時表示する画面の生成と解放を管理する
    /// </summary>
    public sealed class RunOverlayHost
    {
        private readonly IResourceService _resources;
        private readonly IObjectResolver _injector;

        public RunOverlayHost(IResourceService resources, IObjectResolver injector)
        {
            _resources = resources;
            _injector = injector;
        }

        public async UniTask<TResult> ShowDialogAsync<T, TResult>(string address, object param,
            Func<T, IUIAnimation> motion, Func<T, CancellationToken, UniTask<TResult>> wait,
            CancellationToken ct) where T : Component, IUIDialog
        {
            return await WithOverlayAsync<T, TResult>(address, async (dialog, group, token) =>
            {
                await dialog.OnPreOpenAsync(param, token);
                Canvas.ForceUpdateCanvases();
                var transition = motion(dialog);
                await transition.PlayShowAsync(group, token);
                dialog.OnOpened();
                TResult result = await wait(dialog, token);
                await dialog.OnPreCloseAsync(token);
                await transition.PlayHideAsync(group, token);
                dialog.OnClosed();
                return result;
            }, dialog => dialog.OnTerminate(), ct);
        }

        public async UniTask<TResult> WithOverlayAsync<T, TResult>(string address,
            Func<T, CanvasGroup, CancellationToken, UniTask<TResult>> show, Action<T> terminate,
            CancellationToken ct) where T : Component
        {
            var root = UnityEngine.Object.FindFirstObjectByType<UIRoot>();
            if (root == null) throw new InvalidOperationException("UIRoot が見つかりません");
            var parent = root.GetLayerContainer(UILayer.Dialog);
            var hud = root.GetComponentInChildren<BattleSupplyHudView>();
            var shield = hud != null ? hud.GetComponent<UnityEngine.UI.Image>() : null;
            T view = null;
            if (shield != null) shield.enabled = true;
            try
            {
                view = await _resources.InstantiateAsync<T>(address, parent, ct);
                var group = view.GetComponent<CanvasGroup>();
                group.alpha = 0;
                group.interactable = false;
                group.blocksRaycasts = true;
                var rect = (RectTransform)view.transform;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                _injector.InjectGameObject(view.gameObject);
                view.gameObject.SetActive(true);
                var task = show(view, group, ct);
                if (shield != null) shield.enabled = false;
                return await task;
            }
            finally
            {
                if (shield != null) shield.enabled = false;
                if (view != null)
                {
                    try { terminate(view); }
                    finally
                    {
                        view.gameObject.SetActive(false);
                        _resources.ReleaseInstance(view.gameObject);
                    }
                }
            }
        }
    }
}
