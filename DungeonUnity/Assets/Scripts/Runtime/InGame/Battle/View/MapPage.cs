using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.Services;
using Dungeon.Runtime.InGame.Domain;
using TFramework.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Runtime.InGame.Battle.View
{
    /// <summary>
    /// マップ画面クラス
    /// </summary>
    public sealed class MapPage : UIPageBase, IMapPageView
    {
        [SerializeField] private Button _returnButton;
        [SerializeField] private Button _saveQuitButton;
        [SerializeField] private Transform _nodeRoot;
        [SerializeField] private BattleOptionButtonView _battleNodeButtonTemplate;
        [SerializeField] private BattleOptionButtonView _eliteNodeButtonTemplate;
        [SerializeField] private BattleOptionButtonView _eventNodeButtonTemplate;
        [SerializeField] private BattleOptionButtonView _restNodeButtonTemplate;
        [SerializeField] private BattleOptionButtonView _bossNodeButtonTemplate;
        [SerializeField] private BattleOptionButtonView _treasureNodeButtonTemplate;
        [SerializeField] private TFTextUGUI _stateText;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _connectionRoot;
        [SerializeField] private Image _connectionLineTemplate;
        [SerializeField] private Vector2 _nodeSpacing = new Vector2(288f, 288f);
        [SerializeField] private Vector2 _nodeOffset = Vector2.zero;
        [SerializeField] private float _connectionLineThickness = 6f;
        [SerializeField] private Color _availableConnectionColor = new Color(0.95f, 0.74f, 0.28f, 0.8f);
        [SerializeField] private Color _visitedConnectionColor = new Color(0.22f, 0.82f, 0.78f, 0.85f);
        [SerializeField] private Color _fogConnectionColor = new Color(0.44f, 0.47f, 0.55f, 0.25f);
        [SerializeField] private float _currentNodeAlpha = 1f;
        [SerializeField] private float _availableNodeAlpha = 1f;
        [SerializeField] private float _visitedNodeAlpha = 0.68f;
        [SerializeField] private float _fogNodeAlpha = 0.32f;
        [SerializeField] private Vector3 _currentNodeScale = new Vector3(1.08f, 1.08f, 1f);

        private readonly List<BattleOptionButtonView> _buttons = new List<BattleOptionButtonView>();
        private readonly List<int> _buttonNodeIndices = new List<int>();
        private readonly List<Image> _connectionLines = new List<Image>();
        private const float EndPadding = 136f;
        private const float CurrentNodeViewportHeight = 0.316f;
        private float _routeTop;
        private BattleMapPageParam _param;
        private MapNodeMarker _destination;

        internal MapNodeMarker TakeDestination()
        {
            if (_scrollRect != null) _scrollRect.StopMovement();
            var destination = _destination;
            _destination = null;
            return destination;
        }

        /// <summary>
        /// ページ表示内容適用
        /// </summary>
        public void Apply(BattleMapPageParam param)
        {
            _destination = null;
            bool keepScroll = _param != null && param != null
                && _param.Snapshot.CurrentNodeIndex == param.Snapshot.CurrentNodeIndex
                && _param.Snapshot.TotalFloors == param.Snapshot.TotalFloors
                && _param.IsReadOnly == param.IsReadOnly;
            Vector2 scrollPosition = _scrollRect != null && _scrollRect.content != null
                ? _scrollRect.content.anchoredPosition : Vector2.zero;
            _param = param;
            BindAction(_returnButton, param?.OnReturn);
            // 共通ヘッダーがない単独表示ではページ内の入口を使う
            BindAction(_saveQuitButton, param != null && !param.IsReadOnly ? param.OnSaveQuit : null);
            if (_param == null)
            {
                ClearDynamicButtons();
                SetMapStateText(string.Empty);
                return;
            }

            BattleMapSnapshot snapshot = _param.Snapshot;
            bool readOnly = _param.IsReadOnly;
            if (_param.OnReturn != null && _returnButton != null)
            {
                TFTextUGUI label = _returnButton.GetComponentInChildren<TFTextUGUI>(true);
                if (label != null)
                {
                    label.text = readOnly ? "続ける" : "報酬に戻る";
                    label.SetLocalizationKey(readOnly ? "battle.menu.resume" : "battle.reward.return");
                }
            }
            BuildMapGraph(snapshot.Nodes, snapshot.NodeLayouts,
                readOnly ? Array.Empty<int>() : snapshot.AvailableNodeIndices,
                snapshot.CurrentFloor, snapshot.CurrentNodeIndex, snapshot.MapRouteNodeIndices,
                readOnly ? null : _param.OnMapNodeClicked);
            SetMapStateText(readOnly ? string.Empty : BattleIconViewModelFactory.Localize(
                _param.Localization, "battle.map.choose_destination", "次の行き先を選択"));

            if (keepScroll && _scrollRect != null && _scrollRect.content != null)
            {
                _scrollRect.content.anchoredPosition = scrollPosition;
            }
            else
            {
                SetScrollPosition(snapshot.CurrentFloor);
            }
        }

        private static void BindAction(Button button, Action action)
        {
            if (button == null)
            {
                return;
            }
            button.onClick.RemoveAllListeners();
            button.gameObject.SetActive(action != null);
            if (action != null) button.onClick.AddListener(() => action());
        }

        /// <summary>
        /// マップ状態文言反映
        /// </summary>
        public void SetMapStateText(string message)
        {
            if (_stateText != null)
            {
                _stateText.text = message;
            }
        }

        /// <summary>
        /// ノード選択ボタン構築
        /// </summary>
        public void BuildMapButtons(IReadOnlyList<RuntimeMapNode> nodes, Action<int> onClicked)
        {
            ClearDynamicButtons();
            if (_nodeRoot == null || nodes == null)
            {
                return;
            }

            SetNodeRootLayoutEnabled(true);
            DeactivateTemplate(_battleNodeButtonTemplate);
            DeactivateTemplate(_eliteNodeButtonTemplate);
            DeactivateTemplate(_eventNodeButtonTemplate);
            DeactivateTemplate(_restNodeButtonTemplate);
            DeactivateTemplate(_bossNodeButtonTemplate);
            DeactivateTemplate(_treasureNodeButtonTemplate);
            DeactivateConnectionTemplate(_connectionLineTemplate);

            for (int i = 0; i < nodes.Count; i++)
            {
                int nodeIndex = i;
                RuntimeMapNode node = nodes[nodeIndex];
                BattleOptionButtonView template = ResolveTemplate(node.NodeType);
                if (template == null)
                {
                    continue;
                }

                BattleOptionButtonView button = Instantiate(template, _nodeRoot);
                button.gameObject.SetActive(true);
                button.Configure(
                    string.Format(BattleSceneConstants.MapNodeLabelFormat, node.Floor, node.DisplayName),
                    delegate
                    {
                        onClicked?.Invoke(nodeIndex);
                    });
                _buttons.Add(button);
                _buttonNodeIndices.Add(nodeIndex);
            }
        }

        /// <summary>
        /// 遷移可能ノード反映
        /// </summary>
        public void SetMapButtonInteractable(IReadOnlyList<int> allowedIndices)
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                int nodeIndex = i < _buttonNodeIndices.Count ? _buttonNodeIndices[i] : i;
                _buttons[i].SetInteractable(ContainsIndex(allowedIndices, nodeIndex));
            }
        }

        /// <summary>
        /// グラフ形式マップ構築
        /// </summary>
        public void BuildMapGraph(
            IReadOnlyList<RuntimeMapNode> nodes,
            IReadOnlyList<MapNodeLayout> layouts,
            IReadOnlyList<int> availableNodeIndices,
            int currentFloor,
            int currentNodeIndex,
            IReadOnlyList<int> mapRouteNodeIndices,
            Action<int> onNodeClicked)
        {
            ClearDynamicButtons();
            if (_nodeRoot == null || nodes == null)
            {
                return;
            }

            SetNodeRootLayoutEnabled(false);
            DeactivateTemplate(_battleNodeButtonTemplate);
            DeactivateTemplate(_eliteNodeButtonTemplate);
            DeactivateTemplate(_eventNodeButtonTemplate);
            DeactivateTemplate(_restNodeButtonTemplate);
            DeactivateTemplate(_bossNodeButtonTemplate);
            DeactivateTemplate(_treasureNodeButtonTemplate);
            DeactivateConnectionTemplate(_connectionLineTemplate);

            Dictionary<int, MapNodeLayout> layoutByNodeIndex = BuildLayoutLookup(layouts);
            Dictionary<int, Vector2> positionByNodeIndex = BuildPositionLookup(nodes, layoutByNodeIndex);
            _routeTop = 0f;
            foreach (Vector2 position in positionByNodeIndex.Values)
            {
                _routeTop = Mathf.Max(_routeTop, position.y);
            }
            ResizeScrollContent();
            BuildConnectionLines(nodes, positionByNodeIndex, availableNodeIndices, currentNodeIndex, mapRouteNodeIndices);
            BuildGraphButtons(nodes, positionByNodeIndex, availableNodeIndices, currentNodeIndex, mapRouteNodeIndices, onNodeClicked);
        }

        /// <summary>
        /// 表示フロア位置反映
        /// </summary>
        public void SetScrollPosition(int floor)
        {
            if (_scrollRect == null || _scrollRect.content == null || _scrollRect.viewport == null)
            {
                return;
            }

            ResizeScrollContent();
            float nodeY = (Mathf.Max(1, floor) - 1) * _nodeSpacing.y + _nodeOffset.y;
            float viewportHeight = _scrollRect.viewport.rect.height;
            float maxOffset = Mathf.Max(0f, _scrollRect.content.rect.height - viewportHeight);
            float offset = Mathf.Clamp(EndPadding + nodeY - viewportHeight * CurrentNodeViewportHeight, 0f, maxOffset);
            _scrollRect.StopMovement();
            _scrollRect.content.anchoredPosition = new Vector2(0f, -offset);
        }

        private void ResizeScrollContent()
        {
            if (_scrollRect == null || _scrollRect.content == null || _scrollRect.viewport == null)
            {
                return;
            }

            float height = Mathf.Max(_routeTop + EndPadding * 2, _scrollRect.viewport.rect.height);
            _scrollRect.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        /// <summary>
        /// 動的ノードボタン消去
        /// </summary>
        public void ClearDynamicButtons()
        {
            ClearButtons(_buttons);
            _buttonNodeIndices.Clear();
            ClearConnectionLines(_connectionLines);
        }

        protected override UniTask OnPreOpenAsync(object param, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            // 閲覧時は専用の遷移が位置と透明度を制御する
            if (TryGetComponent<RunWindowMotion>(out var motion))
                motion.enabled = (param as BattleMapPageParam)?.IsReadOnly != true;
            Canvas.ForceUpdateCanvases();
            Apply(param as BattleMapPageParam);
            return UniTask.CompletedTask;
        }

        public IUIAnimation CreatePreviewTransition()
        {
            var rect = (RectTransform)transform;
            float scale = Mathf.Min(rect.rect.width / 1080f, rect.rect.height / 1920f);
            return RunTransition.Preview(CanvasGroup, rect, scale);
        }

        protected override void OnClosed()
        {
            _param = null;
            BindAction(_returnButton, null);
            BindAction(_saveQuitButton, null);
            ClearDynamicButtons();
        }

        protected override void OnTerminate()
        {
            ClearDynamicButtons();
        }

        /// <summary>
        /// ノード種別に応じたテンプレートを返す
        /// </summary>
        private BattleOptionButtonView ResolveTemplate(InGameNodeType nodeType)
        {
            return nodeType switch
            {
                InGameNodeType.Battle => _battleNodeButtonTemplate,
                InGameNodeType.EliteBattle => _eliteNodeButtonTemplate ?? _battleNodeButtonTemplate,
                InGameNodeType.Event => _eventNodeButtonTemplate ?? _battleNodeButtonTemplate,
                InGameNodeType.RestShop => _restNodeButtonTemplate ?? _battleNodeButtonTemplate,
                InGameNodeType.Boss => _bossNodeButtonTemplate ?? _battleNodeButtonTemplate,
                InGameNodeType.Treasure => _treasureNodeButtonTemplate ?? _battleNodeButtonTemplate,
                _ => _battleNodeButtonTemplate
            };
        }

        /// <summary>
        /// グラフ用ノードボタン構築
        /// </summary>
        private void BuildGraphButtons(
            IReadOnlyList<RuntimeMapNode> nodes,
            IReadOnlyDictionary<int, Vector2> positionByNodeIndex,
            IReadOnlyList<int> availableNodeIndices,
            int currentNodeIndex,
            IReadOnlyList<int> mapRouteNodeIndices,
            Action<int> onNodeClicked)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                int nodeIndex = i;
                RuntimeMapNode node = nodes[nodeIndex];
                BattleOptionButtonView template = ResolveTemplate(node.NodeType);
                if (template == null)
                {
                    continue;
                }

                BattleOptionButtonView button = Instantiate(template, _nodeRoot);
                button.gameObject.SetActive(true);
                MapNodeViewState state = ResolveNodeState(nodeIndex, availableNodeIndices, currentNodeIndex, mapRouteNodeIndices);
                Action onClick = state == MapNodeViewState.Available && onNodeClicked != null
                    ? () =>
                    {
                        _destination = button.GetComponent<MapNodeMarker>();
                        onNodeClicked(nodeIndex);
                    }
                    : null;
                button.Configure(node.DisplayName, onClick);

                RectTransform rectTransform = button.transform as RectTransform;
                if (rectTransform != null && positionByNodeIndex.TryGetValue(nodeIndex, out Vector2 position))
                {
                    rectTransform.anchoredPosition = position;
                }

                ApplyNodeViewState(button, state);
                if (button.TryGetComponent(out MapNodeMarker marker))
                {
                    marker.ShowGraphState(state, positionByNodeIndex[nodeIndex].x > 0f);
                }

                _buttons.Add(button);
                _buttonNodeIndices.Add(nodeIndex);
            }
        }

        /// <summary>
        /// ノード間接続線構築
        /// </summary>
        private void BuildConnectionLines(
            IReadOnlyList<RuntimeMapNode> nodes,
            IReadOnlyDictionary<int, Vector2> positionByNodeIndex,
            IReadOnlyList<int> availableNodeIndices,
            int currentNodeIndex,
            IReadOnlyList<int> mapRouteNodeIndices)
        {
            Transform parent = _connectionRoot != null ? _connectionRoot : _nodeRoot;
            if (parent == null)
            {
                return;
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                if (!positionByNodeIndex.TryGetValue(i, out Vector2 startPosition))
                {
                    continue;
                }

                RuntimeMapNode sourceNode = nodes[i];
                IReadOnlyList<int> nextNodeIndices = sourceNode.NextNodeIndices;
                if (nextNodeIndices == null)
                {
                    continue;
                }

                for (int j = 0; j < nextNodeIndices.Count; j++)
                {
                    int targetIndex = nextNodeIndices[j];
                    if (targetIndex < 0 ||
                        targetIndex >= nodes.Count ||
                        !positionByNodeIndex.TryGetValue(targetIndex, out Vector2 endPosition))
                    {
                        continue;
                    }

                    Image line = CreateConnectionLine(parent);
                    ConfigureConnectionLine(
                        line,
                        startPosition,
                        endPosition,
                        ResolveConnectionColor(i, targetIndex, availableNodeIndices, currentNodeIndex, mapRouteNodeIndices));
                    _connectionLines.Add(line);
                }
            }
        }

        /// <summary>
        /// 接続線を生成する
        /// </summary>
        private Image CreateConnectionLine(Transform parent)
        {
            Image line;
            if (_connectionLineTemplate != null)
            {
                line = Instantiate(_connectionLineTemplate, parent);
            }
            else
            {
                GameObject lineObject = new GameObject("MapConnectionLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                lineObject.transform.SetParent(parent, false);
                line = lineObject.GetComponent<Image>();
            }

            line.gameObject.SetActive(true);
            line.raycastTarget = false;
            return line;
        }

        /// <summary>
        /// 接続線の位置と色を反映する
        /// </summary>
        private void ConfigureConnectionLine(Image line, Vector2 startPosition, Vector2 endPosition, Color color)
        {
            if (line == null)
            {
                return;
            }

            Vector2 delta = endPosition - startPosition;
            RectTransform rectTransform = line.transform as RectTransform;
            if (rectTransform != null)
            {
                rectTransform.anchorMin = new Vector2(0.5f, 0f);
                rectTransform.anchorMax = new Vector2(0.5f, 0f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.anchoredPosition = startPosition + (delta * 0.5f);
                rectTransform.sizeDelta = new Vector2(delta.magnitude, _connectionLineThickness);
                rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }

            line.color = color;
        }

        /// <summary>
        /// ノード表示状態を反映する
        /// </summary>
        private void ApplyNodeViewState(BattleOptionButtonView button, MapNodeViewState state)
        {
            if (button == null)
            {
                return;
            }

            button.SetInteractable(state == MapNodeViewState.Available);
            button.transform.localScale = state == MapNodeViewState.Current ? _currentNodeScale : Vector3.one;

            CanvasGroup canvasGroup = button.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = button.gameObject.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = ResolveNodeAlpha(state);
        }

        /// <summary>
        /// ノード表示状態を判定する
        /// </summary>
        private MapNodeViewState ResolveNodeState(
            int nodeIndex,
            IReadOnlyList<int> availableNodeIndices,
            int currentNodeIndex,
            IReadOnlyList<int> mapRouteNodeIndices)
        {
            if (nodeIndex == currentNodeIndex)
            {
                return MapNodeViewState.Current;
            }

            if (ContainsIndex(availableNodeIndices, nodeIndex))
            {
                return MapNodeViewState.Available;
            }

            if (currentNodeIndex >= 0 && ContainsIndex(mapRouteNodeIndices, nodeIndex))
            {
                return MapNodeViewState.Visited;
            }

            return MapNodeViewState.Fog;
        }

        /// <summary>
        /// ノード表示状態の透明度を返す
        /// </summary>
        private float ResolveNodeAlpha(MapNodeViewState state)
        {
            return state switch
            {
                MapNodeViewState.Current => _currentNodeAlpha,
                MapNodeViewState.Available => _availableNodeAlpha,
                MapNodeViewState.Visited => _visitedNodeAlpha,
                _ => _fogNodeAlpha
            };
        }

        /// <summary>
        /// 接続線の色を返す
        /// </summary>
        private Color ResolveConnectionColor(
            int sourceIndex,
            int targetIndex,
            IReadOnlyList<int> availableNodeIndices,
            int currentNodeIndex,
            IReadOnlyList<int> mapRouteNodeIndices)
        {
            if (sourceIndex == currentNodeIndex && ContainsIndex(availableNodeIndices, targetIndex))
            {
                return _availableConnectionColor;
            }

            if (ContainsRouteEdge(mapRouteNodeIndices, sourceIndex, targetIndex))
            {
                return _visitedConnectionColor;
            }

            return _fogConnectionColor;
        }

        /// <summary>
        /// レイアウト位置辞書を構築する
        /// </summary>
        private Dictionary<int, MapNodeLayout> BuildLayoutLookup(IReadOnlyList<MapNodeLayout> layouts)
        {
            Dictionary<int, MapNodeLayout> lookup = new Dictionary<int, MapNodeLayout>();
            if (layouts == null)
            {
                return lookup;
            }

            for (int i = 0; i < layouts.Count; i++)
            {
                MapNodeLayout layout = layouts[i];
                if (layout != null)
                {
                    lookup[layout.NodeIndex] = layout;
                }
            }

            return lookup;
        }

        /// <summary>
        /// ノード位置辞書を構築する
        /// </summary>
        private Dictionary<int, Vector2> BuildPositionLookup(
            IReadOnlyList<RuntimeMapNode> nodes,
            IReadOnlyDictionary<int, MapNodeLayout> layoutByNodeIndex)
        {
            Dictionary<int, Vector2> lookup = new Dictionary<int, Vector2>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (layoutByNodeIndex.TryGetValue(i, out MapNodeLayout layout))
                {
                    lookup[i] = new Vector2(
                        _nodeOffset.x + (layout.X * _nodeSpacing.x),
                        _nodeOffset.y + (layout.Y * _nodeSpacing.y));
                }
                else
                {
                    lookup[i] = new Vector2(_nodeOffset.x, _nodeOffset.y + (Mathf.Max(1, nodes[i].Floor) - 1) * _nodeSpacing.y);
                }
            }

            return lookup;
        }

        /// <summary>
        /// ノードルートの自動レイアウト有効状態を切り替える
        /// </summary>
        private void SetNodeRootLayoutEnabled(bool enabled)
        {
            if (_nodeRoot == null)
            {
                return;
            }

            LayoutGroup layoutGroup = _nodeRoot.GetComponent<LayoutGroup>();
            if (layoutGroup != null)
            {
                layoutGroup.enabled = enabled;
            }
        }

        /// <summary>
        /// テンプレートを非表示にする
        /// </summary>
        private static void DeactivateTemplate(BattleOptionButtonView template)
        {
            if (template != null)
            {
                template.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 接続線テンプレートを非表示にする
        /// </summary>
        private static void DeactivateConnectionTemplate(Image template)
        {
            if (template != null)
            {
                template.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 動的ボタン一覧消去
        /// </summary>
        private static void ClearButtons(List<BattleOptionButtonView> buttons)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                BattleOptionButtonView button = buttons[i];
                if (button == null)
                {
                    continue;
                }

                button.Clear();
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }

            buttons.Clear();
        }

        /// <summary>
        /// 動的接続線一覧消去
        /// </summary>
        private static void ClearConnectionLines(List<Image> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                Image line = lines[i];
                if (line == null)
                {
                    continue;
                }

                line.gameObject.SetActive(false);
                Destroy(line.gameObject);
            }

            lines.Clear();
        }

        /// <summary>
        /// 遷移可能ノード判定
        /// </summary>
        private static bool ContainsIndex(IReadOnlyList<int> indices, int index)
        {
            if (indices == null)
            {
                return false;
            }

            for (int i = 0; i < indices.Count; i++)
            {
                if (indices[i] == index)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 実際に通過した接続線か判定する
        /// </summary>
        private static bool ContainsRouteEdge(IReadOnlyList<int> routeNodeIndices, int sourceIndex, int targetIndex)
        {
            if (routeNodeIndices == null)
            {
                return false;
            }

            for (int i = 0; i < routeNodeIndices.Count - 1; i++)
            {
                if (routeNodeIndices[i] == sourceIndex && routeNodeIndices[i + 1] == targetIndex)
                {
                    return true;
                }
            }

            return false;
        }

    }
}
