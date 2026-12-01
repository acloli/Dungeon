using Dungeon.Runtime.InGame.Battle.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Editor.BattleUi
{
    public static partial class BattleUiPrefabBuilder
    {
        [MenuItem("Tools/Neko Relic/Rebuild Event Dialog")]
        public static void BuildEventDialog()
        {
            _font = LoadSupplyFont();
            EditSupplyPrefab(null, "EventDialog", root =>
            {
                var view = root.GetComponent<EventDialog>();
                var content = SupplyDialogViewport(root);
                const string panel = "Assets/Sprites/Common/Panel/Popup_01_Bg.png";
                const string row = "Assets/Sprites/Common/Panel/PanelFrame_01_Basic_Round_84.png";
                SupplyImage("Rim", content, panel, 65, 565, 950, 924, ColorOf("#4134A6"), 1.35f);
                SupplyImage("Surface", content, panel, 85, 585, 910, 884, ColorOf("#523EC9"), 1.7f);
                SupplyImage("StoryPaper", content, row, 96, 640, 888, 306, ColorOf("#F3E8D5"));
                var art = Picture("Illustration", content, null, 114, 664, 228, 250);
                art.preserveAspect = true;
                var title = SupplyTitle(content, 608, 450, string.Empty);
                var ribbon = (RectTransform)title.transform.parent;
                ribbon.pivot = new Vector2(.5f, 0);
                title.textWrappingMode = TextWrappingModes.Normal;
                title.enableAutoSizing = true;
                title.fontSizeMin = 26;
                title.fontSizeMax = 52;
                title.overflowMode = TextOverflowModes.Ellipsis;

                ScrollRect story = SupplyScroll("StoryScroll", content, 362, 664, 604, 256, out var storyList);
                VerticalStack(storyList, 0);
                storyList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var body = Label("Body", storyList, 0, 0, 604, 100, string.Empty, 38, SupplyInk);
                body.textWrappingMode = TextWrappingModes.Normal;
                body.alignment = TextAlignmentOptions.TopLeft;
                ScrollRect choices = SupplyScroll("ChoiceScroll", content, 100, 970, 880, 468, out var list);
                VerticalStack(list, 12);
                list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var surface = SupplyImage("Choice", list, row, 0, 0, 880, 105, ColorOf("#F2EDFA"), 1.83f);
                surface.raycastTarget = true;
                var button = surface.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                surface.gameObject.AddComponent<LayoutElement>().preferredHeight = 105;
                var label = Label("Label", surface.transform, 0, 0, 810, 100, string.Empty, 38, SupplyInk);
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(35, 8);
                label.rectTransform.offsetMax = new Vector2(-35, -8);
                label.textWrappingMode = TextWrappingModes.Normal;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                button.gameObject.SetActive(false);
                Set(view, "_titleText", title);
                Set(view, "_bodyText", body);
                Set(view, "_titleRibbon", ribbon);
                Set(view, "_storyScroll", story);
                Set(view, "_choiceScroll", choices);
                Set(view, "_illustration", art);
                Set(view, "_catalog", AssetDatabase.LoadAssetAtPath<BattlePresentationCatalog>(CatalogPath));
                Set(view, "_choicesContainer", list);
                Set(view, "_choiceButtonTemplate", button);
            });
        }
    }
}
