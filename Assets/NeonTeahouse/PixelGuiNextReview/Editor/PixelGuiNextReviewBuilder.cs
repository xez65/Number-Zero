#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using AIToUGUI.Lite;
using NeonTeahouse.PixelGui;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NeonTeahouse.PixelGui
{
    public static class PixelGuiNextReviewBuilder
    {
        public const string Root="Assets/NeonTeahouse/PixelGuiNextReview";
        public const string ScenePath=Root + "/Scenes/PixelGuiNextReview.unity";
        public const string PrefabPath=Root + "/Prefabs/PixelGuiNext_menu.prefab";
        public sealed class CurrentPageConfig
        {
            public string pageId, evidenceDirectory, approvedSnapshot, htmlApproval;
            public int generatedPageCount;
        }
        sealed class Catalog { public Entry[] assets; }
        sealed class Entry { public string id; public int[] slice; }
        public static string ProjectPath(string relative) => Path.GetFullPath(Path.Combine(Application.dataPath,"..",relative));
        public static CurrentPageConfig Config()
        {
            var config=JsonConvert.DeserializeObject<CurrentPageConfig>(File.ReadAllText(ProjectPath(Root + "/Data/current-page.json")));
            if (config == null || config.pageId != "menu" || config.htmlApproval != "approved" || config.generatedPageCount != 1 || string.IsNullOrEmpty(config.approvedSnapshot))
                throw new InvalidOperationException("Current-page configuration must authorize exactly the approved menu.");
            var evidence=ProjectPath(config.evidenceDirectory ?? "");
            var design=ProjectPath("Design/PixelGuiNext") + Path.DirectorySeparatorChar;
            if (!evidence.StartsWith(design,StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Evidence path must stay under Design/PixelGuiNext.");
            return config;
        }
        public static string EvidencePath(string name) => Path.Combine(ProjectPath(Config().evidenceDirectory),name);
        public static void WriteNew(string name,byte[] bytes)
        {
            var path=EvidencePath(name); Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write)) stream.Write(bytes,0,bytes.Length);
        }
        public static void WriteReport(string name,object report) => WriteNew(name,System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(report,Formatting.Indented)));

        [MenuItem("Neon Teahouse/Pixel GUI Next/Open Menu Review")]
        public static void OpenReview()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        }

        [MenuItem("Neon Teahouse/Pixel GUI Next/Build and Verify Menu")]
        public static void BuildAndVerify()
        {
            try
            {
                // Guard evidence BEFORE arming verification, so refusal cannot overwrite an earlier success report.
                Config();
                var existing=Directory.Exists(ProjectPath(Config().evidenceDirectory)) ? Directory.GetFiles(ProjectPath(Config().evidenceDirectory)) : Array.Empty<string>();
                if (existing.Any(p => new FileInfo(p).Length > 0 && Path.GetFileName(p).StartsWith("unity-",StringComparison.Ordinal) && (Path.GetExtension(p) == ".json" || Path.GetExtension(p) == ".png")))
                    throw new InvalidOperationException("Evidence directory contains Unity outputs. Choose a fresh evidenceDirectory; existing reports and screenshots are retained.");
                PixelGuiNextReviewVerification.Arm();
                Build(); PixelGuiNextReviewVerification.Begin();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (SessionState.GetBool("PixelGuiNext.Verify.active",false)) PixelGuiNextReviewVerification.Fail(e);
                else EditorApplication.Exit(1);
            }
        }
        public static void Build()
        {
            var config=Config();
            if (TMP_Settings.GetSettings() == null) throw new InvalidOperationException("TMP resources must be supplied before building.");
            foreach (var folder in new[]{"Fonts","Frames","Prefabs","Scenes"}) Directory.CreateDirectory(ProjectPath(Root + "/" + folder));
            AssetDatabase.Refresh(); ImportNewSprites();
            var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/compiled-site.json");
            var parsed=AIToUGUILiteBundleParser.Parse(source);
            if (!parsed.IsValid || parsed.Warnings.Count != 0) throw new InvalidOperationException("Lite parser rejected menu: " + string.Join("\n",parsed.Warnings));
            if (parsed.Bundle.pages.Length != 1 || parsed.Bundle.pages[0].pageId != "menu" || parsed.Bundle.pages[0].root.children.Length != 21)
                throw new InvalidOperationException("Only one menu page with exactly 21 nodes may enter Lite BuildAll.");
            var font=CreateFont(parsed.Bundle);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("NextReviewCamera",typeof(Camera)).GetComponent<Camera>(); camera.tag="MainCamera";
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color32(23,28,39,255); camera.orthographic=true; camera.transform.position=new Vector3(0,0,-10);
            var canvas=new GameObject("PixelGuiNextReview",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var mountRect=Rect(canvas.transform,"Pages",0,0,1920,1080); Stretch(mountRect);
            var mount=mountRect.gameObject.AddComponent<AIToUGUILitePreviewMount>();
            Canvas.ForceUpdateCanvases();
            var built=AIToUGUILitePreviewBuilder.BuildAll(parsed,mount,new AIToUGUILitePreviewBuildOptions { defaultFontOverride=font });
            if (built.builtPageCount != 1 || built.warnings.Count != 0) throw new InvalidOperationException("Lite menu build failed: " + string.Join("\n",built.warnings));
            var menu=built.builtRoots.Single(); menu.name="PixelGuiNext_menu";
            var rootImage=menu.GetComponent<Image>() ?? menu.AddComponent<Image>(); rootImage.sprite=null; rootImage.color=new Color32(23,28,39,255); rootImage.raycastTarget=false;
            var controller=canvas.AddComponent<PixelGuiNextReviewController>();
            var effects=menu.AddComponent<PixelGuiNextMenuEffects>(); controller.effects=effects;
            var nodes=parsed.Bundle.pages[0].root.children;
            controller.menuBindings=nodes.Select(node => {
                var child=menu.transform.Find(node.name);
                if (child == null) throw new InvalidOperationException("Lite node missing: " + node.elementId);
                Skin(child.gameObject,node,font);
                return new PixelGuiNextReviewController.MenuBinding { node=child.GetComponent<PixelGuiReviewNode>(),visibleWhen=Attr(node,"data-visible-when"),disabledWhen=Attr(node,"data-disabled-when"),emptyText=Attr(node,"data-empty-text"),originalText=node.text ?? "" };
            }).ToArray();
            var metadata=menu.GetComponentsInChildren<PixelGuiReviewNode>(true).ToDictionary(n => n.nodeId);
            var night=(RectTransform)metadata["menu.night"].transform;
            BuildBackground(night,effects);
            effects.strips=new[]{Strip(metadata["menu.flame"],"menu-title-flame",8),Strip(metadata["menu.steam"],"menu-title-steam",5)};
            effects.Apply();
            var supportIds=new[]{"dialogue","choices","brewing","feedback","backroom","journal","cabinet","backlog","settings"};
            controller.pageIds=new[]{"menu"}.Concat(supportIds).ToArray();
            controller.pages=new[]{menu}.Concat(supportIds.Select(id => {
                var path=PixelGuiReviewBuilder.Root + "/Prefabs/PixelGui_" + id + ".prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) throw new FileNotFoundException("Read-only support Prefab missing",path);
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab,mountRect);
            })).ToArray();
            if (canvas.GetComponentsInChildren<PixelGuiReviewController>(true).Length != 0) throw new InvalidOperationException("Support Prefabs must not attach an old controller.");
            var all=canvas.GetComponentsInChildren<PixelGuiReviewNode>(true).ToDictionary(n => n.nodeId);
            controller.tea=all["dialogue.tea"].gameObject; controller.teaLabel=all["dialogue.teaLabel"].gameObject; controller.guestBody=all["dialogue.guestBody"].gameObject;
            controller.actorSlots=new[]{all["dialogue.actor1"].gameObject,all["dialogue.actor2"].gameObject};
            controller.SetTeaReady(false); controller.SetActorGuides(true);
            Toolbar(controller,font);
            var eventSystem=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
            eventSystem.firstSelectedGameObject=metadata["menu.start"].gameObject;
            // Save menu only. Existing support assets are never saved or regenerated.
            menu.SetActive(true);
            PrefabUtility.SaveAsPrefabAssetAndConnect(menu,PrefabPath,InteractionMode.AutomatedAction);
            controller.ShowPage("menu");
            var linked=controller.pages.All(p => PrefabUtility.IsPartOfPrefabInstance(p));
            if (!linked) throw new InvalidOperationException("Every page must remain connected to its source Prefab.");
            SessionState.SetBool("PixelGuiNext.PrefabLinks",linked);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath)) throw new IOException("Scene save failed.");
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (saved.GetComponent<PixelGuiNextMenuEffects>().strips.Any(s => s.frames.Any(f => f == null || !AssetDatabase.Contains(f)))) throw new InvalidOperationException("Saved animation frame references are not persistent.");
            // Reopen the saved scene to exercise serialized references, including support instances.
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            WriteReport("unity-build.json",new {
                generatedAt=DateTime.UtcNow.ToString("O"), unity=Application.unityVersion,
                parser="AIToUGUILiteBundleParser.Parse",builder="AIToUGUILitePreviewBuilder.BuildAll",generatedPageCount=1,generatedNodeCount=21,
                supportPageCount=9,pageCount=10,prefabLinks=linked,scene=ScenePath,prefab=PrefabPath,
                approvedSnapshot=config.approvedSnapshot,htmlApproval=config.htmlApproval,warnings=built.warnings,
                redCondition="Before implementation PixelGuiNextReview directory and menu runtime/builder/scene/Prefab were absent; input-only observation, no Unity red test run",
                integration="Isolated preview; no formal gameplay or save system connected"
            });
        }
        static string Attr(LiteCompiledNodeDto node,string key) => node.attributes.FirstOrDefault(a => a.name == key)?.value ?? "";
        static Sprite Sprite(string id)
        {
            var path=Root + "/Sprites/" + id + ".png";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) sprite=AssetDatabase.LoadAssetAtPath<Sprite>(PixelGuiReviewBuilder.Root + "/Sprites/" + id + ".png");
            if (!sprite) throw new FileNotFoundException("Sprite missing: " + id,path);
            return sprite;
        }
        static void ImportNewSprites()
        {
            var catalog=JsonConvert.DeserializeObject<Catalog>(File.ReadAllText(ProjectPath(Root + "/Data/sprite-catalog.json")));
            if (catalog?.assets == null) throw new InvalidOperationException("Invalid sprite catalog.");
            foreach (var file in Directory.GetFiles(ProjectPath(Root + "/Sprites"),"*.png"))
            {
                var path=Root + "/Sprites/" + Path.GetFileName(file);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) throw new InvalidOperationException("Texture importer missing: " + path);
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.filterMode=FilterMode.Point; importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=false;
                importer.maxTextureSize=4096; importer.alphaIsTransparency=true; importer.wrapMode=TextureWrapMode.Clamp; importer.spritePixelsPerUnit=100;
                var slice=catalog.assets.FirstOrDefault(a => a.id == Path.GetFileNameWithoutExtension(file))?.slice;
                importer.spriteBorder=slice != null && slice.Length == 4 ? new Vector4(slice[0],slice[3],slice[2],slice[1]) : Vector4.zero;
                importer.SaveAndReimport();
            }
        }
        static TMP_FontAsset CreateFont(LiteCompiledSiteBundle bundle)
        {
            var path=Root + "/Fonts/TeaPixel_menu.asset";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (!font)
            {
                var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/NeonTeahouse/Fonts/fusion-pixel-12px-mono-zh_hans.ttf");
                if (!source) throw new FileNotFoundException("Original TTF missing.");
                font=TMP_FontAsset.CreateFontAsset(source,12,1,GlyphRenderMode.RASTER_HINTED,2048,2048,AtlasPopulationMode.Dynamic);
                font.name="TeaPixel_menu"; font.material.name="TeaPixel_menu Material";
                AssetDatabase.CreateAsset(font,path); AssetDatabase.AddObjectToAsset(font.material,font);
                foreach (var atlas in font.atlasTextures) { atlas.name="TeaPixel_menu Atlas"; AssetDatabase.AddObjectToAsset(atlas,font); }
            }
            // TMP also clears dynamic atlas data on Editor exit when this setting is enabled.
            var serializedFont=new SerializedObject(font);
            serializedFont.FindProperty("m_ClearDynamicDataOnBuild").boolValue=false;
            serializedFont.ApplyModifiedPropertiesWithoutUndo();
            var chars=string.Concat(bundle.pages.SelectMany(p => p.root.children).Select(n => n.text + Attr(n,"data-empty-text")));
            chars+="主菜单交谈选择调茶茶后后室手账茶柜回顾设置返回主菜单切换存档暂停动画减少动态茶态角色位预览：未已调茶操作已响应；不会写入游戏数据。有无演示存档0123456789";
            var requested=new string(chars.Where(c => !char.IsControl(c)).Distinct().ToArray());
            var absent=new string(requested.Where(c => !font.HasCharacter(c)).ToArray());
            if (absent.Length != 0 && !font.TryAddCharacters(absent,out var missing)) throw new InvalidOperationException("Menu font missing glyphs: " + missing);
            foreach (var atlas in font.atlasTextures) { atlas.filterMode=FilterMode.Point; EditorUtility.SetDirty(atlas); }
            EditorUtility.SetDirty(font); return font;
        }
        static void Skin(GameObject obj,LiteCompiledNodeDto node,TMP_FontAsset font)
        {
            obj.name=Attr(node,"data-source-name");
            var meta=obj.AddComponent<PixelGuiReviewNode>(); meta.nodeId=node.elementId; meta.sourceName=obj.name; meta.bindingKey=Attr(node,"data-binding-key"); meta.previewTarget=Attr(node,"data-preview-target");
            var path=Attr(node,"data-pixel-sprite"); var image=obj.GetComponent<Image>();
            if (!string.IsNullOrEmpty(path))
            {
                if (!image) image=obj.AddComponent<Image>();
                image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!image.sprite) throw new FileNotFoundException("Referenced menu sprite missing",path);
                image.color=Color.white; image.type=image.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier=1f/3f; image.preserveAspect=node.controlType == "Image";
            }
            if (image) image.raycastTarget=node.controlType == "Button" || node.elementId == "menu.confirmShade" || node.elementId == "menu.confirmPanel";
            if (node.elementId == "menu.confirmShade") { if (!image) image=obj.AddComponent<Image>(); image.color=new Color32(16,21,30,222); image.raycastTarget=true; }
            foreach (var label in obj.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font=font; label.richText=false; label.enableAutoSizing=false; label.maxVisibleLines=9999; label.overflowMode=TextOverflowModes.Overflow; label.raycastTarget=false;
                label.alignment=node.textStyle.textAlign == "center" ? TextAlignmentOptions.Center : node.textStyle.textAlign == "right" ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                if (node.elementId == "menu.title" || node.elementId == "menu.codename") { label.alignment=TextAlignmentOptions.TopLeft; label.textWrappingMode = TMPro.TextWrappingModes.NoWrap; }
                if (node.elementId == "menu.confirmBody") label.alignment=TextAlignmentOptions.Top;
                if (node.controlType == "Button") { label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero; label.margin=new Vector4(32,18,32,18); }
            }
            if (node.controlType == "Button")
            {
                var b=obj.GetComponent<Button>(); var family=Attr(node,"data-button-family");
                if (string.IsNullOrEmpty(family)) throw new InvalidOperationException("Missing button family: " + node.elementId);
                b.transition=Selectable.Transition.SpriteSwap; b.targetGraphic=image;
                b.spriteState=new SpriteState { highlightedSprite=Sprite("button-"+family+"-hover"),pressedSprite=Sprite("button-"+family+"-pressed"),selectedSprite=Sprite("button-"+family+"-selected"),disabledSprite=Sprite("button-"+family+"-disabled") };
            }
            if (Attr(node,"data-initial-hidden") == "true" || !string.IsNullOrEmpty(Attr(node,"data-visible-when"))) obj.SetActive(false);
        }
        static void BuildBackground(RectTransform night,PixelGuiNextMenuEffects effects)
        {
            var image=night.GetComponent<Image>(); var sprite=image.sprite; image.enabled=false; night.gameObject.AddComponent<RectMask2D>();
            var scale=Mathf.Max(night.sizeDelta.x/1280f,night.sizeDelta.y/1024f);
            var art=Rect(night,"SceneArt",(night.sizeDelta.x-1280*scale)/2,0,1280*scale,1024*scale);
            var artImage=art.gameObject.AddComponent<Image>(); artImage.sprite=sprite; artImage.raycastTarget=false;
            // CSS ::after sits above atmosphere and source art.
            effects.BuildAtmosphere(night,Sprite("lantern-glow"));
            var fade=Rect(night,"BackgroundFade",0,0,night.sizeDelta.x,night.sizeDelta.y).gameObject.AddComponent<Image>(); fade.sprite=Sprite("background-fade"); fade.raycastTarget=false;
        }
        static PixelGuiNextMenuEffects.Strip Strip(PixelGuiReviewNode node,string id,float fps)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Sprites/" + id + ".png");
            if (!texture || texture.width%8 != 0) throw new InvalidOperationException("Eight-frame horizontal strip missing or invalid: " + id);
            var frames=new Sprite[8];
            for (var i=0;i<8;i++)
            {
                var path=Root + "/Frames/" + id + "_" + i + ".asset";
                frames[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!frames[i])
                {
                    frames[i]=UnityEngine.Sprite.Create(texture,new Rect(i*texture.width/8f,0,texture.width/8f,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                    frames[i].name=id + "_" + i; AssetDatabase.CreateAsset(frames[i],path);
                }
            }
            var image=node.GetComponent<Image>(); image.sprite=frames[0]; image.type=Image.Type.Simple; image.preserveAspect=true; image.raycastTarget=false;
            return new PixelGuiNextMenuEffects.Strip { target=image,frames=frames,fps=fps };
        }
        static void Toolbar(PixelGuiNextReviewController controller,TMP_FontAsset font)
        {
            var bar=Rect(controller.transform,"ReviewToolbar",0,0,1920,42); controller.reviewToolbar=bar.gameObject; bar.gameObject.AddComponent<CanvasGroup>();
            var titles=new[]{"主菜单","交谈","选择","调茶","茶后","后室","手账","茶柜","回顾","设置"};
            for (var i=0;i<controller.pageIds.Length;i++) UnityEventTools.AddStringPersistentListener(ToolButton(bar,font,titles[i],i*92,88).onClick,controller.SelectPage,controller.pageIds[i]);
            controller.returnToMenu=ToolButton(bar,font,"返回主菜单",920,150); UnityEventTools.AddPersistentListener(controller.returnToMenu.onClick,controller.ReturnToMenu);
            UnityEventTools.AddPersistentListener(ToolButton(bar,font,"切换存档",1074,140).onClick,controller.ToggleHasSave);
            UnityEventTools.AddPersistentListener(ToolButton(bar,font,"暂停动画",1218,140).onClick,controller.TogglePaused);
            UnityEventTools.AddPersistentListener(ToolButton(bar,font,"减少动态",1362,140).onClick,controller.ToggleReducedMotion);
            UnityEventTools.AddPersistentListener(ToolButton(bar,font,"茶态",1506,90).onClick,controller.ToggleTeaReady);
            UnityEventTools.AddPersistentListener(ToolButton(bar,font,"角色位",1600,110).onClick,controller.ToggleActorGuides);
            controller.status=Text(Rect(bar,"Status",1714,4,206,34),font,"预览：未调茶",18);
        }
        static Button ToolButton(Transform parent,TMP_FontAsset font,string title,float x,float width)
        {
            var rect=Rect(parent,title,x,4,width,34); var image=rect.gameObject.AddComponent<Image>(); image.color=new Color32(30,44,49,255);
            var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            Text(Rect(rect,"Label",0,0,width,34),font,title,20); return button;
        }
        static TMP_Text Text(RectTransform rect,TMP_FontAsset font,string text,int size)
        {
            var label=rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font=font; label.text=text; label.fontSize=size;
            label.color=new Color32(212,180,119,255); label.raycastTarget=false; label.richText=false; label.alignment=TextAlignmentOptions.Center; label.overflowMode=TextOverflowModes.Overflow; return label;
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) => PixelGuiNextMenuEffects.Rect(parent,name,x,y,w,h);
        static void Stretch(RectTransform rect) { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    }
}
#endif
