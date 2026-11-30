using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dungeon.Runtime.Common.UI.MultiIcon;
using Dungeon.Runtime.InGame.Battle.View;
using Dungeon.Runtime.OutGame.Main;
using TMPro;
using TFramework.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dungeon.Editor.BattleUi
{
    /// <summary>
    /// 既存素材から戦闘画面Prefabを構築しScene参照を移行する
    /// </summary>
    public static partial class BattleUiPrefabBuilder
    {
        private const string Ui = "Assets/Prefabs/InGame/UI/";
        private const string Sprites = "Assets/Sprites/InGame/Battle/";
        private const string CatalogPath = "Assets/Settings/InGame/BattlePresentationCatalog.asset";
        private const string Common = "Assets/Prefabs/Common/UI/";
        private static readonly Dictionary<string, Sprite> Copies = new Dictionary<string, Sprite>();
        private static TMP_FontAsset _font;

        [MenuItem("Tools/Neko Relic/Rebuild Battle UI")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("PlayModeとコンパイルの終了後に実行してください");
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("現在のSceneに未保存の変更があります");
            EnsureFolder(Sprites.TrimEnd('/'));
            EnsureFolder("Assets/Settings/InGame");
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/GenJyuuGothic-Monospace-Bold OutGame SDF.asset");
            if (_font == null) throw new InvalidOperationException("既存の日本語フォントが見つかりません");
            Copies.Clear();
            BattlePresentationCatalog catalog = BuildCatalog();
            BuildHandCard();
            BuildEnemy(catalog);
            BuildPage(catalog);
            BuildMapReturn();
            IntegrateScene(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(AddressableAssetSettingsDefaultObject.Settings.DefaultGroup);
        }

        private static BattlePresentationCatalog BuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BattlePresentationCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BattlePresentationCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            var menu = AssetDatabase.LoadAssetAtPath<MenuPresentationCatalog>("Assets/Settings/OutGame/Main/MenuPresentationCatalog.asset");
            var entries = new List<BattlePresentationCatalog.ArtworkEntry>(catalog.Artwork);
            if (menu != null)
                foreach (var entry in menu.Artwork)
                    AddArtwork(entries, entry.ImageId, entry.Sprite);
            AddArtwork(entries, "relic_art_cracked_crystal_core", Sprite("ItemIcon_Gem"));
            AddArtwork(entries, "relic_art_hunters_talisman", Sprite("ItemIcon_Bag_Gem"));
            AddArtwork(entries, "relic_art_echo_vessel", Sprite("ItemIcon_Bell"));
            catalog.AttackCardArtwork ??= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Card/Art/CardStrike.png");
            catalog.GuardCardArtwork ??= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Card/Art/CardGuard.png");
            catalog.MultiHitCardArtwork ??= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Card/Art/CardScratch.png");
            catalog.Artwork = entries.ToArray();
            catalog.MissingArtwork = Sprite("Icon_Dot3_");
            catalog.EnemyPlaceholder = Sprite("InviteGuest_SampleCharacter_1_Silhouette");
            catalog.PlayerPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Character/MeowGuestInfo_SampleCharacter_3.png");
            catalog.AttackIntent = Sprite("ItemIcon_Sole");
            catalog.DirectionIntent = Sprite("Icon_Down");
            catalog.SpecialIntent = Sprite("Icon_Dot3_");
            catalog.GuideDot = Sprite("Slider_Circle_40_BgCenter");
            catalog.GuideArrow = Sprite("Icon_Arrow_Triangle_Next_l");
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void AddArtwork(List<BattlePresentationCatalog.ArtworkEntry> entries, string imageId, Sprite sprite)
        {
            if (sprite != null && !entries.Any(entry => entry.ImageId == imageId && entry.Sprite != null))
                entries.Add(new BattlePresentationCatalog.ArtworkEntry { ImageId = imageId, Sprite = sprite });
        }

        private static void BuildHandCard()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Common + "MultiIcon/CardIcon.prefab");
                var root = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                root.name = "BattleHandCard";
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = new Vector2(400, 562);
                rect.localScale = Vector3.one;
                foreach (var name in new[] { "Frame", "Art", "CostBadge", "NameText", "DescriptionText" })
                {
                    var child = root.transform.Find(name);
                    if (child != null) child.gameObject.SetActive(false);
                }
                RectTransform face = root.transform.Find("CardFace") as RectTransform;
                face.anchorMin = face.anchorMax = new Vector2(.5f, .5f);
                face.pivot = new Vector2(.5f, .5f);
                face.anchoredPosition = Vector2.zero;
                face.localScale = Vector3.one;
                face.gameObject.SetActive(true);
                var icon = root.GetComponent<CardIconView>();
                var oldButton = root.GetComponent<Button>();
                if (oldButton != null) Object.DestroyImmediate(oldButton);
                var button = root.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                var hit = root.GetComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;
                button.targetGraphic = hit;
                Set(icon, "_button", button);
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = _font;
                    text.fontSharedMaterial = _font.material;
                    text.raycastTarget = false;
                }
                var selection = root.transform.Find("SelectionHighlight").GetComponent<Image>();
                selection.sprite = Sprite("CardFrame_04_BorderGlow");
                selection.type = Image.Type.Sliced;
                selection.color = new Color(.5f, .9f, 1, .65f);
                selection.raycastTarget = false;
                Stretch(selection.rectTransform);
                var hand = root.GetComponent<BattleHandCard>() ?? root.AddComponent<BattleHandCard>();
                Set(hand, "_icon", icon);
                PrefabUtility.SaveAsPrefabAsset(root, Ui + "BattleHandCard.prefab");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void BuildEnemy(BattlePresentationCatalog catalog)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = Node("BattleEnemyActor", null, 0, 0, 160, 340);
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                var actor = root.gameObject.AddComponent<BattleEnemyActor>();
                var hit = root.gameObject.AddComponent<Image>();hit.color = Color.clear;
                var button = root.gameObject.AddComponent<Button>();button.targetGraphic = hit;button.transition = Selectable.Transition.None;
                var glow = Picture("TargetGlow", root, "Glow_Oval_02", -15, 243, 190, 54, ColorOf("#61DBE8"));glow.gameObject.SetActive(false);
                var art = Picture("EnemyArt", root, null, 3, 70, 154, 200, ColorOf("#AAA4C8"));art.sprite = catalog.EnemyPlaceholder;art.preserveAspect = true;
                var intent = Picture("IntentIcon", root, null, 12, 0, 50, 50);intent.sprite = catalog.AttackIntent;
                var damage = Text("Damage", root, 74, 0, 90, 54, "6", 40);
                var secondary = Picture("SecondaryIntent", root, null, 133, 38, 22, 28);secondary.sprite = catalog.DirectionIntent;secondary.gameObject.SetActive(false);
                var hp = Health(root, "EnemyHp", 6, 285, 148, 34, out var hpValue, out var hpFill);
                var block = Text("Block", root, 12, 318, 136, 28, string.Empty, 22);
                var name = Text("EnemyName", root, -40, 340, 240, 36, string.Empty, 28);
                var statuses = Text("Statuses", root, -20, 344, 200, 52, string.Empty, 20);
                Set(actor,"_button",button);Set(actor,"_art",art);Set(actor,"_intentIcon",intent);Set(actor,"_secondaryIntent",secondary);
                Set(actor,"_damageText",damage);Set(actor,"_hpFill",hpFill);Set(actor,"_hpText",hpValue);Set(actor,"_blockText",block);
                Set(actor,"_nameText",name);Set(actor,"_statusText",statuses);Set(actor,"_targetGlow",glow);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, Ui + "BattleEnemyActor.prefab");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void BuildPage(BattlePresentationCatalog catalog)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Common + "Page/CommonPage.prefab");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);go.name = "BattlePage";
                var root = (RectTransform)go.transform;Stretch(root);
                foreach (var child in go.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                foreach (var old in go.GetComponents<UIPageBase>()) Object.DestroyImmediate(old);
                var page = go.AddComponent<BattlePage>();
                var group = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();group.alpha = 1;group.interactable = true;group.blocksRaycasts = true;
                Set(page,"_canvasGroup",group);SetString(page,"_pageAddress","BattlePage");
                var bg = Picture("Background",root,null,0,0,1080,1920);Stretch(bg.rectTransform);
                bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + "BackgroundGradient.png");
                if (bg.sprite == null) throw new InvalidOperationException("背景の既存グラデーション部分を先に取り込んでください");
                var content = MakeViewport(root);
                Picture("LowerGradient", content,"Gradient_Bottom_05",0,1100,1080,820,ColorOf("#211B42"));
                Button("MapButton",content,"Button_Border_Round_127_Bg_Single_Sky",704,62,210,108,"マップ","battle.map",38);
                var menuButton=Button("MenuButton",content,"Button_Border_Circle_78_Bg",951,75,78,78,null,null);
                Picture("Gear",menuButton.transform,"Icon_SettingGear_l",16,16,46,46);
                Picture("RelicRibbon",content,"Title_Ribbon_Navy",51,236,430,78,new Color(1,1,1,.85f));
                Text("PotionLabel",content,744,191,262,50,"ポーション",23,ColorOf("#D6CDE6"),"battle.potions");
                Picture("PlayerShadow",content,"Glow_Oval_02",112,972,246,66,new Color(.61f,.54f,.72f,.28f));
                var portrait=Picture("PlayerPortrait",content,null,152,696,164,304);portrait.sprite=catalog.PlayerPortrait;portrait.preserveAspect=true;
                Health(content,"PlayerHp",91,1070,302,34,out var playerHp,out var playerFill);
                Picture("Heart",content,"ItemIcon_Heart",62,1061,58,58);
                Text("PlayerBlockLabel",content,220,1013,122,44,"ブロック",23,Color.white,"battle.block");
                Text("PlayerBlockValue",content,345,1013,48,44,string.Empty,28);
                Text("PlayerStatuses",content,85,1124,208,65,string.Empty,20);
                Picture("EnergyBadge",content,"Buff_Hexagon_74_Bg",48,1259,91,99,ColorOf("#0CBAC6"));
                Text("EnergyValue",content,48,1272,91,72,"3",58);
                Text("EnergyCapacity",content,155,1269,122,58,"/ 3",33);
                Text("EnergyLabel",content,163,1316,130,44,"エナジー",25,ColorOf("#D8D1EB"),"battle.energy");
                Button("EndTurnButton",content,"Button_Border_Round_127_Bg_Single_Yellow",703,1255,330,114,"ターン終了","battle.end_turn",41,ColorOf("#4C355F"));
                var enemies=Node("Enemies",content,0,0,1080,1920);
                var enemy=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ui+"BattleEnemyActor.prefab"),enemies);
                enemy.name="EnemyTemplate";enemy.SetActive(false);
                var handRoot=Node("Hand",content,0,0,1080,1920);
                var card=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ui+"BattleHandCard.prefab"),handRoot);
                card.name="HandCardTemplate";card.SetActive(false);
                Node("Guidance",content,0,0,1080,1920);
                Node("CardEffects",content,0,0,1080,1920);
                var draw=Button("DrawPilePanel",content,null,42,1798,255,72,null,null);
                Picture("DrawIcon",draw.transform,"ItemIcon_Card_Blue",0,8,48,52);
                Text("Label",draw.transform,62,4,111,64,"山札",27,Color.white,"battle.pile.draw");Text("Count",draw.transform,180,4,66,64,"0",28);
                var exhaust=Button("ExhaustPilePanel",content,null,415,1798,255,72,null,null);
                Text("Label",exhaust.transform,0,4,166,64,"廃棄札",25,ColorOf("#C2B6D8"),"battle.pile.exhaust");Text("Count",exhaust.transform,178,4,66,64,"0",27);
                var discard=Button("DiscardPilePanel",content,null,770,1798,267,72,null,null);
                Text("Label",discard.transform,0,4,156,64,"捨て札",27,Color.white,"battle.pile.discard");Text("Count",discard.transform,160,4,54,64,"0",28);
                Picture("DiscardIcon",discard.transform,"ItemIcon_Card_Pink",225,8,43,52);
                PrefabUtility.SaveAsPrefabAsset(go,Ui+"BattlePage.prefab");
                var settings=AddressableAssetSettingsDefaultObject.Settings;
                var entry=settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(Ui+"BattlePage.prefab"),settings.DefaultGroup);
                entry.address="BattlePage";
                EditorUtility.SetDirty(settings.DefaultGroup);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void BuildMapReturn()
        {
            string path = Ui + "MapPage.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old = root.transform.Find("ReturnToBattleButton");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var button = Button("ReturnToBattleButton", root.transform,
                    "Button_Border_Round_127_Bg_Single_Sky", 0, 0, 360, 100, "戦闘に戻る", "battle.menu.resume", 32);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
                rect.pivot = new Vector2(.5f,0);
                rect.anchoredPosition = new Vector2(0,80);
                Set(root.GetComponent<MapPage>(), "_returnButton", button);
                button.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void IntegrateScene(BattlePresentationCatalog catalog)
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleScene.unity",OpenSceneMode.Single);
                var host=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BattleSceneView>(true)).First();
                var hs=new SerializedObject(host);
                var panel=(GameObject)hs.FindProperty("_battlePanel").objectReferenceValue;
                var view=(BattlePageView)hs.FindProperty("_battlePageView").objectReferenceValue;
                var viewport=host.transform.Find("BattleViewport") as RectTransform;
                if(viewport==null){viewport=Node("BattleViewport",host.transform,0,0,1080,1920);Stretch(viewport);}
                var safe=viewport.Find("SafeArea") as RectTransform;
                if(safe==null){safe=Node("SafeArea",viewport,0,0,1080,1920);Stretch(safe);}
                panel.transform.SetParent(safe,false);
                var panelRect=(RectTransform)panel.transform;
                panelRect.anchorMin=panelRect.anchorMax=new Vector2(.5f,.5f);panelRect.pivot=new Vector2(.5f,.5f);
                panelRect.sizeDelta=new Vector2(1080,1920);panelRect.anchoredPosition=Vector2.zero;
                var viewportFitter=viewport.GetComponent<BattleViewportFitter>()??viewport.gameObject.AddComponent<BattleViewportFitter>();
                Set(viewportFitter,"_safeArea",safe);Set(viewportFitter,"_content",panelRect);
                var protectedFields=new[]{"_ownedRelicRoot","_ownedRelicHintRoot","_ownedPotionRoot","_ownedPotionHintRoot","_ownedPotionUseButton","_hostBackgroundButton","_saveQuitButton"};
                var protectedObjects=new List<Transform>();
                foreach(var field in protectedFields)
                {
                    var obj=hs.FindProperty(field).objectReferenceValue;
                    var component=obj as Component;var gameObject=obj as GameObject;
                    var t=component!=null?component.transform:gameObject!=null?gameObject.transform:null;
                    if(t!=null){t.SetParent(panel.transform,false);protectedObjects.Add(t);}
                }
                var oldPage=panel.transform.Find("BattlePage");if(oldPage!=null)Object.DestroyImmediate(oldPage.gameObject);
                var oldChrome=panel.transform.Find("BattleChrome");if(oldChrome!=null)Object.DestroyImmediate(oldChrome.gameObject);
                var diagnostic=panel.transform.Find("DiagnosticHud") as RectTransform;
                if(diagnostic==null){diagnostic=Node("DiagnosticHud",panel.transform,0,0,1080,1920);Stretch(diagnostic);}
                foreach(var child in panel.transform.Cast<Transform>().ToArray())
                    if(child!=diagnostic&&!protectedObjects.Contains(child))child.SetParent(diagnostic,false);
                diagnostic.gameObject.SetActive(false);
                var page=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ui+"BattlePage.prefab"),panel.transform);
                page.name="BattlePage";Stretch((RectTransform)page.transform);
                var content=page.transform.Find("SafeArea/Content") as RectTransform;
                page.GetComponent<BattleViewportFitter>().enabled=false;
                Stretch(page.transform.Find("SafeArea") as RectTransform);content.localScale=Vector3.one;
                var chrome=Node("BattleChrome",panel.transform,0,0,1080,1920);Stretch(chrome);
                var chromeContent=MakeViewport(chrome);
                chrome.GetComponent<BattleViewportFitter>().enabled=false;
                chromeContent.localScale=Vector3.one;
                Set(host,"_diagnosticHud",diagnostic.gameObject);Set(host,"_hostChromeRoot",chrome);Set(host,"_presentationCatalog",catalog);
                ConfigureInventory(host,panelRect,"_ownedRelicRoot","_ownedRelicTemplate",80,218,490,82,82,38);
                ConfigureInventory(host,panelRect,"_ownedPotionRoot","_ownedPotionTemplate",744,242,262,74,74,20);
                ((Transform)hs.FindProperty("_ownedRelicRoot").objectReferenceValue).SetAsLastSibling();
                ((Transform)hs.FindProperty("_ownedPotionRoot").objectReferenceValue).SetAsLastSibling();
                PlaceExisting(hs,"_ownedRelicHintRoot",chromeContent,50,330,650,175);
                PlaceExisting(hs,"_ownedPotionHintRoot",chromeContent,440,330,590,175);
                PlaceExisting(hs,"_ownedPotionUseButton",chromeContent,790,510,210,78);
                var quit=(Button)hs.FindProperty("_saveQuitButton").objectReferenceValue;
                quit.transform.SetParent(chromeContent,false);Box((RectTransform)quit.transform,951,75,78,78);
                foreach(Transform child in quit.transform)child.gameObject.SetActive(false);
                var oldGear=quit.transform.Find("Gear");if(oldGear!=null)Object.DestroyImmediate(oldGear.gameObject);
                var quitImage=quit.GetComponent<Image>();quitImage.sprite=Sprite("Button_Border_Circle_78_Bg");quitImage.color=ColorOf("#DFDCED");quitImage.type=Image.Type.Sliced;
                Picture("Gear",quit.transform,"Icon_SettingGear_l",16,16,46,46);
                Set(view,"_presentationRoot",content);Set(view,"_presentationCatalog",catalog);
                Set(view,"_enemyActorTemplate",content.Find("Enemies/EnemyTemplate").GetComponent<BattleEnemyActor>());
                Set(view,"_handCardRoot",content.Find("Hand"));Set(view,"_handCardTemplate",content.Find("Hand/HandCardTemplate").GetComponent<CardIconView>());
                Set(view,"_endTurnButton",content.Find("EndTurnButton").GetComponent<Button>());
                Set(view,"_mapButton",content.Find("MapButton").GetComponent<Button>());
                Set(view,"_menuButton",content.Find("MenuButton").GetComponent<Button>());
                foreach(var binding in new[]{new[]{"_playerPortrait","PlayerPortrait"},new[]{"_playerHpFill","PlayerHp/Fill"}})
                    Set(view,binding[0],content.Find(binding[1]).GetComponent<Image>());
                foreach(var binding in new[]{new[]{"_playerHpValue","PlayerHp/Value"},new[]{"_playerBlockValue","PlayerBlockValue"},new[]{"_playerEnergyValue","EnergyValue"},new[]{"_energyCapacityValue","EnergyCapacity"},new[]{"_nativePlayerStatuses","PlayerStatuses"},new[]{"_drawPileCountText","DrawPilePanel/Count"},new[]{"_discardPileCountText","DiscardPilePanel/Count"},new[]{"_exhaustPileCountText","ExhaustPilePanel/Count"}})
                    Set(view,binding[0],content.Find(binding[1]).GetComponent<TFTextUGUI>());
                foreach(var binding in new[]{new[]{"_drawPileButton","DrawPilePanel"},new[]{"_discardPileButton","DiscardPilePanel"},new[]{"_exhaustPileButton","ExhaustPilePanel"}})
                    Set(view,binding[0],content.Find(binding[1]).GetComponent<Button>());
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static void ConfigureInventory(BattleSceneView host,RectTransform parent,string rootField,string templateField,float x,float y,float width,float height,float size,float spacing)
        {
            var so=new SerializedObject(host);var root=(Transform)so.FindProperty(rootField).objectReferenceValue;
            root.SetParent(parent,false);Box((RectTransform)root,x,y,width,height);
            foreach(var layout in root.GetComponents<LayoutGroup>())Object.DestroyImmediate(layout);
            foreach(var child in root.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            Transform itemParent = root;
            if(rootField == "_ownedRelicRoot")
            {
                var scrollHit=root.GetComponent<Image>()??root.gameObject.AddComponent<Image>();scrollHit.color=Color.clear;scrollHit.raycastTarget=true;
                var mask=root.GetComponent<RectMask2D>()??root.gameObject.AddComponent<RectMask2D>();
                var content=Node("RelicContent",root,0,0,width,height);
                var scroll=root.GetComponent<ScrollRect>()??root.gameObject.AddComponent<ScrollRect>();
                scroll.content=content;scroll.viewport=(RectTransform)root;scroll.horizontal=true;scroll.vertical=false;
                scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
                Set(host,"_ownedRelicContent",content);itemParent=content;
            }
            var row=itemParent.gameObject.AddComponent<HorizontalLayoutGroup>();row.spacing=spacing;row.childControlWidth=false;row.childControlHeight=false;row.childForceExpandWidth=false;row.childForceExpandHeight=false;
            var template=Node("OwnedIconTemplate",itemParent,0,0,size,size);
            var hit=template.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var button=template.gameObject.AddComponent<Button>();button.targetGraphic=hit;
            var icon=template.gameObject.AddComponent<MultiIconView>();
            var art=Picture("Artwork",template,null,0,0,size,size);art.preserveAspect=true;
            Stretch(art.rectTransform);
            if (rootField == "_ownedPotionRoot") AddPotionSlotDecoration(template);
            Set(icon,"_button",button);Set(icon,"_artImage",art);Set(host,templateField,icon);
            template.gameObject.SetActive(false);
        }

        private static void AddPotionSlotDecoration(RectTransform slot)
        {
            if (slot.Find("SlotBackground") != null) return;

            var background = Picture("SlotBackground", slot, "Label_Oval_48_Bg", 0, 0, 74, 74, ColorOf("#373153"));
            var border = Picture("SlotBorder", slot, "Label_Oval_48_Border", 0, 0, 74, 74, ColorOf("#B5AECF"));
            Stretch(background.rectTransform);
            Stretch(border.rectTransform);
            background.transform.SetSiblingIndex(0);
            border.transform.SetSiblingIndex(1);
            if (slot.Find("Artwork") is RectTransform art) Stretch(art);
        }

        private static void PlaceExisting(SerializedObject owner,string field,RectTransform parent,float x,float y,float w,float h)
        {
            var obj=owner.FindProperty(field).objectReferenceValue;var component=obj as Component;var go=obj as GameObject;
            var rect=component!=null?component.transform as RectTransform:go!=null?go.transform as RectTransform:null;
            if(rect==null)return;rect.SetParent(parent,false);Box(rect,x,y,w,h);
        }

        private static RectTransform MakeViewport(RectTransform root)
        {
            var safe=Node("SafeArea",root,0,0,1080,1920);Stretch(safe);
            var content=Node("Content",safe,0,0,1080,1920);
            content.anchorMin=content.anchorMax=new Vector2(.5f,.5f);content.pivot=new Vector2(.5f,.5f);content.anchoredPosition=Vector2.zero;
            var fitter=root.gameObject.AddComponent<BattleViewportFitter>();Set(fitter,"_safeArea",safe);Set(fitter,"_content",content);
            return content;
        }

        private static RectTransform Node(string name,Transform parent,float x,float y,float width,float height)
        {
            var go=new GameObject(name,typeof(RectTransform));if(parent!=null)go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;Box(rect,x,y,width,height);return rect;
        }

        private static Image Picture(string name,Transform parent,string sprite,float x,float y,float w,float h,Color? color=null)
        {
            var rect=Node(name,parent,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();
            image.sprite=sprite!=null?Sprite(sprite):null;image.color=color??Color.white;image.raycastTarget=false;
            if(image.sprite!=null&&image.sprite.border.sqrMagnitude>0)image.type=Image.Type.Sliced;
            return image;
        }

        private static TFTextUGUI Text(string name,Transform parent,float x,float y,float w,float h,string value,float fontSize,Color? color=null,string key=null)
        {
            var rect=Node(name,parent,x,y,w,h);var text=rect.gameObject.AddComponent<TFTextUGUI>();
            text.font=_font;text.fontSize=fontSize;text.fontSharedMaterial=_font.material;text.text=value;text.color=color??ColorOf("#FFF6EF");
            text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.overflowMode=TextOverflowModes.Overflow;
            text.textWrappingMode=TextWrappingModes.NoWrap;
            if(!string.IsNullOrEmpty(key))text.SetLocalizationKey(key);
            return text;
        }

        private static Button Button(string name,Transform parent,string sprite,float x,float y,float w,float h,string label,string key,float font=32,Color? textColor=null)
        {
            var image=Picture(name,parent,sprite,x,y,w,h,sprite==null?Color.clear:Color.white);image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.ColorTint;
            if(label!=null)Text("Label",image.transform,0,0,w,h,label,font,textColor,key);
            return button;
        }

        private static Image Health(Transform parent,string name,float x,float y,float w,float h,out TFTextUGUI value,out Image fill)
        {
            var background=Picture(name,parent,"Slider_Round_46_Bg",x,y,w,h,ColorOf("#302856"));
            fill=Picture("Fill",background.transform,"Slider_Round_46_Fill",5,4,w-10,h-8,ColorOf("#ED93A4"));
            fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=1;
            value=Text("Value",background.transform,0,0,w,h,"0 / 0",28);return background;
        }

        private static void Box(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);rect.localScale=Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;
        }

        private static Color ColorOf(string hex){ColorUtility.TryParseHtmlString(hex,out var value);return value;}

        private static void Set(Object target,string property,Object value)
        {
            var so=new SerializedObject(target);var p=so.FindProperty(property);
            if(p==null)throw new InvalidOperationException(target.name+" に "+property+" がありません");
            p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);
        }

        private static void SetString(Object target,string property,string value)
        {
            var so=new SerializedObject(target);so.FindProperty(property).stringValue=value;so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Sprite(string name)
        {
            if(Copies.TryGetValue(name,out var cached))return cached;
            string target=Sprites+name+".png";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(target);
            if(sprite==null)
            {
                string source=AssetDatabase.FindAssets(name+" t:Texture2D",new[]{"Assets/Layer Lab/GUI-Neon2/ResourcesData/Sprites","Assets/Sprites"})
                    .Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name&&!p.StartsWith(Sprites,StringComparison.Ordinal))
                    .OrderBy(p=>p.Contains("/512/")?0:1).ThenBy(p=>p.Length).FirstOrDefault();
                if(source==null)throw new InvalidOperationException("既存素材が見つかりません: "+name);
                if(!AssetDatabase.CopyAsset(source,target))throw new InvalidOperationException("素材を複製できません: "+source);
                sprite=AssetDatabase.LoadAssetAtPath<Sprite>(target);
                if(sprite==null)throw new InvalidOperationException("Spriteとして取り込まれていません: "+target);
            }
            Copies[name]=sprite;return sprite;
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            string parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
    }
}
