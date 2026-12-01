using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.View;
using TMPro;
using TFramework.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dungeon.Editor.BattleUi
{
    public static partial class BattleUiPrefabBuilder
    {
        [MenuItem("Tools/Neko Relic/Rebuild Result Dialog")]
        public static void BuildResultDialog()
        {
            _font = LoadSupplyFont();
            EditSupplyPrefab(null, "ResultDialog", root =>
            {
                var dialog = root.GetComponent<ResultDialog>();
                var viewport = SupplyDialogViewport(root);
                root.GetComponent<Image>().color = ColorOf("#100C28");
                var binding = new SerializedObject(dialog);
                binding.FindProperty("_closeOnBackgroundClick").boolValue = false;
                binding.ApplyModifiedPropertiesWithoutUndo();

                SupplyImage("Ruins", viewport, Sprites + "RunResultBackdrop.png", 0, 0, 1080, 1920, Color.white);
                Set(dialog, "_retreatShade", Picture("RetreatShade", viewport, null, 0, 0, 1080, 1920,
                    ColorOf("#100C285C")));
                BuildResultSummary(dialog, viewport);
                BuildResultInventory(dialog, viewport);
            });
        }

        private static void BuildResultSummary(ResultDialog dialog, RectTransform viewport)
        {
            Color highlight = ColorOf("#FFF0CE");
            Color quiet = ColorOf("#CBB8DF");
            var summary = Node("Summary", viewport, 0, 0, 1080, 1920);
            Set(dialog, "_summary", summary.gameObject);
            Set(dialog, "_resultText", Text("Outcome", summary, 90, 125, 900, 122, "勝利……？", 100, highlight));
            Picture("GroundGlow", summary, "Glow_Oval_02", 139, 854, 380, 82, ColorOf("#E1A1FB66"));
            var portrait = Picture("Portrait", summary, null, 178.5f, 339, 301, 559);
            var catalog = AssetDatabase.LoadAssetAtPath<BattlePresentationCatalog>(CatalogPath);
            portrait.sprite = catalog.PlayerPortrait;
            portrait.preserveAspect = true;
            Set(dialog, "_catalog", catalog);

            Text("ReachedFloor", summary, 574, 482, 396, 53, "到達階層", 35, ColorOf("#EDDDF8"), "battle.result.floor");
            Set(dialog, "_floorText", Text("Floor", summary, 574, 536, 396, 212, "8<size=45> 階</size>", 190, highlight));
            ResultLabel("CombatLog", summary, 155, 997, 620, 44, "戦闘記録", 34, quiet, "battle.result.combat_log");
            BindResultWin(dialog, summary, "_normalWinsText", "Normal", 1061, "通常戦", "battle.result.normal", 4);
            BindResultWin(dialog, summary, "_eliteWinsText", "Elite", 1144, "エリート戦", "battle.result.elite", 1);
            BindResultWin(dialog, summary, "_bossWinsText", "Boss", 1227, "ボス戦", "battle.result.boss", 1);

            Picture("Heart", summary, "ItemIcon_Heart_Bubble", 155, 1346, 44, 44);
            ResultLabel("RemainingHp", summary, 210, 1343, 155, 50, "残りHP", 32, quiet, "battle.result.hp");
            Set(dialog, "_hpText", ResultLabel("Hp", summary, 369, 1343, 150, 50, "28 / 80", 37, ColorOf("#F1EAFA")));
            Picture("GoldIcon", summary, "ItemIcon_Money_Bill", 596, 1346, 44, 44);
            ResultLabel("HeldGold", summary, 650, 1343, 204, 50, "所持ゴールド", 32, quiet, "battle.result.gold");
            var gold = Text("Gold", summary, 861, 1343, 64, 50, "146", 37);
            gold.alignment = TextAlignmentOptions.MidlineRight;
            gold.enableAutoSizing = true;
            gold.fontSizeMin = 24;
            gold.fontSizeMax = 37;
            Set(dialog, "_goldText", gold);

            Button inventory = Button("InventoryButton", summary, null, 155, 1523, 770, 117, null, null);
            SupplyImage("Cards", inventory.transform, "Assets/Sprites/Item/ItemIcon_Card_Hologram.Png",
                0, 12, 81, 81, Color.white);
            SupplyImage("Relic", inventory.transform, "Assets/Sprites/Item/ItemIcon_Bell.Png",
                50, 48, 58, 58, Color.white);
            ResultLabel("Label", inventory.transform, 130, 0, 590, 117, "カード・レリック一覧",
                37, ColorOf("#F1EAFA"), "battle.result.inventory");
            SupplyImage("Arrow", inventory.transform, "Assets/Sprites/Common/Icon/Icon_Arrow_Head_01_Next_l.png",
                747, 43, 23, 31, ColorOf("#FFFFFFD9"));
            Set(dialog, "_inventoryButton", inventory);

            Button home = SupplyButton("ResultBackButton", summary,
                "Assets/Sprites/Common/Button/Button_Border_Round_127_Bg_Single_Sky.png", 118, 1718, 844, 130);
            home.GetComponent<Image>().pixelsPerUnitMultiplier = 1.02f;
            var text = Text("Label", home.transform, 30, 0, 784, 130, "ホームへ", 49, Color.white, "battle.result.home");
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ColorOf("#126378");
            shadow.effectDistance = new Vector2(0, -2);
            Set(dialog, "_backButton", home);
        }

        private static TFTextUGUI ResultLabel(string name, Transform parent, float x, float y, float width,
            float height, string value, float fontSize, Color color, string key = null)
        {
            TFTextUGUI text = Text(name, parent, x, y, width, height, value, fontSize, color, key);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        private static void BindResultWin(ResultDialog dialog, RectTransform summary, string field,
            string name, float y, string label, string key, int count)
        {
            ResultLabel(name + "Label", summary, 155, y, 570, 75, label, 42, ColorOf("#F1EAFA"), key);
            TFTextUGUI number = Text(name + "Wins", summary, 725, y, 200, 75,
                $"{count}<size=32><color=#CBB8DF> 勝</color></size>", 60, ColorOf("#FFF0CE"));
            number.alignment = TextAlignmentOptions.MidlineRight;
            Set(dialog, field, number);
        }

        private static void BuildResultInventory(ResultDialog dialog, RectTransform viewport)
        {
            var inventory = Node("Inventory", viewport, 0, 0, 1080, 1920);
            Picture("ReadingShade", inventory, null, 0, 0, 1080, 1920, ColorOf("#100C28DC"));
            Text("Title", inventory, 90, 120, 900, 96, "カード・レリック一覧", 54, Color.white, "battle.result.inventory");
            ScrollRect scroll = SupplyScroll("InventoryScroll", inventory, 118, 276, 844, 1360, out var contents);
            VerticalStack(contents, 38);
            contents.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform cards = InventorySection(contents, "Cards", "カード", "battle.result.cards", out var emptyCards);
            RectTransform relics = InventorySection(contents, "Relics", "レリック", "battle.result.relics", out var emptyRelics);
            MultiIconView row = InventoryRow(inventory);
            Button back = SupplyButton("ReturnToResultButton", inventory,
                "Assets/Sprites/Common/Button/Button_Border_Round_127_Bg_Single_Sky.png", 118, 1718, 844, 130);
            Text("Label", back.transform, 20, 0, 804, 130, "結果に戻る", 46, Color.white, "battle.result.back");
            Set(dialog, "_inventory", inventory.gameObject);
            Set(dialog, "_inventoryScroll", scroll);
            Set(dialog, "_cards", cards);
            Set(dialog, "_relics", relics);
            Set(dialog, "_emptyCards", emptyCards.gameObject);
            Set(dialog, "_emptyRelics", emptyRelics.gameObject);
            Set(dialog, "_inventoryRow", row);
            Set(dialog, "_returnToResultButton", back);
            inventory.gameObject.SetActive(false);
        }

        private static RectTransform InventorySection(RectTransform parent, string name, string title,
            string key, out TFTextUGUI empty)
        {
            var section = Node(name, parent, 0, 0, 844, 0);
            VerticalStack(section, 12);
            var heading = ResultLabel("Heading", section, 0, 0, 844, 62, title, 40, ColorOf("#E9DEFA"), key);
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 62;
            var rows = Node("Items", section, 0, 0, 844, 0);
            VerticalStack(rows, 12);
            empty = ResultLabel("Empty", rows, 0, 0, 844, 58, "なし", 34, ColorOf("#CBB8DF"), "battle.result.empty");
            return rows;
        }

        private static MultiIconView InventoryRow(RectTransform parent)
        {
            Image surface = SupplyImage("InventoryRowTemplate", parent,
                "Assets/Sprites/Common/Panel/PanelFrame_01_Basic_Round_84.png", 0, 0, 844, 126, ColorOf("#372C59"), 1.8f);
            var row = surface.gameObject.AddComponent<MultiIconView>();
            var layout = surface.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(21, 24, 15, 15);
            layout.spacing = 22;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            Image art = Picture("Artwork", surface.transform, null, 0, 0, 96, 96);
            art.preserveAspect = true;
            var artSize = art.gameObject.AddComponent<LayoutElement>();
            artSize.preferredWidth = artSize.preferredHeight = 96;
            var labels = Node("Labels", surface.transform, 0, 0, 680, 0);
            labels.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var stack = VerticalStack(labels, 4);
            stack.childAlignment = TextAnchor.MiddleLeft;
            TFTextUGUI itemName = ResultLabel("Name", labels, 0, 0, 680, 45, "", 37, Color.white);
            TFTextUGUI description = ResultLabel("Description", labels, 0, 0, 680, 56, "", 31, ColorOf("#E1D4F0"));
            itemName.textWrappingMode = description.textWrappingMode = TextWrappingModes.Normal;
            Set(row, "_artImage", art);
            Set(row, "_nameText", itemName);
            Set(row, "_descriptionText", description);
            row.gameObject.SetActive(false);
            return row;
        }
    }
}
