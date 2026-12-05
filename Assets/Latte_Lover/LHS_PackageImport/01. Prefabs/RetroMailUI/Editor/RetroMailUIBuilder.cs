using System;
using System.IO;
using System.Linq;
using System.Text;
using LatteLover.RetroMailUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LatteLover.RetroMailUI.Editor
{
    [InitializeOnLoad]
    public static class RetroMailUIBuilder
    {
        public const string Root = "Assets/Latte_Lover/LHS_PackageImport/01. Prefabs/RetroMailUI";
        const string FontGuid = "982ad9a99f0acfe428c4e6d37b229d08";
        const string SharedArt = "Assets/Latte_Lover/LHS_PackageImport/04. Textures/UI Resource/illastration/";
        static TMP_FontAsset font;
        static Scene constructionScene;
        static readonly Color Ink = new Color32(20, 20, 24, 255);
        static readonly Color Gray = new Color32(196, 196, 196, 255);
        static readonly Color Paper = new Color32(250, 250, 250, 255);
        static readonly string[] Names = { "01_Mail_Inbox", "02_Mail_Read", "03_Download_Confirm", "04_Download_Progress", "05_Download_Complete", "06_Viewer_Installer" };
        static RetroMailUIBuilder() { EditorApplication.delayCall += AutoBuild; }
        static void AutoBuild()
        {
            if(File.Exists(Root+"/EXPORT_REQUEST.txt"))
            {
                File.Delete(Root+"/EXPORT_REQUEST.txt");
                ExportPackage();return;
            }
            if (!File.Exists(Root + "/BUILD_REQUEST.txt") || EditorApplication.isCompiling || EditorApplication.isPlaying) return;
            File.Delete(Root + "/BUILD_REQUEST.txt");
            Build();
        }

        [MenuItem("Tools/Latte Lover/Retro Mail UI/Rebuild prefabs and previews")]
        public static void Build()
        {
            var report = new StringBuilder();
            try
            {
                Directory.CreateDirectory(Root + "/Prefabs");
                Directory.CreateDirectory(Root + "/Preview");
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
                if (!font) throw new InvalidOperationException("The existing MaruMinyaHangul 1 SDF font is required.");
                MakeArt();
                constructionScene = EditorSceneManager.NewPreviewScene();
                report.AppendLine("Existing scene font: " + AssetDatabase.GetAssetPath(font));
                report.AppendLine("Existing sprite sources: UI1.png and CheckMarkTintable.png");
                var prefabs = new GameObject[6];
                for (int i = 0; i < 6; i++)
                {
                    var view = Create((RetroMailScreen)i);
                    Validate(view, report);
                    prefabs[i] = PrefabUtility.SaveAsPrefabAsset(view.gameObject, Root + "/Prefabs/" + Names[i] + ".prefab");
                    Render(view.gameObject, Root + "/Preview/" + Names[i] + ".png");
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
                }
                MakeDemo(prefabs);
                ValidateDemo(report);
                MakeContactSheet();
                AssetDatabase.SaveAssets();
                report.AppendLine("PASS: 6 editable UGUI windows + 1 demo Canvas prefab.");
                report.AppendLine("PASS: button callbacks, progress clamping, required toggle and original-font references.");
                report.AppendLine("Current open scene was not saved or replaced.");
                File.WriteAllText(Root + "/Validation.txt", report.ToString());
                ExportPackage();
                Debug.Log("[RetroMailUI] BUILD SUCCESS\n" + report);
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/00_RetroMail_DemoCanvas.prefab"));
            }
            catch (Exception ex)
            {
                File.WriteAllText(Root + "/Validation.txt", report + "\nFAILED\n" + ex);
                Debug.LogException(ex);
            }
            finally
            {
                if (constructionScene.IsValid()) EditorSceneManager.ClosePreviewScene(constructionScene);
                AssetDatabase.Refresh();
            }
        }

        [MenuItem("Tools/Latte Lover/Retro Mail UI/Export handoff package")]
        public static void ExportPackage()
        {
            const string exportFolder="C:/Users/USER/Desktop/Frontier_New/Exports/RetroMail_UI";
            Directory.CreateDirectory(exportFolder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var own=AssetDatabase.FindAssets("",new[]{Root}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!Directory.Exists(p)).ToArray();
            // Keep shared font/sprite dependencies; package-manager source files stay in their installed packages.
            var shaderIncludes=new[]{"Assets/TextMesh Pro/Shaders/TMPro.cginc","Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc"};
            var dependencies=AssetDatabase.GetDependencies(own,true).Concat(shaderIncludes).Where(p=>p.StartsWith("Assets/")&&!Directory.Exists(p)&&File.Exists(p)).Distinct().ToArray();
            AssetDatabase.ExportPackage(dependencies,exportFolder+"/RetroMail_UnityPrefabs.unitypackage",ExportPackageOptions.Default);
            Debug.Log("[RetroMailUI] Exported "+dependencies.Length+" project assets, including the existing font and reused sprites.");
        }

        static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/" + name + ".png");
        static Sprite Existing(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(SharedArt + name + ".png").OfType<Sprite>().FirstOrDefault();
        }
        static void MakeArt()
        {
            Directory.CreateDirectory(Root + "/Art");
            Tile("ClassicFrame", 16, 16, (x,y) => {
                if (x == 0 || y == 15) return new Color32(225,225,225,255);
                if (x == 15 || y == 0) return new Color32(0,0,0,255);
                if (x == 1 || y == 14) return Color.white;
                if (x == 14 || y == 1) return new Color32(104,104,104,255);
                return Gray;
            }, 3);
            Tile("ClassicButton", 16, 16, (x,y) => {
                if (x == 0 || y == 15) return Color.white;
                if (x == 15 || y == 0) return new Color32(48,48,48,255);
                if (x == 1 || y == 14) return new Color32(222,222,222,255);
                if (x == 14 || y == 1) return new Color32(128,128,128,255);
                return Gray;
            }, 3);
            Tile("ClassicPressed", 16, 16, (x,y) => {
                if (x == 0 || y == 15) return new Color32(32,32,32,255);
                if (x == 15 || y == 0) return Color.white;
                if (x == 1 || y == 14) return new Color32(128,128,128,255);
                return Gray;
            }, 3);
            Tile("ClassicInset", 16,16,(x,y)=> {
                if (x == 0 || y == 15) return new Color32(108,108,108,255);
                if (x == 15 || y == 0) return Color.white;
                if (x == 1 || y == 14) return Color.black;
                if (x == 14 || y == 1) return new Color32(220,220,220,255);
                return Paper;
            },3);
            Tile("TitleBlue",256,8,(x,y) => Color.Lerp(new Color32(0,0,128,255),new Color32(32,108,232,255),x/255f),0);
            Tile("SelectedBlue",8,8,(x,y)=>new Color32(0,0,128,255),0);
            Tile("ProgressBlue",8,8,(x,y)=>new Color32(0,0,128,255),0);
            AssetDatabase.Refresh();
            foreach (var path in Directory.GetFiles(Root + "/Art", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = Path.GetFileName(path).StartsWith("Classic") ? new Vector4(3,3,3,3) : Vector4.zero;
                importer.SaveAndReimport();
            }
        }
        static void Tile(string name,int w,int h,Func<int,int,Color> pixel,int border)
        {
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) texture.SetPixel(x,y,pixel(x,y));
            texture.Apply(); File.WriteAllBytes(Root+"/Art/"+name+".png",texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.layer=5;
            var rt = go.GetComponent<RectTransform>();
            if (parent) rt.SetParent(parent,false); else SceneManager.MoveGameObjectToScene(go,constructionScene);
            rt.anchorMin = rt.anchorMax = new Vector2(0,1); rt.pivot = new Vector2(0,1);
            rt.anchoredPosition=new Vector2(x,-y); rt.sizeDelta=new Vector2(w,h); return rt;
        }
        static Image Img(Transform parent,string name,float x,float y,float w,float h,Sprite sprite,Color? color=null,bool raycast=false)
        {
            var im=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            im.sprite=sprite; im.type = sprite && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            im.color=color??Color.white; im.raycastTarget=raycast; return im;
        }
        static TMP_Text Txt(Transform parent,string name,string value,float x,float y,float w,float h,float size=24,Color? color=null,bool bold=false,TextAlignmentOptions align=TextAlignmentOptions.TopLeft)
        {
            var t=Rect(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=font; t.text=value; t.fontSize=size; t.color=color??Ink;
            // This existing pixel font has no bold face; synthetic SDF bold floods its glyphs.
            t.fontStyle=FontStyles.Normal; t.fontWeight=FontWeight.Regular; t.alignment=align;
            t.enableAutoSizing=false; t.textWrappingMode=TextWrappingModes.NoWrap;
            t.overflowMode=TextOverflowModes.Overflow; t.raycastTarget=false;
            t.margin=Vector4.zero; t.extraPadding=false; return t;
        }
        static Button Btn(Transform parent,string name,string label,float x,float y,float w,float h,bool primary=false)
        {
            var im=Img(parent,name,x,y,w,h,Art("ClassicButton"),null,true);
            var b=im.gameObject.AddComponent<Button>(); b.targetGraphic=im;
            b.transition=Selectable.Transition.SpriteSwap;
            b.spriteState=new SpriteState{highlightedSprite=Art("ClassicButton"),pressedSprite=Art("ClassicPressed"),selectedSprite=Art("ClassicButton"),disabledSprite=Art("ClassicButton")};
            var colors=b.colors; colors.disabledColor=new Color(.65f,.65f,.65f,1); b.colors=colors;
            Txt(b.transform,"Label",label,4,3,w-8,h-6,24,null,false,TextAlignmentOptions.Center);
            if(primary)
            {
                var focus=Img(b.transform,"DefaultActionOutline",4,4,w-8,h-8,null,new Color32(36,36,36,255));
                focus.transform.SetAsFirstSibling();
                Img(focus.transform,"Inner",1,1,w-10,h-10,Art("ClassicButton"));
            }
            return b;
        }
        static void Link(Button b,UnityAction action) { if(b) UnityEventTools.AddPersistentListener(b.onClick,action); }
        static void Rule(Transform parent,float x,float y,float w)
        {
            Img(parent,"SeparatorShadow",x,y,w,1,null,new Color32(128,128,128,255));
            Img(parent,"SeparatorLight",x,y+1,w,1,null,Color.white);
        }
        static RetroMailWindowView Window(RetroMailScreen screen,string title,float w,float h,string icon)
        {
            var rt=Rect(null,Names[(int)screen],0,0,w,h);
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f); rt.anchoredPosition=Vector2.zero;
            var im=rt.gameObject.AddComponent<Image>(); im.sprite=Art("ClassicFrame"); im.type=Image.Type.Sliced;
            var v=rt.gameObject.AddComponent<RetroMailWindowView>(); v.screen=screen;v.windowRect=rt;
            var titleBar=Img(rt,"TitleBar",5,5,w-10,32,Art("TitleBlue"),null,true);
            titleBar.gameObject.AddComponent<RetroMailTitleDrag>().windowRect=rt;
            Img(titleBar.transform,"ApplicationIcon",5,5,22,22,Art(icon));
            v.titleLabel=Txt(titleBar.transform,"Title",title,34,3,w-135,26,24,Color.white);
            v.closeButton=Btn(titleBar.transform,"CloseButton","X",w-40,4,26,24);
            v.closeButton.GetComponentInChildren<TMP_Text>().fontSize=20;
            Link(v.closeButton,v.InvokeClose);
            v.minimizeButton=Btn(titleBar.transform,"MinimizeButton","",w-69,4,26,24);
            Img(v.minimizeButton.transform,"MinimizeGlyph",6,16,12,2,null,Color.black);
            Link(v.minimizeButton,v.InvokeMinimize);
            return v;
        }
        static RetroMailWindowView Create(RetroMailScreen screen)
        {
            if(screen==RetroMailScreen.Inbox || screen==RetroMailScreen.ReadMail) return Mail(screen==RetroMailScreen.ReadMail);
            if(screen==RetroMailScreen.DownloadConfirm) return Confirm();
            if(screen==RetroMailScreen.DownloadProgress) return Progress();
            if(screen==RetroMailScreen.DownloadComplete) return Complete();
            return Installer();
        }
        static void Nav(RetroMailWindowView v)
        {
            var p=v.transform;
            // Background sprite is the same asset as the existing installer UI.
            Img(p,"Sidebar",8,42,188,574,Existing("UI1"));
            Img(p,"MailIcon",30,62,54,44,Art("Icon_Mail"));
            Txt(p,"AppName","MAIL",94,68,82,40,30);
            Rule(p,16,126,170);
            v.inboxButton=Btn(p,"InboxButton","받은편지함",18,144,168,40);
            v.sentButton=Btn(p,"SentButton","보낸편지함",18,192,168,40);
            v.favoritesButton=Btn(p,"FavoritesButton","즐겨찾기",18,240,168,40);
            var navButtons=new[]{v.inboxButton,v.sentButton,v.favoritesButton};
            var navIcons=new[]{"Icon_Inbox","Icon_Sent","Icon_Star"};
            for(int i=0;i<navButtons.Length;i++)
            {
                Img(navButtons[i].transform,"NavigationIcon",9,10,20,20,Art(navIcons[i]));
                var label=navButtons[i].GetComponentInChildren<TMP_Text>(); label.fontSize=20;
                var labelRt=(RectTransform)label.transform;labelRt.anchoredPosition=new Vector2(34,-3);labelRt.sizeDelta=new Vector2(128,34);
            }
            var badge=Img(v.inboxButton.transform,"UnreadBadge",148,-6,22,22,null,new Color32(176,30,30,255));
            v.unreadCountLabel=Txt(badge.transform,"Count","1",0,0,22,22,19,Color.white,false,TextAlignmentOptions.Center);
            Link(v.inboxButton,v.InvokeInbox); Link(v.sentButton,v.InvokeSent); Link(v.favoritesButton,v.InvokeFavorites);
            Rule(p,10,622,1100);
            Txt(p,"StatusLabel","메시지 1개  |  읽지 않음 1개",17,628,1080,24,18);
        }
        static RetroMailWindowView Mail(bool read)
        {
            var v=Window(read?RetroMailScreen.ReadMail:RetroMailScreen.Inbox,"MAIL - 받은편지함",1120,660,"Icon_Mail"); Nav(v);
            var p=v.transform;
            Img(p,"MailPane",202,44,908,572,Art("ClassicInset"));
            Img(p,"MailboxHeading",205,47,902,34,Existing("UI1"));
            Txt(p,"MailboxTitle","받은편지함",218,49,780,30,25);
            Rule(p,205,82,902);
            Img(p,"SenderHeader",205,84,170,34,Existing("UI1"));
            Txt(p,"SenderHeading","보낸사람",218,86,152,30,23);
            Img(p,"ContentHeader",376,84,731,34,Existing("UI1"));
            Txt(p,"ContentHeading","내용",392,86,700,30,23);
            Img(p,"ColumnDivider",374,84,2,529,null,new Color32(128,128,128,255));
            var row=Img(p,"MailRowButton",205,119,read?168:902,read?58:38,read?Art("SelectedBlue"):null,read?Color.white:new Color32(236,236,236,255),true);
            v.mailRowButton=row.gameObject.AddComponent<Button>();v.mailRowButton.targetGraphic=row; Link(v.mailRowButton,v.InvokeOpenMail);
            var star=Img(row.transform,"FavoriteButton",7,9,20,20,Art("Icon_Star_Outline"),null,true);
            v.favoriteStarButton=star.gameObject.AddComponent<Button>();v.favoriteStarButton.targetGraphic=star; Link(v.favoriteStarButton,v.InvokeToggleFavorite);
            v.senderLabel=Txt(row.transform,"Sender","프라이더스",34,6,130,30,22,read?Color.white:Ink);
            if(!read)
            {
                var snippet=Txt(row.transform,"Snippet","안녕하세요! 저번에 요청주신 3D 모델 완성 되셨습니다! 이 3D 모델을 보시려면...",186,6,701,28,20);
                snippet.overflowMode=TextOverflowModes.Ellipsis;
            }
            else
            {
                var selectedSnippet=Txt(row.transform,"SelectedSnippet","요청하신 3D 모델 작업이...",8,34,150,20,16,Color.white);
                selectedSnippet.overflowMode=TextOverflowModes.Ellipsis;
                v.subjectLabel=Txt(p,"Subject","요청하신 3D 모델 작업이 완료 되었습니다.",396,134,690,44,28,null,true);
                Txt(p,"SenderMetadata","보낸사람 :  프라이더스   <priders_model@xmail.com>",398,185,680,26,18);
                Txt(p,"TimeMetadata","받은시간 :  2097-10-5    12:43",398,214,680,26,18);
                Rule(p,398,248,686);
                var scrollRt=Rect(p,"MessageScroll",398,260,688,245);
                v.messageScroll=scrollRt.gameObject.AddComponent<ScrollRect>();v.messageScroll.horizontal=false;v.messageScroll.movementType=ScrollRect.MovementType.Clamped;
                var viewport=Rect(scrollRt,"Viewport",0,0,668,245); viewport.gameObject.AddComponent<RectMask2D>();
                var content=Rect(viewport,"Content",0,0,668,245);
                v.messageBodyLabel=Txt(content,"MessageBody","안녕하세요!\n저번에 요청해주신 3D 모델 작업이 완료되어 전달드립니다.\n\n요청해주신 내용을 기준으로 모델링 및 텍스처 작업을 완료했습니다.\n아래 첨부파일을 다운로드하여 확인해주세요.\n\n일부 모델 파일은 기본 프로그램으로 열리지 않을 수 있습니다.\n파일 실행 시 안내 되는 3D Viewer를 설치하고 파일 내부에 3D_C_F\n라는 파일을 클릭하면 확인할 수 있습니다.\n\n감사합니다.\n프라이더스 드림.",0,0,668,390,18);
                v.messageBodyLabel.textWrappingMode=TextWrappingModes.Normal;
                v.messageBodyLabel.lineSpacing=2;
                content.sizeDelta=new Vector2(668,Mathf.Max(245,v.messageBodyLabel.GetPreferredValues(v.messageBodyLabel.text,668,Mathf.Infinity).y+8));
                ((RectTransform)v.messageBodyLabel.transform).sizeDelta=content.sizeDelta;
                var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
                var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
                v.messageScroll.viewport=viewport;v.messageScroll.content=content;
                v.messageScroll.verticalNormalizedPosition=1;
                var track=Img(scrollRt,"Scrollbar",674,0,14,245,Art("ClassicInset"));
                var handleArea=Rect(track.transform,"SlidingArea",2,2,10,241);
                var handle=Img(handleArea,"Handle",0,0,10,70,Art("ClassicButton"),null,true);
                var sb=track.gameObject.AddComponent<Scrollbar>();sb.handleRect=handle.rectTransform;sb.targetGraphic=handle;sb.direction=Scrollbar.Direction.BottomToTop;
                handle.rectTransform.sizeDelta=Vector2.zero;handle.rectTransform.anchoredPosition=Vector2.zero;
                v.messageScroll.verticalScrollbar=sb;v.messageScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
                track.gameObject.SetActive(content.sizeDelta.y>245);
                Rule(p,398,516,686);
                Img(p,"Paperclip",400,526,16,24,Art("Icon_Paperclip"));
                Txt(p,"AttachmentCount","첨부파일 1개",422,526,290,26,20);
                var attachment=Img(p,"Attachment",398,558,686,48,Art("ClassicInset"));
                Img(attachment.transform,"FileIcon",10,8,32,32,Art("Icon_Archive_3D"));
                v.fileNameLabel=Txt(attachment.transform,"FileName","3D_Viewer_Premium.zip",54,4,410,24,22);
                v.fileSizeLabel=Txt(attachment.transform,"FileSize","압축 파일 - 1.94 GB",54,27,410,18,16,new Color32(80,80,80,255));
                v.primaryButton=Btn(attachment.transform,"DownloadButton","다운로드",530,7,146,34,true); Link(v.primaryButton,v.InvokePrimary);
            }
            return v;
        }
        static void Info(Transform p,float y,float w)
        {
            Rule(p,30,y,w-60); Img(p,"InformationIcon",32,y+22,28,28,Art("Icon_Info"));
            Txt(p,"InternetNotice","이 파일은 인터넷에서 다운로드된 파일입니다.",76,y+23,w-106,30,23);
        }
        static void FileRows(RetroMailWindowView v,float x,float y,bool source)
        {
            var p=v.transform;
            Txt(p,"NameCaption",source?"파일 형식 :":"파일 이름 :",x,y,125,28,23);
            var firstValue=Txt(p,source?"FileType":"FileName",source?"압축 파일(.zip)":"3D_Viewer_Premium.zip",x+128,y,480,28,23);
            if(!source) v.fileNameLabel=firstValue;
            Txt(p,"SizeCaption","파일 크기 :",x,y+34,125,28,23);
            v.fileSizeLabel=Txt(p,"FileSize","1.94 GB",x+128,y+34,480,28,23);
            int offset=68;
            if(source) { Txt(p,"SourceCaption","보낸 위치 :",x,y+68,125,28,23);Txt(p,"SourceValue","mail 첨부파일",x+128,y+68,480,28,23);offset=102; }
            Txt(p,"PathCaption","저장 위치 :",x,y+offset,125,28,23);
            v.savePathLabel=Txt(p,"SavePath",@"C:\Users\사용자\Downloads",x+128,y+offset,480,30,23);
        }
        static RetroMailWindowView Confirm()
        {
            var v=Window(RetroMailScreen.DownloadConfirm,"파일 다운로드",820,450,"Icon_Archive_3D");var p=v.transform;
            v.fileNameLabel=Txt(p,"FileName","3D_Viewer_Premium.zip",38,74,748,40,23);
            float nameWidth=v.fileNameLabel.GetPreferredValues(v.fileNameLabel.text).x;
            ((RectTransform)v.fileNameLabel.transform).sizeDelta=new Vector2(nameWidth+2,40);
            v.subjectLabel=Txt(p,"Question","을(를) 다운로드하시겠습니까?",48+nameWidth,74,738-nameWidth,40,23);
            FileRows(v,40,142,true); Info(p,310,820);
            v.primaryButton=Btn(p,"DownloadButton","다운로드",514,386,158,42,true);
            v.cancelButton=Btn(p,"CancelButton","취소",684,386,100,42);
            Link(v.primaryButton,v.InvokePrimary); Link(v.cancelButton,v.InvokeCancel); return v;
        }
        static RetroMailWindowView Progress()
        {
            var v=Window(RetroMailScreen.DownloadProgress,"다운로드 중",820,350,"Icon_Archive_3D");var p=v.transform;
            v.subjectLabel=Txt(p,"ProgressHeading","3D_Viewer_Premium.zip 을(를) 다운로드 중입니다...",38,72,746,38,26);
            var track=Img(p,"ProgressBar",40,132,630,36,Art("ClassicInset"));
            v.progressBar=track.gameObject.AddComponent<Slider>();v.progressBar.transition=Selectable.Transition.None;v.progressBar.interactable=false;v.progressBar.navigation=new Navigation{mode=Navigation.Mode.None};
            var fillArea=Rect(track.transform,"FillArea",4,4,622,28);
            var fill=Img(fillArea,"Fill",0,0,622,28,Art("ProgressBlue"));
            fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.sizeDelta=Vector2.zero;
            fill.rectTransform.anchoredPosition=Vector2.zero;v.progressBar.fillRect=fill.rectTransform;
            v.progressLabel=Txt(p,"ProgressPercent","73%",694,134,90,32,27);
            v.remainingLabel=Txt(p,"RemainingTime","남은 시간 : 1분 12초 (1.42 GB / 1.94 GB)",40,181,736,30,22);
            v.SetProgress(.73f,v.remainingLabel.text);Info(p,225,820);
            v.cancelButton=Btn(p,"CancelButton","취소",684,288,100,40);Link(v.cancelButton,v.InvokeCancel);return v;
        }
        static RetroMailWindowView Complete()
        {
            var v=Window(RetroMailScreen.DownloadComplete,"다운로드 완료",820,440,"Icon_Archive_3D");var p=v.transform;
            Img(p,"ArchiveIcon",40,86,70,70,Art("Icon_Archive_3D"));
            Txt(p,"CompleteHeading","다운로드가 완료되었습니다.",142,82,620,42,30,null,true);
            FileRows(v,142,148,false);
            Rule(p,34,296,752);
            Txt(p,"RunQuestion","이 파일을 실행하시겠습니까?",40,313,736,36,27);
            v.cancelButton=Btn(p,"CancelButton","취소",554,376,106,42);
            v.primaryButton=Btn(p,"RunButton","실행",674,376,112,42,true);
            Link(v.primaryButton,v.InvokePrimary);Link(v.cancelButton,v.InvokeCancel);return v;
        }
        static Toggle Option(Transform parent,string name,string caption,float y,bool required)
        {
            var row=Rect(parent,name,22,y,708,42);var t=row.gameObject.AddComponent<Toggle>();
            var hit=Img(row,"HitArea",0,0,708,42,null,new Color(1,1,1,0),true);t.targetGraphic=hit;
            var box=Img(row,"Checkbox",6,9,24,24,Art("ClassicInset"));
            var check=Img(box.transform,"Checkmark",3,3,18,18,Existing("CheckMarkTintable"),required?new Color32(110,110,110,255):new Color32(0,100,20,255));
            t.graphic=check;t.isOn=true;t.interactable=!required;
            Txt(row,"Label",caption,46,6,654,32,28,required?new Color32(72,72,72,255):Ink);
            return t;
        }
        static RetroMailWindowView Installer()
        {
            var v=Window(RetroMailScreen.Installer,"3D Viewer Premium 설치",940,590,"Icon_Archive_3D");var p=v.transform;
            Img(p,"Header",8,42,924,126,null,Paper);
            Txt(p,"ViewerLogo","3D\nviewer",28,68,94,72,30,Ink,true,TextAlignmentOptions.Center);
            Txt(p,"InstallerHeading","3D Viewer Premium을 설치합니다.",142,64,752,40,32,null,true);
            Txt(p,"InstallerDescription","3D 모델 파일을 열고 확인할 수 있는 전용 뷰어입니다.\n설치를 계속하려면 구성 요소를 선택하세요.",142,111,752,51,23);
            Rule(p,10,170,920);
            Txt(p,"OptionsCaption","설치할 구성 요소",42,196,820,28,24);
            var options=Img(p,"InstallOptions",42,236,854,226,Art("ClassicInset"));
            v.requiredOption=Option(options.transform,"RequiredViewer","3D Viewer 기본 설치 (필수)",20,true);
            v.rendererOption=Option(options.transform,"RendererModule","3D 모델 렌더링 모듈 설치",67,false);
            v.pluginsOption=Option(options.transform,"AdditionalPlugins","추가 플러그인 자동 설치",114,false);
            v.texturesOption=Option(options.transform,"ExternalTextures","외부 텍스처 자동 불러오기",161,false);
            Rule(p,12,492,916);
            v.primaryButton=Btn(p,"InstallButton","설치",628,520,126,44,true);
            v.cancelButton=Btn(p,"BackButton","전원",770,520,126,44);
            Link(v.primaryButton,v.InvokePrimary);Link(v.cancelButton,v.InvokeCancel);return v;
        }
        static void Validate(RetroMailWindowView v,StringBuilder report)
        {
            if(!v.closeButton || !v.windowRect || !v.titleLabel) throw new Exception(v.name+": missing window bindings");
            foreach(var t in v.GetComponentsInChildren<TMP_Text>(true))
                if(t.font!=font) throw new Exception(t.name+": font mismatch");
            foreach(var b in v.GetComponentsInChildren<Button>(true))
                if(b.onClick.GetPersistentEventCount()!=1) throw new Exception(b.name+": missing callback");
            bool fired=false;UnityAction handler=()=>fired=true;v.onClose.AddListener(handler);
            v.closeButton.onClick.SetPersistentListenerState(0,UnityEventCallState.EditorAndRuntime);
            v.closeButton.onClick.Invoke();v.onClose.RemoveListener(handler);
            v.closeButton.onClick.SetPersistentListenerState(0,UnityEventCallState.RuntimeOnly);
            if(!fired)throw new Exception(v.name+": close event did not propagate");
            if(v.progressBar)
            {
                v.SetProgress(2,"check");if(v.progressBar.value!=1)throw new Exception("Progress did not clamp");
                v.SetProgress(-1,"check");if(v.progressBar.value!=0)throw new Exception("Progress did not clamp");
                v.SetProgress(.73f,"남은 시간 : 1분 12초 (1.42 GB / 1.94 GB)");
            }
            if(v.requiredOption && (!v.requiredOption.isOn || v.requiredOption.interactable)) throw new Exception("Required installation option must be locked on");
            report.AppendLine("PASS "+v.name+": "+v.GetComponentsInChildren<TMP_Text>(true).Length+" original-font text objects; "+v.GetComponentsInChildren<Button>(true).Length+" connected buttons.");
        }
        static void MakeDemo(GameObject[] prefabs)
        {
            var canvasRt=Rect(null,"00_RetroMail_DemoCanvas",0,0,1920,1080);
            var canvas=canvasRt.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasRt.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            canvasRt.gameObject.AddComponent<GraphicRaycaster>();
            var bg=Img(canvasRt,"Desktop",0,0,1920,1080,null,new Color32(45,74,124,255));
            bg.rectTransform.anchorMin=Vector2.zero;bg.rectTransform.anchorMax=Vector2.one;bg.rectTransform.offsetMin=bg.rectTransform.offsetMax=Vector2.zero;
            var demo=canvasRt.gameObject.AddComponent<RetroMailDemo>();demo.windows=new RetroMailWindowView[6];
            var open=Btn(canvasRt,"OpenMailButton","MAIL 열기",820,490,280,64);demo.desktopStartButton=open.gameObject;
            Link(open,demo.OpenInbox);open.gameObject.SetActive(false);
            for(int i=0;i<6;i++)
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i],canvasRt);
                demo.windows[i]=go.GetComponent<RetroMailWindowView>();go.SetActive(i==0);
            }
            PrefabUtility.SaveAsPrefabAsset(canvasRt.gameObject,Root+"/Prefabs/00_RetroMail_DemoCanvas.prefab");
            // Separate, disposable preview scene: user's current scene remains open and unsaved.
            var scene=EditorSceneManager.NewPreviewScene();SceneManager.MoveGameObjectToScene(canvasRt.gameObject,scene);
            var es=new GameObject("EventSystem",typeof(EventSystem));SceneManager.MoveGameObjectToScene(es,scene);
            var inputModule=Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            es.AddComponent(inputModule ?? typeof(StandaloneInputModule));
            // Save a normal demo scene, not a preview-scene handle.
            var normal=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.MoveGameObjectToScene(canvasRt.gameObject,normal);SceneManager.MoveGameObjectToScene(es,normal);
            EditorSceneManager.SaveScene(normal,Root+"/RetroMail_Demo.unity");
            EditorSceneManager.CloseScene(normal,true);EditorSceneManager.ClosePreviewScene(scene);
        }
        static void Render(GameObject go,string output)
        {
            var size=((RectTransform)go.transform).sizeDelta;
            var w=Mathf.RoundToInt(size.x)+32;var h=Mathf.RoundToInt(size.y)+32;
            var scene=EditorSceneManager.NewPreviewScene();SceneManager.MoveGameObjectToScene(go,scene);
            var camGO=new GameObject("PreviewCamera",typeof(Camera));SceneManager.MoveGameObjectToScene(camGO,scene);
            var camera=camGO.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=h/2f;camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(45,74,124,255);camera.cullingMask=1<<5;
            camera.scene=scene;
            var canvasGO=new GameObject("PreviewCanvas",typeof(RectTransform),typeof(Canvas));canvasGO.layer=5;SceneManager.MoveGameObjectToScene(canvasGO,scene);
            var canvas=canvasGO.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            var cr=canvasGO.GetComponent<RectTransform>();cr.sizeDelta=new Vector2(w,h);cr.position=Vector3.zero;
            go.transform.SetParent(cr,false);((RectTransform)go.transform).anchoredPosition=Vector2.zero;
            var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;
            foreach(var text in go.GetComponentsInChildren<TMP_Text>(true))text.ForceMeshUpdate(true);
            Canvas.ForceUpdateCanvases();camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=rt;
            var png=new Texture2D(w,h,TextureFormat.RGB24,false);png.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);png.Apply();File.WriteAllBytes(output,png.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(png);
            go.transform.SetParent(null,false);SceneManager.MoveGameObjectToScene(go,constructionScene);
            EditorSceneManager.ClosePreviewScene(scene);
        }
        static void ValidateDemo(StringBuilder report)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/00_RetroMail_DemoCanvas.prefab");
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,constructionScene);
            try
            {
                var demo=copy.GetComponent<RetroMailDemo>();
                foreach(var b in copy.GetComponentsInChildren<Button>(true))
                    for(int i=0;i<b.onClick.GetPersistentEventCount();i++)b.onClick.SetPersistentListenerState(i,UnityEventCallState.EditorAndRuntime);
                demo.SendMessage("Awake");
                Action<RetroMailScreen> expect=screen=> {
                    if(demo.windows.Count(v=>v.gameObject.activeSelf)!=1 || !demo.windows[(int)screen].gameObject.activeSelf)
                        throw new Exception("Demo transition failed: "+screen);
                };
                expect(RetroMailScreen.Inbox);
                demo.windows[0].mailRowButton.onClick.Invoke();expect(RetroMailScreen.ReadMail);
                demo.windows[1].primaryButton.onClick.Invoke();expect(RetroMailScreen.DownloadConfirm);
                demo.windows[2].primaryButton.onClick.Invoke();expect(RetroMailScreen.DownloadProgress);
                demo.windows[3].cancelButton.onClick.Invoke();expect(RetroMailScreen.ReadMail);
                demo.windows[1].primaryButton.onClick.Invoke();demo.windows[2].primaryButton.onClick.Invoke();
                typeof(RetroMailDemo).GetField("progress",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(demo,1f);
                demo.SendMessage("Update");expect(RetroMailScreen.DownloadComplete);
                demo.windows[4].primaryButton.onClick.Invoke();expect(RetroMailScreen.Installer);
                demo.windows[5].pluginsOption.isOn=false;
                if(demo.windows[5].pluginsOption.isOn)throw new Exception("Optional toggle failed");
                demo.windows[5].cancelButton.onClick.Invoke();expect(RetroMailScreen.DownloadComplete);
                demo.windows[4].closeButton.onClick.Invoke();
                if(demo.windows.Any(v=>v.gameObject.activeSelf)||!demo.desktopStartButton.activeSelf)throw new Exception("Demo close failed");
                demo.OpenInbox();expect(RetroMailScreen.Inbox);
                demo.windows[0].minimizeButton.onClick.Invoke();
                if(!demo.desktopStartButton.activeSelf)throw new Exception("Demo minimize failed");
                report.AppendLine("PASS demo transitions: inbox/read/confirm/progress/cancel/complete/installer/back/close/reopen/minimize; optional toggle.");
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
        static void MakeContactSheet()
        {
            var sheet=new Texture2D(1640,1400,TextureFormat.RGB24,false);
            var pixels=Enumerable.Repeat((Color)new Color32(34,49,77,255),1640*1400).ToArray();sheet.SetPixels(pixels);
            for(int i=0;i<6;i++)
            {
                var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(Root+"/Preview/"+Names[i]+".png"));
                float scale=Mathf.Min(790f/tex.width,435f/tex.height);
                int w=Mathf.RoundToInt(tex.width*scale),h=Mathf.RoundToInt(tex.height*scale);
                int left=20+(i%2)*820+(790-w)/2,top=20+(i/2)*460+(435-h)/2;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)sheet.SetPixel(left+x,1400-top-h+y,tex.GetPixel(Mathf.Min(tex.width-1,(int)(x/scale)),Mathf.Min(tex.height-1,(int)(y/scale))));
                UnityEngine.Object.DestroyImmediate(tex);
            }
            sheet.Apply();File.WriteAllBytes(Root+"/Preview/RetroMail_AllScreens.png",sheet.EncodeToPNG());UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
}
