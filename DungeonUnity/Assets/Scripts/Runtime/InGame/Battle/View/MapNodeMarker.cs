using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    internal enum MapNodeViewState
    {
        Current,
        Available,
        Visited,
        Fog
    }

    public sealed class MapNodeMarker : MonoBehaviour
    {
        [SerializeField] private Image _fill;
        [SerializeField] private Image _border;
        [SerializeField] private TFTextUGUI _roomLabel;
        [SerializeField] private RectTransform _currentLabel;
        [SerializeField] private GameObject _visitedMark;

        private static readonly Color32 AvailableBorder = new Color32(222, 180, 71, 255);

        internal void HighlightDestination(float amount)
        {
            transform.localScale = Vector3.one * (1 + .12f * amount);
            _border.color = Color.Lerp(AvailableBorder, Color.white, amount);
        }

        internal void ShowGraphState(MapNodeViewState state, bool labelOnRight)
        {
            (_fill.color, _border.color) = state switch
            {
                MapNodeViewState.Current => (new Color32(210, 243, 231, 255), new Color32(49, 185, 180, 255)),
                MapNodeViewState.Available => (new Color32(255, 249, 220, 255), AvailableBorder),
                MapNodeViewState.Visited => (new Color32(245, 242, 231, 255), new Color32(126, 170, 161, 255)),
                _ => (new Color32(255, 253, 245, 255), new Color32(153, 139, 166, 255))
            };
            _roomLabel.gameObject.SetActive(false);
            _visitedMark.SetActive(state == MapNodeViewState.Visited);
            _currentLabel.anchoredPosition = new Vector2(labelOnRight ? 134f : -134f, 0f);
            _currentLabel.gameObject.SetActive(state == MapNodeViewState.Current);
        }
    }
}
