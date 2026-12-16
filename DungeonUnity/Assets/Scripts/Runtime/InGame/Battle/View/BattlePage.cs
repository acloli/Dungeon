using TFramework.UI;
using UnityEngine;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// Sceneの戦闘Viewから表示されるCommonPage派生の画面
    /// </summary>
    public sealed class BattlePage : UIPageBase
    {
        [SerializeField] private GameObject[] _battleControls;

        public void SetRewardBackdrop(bool visible)
        {
            if (_battleControls != null)
            {
                foreach (GameObject control in _battleControls)
                {
                    if (control != null)
                    {
                        control.SetActive(!visible);
                    }
                }
            }

            if (CanvasGroup != null)
            {
                CanvasGroup.interactable = !visible;
                CanvasGroup.blocksRaycasts = !visible;
            }
        }
    }
}
