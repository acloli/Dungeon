using System.Linq;
using Dungeon.Runtime.InGame.Battle.Model;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.InGame.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Tests.EditMode
{
    /// <summary>
    /// MapPageのEditorモードテストクラス
    /// </summary>
    [TestFixture]
    public sealed class MapPageTests
    {
        private const string MapPagePrefabPath = "Assets/Prefabs/InGame/UI/MapPage.prefab";
        private const float PositionTolerance = 0.01f;

        [TestCase(InGameNodeType.Battle, "BattleNodeTemplate")]
        [TestCase(InGameNodeType.EliteBattle, "EliteNodeTemplate")]
        [TestCase(InGameNodeType.Event, "EventNodeTemplate")]
        [TestCase(InGameNodeType.RestShop, "RestNodeTemplate")]
        [TestCase(InGameNodeType.Boss, "BossNodeTemplate")]
        [TestCase(InGameNodeType.Treasure, "TreasureNodeTemplate")]
        public void BuildMapButtons_UsesTemplateForNodeType(InGameNodeType nodeType, string expectedTemplateName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                RuntimeMapNode node = new RuntimeMapNode(
                    1,
                    "node",
                    1,
                    nodeType,
                    "Node",
                    string.Empty,
                    System.Array.Empty<int>());

                page.BuildMapButtons(new[] { node }, null);

                Transform nodeRoot = GetSerializedReference<Transform>(page, "_nodeRoot");
                Transform activeChild = nodeRoot.Cast<Transform>().Single(child => child.gameObject.activeSelf);

                Assert.That(activeChild.name, Is.EqualTo($"{expectedTemplateName}(Clone)"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void MapPagePrefab_DeclaresDistinctNodeTemplates()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            MapPage page = prefab.GetComponent<MapPage>();
            SerializedObject serialized = new SerializedObject(page);

            AssertDistinctTemplate(serialized, "_battleNodeButtonTemplate");
            AssertDistinctTemplate(serialized, "_eliteNodeButtonTemplate");
            AssertDistinctTemplate(serialized, "_eventNodeButtonTemplate");
            AssertDistinctTemplate(serialized, "_restNodeButtonTemplate");
            AssertDistinctTemplate(serialized, "_bossNodeButtonTemplate");
            AssertDistinctTemplate(serialized, "_treasureNodeButtonTemplate");
            AssertAssignedReference<Transform>(serialized, "_nodeRoot");
            AssertAssignedReference<Transform>(serialized, "_connectionRoot");
            AssertAssignedReference<Image>(serialized, "_connectionLineTemplate");

            Assert.That(serialized.FindProperty("_nodeSpacing").vector2Value, Is.EqualTo(new Vector2(288f, 288f)));
            Assert.That(serialized.FindProperty("_nodeOffset").vector2Value, Is.EqualTo(Vector2.zero));
            Assert.That(serialized.FindProperty("_connectionLineThickness").floatValue, Is.EqualTo(10f));
            Assert.That(serialized.FindProperty("_currentNodeScale").vector3Value, Is.EqualTo(new Vector3(1.08f, 1.08f, 1f)));
        }

        [Test]
        public void MapPagePrefab_NodeTypesHaveDistinctMarkers()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);

            Transform root = GetSerializedReference<Transform>(prefab.GetComponent<MapPage>(), "_nodeRoot");
            AssertMarkerIcon(root, "BattleNodeTemplate", "ItemIcon_Sole");
            AssertMarkerIcon(root, "EliteNodeTemplate", "ItemIcon_Sole");
            Assert.That(root.Find("EliteNodeTemplate/EliteStar").GetComponent<Image>().sprite.name, Is.EqualTo("ItemIcon_Star"));
            Assert.That(ReadText(root.Find("EventNodeTemplate/RoomIcon")), Is.EqualTo("？"));
            AssertMarkerIcon(root, "RestNodeTemplate", "ItemIcon_Bag_Fish");
            AssertMarkerIcon(root, "BossNodeTemplate", "ItemIcon_Cat_Icon_Purple");
            AssertMarkerIcon(root, "TreasureNodeTemplate", "ItemIcon_Box");
        }

        [Test]
        public void MapPagePrefab_TreasureTemplateDeclaresButtonAndLabel()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            Transform template = GetSerializedReference<Transform>(prefab.GetComponent<MapPage>(), "_nodeRoot")
                .Find("TreasureNodeTemplate");

            Assert.That(template, Is.Not.Null);
            Assert.That(template.GetComponent<BattleOptionButtonView>(), Is.Not.Null);
            Assert.That(template.GetComponent<Button>(), Is.Not.Null);
            Assert.That(ReadLabel(template), Is.EqualTo("Treasure"));
        }

        [Test]
        public void BuildMapButtons_WithSameTypeNodes_PreservesVisualOrder()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapButtons(
                    new[]
                    {
                        CreateNode(1, InGameNodeType.Battle, "Top"),
                        CreateNode(1, InGameNodeType.Battle, "Bottom")
                    },
                    null);

                string[] labels = GetActiveButtonLabels(page);

                Assert.That(labels, Is.EqualTo(new[] { "1.Top", "1.Bottom" }));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapButtons_WithMixedTypeNodes_PreservesVisualOrder()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapButtons(
                    new[]
                    {
                        CreateNode(2, InGameNodeType.RestShop, "Rest"),
                        CreateNode(2, InGameNodeType.Event, "Event")
                    },
                    null);

                string[] labels = GetActiveButtonLabels(page);

                Assert.That(labels, Is.EqualTo(new[] { "2.Rest", "2.Event" }));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapGraph_AppliesLayoutCoordinatesAndCreatesUiImageConnectionLines()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapGraph(
                    new[]
                    {
                        CreateNode(1, InGameNodeType.Battle, "Start", new[] { 1, 2 }),
                        CreateNode(2, InGameNodeType.EliteBattle, "Elite"),
                        CreateNode(2, InGameNodeType.Event, "Event")
                    },
                    new[]
                    {
                        new MapNodeLayout(0, 0f, 0f, 1),
                        new MapNodeLayout(1, 0.5f, 1f, 2),
                        new MapNodeLayout(2, -0.5f, 1f, 2)
                    },
                    new[] { 1 },
                    1,
                    0,
                    new[] { 0 },
                    null);

                Transform[] activeChildren = GetActiveChildren(page);
                Image[] activeConnectionLines = GetActiveConnectionLines(page);

                AssertVector2(ReadAnchoredPosition(activeChildren[0]), Vector2.zero);
                AssertVector2(ReadAnchoredPosition(activeChildren[1]), new Vector2(144f, 288f));
                AssertVector2(ReadAnchoredPosition(activeChildren[2]), new Vector2(-144f, 288f));

                Assert.That(activeConnectionLines, Has.Length.EqualTo(2));
                Assert.That(activeConnectionLines.All(line => line.GetComponent<MapRouteDots>() != null), Is.True);
                Assert.That(activeConnectionLines.All(line => line.raycastTarget == false), Is.True);
                AssertVector2(ReadAnchoredPosition(activeConnectionLines[0].transform), new Vector2(72f, 144f));
                AssertVector2(ReadSize(activeConnectionLines[0].transform), new Vector2(Mathf.Sqrt(103680f), 10f));
                Assert.That((Color32)activeConnectionLines[0].color, Is.EqualTo((Color32)new Color(0.95f, 0.74f, 0.28f, 0.8f)));
                Assert.That((Color32)activeConnectionLines[1].color, Is.EqualTo((Color32)new Color(0.44f, 0.47f, 0.55f, 0.25f)));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapGraph_DisablesFogNodeAndHighlightsCurrentNode()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapGraph(
                    new[]
                    {
                        CreateNode(1, InGameNodeType.Battle, "Start", new[] { 1 }),
                        CreateNode(2, InGameNodeType.Event, "Event"),
                        CreateNode(3, InGameNodeType.Boss, "Boss")
                    },
                    new[]
                    {
                        new MapNodeLayout(0, 0f, 0f, 1),
                        new MapNodeLayout(1, 0f, 1f, 2),
                        new MapNodeLayout(2, 0f, 2f, 3)
                    },
                    new[] { 1 },
                    1,
                    0,
                    new[] { 0 },
                    null);

                Transform[] activeChildren = GetActiveChildren(page);

                Assert.That(activeChildren[0].GetComponent<Button>().interactable, Is.False);
                Assert.That(activeChildren[0].localScale, Is.EqualTo(new Vector3(1.08f, 1.08f, 1f)));
                Assert.That(activeChildren[0].GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));

                Assert.That(activeChildren[1].GetComponent<Button>().interactable, Is.True);
                Assert.That(activeChildren[1].localScale, Is.EqualTo(Vector3.one));
                Assert.That(activeChildren[1].GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));

                Assert.That(activeChildren[2].GetComponent<Button>().interactable, Is.False);
                Assert.That(activeChildren[2].localScale, Is.EqualTo(Vector3.one));
                Assert.That(activeChildren[2].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.58f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapGraph_HighlightsOnlyActualRouteNodes()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapGraph(
                    CreateRouteTestNodes(),
                    CreateRouteTestLayouts(),
                    new[] { 5 },
                    3,
                    3,
                    new[] { 0, 1, 3 },
                    null);

                Transform[] activeChildren = GetActiveChildren(page);

                Assert.That(activeChildren[0].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.68f));
                Assert.That(activeChildren[1].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.68f));
                Assert.That(activeChildren[2].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.58f));
                Assert.That(activeChildren[3].GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
                Assert.That(activeChildren[4].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.58f));
                Assert.That(activeChildren[5].GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
                Assert.That(activeChildren[6].GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.58f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapGraph_HighlightsOnlyActualRouteConnections()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapGraph(
                    CreateRouteTestNodes(),
                    CreateRouteTestLayouts(),
                    new[] { 5 },
                    3,
                    3,
                    new[] { 0, 1, 3 },
                    null);

                Image[] activeConnectionLines = GetActiveConnectionLines(page);

                Assert.That(activeConnectionLines, Has.Length.EqualTo(7));
                AssertColor(activeConnectionLines[0].color, new Color(0.22f, 0.82f, 0.78f, 0.85f));
                AssertColor(activeConnectionLines[1].color, new Color(0.44f, 0.47f, 0.55f, 0.25f));
                AssertColor(activeConnectionLines[2].color, new Color(0.22f, 0.82f, 0.78f, 0.85f));
                AssertColor(activeConnectionLines[3].color, new Color(0.44f, 0.47f, 0.55f, 0.25f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildMapGraph_KeepsAvailableConnectionsDistinctFromRoute()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapGraph(
                    CreateRouteTestNodes(),
                    CreateRouteTestLayouts(),
                    new[] { 5 },
                    3,
                    3,
                    new[] { 0, 1, 3 },
                    null);

                Image[] activeConnectionLines = GetActiveConnectionLines(page);

                AssertColor(activeConnectionLines[4].color, new Color(0.95f, 0.74f, 0.28f, 0.8f));
                AssertColor(activeConnectionLines[5].color, new Color(0.44f, 0.47f, 0.55f, 0.25f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void Apply_LongRouteShowsCurrentAndNextNodesAndOnlyAcceptsLegalTravel()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);
            GameObject previewInstance = Object.Instantiate(prefab);

            try
            {
                ((RectTransform)instance.transform).sizeDelta = new Vector2(1080f, 1920f);
                MapPage page = instance.GetComponent<MapPage>();
                var nodes = Enumerable.Range(1, 12).Select(floor => CreateNode(floor,
                    floor == 12 ? InGameNodeType.Boss : InGameNodeType.Battle, $"Floor {floor}",
                    floor < 12 ? new[] { floor } : System.Array.Empty<int>())).ToArray();
                var layouts = Enumerable.Range(0, 12).Select(index => new MapNodeLayout(index, 0, index, index + 1)).ToArray();
                var snapshot = new BattleMapSnapshot(nodes, new[] { 8 }, currentFloor: 8, totalFloors: 12,
                    currentNodeIndex: 7, mapRouteNodeIndices: Enumerable.Range(0, 8).ToArray(),
                    nodeLayouts: layouts, playerHp: 64, playerMaxHp: 80, gold: 99);
                int clicked = -1;
                int saveQuitCalls = 0;
                page.Apply(new BattleMapPageParam(snapshot, index => clicked = index, onSaveQuit: () => saveQuitCalls++));

                ScrollRect scroll = GetSerializedReference<ScrollRect>(page, "_scrollRect");
                Assert.That(scroll.horizontal, Is.False);
                Assert.That(scroll.vertical, Is.True);
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
                Assert.That(scroll.content.rect.height, Is.EqualTo(3440f).Within(PositionTolerance));
                Assert.That(scroll.content.anchoredPosition.y, Is.LessThan(0f));
                Transform[] visibleButtons = GetActiveChildren(page);
                RectTransform current = (RectTransform)visibleButtons[7];
                RectTransform next = (RectTransform)visibleButtons[8];
                float firstVisibleY = -scroll.content.anchoredPosition.y;
                Assert.That(136f + current.anchoredPosition.y - current.rect.height / 2f, Is.GreaterThan(firstVisibleY));
                Assert.That(136f + next.anchoredPosition.y + next.rect.height / 2f,
                    Is.LessThan(firstVisibleY + scroll.viewport.rect.height));
                visibleButtons[11].GetComponent<Button>().onClick.Invoke();
                Assert.That(clicked, Is.EqualTo(-1));
                visibleButtons[8].GetComponent<Button>().onClick.Invoke();
                Assert.That(clicked, Is.EqualTo(8));
                GetSerializedReference<Button>(page, "_saveQuitButton").onClick.Invoke();
                Assert.That(saveQuitCalls, Is.EqualTo(1));

                bool returned = false;
                MapPage previewPage = previewInstance.GetComponent<MapPage>();
                previewPage.Apply(new BattleMapPageParam(snapshot, _ => Assert.Fail("閲覧中の移動が通知された"), () => returned = true));
                Assert.That(GetActiveChildren(previewPage).All(node => !node.GetComponent<Button>().interactable), Is.True);
                Assert.That(GetSerializedReference<Button>(previewPage, "_saveQuitButton").gameObject.activeSelf, Is.False);
                GetSerializedReference<Button>(previewPage, "_returnButton").onClick.Invoke();
                Assert.That(returned, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(previewInstance);
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void SetMapButtonInteractable_MatchesDisplayedButtonOrder()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPagePrefabPath);
            GameObject instance = Object.Instantiate(prefab);

            try
            {
                MapPage page = instance.GetComponent<MapPage>();
                page.BuildMapButtons(
                    new[]
                    {
                        CreateNode(1, InGameNodeType.RestShop, "Rest"),
                        CreateNode(1, InGameNodeType.Event, "Event")
                    },
                    null);
                page.SetMapButtonInteractable(new[] { 0 });

                Transform[] activeChildren = GetActiveChildren(page);

                Assert.That(ReadLabel(activeChildren[0]), Is.EqualTo("1.Rest"));
                Assert.That(activeChildren[0].GetComponent<Button>().interactable, Is.True);
                Assert.That(ReadLabel(activeChildren[1]), Is.EqualTo("1.Event"));
                Assert.That(activeChildren[1].GetComponent<Button>().interactable, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static T GetSerializedReference<T>(Object target, string propertyName) where T : Object
        {
            SerializedObject serialized = new SerializedObject(target);
            return serialized.FindProperty(propertyName).objectReferenceValue as T;
        }

        private static void AssertAssignedReference<T>(SerializedObject serialized, string propertyName) where T : Object
        {
            T component = serialized.FindProperty(propertyName).objectReferenceValue as T;

            Assert.That(component, Is.Not.Null, $"{propertyName} should be assigned.");
        }

        private static void AssertDistinctTemplate(SerializedObject serialized, string propertyName)
        {
            Component component = serialized.FindProperty(propertyName).objectReferenceValue as Component;

            Assert.That(component, Is.Not.Null, $"{propertyName} should be assigned.");
            Assert.That(component.gameObject.name, Does.EndWith("NodeTemplate"));
        }

        private static void AssertMarkerIcon(Transform nodeRoot, string templateName, string expectedSprite)
        {
            Image image = nodeRoot.Find($"{templateName}/RoomIcon").GetComponent<Image>();
            Assert.That(image.sprite.name, Is.EqualTo(expectedSprite));
        }

        private static RuntimeMapNode CreateNode(int floor, InGameNodeType nodeType, string displayName)
        {
            return new RuntimeMapNode(
                floor,
                displayName,
                floor,
                nodeType,
                displayName,
                string.Empty,
                System.Array.Empty<int>());
        }

        private static RuntimeMapNode CreateNode(
            int floor,
            InGameNodeType nodeType,
            string displayName,
            int[] nextNodeIndices)
        {
            return new RuntimeMapNode(
                floor,
                displayName,
                floor,
                nodeType,
                displayName,
                string.Empty,
                nextNodeIndices);
        }

        private static RuntimeMapNode[] CreateRouteTestNodes()
        {
            return new[]
            {
                CreateNode(1, InGameNodeType.Battle, "Start", new[] { 1, 2 }),
                CreateNode(2, InGameNodeType.Event, "RouteEvent", new[] { 3 }),
                CreateNode(2, InGameNodeType.EliteBattle, "SkippedElite", new[] { 4 }),
                CreateNode(3, InGameNodeType.RestShop, "CurrentRest", new[] { 5, 6 }),
                CreateNode(3, InGameNodeType.Treasure, "SkippedTreasure", new[] { 6 }),
                CreateNode(4, InGameNodeType.Battle, "NextBattle"),
                CreateNode(4, InGameNodeType.Boss, "LockedBoss")
            };
        }

        private static MapNodeLayout[] CreateRouteTestLayouts()
        {
            return new[]
            {
                new MapNodeLayout(0, 0f, 0f, 1),
                new MapNodeLayout(1, -0.5f, 1f, 2),
                new MapNodeLayout(2, 0.5f, 1f, 2),
                new MapNodeLayout(3, -0.5f, 2f, 3),
                new MapNodeLayout(4, 0.5f, 2f, 3),
                new MapNodeLayout(5, -0.5f, 3f, 4),
                new MapNodeLayout(6, 0.5f, 3f, 4)
            };
        }

        private static string[] GetActiveButtonLabels(MapPage page)
        {
            Transform[] activeChildren = GetActiveChildren(page);
            return activeChildren.Select(ReadLabel).ToArray();
        }

        private static Transform[] GetActiveChildren(MapPage page)
        {
            Transform nodeRoot = GetSerializedReference<Transform>(page, "_nodeRoot");
            return nodeRoot.Cast<Transform>().Where(child => child.gameObject.activeSelf).ToArray();
        }

        private static Image[] GetActiveConnectionLines(MapPage page)
        {
            Transform connectionRoot = GetSerializedReference<Transform>(page, "_connectionRoot");
            return connectionRoot.Cast<Transform>()
                .Where(child => child.gameObject.activeSelf)
                .Select(child => child.GetComponent<Image>())
                .Where(image => image != null)
                .ToArray();
        }

        private static Vector2 ReadAnchoredPosition(Transform transform)
        {
            RectTransform rectTransform = transform as RectTransform;

            Assert.That(rectTransform, Is.Not.Null);
            return rectTransform.anchoredPosition;
        }

        private static Vector2 ReadSize(Transform transform)
        {
            RectTransform rectTransform = transform as RectTransform;

            Assert.That(rectTransform, Is.Not.Null);
            return rectTransform.sizeDelta;
        }

        private static string ReadLabel(Transform child)
        {
            return ReadText(child.Find("Label"));
        }

        private static string ReadText(Transform text)
        {
            Component label = text.GetComponents<Component>()
                .First(component => component.GetType().Name == "TFTextUGUI");
            SerializedObject serialized = new SerializedObject(label);
            return serialized.FindProperty("m_text").stringValue;
        }

        private static void AssertVector2(Vector2 actual, Vector2 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(PositionTolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(PositionTolerance));
        }

        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That((Color32)actual, Is.EqualTo((Color32)expected));
        }
    }
}
