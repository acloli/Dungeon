using System;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle;
using Dungeon.Runtime.InGame.Battle.View;
using TMPro;
using TFramework.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dungeon.Editor.BattleUi
{
    public static partial class BattleUiPrefabBuilder
    {
        private const string SupplyBodyPath = Ui + "BattleSupplyStationView.prefab";
        private const string SupplyHudPath = Ui + "BattleSupplyHudView.prefab";
        private const string PriceRowPath = Ui + "BattlePriceRow.prefab";
        private const string ItemBadgePath = Ui + "BattleItemBadge.prefab";
        private const string ProductPath = Ui + "BattleShopItemView.prefab";
        private const string Rounded = "Assets/Sprites/Common/Button/Button_Basic_Round_117.png";
        private const string PurpleButton = "Assets/Sprites/Common/Button/Button_Border_Round_127_Bg_Single_Purple_1.png";
        private const string CyanButton = Sprites + "Button_Border_Round_127_Bg_Single_Sky.png";
        private const string Arrow = "Assets/Sprites/Common/Icon/Icon_Arrow_Head_01_Next_l.png";
        private const string Check = "Assets/Sprites/InGame/Map/Icon_Check_01_s.png";
        private static readonly Color SupplyInk = ColorOf("#32254F");

        [MenuItem("Tools/Neko Relic/Rebuild Supply Station UI")]
        public static void BuildSupplyStation()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("PlayModeとコンパイルの終了後に実行してください");

            _font = LoadSupplyFont();

            Copies.Clear();
            BuildSupplyHud();
            BuildSupplyBody();
            BuildItemBadge();
            BuildPriceRow();
            EditSupplyPrefab(BaseProduct(), "BattleShopItemView", CreateProductTemplate);
            BuildSupplyPage();
            EditSupplyPrefab(null, "CardSelectDialog", CreateSupplyCardSelect);
            EditSupplyPrefab(null, "ShopDialog", CreateShopDialog);
            InstallRunHud();
        }

        private static TMP_FontAsset LoadSupplyFont()
        {
            const string sourcePath = "Assets/TextMesh Pro/Fonts/GenJyuuGothic-Monospace-Bold.ttf";
            const string fontPath = "Assets/TextMesh Pro/Fonts/GenJyuuGothic-Monospace-Bold Supply SDF.asset";
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) return font;

            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new InvalidOperationException("既存の日本語フォントが見つかりません");

            font = TMP_FontAsset.CreateFontAsset(source, 64, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            font.name = "GenJyuuGothic-Monospace-Bold Supply SDF";
            AssetDatabase.CreateAsset(font, fontPath);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssetIfDirty(font);
            return font;
        }

        private static void EditSupplyPrefab(GameObject fallback, string name, Action<GameObject> configure)
        {
            string path = Ui + name + ".prefab";
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null
                ? PrefabUtility.LoadPrefabContents(path)
                : fallback;
            if (root == null) throw new InvalidOperationException("Prefabが見つかりません: " + path);

            try
            {
                foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);

                configure(root);
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                    throw new InvalidOperationException("Prefabを保存できません: " + path);
            }
            finally
            {
                if (root == fallback) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject BaseProduct() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(ProductPath) == null
                ? new GameObject("BattleShopItemView", typeof(RectTransform), typeof(Image), typeof(Button), typeof(BattleShopItemView))
                : null;

        private static void BuildSupplyHud()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                RectTransform root = Node("BattleSupplyHudView", null, 0, 0, 1080, 244);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                Stretch(root);
                RectTransform content = MakeViewport(root);
                var view = root.gameObject.AddComponent<BattleSupplyHudView>();
                Color surface = ColorOf("#EEEBF7");
                Color ink = ColorOf("#3B2B63");
                Image floor = SupplyImage("Floor", content, Rounded, 40, 55, 205, 112, surface, 1f);
                Picture("FloorBadge", floor.transform, "Label_Badge_Circle_Colorful_l", 3, 10, 92, 92);
                TFTextUGUI floorText = Label("CurrentFloor", floor.transform, 3, 10, 92, 92, "7", 50, ink);
                TFTextUGUI total = Label("TotalFloors", floor.transform, 99, 24, 96, 63, "/ 8 階", 29, ink);
                total.alignment = TextAlignmentOptions.MidlineLeft;
                total.enableAutoSizing = true;
                total.fontSizeMin = 22;
                total.fontSizeMax = 29;

                Image hp = SupplyImage("HP", content, Rounded, 261, 55, 236, 112, surface, 1f);
                Picture("Heart", hp.transform, "ItemIcon_Heart", 15, 26, 47, 47);
                TFTextUGUI hpText = Label("HpText", hp.transform, 72, 15, 150, 63, "46 / 80", 34, ink);
                hpText.alignment = TextAlignmentOptions.MidlineLeft;
                hpText.enableAutoSizing = true;
                hpText.fontSizeMin = 23;
                hpText.fontSizeMax = 34;
                Image track = SupplyImage("HealthTrack", hp.transform, Rounded, 15, 88, 206, 11, ColorOf("#D0C7DE"), 1f);
                Image fill = SupplyImage("HealthFill", track.transform, Rounded, 0, 0, 206, 11, ColorOf("#B75E81"));
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = .575f;

                Image wallet = SupplyImage("Wallet", content, Rounded, 513, 55, 159, 112, surface, 1f);
                Picture("GoldIcon", wallet.transform, "ItemIcon_Money_Bill", 12, 31, 49, 49);
                TFTextUGUI gold = Label("GoldText", wallet.transform, 68, 20, 78, 72, "168", 34, ink);
                gold.enableAutoSizing = true;
                gold.fontSizeMin = 22;
                gold.fontSizeMax = 34;
                TFTextUGUI delta = Label("HpRecovery", content, 261, 175, 236, 52, "HP +24", 44, ColorOf("#BDF8D3"));
                delta.gameObject.SetActive(false);
                Set(view, "_floor", floorText);
                Set(view, "_totalFloors", total);
                Set(view, "_hp", hpText);
                Set(view, "_gold", gold);
                Set(view, "_recovery", delta);
                Set(view, "_healthFill", fill);
                SaveSupplyAsset(root.gameObject, SupplyHudPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildSupplyBody()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                RectTransform root = Node("BattleSupplyStationView", null, 0, 0, 1080, 1920);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                var view = root.gameObject.AddComponent<BattleSupplyStationView>();
                Image outer = SupplyImage("PanelRim", root, Rounded, 65, 562, 950, 761, ColorOf("#4134A6"), .65f);
                Image inner = SupplyImage("PanelSurface", outer.transform, Rounded, 18, 18, 914, 725, ColorOf("#523EC9"), .75f);
                TFTextUGUI title = SupplyTitle(root, 512, 530, "前線補給所");
                Picture("LeftSparkle", title.transform.parent, "RewardTitleSparkle", 55, 27, 37, 37);
                Picture("RightSparkle", title.transform.parent, "RewardTitleSparkle", 438, 27, 37, 37);
                Button rest = SupplyButton("RestButton", inner.transform, Rounded, 47, 133, 820, 246, true, ColorOf("#F3E8D5"));
                Image restArt = SupplyIcon("RestArtwork", rest.transform, "ItemIcon_Fish_Bread", 37, 34, 205, 179);
                TFTextUGUI restLabel = Label("Label", rest.transform, 279, 63, 266, 120, "休憩", 63, SupplyInk);
                restLabel.alignment = TextAlignmentOptions.MidlineLeft;
                TFTextUGUI heal = Label("HealPreview", rest.transform, 570, 66, 164, 113, "HP +24", 47, ColorOf("#176C5F"));
                GameObject restArrow = SupplyImage("Chevron", rest.transform, Arrow, 766, 110, 19, 27, ColorOf("#405B64")).gameObject;
                GameObject restCheck = SupplyImage("Complete", rest.transform, Check, 720, 100, 45, 45, ColorOf("#2D6253")).gameObject;

                Button upgrade = SupplyTile(inner.transform, 47, "UpgradeButton", "強化", "ItemIcon_Hammer", out var upgradeArt, out var upgradeLabel, out var upgradeArrow);
                GameObject upgradeCheck = SupplyImage("Complete", upgrade.transform, Check, 325, 226, 45, 45, ColorOf("#2D6253")).gameObject;
                Button shop = SupplyTile(inner.transform, 474, "ShopButton", "ショップ", "ItemIcon_Bag_Fish", out _, out var shopLabel, out _);
                Button proceed = SupplyButton("RestShopContinueButton", root, CyanButton, 308, 1382, 464, 97);
                TFTextUGUI next = Label("Label", proceed.transform, 0, 0, 464, 97, "先へ進む", 38);
                SupplyImage("Chevron", proceed.transform, Arrow, 416, 33, 18, 28, Color.white);
                restCheck.SetActive(false);
                upgradeCheck.SetActive(false);

                Set(view, "_rest", rest);
                Set(view, "_upgrade", upgrade);
                Set(view, "_shop", shop);
                Set(view, "_continue", proceed);
                Set(view, "_restCheck", restCheck);
                Set(view, "_upgradeCheck", upgradeCheck);
                Set(view, "_restArrow", restArrow);
                Set(view, "_upgradeArrow", upgradeArrow);
                Set(view, "_title", title);
                Set(view, "_restLabel", restLabel);
                Set(view, "_upgradeLabel", upgradeLabel);
                Set(view, "_shopLabel", shopLabel);
                Set(view, "_continueLabel", next);
                Set(view, "_healPreview", heal);
                Set(view, "_restArtwork", restArt);
                Set(view, "_upgradeArtwork", upgradeArt);
                SaveSupplyAsset(root.gameObject, SupplyBodyPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Button SupplyTile(Transform parent, float x, string name, string title, string icon,
            out Image artwork, out TFTextUGUI label, out GameObject arrow)
        {
            Button button = SupplyButton(name, parent, Rounded, x, 413, 393, 281, true, ColorOf("#F2EBFA"));
            artwork = SupplyIcon("Artwork", button.transform, icon, 128, 33, 137, 137);
            label = Label("Label", button.transform, 30, 166, 333, 88, title, 55, SupplyInk);
            arrow = SupplyImage("Chevron", button.transform, Arrow, 343, 234, 18, 27, ColorOf("#405B64")).gameObject;
            return button;
        }

        private static void BuildSupplyPage()
        {
            string path = Ui + BattleUiAddressCatalog.BattleSupplyPage + ".prefab";
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Common + "Page/CommonPage.prefab");
                var root = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                root.name = BattleUiAddressCatalog.BattleSupplyPage;
                Stretch((RectTransform)root.transform);

                var page = root.AddComponent<BattleSupplyPage>();
                var group = root.GetComponent<CanvasGroup>() ?? root.AddComponent<CanvasGroup>();
                Set(page, "_canvasGroup", group);
                SetString(page, "_pageAddress", BattleUiAddressCatalog.BattleSupplyPage);
                if (!root.TryGetComponent(out Image _)) root.AddComponent<Image>();

                RectTransform content = SupplyViewport(root, ColorOf("#0B061E"), ColorOf("#18103B"));
                var backdrop = root.GetComponent<BattleSupplyBackdrop>();
                var serialized = new SerializedObject(backdrop);
                serialized.FindProperty("_shopTop").colorValue = ColorOf("#211748");
                serialized.FindProperty("_shopBottom").colorValue = ColorOf("#14102F");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Set(page, "_backdrop", backdrop);

                BattleSupplyStationView station = Nest<BattleSupplyStationView>(SupplyBodyPath, content);
                RectTransform shopRoot = Node("Shop", content, 0, 0, 1080, 1920);
                BattleShopView shop = shopRoot.gameObject.AddComponent<BattleShopView>();
                CreateShopView(shop, shopRoot);
                shopRoot.gameObject.SetActive(false);
                Set(page, "_station", station);
                Set(page, "_shop", shop);

                SaveSupplyAsset(root, path);
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), settings.DefaultGroup);
                entry.address = BattleUiAddressCatalog.BattleSupplyPage;
                EditorUtility.SetDirty(settings.DefaultGroup);
                AssetDatabase.SaveAssetIfDirty(settings.DefaultGroup);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void InstallRunHud()
        {
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("現在のSceneに未保存の変更があります");

            EditPageHeader("MapPage", root =>
            {
                Transform header = root.GetComponentsInChildren<RectTransform>(true).First(rect => rect.name == "MapHeader");
                DeleteChildren(header, "RunProgressBar", "FloorBadge", "FloorValue", "TotalFloors", "HealthPill",
                    "HealthValue", "Heart", "GoldIcon", "GoldValue");
            });
            EditPageHeader("BattlePage", root =>
            {
                var content = root.GetComponent<BattleViewportFitter>().Content;
                DeleteChildren(content, "Resources", "FloorBadge", "FloorValue", "FloorTotal", "FloorSuffix", "GoldIcon", "GoldValue");
            });

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleScene.unity", OpenSceneMode.Single);
                BattleSceneView view = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BattleSceneView>(true)).Single();
                Set(view, "_runHudPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(SupplyHudPath).GetComponent<BattleSupplyHudView>());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void EditPageHeader(string name, Action<GameObject> edit)
        {
            string path = Ui + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                SaveSupplyAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void DeleteChildren(Transform parent, params string[] names)
        {
            foreach (string name in names)
            {
                Transform child = parent.Find(name);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void CreateSupplyCardSelect(GameObject root)
        {
            var view = root.GetComponent<CardSelectDialog>();
            RectTransform content = SupplyDialogViewport(root);
            TFTextUGUI title = Label("Title", content, 80, 227, 920, 79, "強化するカードを選ぶ", 48);

            ScrollRect scroll = SupplyScroll("DeckViewport", content, 64, 354, 952, 1325, out RectTransform deck);
            Grid(deck, 291, 409, 35, 40, TextAnchor.UpperCenter);
            deck.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform preview = Node("PreviewContainer", content, 0, 0, 1080, 1742);
            RectTransform beforeSlot = Node("BeforeSlot", preview, 540, 1059, 0, 0);
            RectTransform afterSlot = Node("AfterSlot", preview, 798, 1059, 0, 0);
            RectTransform comparisons = Node("ComparisonLabels", preview, 0, 0, 1080, 1742);
            TFTextUGUI beforeLabel = Label("BeforeLabel", comparisons, 70, 701, 424, 54, "強化前", 38);
            TFTextUGUI afterLabel = Label("AfterLabel", comparisons, 586, 701, 424, 54, "強化後", 38, ColorOf("#E9D0FF"));
            SupplyImage("ComparisonArrow", comparisons, Arrow, 522, 1027, 36, 52, ColorOf("#C8B8EE"));
            KeywordTooltip keyword = CreateSupplyKeywordTemplate(preview);
            TFTextUGUI message = Label("MessageText", content, 120, 1605, 840, 60, string.Empty, 34, ColorOf("#FFBFCC"));

            Button cancel = SupplyAction("CancelButton", content, 335, PurpleButton, "補給所に戻る", out var cancelLabel);
            Button reselect = SupplyAction("PreviewCancelButton", content, 114, PurpleButton, "選び直す", out var reselectLabel);
            Button confirm = SupplySale("ConfirmButton", content, 556, CyanButton, "強化する", out var confirmLabel, out var price, out _);
            CardIconView template = CardTemplate(content);
            Set(view, "_cancelButton", cancel);
            Set(view, "_previewCancelButton", reselect);
            Set(view, "_confirmButton", confirm);
            Set(view, "_messageText", message);
            Set(view, "_title", title);
            Set(view, "_cancelLabel", cancelLabel);
            Set(view, "_previewCancelLabel", reselectLabel);
            Set(view, "_confirmLabel", confirmLabel);
            Set(view, "_price", price);
            Set(view, "_beforeLabel", beforeLabel);
            Set(view, "_afterLabel", afterLabel);
            Set(view, "_cardContainer", deck);
            Set(view, "_previewContainer", preview);
            Set(view, "_cardTemplate", template);
            Set(view, "_deckScroll", scroll);
            Set(view, "_beforeSlot", beforeSlot);
            Set(view, "_afterSlot", afterSlot);
            Set(view, "_comparisonDecorations", comparisons.gameObject);
            Set(view, "_keywordTemplate", keyword);
            SetSupplyArtwork(view);
            preview.gameObject.SetActive(false);
            reselect.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            message.gameObject.SetActive(false);
        }

        private static KeywordTooltip CreateSupplyKeywordTemplate(Transform parent)
        {
            RectTransform root = Node("Keywords", parent, 126, 1378, 828, 192);
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 8f;

            const string path = "Assets/Prefabs/OutGame/CardDetail/UI/KeywordTooltip.prefab";
            KeywordTooltip template = Nest<KeywordTooltip>(path, root);
            template.name = "KeywordTemplate";
            Box((RectTransform)template.transform, 0, 0, 828, 56);
            Box(template.TitleText.rectTransform, 6, 0, 154, 56);
            Box(template.DescriptionText.rectTransform, 175, 0, 645, 56);
            foreach (TFTextUGUI text in new[] { template.TitleText, template.DescriptionText })
            {
                text.font = _font;
                text.fontSharedMaterial = _font.material;
                text.fontSize = 30;
                text.enableAutoSizing = true;
                text.fontSizeMin = 23;
                text.fontSizeMax = 30;
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            template.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return template;
        }

        private static void CreateProductTemplate(GameObject root)
        {
            var view = root.GetComponent<BattleShopItemView>();
            var rect = (RectTransform)root.transform;
            Box(rect, 0, 0, 300, 378);
            Image hit = root.GetComponent<Image>();
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            Button button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            var existingLayout = root.GetComponent<LayoutElement>();
            if (existingLayout != null) Object.DestroyImmediate(existingLayout);
            var group = root.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = group.blocksRaycasts = true;
            }

            RectTransform artRoot = Node("Visual", root.transform, 0, 0, 0, 0);
            artRoot.anchorMin = artRoot.anchorMax = new Vector2(.5f, 1);
            artRoot.pivot = new Vector2(.5f, .5f);
            RectTransform priceRow = Nest<RectTransform>(PriceRowPath, root.transform);
            priceRow.name = "PriceRow";
            priceRow.anchorMin = priceRow.anchorMax = new Vector2(.5f, 1);
            priceRow.pivot = new Vector2(.5f, .5f);
            priceRow.anchoredPosition = Vector2.zero;
            TFTextUGUI price = priceRow.Find("PriceText").GetComponent<TFTextUGUI>();
            GameObject coin = priceRow.Find("GoldIcon").gameObject;
            MultiIconView icon = ProductIcon("IconView", artRoot, -68.5f, -58f, 137f, 116f);

            Set(view, "_button", button);
            Set(view, "_iconView", icon);
            Set(view, "_priceText", price);
            Set(view, "_visualRoot", artRoot);
            Set(view, "_priceRow", priceRow);
            Set(view, "_coin", coin);
        }

        private static void CreateShopView(BattleShopView view, RectTransform content)
        {
            ScrollRect scroll = SupplyScroll("ShopViewport", content, 68, 349, 944, 1372, out RectTransform inventory);
            inventory.gameObject.name = "ShopItemsContainer";
            VerticalStack(inventory, 23);
            inventory.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform cards = Shelf(inventory, "Cards", "カード", 378, 16, out TFTextUGUI cardsTitle);
            RectTransform relics = Shelf(inventory, "Relics", "遺物", 168, 10, out TFTextUGUI relicsTitle);
            RectTransform potions = Shelf(inventory, "Potions", "ポーション", 168, 10, out TFTextUGUI potionsTitle);
            BattleShopItemView item = Nest<BattleShopItemView>(ProductPath, content);
            item.name = "ShopItemTemplate";
            item.gameObject.SetActive(false);
            CardIconView cardTemplate = CardTemplate(content);

            Button leave = SupplyAction("LeaveButton", content, 114, PurpleButton, "補給所に戻る", out var leaveLabel);
            Button removal = SupplySale("CardRemovalButton", content, 556, PurpleButton, "カード削除", out var removeLabel, out var removalPrice, out var removalCoin);
            TFTextUGUI title = SupplyTitle(content, 227, 530, "ショップ");
            Set(view, "_leaveButton", leave);
            Set(view, "_cardRemovalButton", removal);
            Set(view, "_cardRemovalPriceText", removalPrice);
            Set(view, "_shopItemsContainer", inventory);
            Set(view, "_shopItemTemplate", item);
            Set(view, "_cardTemplate", cardTemplate);
            Set(view, "_shopScroll", scroll);
            Set(view, "_cardsGrid", cards);
            Set(view, "_relicsGrid", relics);
            Set(view, "_potionsGrid", potions);
            Set(view, "_heading", title);
            Set(view, "_leaveLabel", leaveLabel);
            Set(view, "_removeLabel", removeLabel);
            Set(view, "_cardsHeading", cardsTitle);
            Set(view, "_relicsHeading", relicsTitle);
            Set(view, "_potionsHeading", potionsTitle);
            Set(view, "_removalCoin", removalCoin);
            SetSupplyArtwork(view);
        }

        private static void CreateShopDialog(GameObject root)
        {
            var view = root.GetComponent<ShopDialog>();
            RectTransform detail = SupplyDialogViewport(root);
            RectTransform detailCard = Node("ProductCard", detail, 540, 989, 0, 0);
            MultiIconView detailIcon = ProductIcon("ProductIcon", detail, 385, 690, 310, 263);
            TFTextUGUI name = Label("ProductName", detail, 115, 984, 850, 100, string.Empty, 54);
            TFTextUGUI description = Label("ProductDescription", detail, 170, 1100, 740, 230, string.Empty, 37);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.alignment = TextAlignmentOptions.Top;
            TFTextUGUI message = Label("ProductMessage", detail, 130, 1585, 820, 80, string.Empty, 34, ColorOf("#FFBFCC"));
            Button back = SupplyAction("BackToShop", detail, 114, PurpleButton, "ショップに戻る", out var backLabel);
            Button buy = SupplySale("Buy", detail, 556, CyanButton, "購入する", out var buyLabel, out var buyPrice, out _);
            Set(view, "_cardTemplate", CardTemplate(detail));
            Set(view, "_backToShop", back);
            Set(view, "_buy", buy);
            Set(view, "_backLabel", backLabel);
            Set(view, "_buyLabel", buyLabel);
            Set(view, "_detailName", name);
            Set(view, "_detailDescription", description);
            Set(view, "_detailPrice", buyPrice);
            Set(view, "_detailMessage", message);
            Set(view, "_detailCardRoot", detailCard);
            Set(view, "_detailIcon", detailIcon);
            SetSupplyArtwork(view);
        }

        private static RectTransform SupplyDialogViewport(GameObject root)
        {
            if (root.TryGetComponent(out BattleSupplyBackdrop gradient)) Object.DestroyImmediate(gradient);
            if (root.TryGetComponent(out BattleViewportFitter fitter)) Object.DestroyImmediate(fitter);
            var confirm = AssetDatabase.LoadAssetAtPath<GameObject>(Common + "Dialog/CommonConfirmDialog.prefab");
            var backdrop = root.GetComponent<Image>();
            backdrop.sprite = null;
            backdrop.color = confirm.GetComponent<Image>().color;
            backdrop.raycastTarget = true;
            return MakeViewport((RectTransform)root.transform);
        }

        private static RectTransform Shelf(Transform parent, string name, string title, float height, float spacing, out TFTextUGUI titleText)
        {
            RectTransform shelf = Node(name, parent, 0, 0, 944, 0);
            VerticalStack(shelf, 9);
            RectTransform heading = Node("ShelfHeader", shelf, 0, 0, 944, 49);
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 49;
            titleText = Label("Label", heading, 0, 0, 260, 49, title, 36, ColorOf("#E8DBF9"));
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            Picture("Rule", heading, null, title.Length > 3 ? 215 : 138, 25, title.Length > 3 ? 729 : 806, 2, ColorOf("#C5AFE34D"));
            RectTransform grid = Node("Products", shelf, 0, 0, 944, height);
            Grid(grid, 300, height, 22, spacing, TextAnchor.UpperCenter);
            grid.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return grid;
        }

        private static VerticalLayoutGroup VerticalStack(RectTransform root, float gap)
        {
            var group = root.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = gap;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.UpperCenter;
            return group;
        }

        private static void Grid(RectTransform root, float width, float height, float xGap, float yGap, TextAnchor alignment)
        {
            var grid = root.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(width, height);
            grid.spacing = new Vector2(xGap, yGap);
            grid.childAlignment = alignment;
        }

        private static ScrollRect SupplyScroll(string name, Transform parent, float x, float y, float w, float h, out RectTransform contents)
        {
            Image hit = Picture(name, parent, null, x, y, w, h, Color.clear);
            hit.raycastTarget = true;
            RectTransform viewport = hit.rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            contents = Node("Contents", viewport, 0, 0, w, h);
            contents.anchorMin = new Vector2(0, 1);
            contents.anchorMax = new Vector2(1, 1);
            contents.pivot = new Vector2(.5f, 1);
            contents.sizeDelta = new Vector2(0, h);
            contents.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = contents;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 63;
            return scroll;
        }

        private static RectTransform SupplyViewport(GameObject root, Color top, Color bottom)
        {
            Image backdrop = root.GetComponent<Image>();
            backdrop.sprite = null;
            backdrop.type = Image.Type.Simple;
            backdrop.color = Color.white;
            backdrop.raycastTarget = true;
            var gradient = root.GetComponent<BattleSupplyBackdrop>() ?? root.AddComponent<BattleSupplyBackdrop>();
            var serialized = new SerializedObject(gradient);
            serialized.FindProperty("_top").colorValue = top;
            serialized.FindProperty("_bottom").colorValue = bottom;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            BattleViewportFitter oldFitter = root.GetComponent<BattleViewportFitter>();
            if (oldFitter != null) Object.DestroyImmediate(oldFitter);
            return MakeViewport((RectTransform)root.transform);
        }

        private static TFTextUGUI SupplyTitle(Transform parent, float y, float width, string title)
        {
            Image skin = Picture("TitleRibbon", parent, "RewardTitleRibbon", (1080 - width) / 2f, y, width, 91);
            skin.type = Image.Type.Simple;
            skin.rectTransform.anchorMin = skin.rectTransform.anchorMax = new Vector2(.5f, 1f);
            skin.rectTransform.pivot = new Vector2(.5f, 1f);
            skin.rectTransform.anchoredPosition = new Vector2(0, -y);
            TFTextUGUI label = Label("Title", skin.transform, 40, 0, width - 80, 85, title, 52, ColorOf("#FFF4E3"));
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(38, 5);
            label.rectTransform.offsetMax = new Vector2(-38, -4);
            return label;
        }

        private static Button SupplyAction(string name, Transform parent, float x, string skin, string label, out TFTextUGUI text)
        {
            Button button = SupplyButton(name, parent, skin, x, 1761, 410, 97);
            text = Label("Label", button.transform, 16, 0, 378, 97, label, 38);
            return button;
        }

        private static Button SupplySale(string name, Transform parent, float x, string skin, string label,
            out TFTextUGUI nameLabel, out TFTextUGUI price, out GameObject coin)
        {
            Button button = SupplyButton(name, parent, skin, x, 1761, 410, 97);
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(.57f, .65f, .74f);
            button.colors = colors;
            RectTransform row = Node("LabelAndPrice", button.transform, 15, 0, 380, 97);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = 10;
            nameLabel = Label("Label", row, 0, 0, 220, 64, label, 38);
            nameLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
            RectTransform prices = Nest<RectTransform>(PriceRowPath, row);
            prices.name = "Price";
            var priceLayout = prices.GetComponent<HorizontalLayoutGroup>();
            priceLayout.spacing = 10f;
            coin = prices.Find("GoldIcon").gameObject;
            LayoutElement coinSize = coin.GetComponent<LayoutElement>();
            coinSize.preferredWidth = coinSize.preferredHeight = 42;
            price = prices.Find("PriceText").GetComponent<TFTextUGUI>();
            price.text = "25";
            price.fontSize = 38;
            price.color = Color.white;
            price.GetComponent<LayoutElement>().preferredHeight = 64;
            return button;
        }

        private static Button SupplyButton(string name, Transform parent, string asset, float x, float y, float w, float h,
            bool tile = false, Color? color = null)
        {
            if (tile)
                SupplyImage(name + "Shadow", parent, Rounded, x, y + 10, w, h, ColorOf("#2B1B77"), 1.22f);
            Image image = SupplyImage(name, parent, asset, x, y, w, h, color ?? Color.white, tile ? 1.22f : 1.35f);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(.98f, .98f, 1f);
            colors.pressedColor = new Color(.86f, .84f, .94f);
            colors.selectedColor = Color.white;
            colors.disabledColor = tile ? Color.white : new Color(1f, 1f, 1f, .37f);
            button.colors = colors;
            return button;
        }

        private static Image SupplyIcon(string name, Transform parent, string sprite, float x, float y, float w, float h)
        {
            Image image = Picture(name, parent, sprite, x, y, w, h);
            image.preserveAspect = true;
            return image;
        }

        private static Image SupplyImage(string name, Transform parent, string path, float x, float y, float w, float h,
            Color color, float pixelScale = 1f)
        {
            Image image = Picture(name, parent, null, x, y, w, h, color);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (image.sprite == null) throw new InvalidOperationException("素材が見つかりません: " + path);
            image.type = image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = pixelScale;
            return image;
        }

        private static TFTextUGUI Label(string name, Transform parent, float x, float y, float w, float h,
            string value, float size, Color? color = null)
        {
            TFTextUGUI text = Text(name, parent, x, y, w, h, value, size, color ?? Color.white);
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = false;
            return text;
        }

        private static T Nest<T>(string path, Transform parent) where T : Component
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidOperationException("Prefabが見つかりません: " + path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            return instance.GetComponent<T>();
        }

        private static CardIconView CardTemplate(Transform parent)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(Ui + "CardPickDialog.prefab");
            var card = source.GetComponentsInChildren<CardIconView>(true).First();
            var template = Nest<CardIconView>(Common + "MultiIcon/CardIcon.prefab", parent);
            var overrides = PrefabUtility.GetPropertyModifications(card.gameObject);
            if (overrides != null)
                PrefabUtility.SetPropertyModifications(template.gameObject, overrides);
            foreach (TMP_Text text in template.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = _font;
                text.fontSharedMaterial = _font.material;
            }
            template.name = "CardTemplate";
            template.gameObject.SetActive(false);
            return template;
        }

        private static void BuildPriceRow()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PriceRowPath) != null) return;

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                RectTransform row = Node("BattlePriceRow", null, 0, 0, 216, 44);
                SceneManager.MoveGameObjectToScene(row.gameObject, scene);
                var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.spacing = 7f;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;

                Image coin = Picture("GoldIcon", row, "ItemIcon_Money_Bill", 0, 0, 43, 43);
                LayoutElement coinSize = coin.gameObject.AddComponent<LayoutElement>();
                coinSize.preferredWidth = coinSize.preferredHeight = 43;
                TFTextUGUI price = Text("PriceText", row, 0, 0, 76, 44, "52", 35, ColorOf("#FFEBB9"));
                price.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
                SaveSupplyAsset(row.gameObject, PriceRowPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildItemBadge()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ItemBadgePath) != null) return;

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                RectTransform root = Node("BattleItemBadge", null, 0, 0, 137, 116);
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                var rim = root.gameObject.AddComponent<Image>();
                rim.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Rounded);
                rim.type = Image.Type.Sliced;
                rim.pixelsPerUnitMultiplier = 2.1f;
                rim.color = ColorOf("#A59AC4");
                rim.raycastTarget = false;
                Image surface = SupplyImage("Surface", root, Rounded, 0, 0, 137, 116, ColorOf("#38306F"), 2.1f);
                Stretch(surface.rectTransform);
                surface.rectTransform.offsetMin = new Vector2(3, 3);
                surface.rectTransform.offsetMax = new Vector2(-3, -3);
                Image art = Picture("Artwork", root, null, 0, 0, 137, 116);
                Stretch(art.rectTransform);
                art.rectTransform.anchorMin = new Vector2(.11f, .09f);
                art.rectTransform.anchorMax = new Vector2(.89f, .91f);
                art.preserveAspect = true;
                Image disabled = SupplyImage("SoldOverlay", root, Rounded, 0, 0, 137, 116, ColorOf("#100B3199"), 2.1f);
                Stretch(disabled.rectTransform);
                disabled.gameObject.SetActive(false);
                var view = root.gameObject.AddComponent<MultiIconView>();
                Set(view, "_frameImage", rim);
                Set(view, "_artImage", art);
                Set(view, "_disabledOverlay", disabled.gameObject);
                SaveSupplyAsset(root.gameObject, ItemBadgePath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static MultiIconView ProductIcon(string name, Transform parent, float x, float y, float w, float h)
        {
            MultiIconView view = Nest<MultiIconView>(ItemBadgePath, parent);
            view.name = name;
            Box((RectTransform)view.transform, x, y, w, h);
            return view;
        }

        private static void SetSupplyArtwork(Component view)
        {
            var serialized = new SerializedObject(view);
            SerializedProperty artwork = serialized.FindProperty("_artwork");
            artwork.FindPropertyRelative("_catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BattlePresentationCatalog>(CatalogPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SaveSupplyAsset(GameObject root, string path)
        {
            if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                throw new InvalidOperationException("Prefabを保存できません: " + path);
        }
    }
}
