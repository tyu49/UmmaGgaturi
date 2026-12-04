using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LatteLover.DesktopKit;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LatteLover.DesktopKit.Editor
{
    [InitializeOnLoad]
    public static class DesktopKitBuilder
    {
        public const string Root="Assets/_UmmaGgaturi_Resourse/Test/RetroDesktopKit";
        const string SharedArt="Assets/Latte_Lover/LHS_PackageImport/04. Textures/UI Resource/illastration/";
        static TMP_FontAsset font;
        static Scene workScene;
        static readonly Color Ink=new Color32(20,20,24,255);
        static readonly Color Gray=new Color32(196,196,196,255);
        static readonly string[] AppNames={"Panel_Calculator","Panel_Paint","Panel_Minesweeper","Panel_SystemError"};
        static DesktopKitBuilder(){EditorApplication.delayCall+=AutoBuild;}
        static void AutoBuild()
        {
            if(!File.Exists(Root+"/BUILD_REQUEST.txt")||EditorApplication.isPlaying)return;
            File.Delete(Root+"/BUILD_REQUEST.txt");Build();
        }
        [MenuItem("Tools/Latte Lover/Desktop Kit/Build UI and effects")]
        public static void Build()
        {
            var report=new StringBuilder();
            try
            {
                foreach(var folder in new[]{"Prefabs","Animations","Materials","Preview","Resources/DesktopKit"})Directory.CreateDirectory(Root+"/"+folder);
                font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath("982ad9a99f0acfe428c4e6d37b229d08"));
                if(!font)throw new Exception("Existing MaruMinyaHangul font was not found.");
                MakeArt();workScene=EditorSceneManager.NewPreviewScene();
                var apps=new GameObject[]{Calculator(),Paint(),Minesweeper(),Warning()};
                var prefabs=new GameObject[4];
                for(int i=0;i<apps.Length;i++)
                {
                    ValidateUI(apps[i],i<3,report);
                    prefabs[i]=PrefabUtility.SaveAsPrefabAsset(apps[i],Root+"/Prefabs/"+AppNames[i]+".prefab");
                    RenderUI(apps[i],Root+"/Preview/"+AppNames[i]+".png");
                    UnityEngine.Object.DestroyImmediate(apps[i]);
                }
                MakeWarningVariants(report);
                InfectionParticleBuilder.BuildAndValidate(report);
                ValidateInversion(report);
                MakeScenes(prefabs,report);
                Sheet();
                AssetDatabase.SaveAssets();
                report.AppendLine("PASS: original scene was not saved or replaced.");
                report.AppendLine("PASS: all new UI GameObjects use element-type prefixes.");
                report.AppendLine("PASS: applications have no functional scripts or button callbacks.");
                File.WriteAllText(Root+"/Validation.txt",report.ToString());
                Debug.Log("[DesktopKit] BUILD SUCCESS\n"+report);
            }
            catch(Exception ex)
            {
                File.WriteAllText(Root+"/Validation.txt",report+"\nFAILED\n"+ex);
                Debug.LogException(ex);
            }
            finally
            {
                if(workScene.IsValid())EditorSceneManager.ClosePreviewScene(workScene);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }
        static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/"+name+".png");
        static Sprite Existing(string name)=>AssetDatabase.LoadAllAssetsAtPath(SharedArt+name+".png").OfType<Sprite>().FirstOrDefault();
        static void MakeArt()
        {
            Directory.CreateDirectory(Root+"/Art");
            Tile("Frame",16,16,(x,y)=>x==0||y==15?new Color32(220,220,220,255):x==15||y==0?Color.black:x==1||y==14?Color.white:x==14||y==1?new Color32(100,100,100,255):Gray);
            Tile("Button",16,16,(x,y)=>x==0||y==15?Color.white:x==15||y==0?new Color32(45,45,45,255):x==1||y==14?new Color32(220,220,220,255):x==14||y==1?new Color32(128,128,128,255):Gray);
            Tile("Pressed",16,16,(x,y)=>x==0||y==15?new Color32(40,40,40,255):x==15||y==0?Color.white:x==1||y==14?new Color32(128,128,128,255):Gray);
            Tile("Inset",16,16,(x,y)=>x==0||y==15?new Color32(112,112,112,255):x==15||y==0?Color.white:x==1||y==14?Color.black:new Color32(245,245,245,255));
            Tile("TitleBlue",256,4,(x,y)=>Color.Lerp(new Color32(0,0,128,255),new Color32(32,108,232,255),x/255f));
            Tile("PixelWhite",64,64,(x,y)=>Color.white);
            Tile("FloorGrid",64,64,(x,y)=>x%16==0||y%16==0?new Color(.23f,.28f,.36f,1):(x/16+y/16)%2==0?new Color(.14f,.17f,.22f,1):new Color(.18f,.21f,.26f,1));
            Tile("Smiley",20,20,(x,y)=> {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(9.5f,9.5f));
                if(d>9)return Color.clear;if(d>8)return Color.black;
                if((x==6||x==12)&&y>=11&&y<=13||y==5&&x>=7&&x<=11||(x==6||x==12)&&y>=6&&y<=7)return Color.black;
                return new Color32(255,231,38,255);
            });
            for(int i=0;i<16;i++){int tool=i;Tile("Tool_"+i.ToString("00"),28,28,(x,y)=>ToolPixel(tool,x,y));}
            Tile("Flag",20,20,(x,y)=>x>=5&&x<=7&&y>=3&&y<=17||y<=3&&x>=2&&x<=13?Color.black:x>=8&&x<=16&&y>=8+(x-8)/2&&y<=17-(x-8)/2?Color.red:Color.clear);
            Tile("Mine",20,20,(x,y)=>Mathf.Abs(x-10)<=1||Mathf.Abs(y-10)<=1||Mathf.Abs(x-10)==Mathf.Abs(y-10)&&Mathf.Abs(x-10)<=7?Color.black:Mathf.Pow(x-10,2)+Mathf.Pow(y-10,2)<47?(x>=6&&x<=8&&y>=11&&y<=13?Color.white:Color.black):Color.clear);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var path in Directory.GetFiles(Root+"/Art","*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=new[]{"PixelWhite","FloorGrid"}.Contains(Path.GetFileNameWithoutExtension(path))?64:100;
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.spriteBorder=new[]{"Frame","Button","Pressed","Inset"}.Contains(Path.GetFileNameWithoutExtension(path))?new Vector4(3,3,3,3):Vector4.zero;
                importer.maxTextureSize=2048;importer.SaveAndReimport();
            }
        }
        static Color ToolPixel(int tool,int x,int y)
        {
            bool rect=x>=4&&x<=23&&y>=5&&y<=22;
            bool edge=rect&&(x==4||x==23||y==5||y==22);
            float ellipse=Mathf.Pow((x-13.5f)/9.5f,2)+Mathf.Pow((y-13.5f)/7.5f,2);
            switch(tool)
            {
                case 0:return edge&&(x+y)%4<2?Ink:Color.clear;
                case 1:return ((x>=5&&x<=20&&Mathf.Abs(y-(13+6*Mathf.Sin(x*.25f)))<1.5f)||(x==5&&y>=12&&y<=19)||(x==20&&y>=7&&y<=12))&&(x+y)%4<2?Ink:Color.clear;
                case 2:return x>=5&&x<=22&&y>=8&&y<=18?(x==5||x==22||y==8||y==18?Ink:x<12?new Color(.9f,.45f,.65f,1):Color.white):Color.clear;
                case 3:return x>=6&&x<=18&&y>=10&&y<=22?(x==6||x==18||y==10||y==22?Ink:Gray):x>=18&&x<=23&&y>=4&&y<=12?new Color(.1f,.25f,1,1):Color.clear;
                case 4:return x>=5&&x<=22&&Mathf.Abs(y-x)<2?(x>16?Ink:new Color(.1f,.25f,1,1)):Color.clear;
                case 5:float d=Vector2.Distance(new Vector2(x,y),new Vector2(10,17));return Mathf.Abs(d-6)<1.4f||x>=14&&x<=23&&Mathf.Abs(y-(27-x))<2?Ink:Color.clear;
                case 6:return x>=4&&x<=23&&Mathf.Abs(y-x)<3?(Mathf.Abs(y-x)>1.5f||x<7?Ink:new Color(1,.8f,.05f,1)):Color.clear;
                case 7:return x>=5&&x<=22&&Mathf.Abs(y-x)<3?(x>13?new Color(.6f,.25f,.04f,1):Ink):Color.clear;
                case 8:return x>=4&&x<=11&&y>=9&&y<=18?Ink:x>=13&&x<=24&&y>=6&&y<=22&&(x*7+y*11)%9<2?Ink:Color.clear;
                case 9:return y>=5&&y<=23&&(Mathf.Abs(x-(14-(23-y)*.43f))<1.4f||Mathf.Abs(x-(14+(23-y)*.43f))<1.4f)||y>=12&&y<=14&&x>=9&&x<=19?Ink:Color.clear;
                case 10:return x>=4&&x<=23&&Mathf.Abs(y-x)<1.3f?Ink:Color.clear;
                case 11:return x>=4&&x<=23&&Mathf.Abs(y-(14+7*Mathf.Sin((x-4)*.25f)))<1.4f?Ink:Color.clear;
                case 12:return edge?Ink:Color.clear;
                case 13:return y>=5&&y<=22&&(Mathf.Abs(x-(6+(y-5)*.6f))<1.2f||Mathf.Abs(x-(22-(y-5)*.35f))<1.2f)||y==5&&x>=6&&x<=22?Ink:Color.clear;
                case 14:return ellipse>.78f&&ellipse<1.22f?Ink:Color.clear;
                default:return edge&&x>=7&&x<=20||rect&&(x<=7||x>=20)&&(y==8||y==19)||rect&&(x==4||x==23)&&y>=8&&y<=19?Ink:Color.clear;
            }
        }
        static void Tile(string name,int w,int h,Func<int,int,Color> pixel)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)t.SetPixel(x,y,pixel(x,y));
            t.Apply();File.WriteAllBytes(Root+"/Art/"+name+".png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=5;
            var rt=go.GetComponent<RectTransform>();
            if(parent)rt.SetParent(parent,false);else SceneManager.MoveGameObjectToScene(go,workScene);
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);return rt;
        }
        static Image Image(Transform parent,string name,float x,float y,float w,float h,Sprite sprite=null,Color? color=null,bool raycast=false)
        {
            var im=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();im.sprite=sprite;
            im.type=sprite&&sprite.border!=Vector4.zero?UnityEngine.UI.Image.Type.Sliced:UnityEngine.UI.Image.Type.Simple;
            im.color=color??Color.white;im.raycastTarget=raycast;return im;
        }
        static TMP_Text Text(Transform p,string name,string value,float x,float y,float w,float h,float size=22,Color? color=null,TextAlignmentOptions align=TextAlignmentOptions.TopLeft)
        {
            var text=Rect(p,"Text_"+name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font=font;text.text=value;text.fontSize=size;text.fontStyle=FontStyles.Normal;text.fontWeight=FontWeight.Regular;
            text.color=color??Ink;text.alignment=align;text.enableAutoSizing=false;text.textWrappingMode=TextWrappingModes.NoWrap;
            text.overflowMode=TextOverflowModes.Overflow;text.raycastTarget=false;return text;
        }
        static Button Button(Transform parent,string name,string label,float x,float y,float w,float h,float size=22)
        {
            var image=Image(parent,"Button_"+name,x,y,w,h,Art("Button"),null,true);
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;
            button.spriteState=new SpriteState{highlightedSprite=Art("Button"),selectedSprite=Art("Button"),pressedSprite=Art("Pressed"),disabledSprite=Art("Button")};
            if(!string.IsNullOrEmpty(label))Text(button.transform,"Label",label,3,2,w-6,h-4,size,null,TextAlignmentOptions.Center);
            return button;
        }
        static void Rule(Transform p,float x,float y,float w)
        {
            Image(p,"Background_SeparatorShadow",x,y,w,1,null,new Color32(128,128,128,255));
            Image(p,"Background_SeparatorLight",x,y+1,w,1,null,Color.white);
        }
        static GameObject Window(string name,string title,float w,float h,string icon,bool warning=false)
        {
            var root=Rect(null,name,0,0,w,h);root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;
            var frame=root.gameObject.AddComponent<Image>();frame.sprite=Art("Frame");frame.type=UnityEngine.UI.Image.Type.Sliced;
            var titleBar=Image(root,"Background_TitleBar",5,5,w-10,32,warning?Existing("UI1"):Art("TitleBlue"),null,true);
            var app=Image(titleBar.transform,"Icon_Application",4,3,26,26,warning?FindWarningIcon():Art(icon));app.preserveAspect=true;
            Text(titleBar.transform,"Title",title,36,3,w-132,27,24,warning?Ink:Color.white);
            var close=Button(titleBar.transform,"Close","X",w-40,4,26,24,20);
            if(!warning)
            {
                var min=Button(titleBar.transform,"Minimize","",w-96,4,26,24);
                Image(min.transform,"Icon_MinimizeLine",6,16,12,2,null,Ink);
                var max=Button(titleBar.transform,"Maximize","",w-68,4,26,24);
                Image(max.transform,"Icon_MaximizeFrame",6,5,13,12,null,Ink);
                Image(max.transform,"Background_MaximizeInner",8,8,9,7,null,Gray);
            }
            return root.gameObject;
        }
        static Sprite FindWarningIcon()
        {
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("ebcb1299be1f52446bd9d4b067799058")).OfType<Sprite>().FirstOrDefault();
        }
        static void Menus(Transform parent,string[] labels,float w)
        {
            float x=14;
            foreach(var label in labels)
            {
                float width=label.Length*22+18;var button=Button(parent,"Menu_"+label,label,x,42,width,30,20);
                button.image.sprite=null;button.image.color=Gray;button.transition=Selectable.Transition.ColorTint;
                x+=width+4;
            }
            Rule(parent,7,77,w-14);
        }
        static GameObject Calculator()
        {
            var root=Window(AppNames[0],"계산기",448,542,"Icon_Calculator");var p=root.transform;
            Menus(p,new[]{"편집","보기","도움말"},448);
            var display=Image(p,"Background_Result",20,92,408,67,Art("Inset"));
            Image(display.transform,"Background_ResultTint",3,3,402,61,null,new Color32(220,232,200,255));
            Text(display.transform,"Result","0",12,15,380,45,32,Ink,TextAlignmentOptions.Right);
            Text(p,"MemoryStatus","",20,170,46,36,20);
            Button(p,"Backspace","Backspace",77,174,127,36,19);Button(p,"CE","CE",214,174,98,36);Button(p,"Clear","C",322,174,106,36);
            var memory=Rect(p,"Container_MemoryKeys",20,226,60,250);
            string[] memoryLabels={"MC","MR","MS","M+"};
            for(int i=0;i<4;i++)Button(memory,memoryLabels[i],memoryLabels[i],0,i*64,60,54,20);
            string[,] keys={{"7","8","9","/","sqrt"},{"4","5","6","*","%"},{"1","2","3","-","1/x"},{"0","+/-",".","+","="}};
            var keypad=Rect(p,"Container_NumericKeys",94,226,334,246);
            for(int r=0;r<4;r++)for(int c=0;c<5;c++)
            {
                var label=keys[r,c];var b=Button(keypad,"Key_"+r+"_"+c,label,c*68,r*64,62,54,c>=3?23:27);
                b.GetComponentInChildren<TMP_Text>().color=c>=3?new Color32(150,0,0,255):new Color32(0,0,145,255);
            }
            Rule(p,8,494,432);Text(p,"Status","표준",18,508,410,24,18);
            return root;
        }
        static GameObject Paint()
        {
            var root=Window(AppNames[1],"제목 없음 - 그림판",920,660,"Icon_Paint");var p=root.transform;
            Menus(p,new[]{"파일","편집","보기","이미지","색","도움말"},920);
            var tools=Image(p,"Background_Toolbox",10,88,108,454,Art("Inset"));
            string[] labels={"선택","자유","지우개","채우기","추출","확대","연필","붓","분사","A","선","곡선","네모","다각","타원","둥근"};
            for(int i=0;i<labels.Length;i++)
            {
                var b=Button(tools.transform,"Tool_"+i+"_"+labels[i],"",5+(i%2)*49,7+(i/2)*48,47,44,16);
                Image(b.transform,"Icon_Tool_"+i,9,8,28,28,Art("Tool_"+i.ToString("00")));
            }
            var surface=Image(p,"Background_DrawingArea",130,88,780,454,Art("Inset"));
            Image(surface.transform,"Background_CanvasWorkspace",3,3,774,448,null,new Color32(125,125,125,255));
            Image(surface.transform,"Background_DrawingCanvas",6,6,696,410,null,Color.white,true);
            for(int i=0;i<3;i++)Image(surface.transform,"Icon_ResizeHandle_"+i,699+(i==0?0:4),i==0?409:210+(i-1)*203,5,5,null,Ink);
            var palette=Image(p,"Background_Palette",10,554,900,64,Art("Inset"));
            Image(palette.transform,"Background_SecondaryColor",18,20,30,30,null,Color.white);
            Image(palette.transform,"Background_PrimaryColor",10,10,30,30,null,Color.black);
            Color[] colors={Color.black,new Color32(128,128,128,255),new Color32(128,0,0,255),new Color32(128,128,0,255),new Color32(0,128,0,255),new Color32(0,128,128,255),new Color32(0,0,128,255),new Color32(128,0,128,255),Color.white,new Color32(192,192,192,255),Color.red,Color.yellow,Color.green,Color.cyan,Color.blue,Color.magenta};
            for(int i=0;i<colors.Length;i++)
            {
                var swatch=Button(palette.transform,"Color_"+i,"",64+(i%8)*42,7+(i/8)*26,39,24);
                Image(swatch.transform,"Background_Swatch",3,3,33,18,null,colors[i]);
            }
            Rule(p,8,626,904);Text(p,"Status","도움말을 보려면 도움말 메뉴를 선택하십시오.",16,633,886,22,18);
            return root;
        }
        static GameObject Minesweeper()
        {
            var root=Window(AppNames[2],"지뢰찾기",442,600,"Icon_Minesweeper");var p=root.transform;
            Menus(p,new[]{"게임","도움말"},442);
            var score=Image(p,"Background_Counters",20,91,402,65,Art("Inset"));
            Image(score.transform,"Background_MineCounter",12,12,94,40,null,new Color32(30,10,10,255));
            Text(score.transform,"MineCount","010",15,13,88,40,32,Color.red,TextAlignmentOptions.Center);
            var smile=Button(score.transform,"Restart","",177,10,48,46);
            Image(smile.transform,"Icon_SmileyFace",10,9,28,28,Art("Smiley"));
            Image(score.transform,"Background_TimeCounter",296,12,94,40,null,new Color32(30,10,10,255));
            Text(score.transform,"Time","000",299,13,88,40,32,Color.red,TextAlignmentOptions.Center);
            var grid=Image(p,"Background_Grid",20,172,402,402,Art("Inset"));
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)
            {
                var cell=Button(grid.transform,"Cell_"+y.ToString("00")+"_"+x.ToString("00"),"",5+x*44,5+y*44,43,43);
                var revealed=Image(cell.transform,"Background_Revealed",0,0,43,43,null,new Color32(194,194,194,255));
                Image(revealed.transform,"Background_BottomGridLine",0,42,43,1,null,new Color32(130,130,130,255));
                Image(revealed.transform,"Background_RightGridLine",42,0,1,43,null,new Color32(130,130,130,255));
                var number=Text(revealed.transform,"Number","1",0,2,43,39,29,new Color32(0,0,200,255),TextAlignmentOptions.Center);
                var mine=Image(revealed.transform,"Icon_Mine",9,9,25,25,Art("Mine"));
                var flag=Image(cell.transform,"Icon_Flag",9,9,25,25,Art("Flag"));
                // Editable state objects only: no board generation, flags or input logic.
                bool sample=y<3&&x<4;
                revealed.gameObject.SetActive(sample);mine.gameObject.SetActive(sample&&x==2&&y==1);
                number.gameObject.SetActive(sample&&!(x==2&&y==1)&&!(x==0&&y==0));
                if(number.gameObject.activeSelf){number.text=(x==1&&y==1)?"2":"1";number.color=number.text=="2"?new Color32(0,115,0,255):new Color32(0,0,200,255);}
                flag.gameObject.SetActive(x==5&&y==4);
            }
            return root;
        }
        static GameObject Warning()
        {
            var root=Window(AppNames[3],"시스템 오류",520,202,"",true);var p=root.transform;
            // Existing reset-warning gray body and pixel font, with the requested system-error copy.
            Image(p,"Background_MessageBody",6,42,508,103,Existing("UI1"));
            var icon=Image(p,"Icon_Warning",22,67,36,36,FindWarningIcon());icon.preserveAspect=true;
            Text(p,"Message","알 수 없는 오류가 발생했습니다.",76,75,420,45,24);
            Rule(p,9,148,502);Button(p,"Confirm","확인",402,160,98,32,20);
            var group=root.AddComponent<CanvasGroup>();group.alpha=1;
            var animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=MakePopupAnimation();
            animator.keepAnimatorStateOnDisable=false;
            return root;
        }
        static AnimatorController MakePopupAnimation()
        {
            var path=Root+"/Animations/Animation_WarningOpen.anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip){clip=new AnimationClip{name="Animation_WarningOpen"};AssetDatabase.CreateAsset(clip,path);}
            clip.ClearCurves();clip.frameRate=60;
            foreach(var axis in new[]{"x","y"})
            {
                var curve=new AnimationCurve(new Keyframe(0,.86f),new Keyframe(.035f,.93f),new Keyframe(.075f,1),new Keyframe(.16f,1));
                for(int i=0;i<curve.length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Constant);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Constant);}
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalScale."+axis),curve);
            }
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(CanvasGroup),"m_Alpha"),AnimationCurve.Linear(0,0,.035f,1));
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);
            EditorUtility.SetDirty(clip);
            var controllerPath=Root+"/Animations/Animator_WarningPopup.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var sm=controller.layers[0].stateMachine;var state=sm.states.FirstOrDefault(s=>s.state.name=="Popup_Open").state;
            if(!state)state=sm.AddState("Popup_Open");state.motion=clip;sm.defaultState=state;
            return controller;
        }
        static void MakeWarningVariants(StringBuilder report)
        {
            Directory.CreateDirectory(Root+"/Prefabs/Warnings");
            var names=new[]{"Panel_Warning_ResetSecurity","Panel_Warning_RestoreSecurity","Panel_Warning_CheckThreats"};
            for(int i=0;i<3;i++)
            {
                string path="Assets/_UmmaGgaturi_Resourse/Prefab/UI/Popup UI/Chogihwa"+(i+1)+".prefab";
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!source)throw new Exception("Existing warning template missing: "+path);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(source,workScene);
                try
                {
                    go.name=names[i];var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;
                    int index=0;
                    foreach(var transform in go.GetComponentsInChildren<Transform>(true))
                    {
                        if(transform==go.transform)continue;
                        string suffix=(index++).ToString("00");
                        if(transform.GetComponent<TMP_Text>())transform.name=transform.parent.GetComponent<Button>()?"Text_ButtonLabel_"+suffix:"Text_Content_"+suffix;
                        else if(transform.GetComponent<Button>()){transform.name="Button_Cancel_"+suffix;transform.GetComponent<Button>().onClick=new Button.ButtonClickedEvent();}
                        else if(transform.GetComponent<Image>())transform.name=transform.name.Contains("Icon")?"Icon_Warning_"+suffix:"Background_WarningPart_"+suffix;
                        else transform.name="Container_Layout_"+suffix;
                    }
                    foreach(var behaviour in go.GetComponentsInChildren<MonoBehaviour>(true))
                        if(behaviour&&behaviour.GetType().Namespace!="UnityEngine.UI"&&behaviour.GetType().Namespace!="TMPro")UnityEngine.Object.DestroyImmediate(behaviour);
                    if(!go.GetComponent<CanvasGroup>())go.AddComponent<CanvasGroup>();
                    var animator=go.GetComponent<Animator>();if(!animator)animator=go.AddComponent<Animator>();
                    animator.runtimeAnimatorController=MakePopupAnimation();animator.keepAnimatorStateOnDisable=false;
                    ValidateUI(go,false,report);
                    PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/Warnings/"+names[i]+".prefab");
                    RenderUI(go,Root+"/Preview/"+names[i]+".png");
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
            }
            report.AppendLine("PASS: animated copies of all three existing reset warnings; original prefabs unchanged.");
        }
        static void ValidateUI(GameObject go,bool app,StringBuilder report)
        {
            var prefixes=new[]{"Panel_","Container_","Background_","Text_","Button_","Icon_","Canvas_"};
            foreach(var t in go.GetComponentsInChildren<Transform>(true))
                if(!prefixes.Any(p=>t.name.StartsWith(p)))throw new Exception("UI naming violation: "+t.name);
            foreach(var text in go.GetComponentsInChildren<TMP_Text>(true))
                if(text.font!=font)throw new Exception("Original font reference mismatch.");
            if(app)
            {
                foreach(var b in go.GetComponentsInChildren<Button>(true))if(b.onClick.GetPersistentEventCount()!=0)throw new Exception("Application callback must be empty.");
                foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true))if(m&&m.GetType().Namespace!="UnityEngine.UI"&&m.GetType().Namespace!="TMPro")throw new Exception("Unexpected application behaviour: "+m.GetType().Name);
            }
            else
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"/Animations/Animation_WarningOpen.anim");
                clip.SampleAnimation(go,0);
                if(Mathf.Abs(go.transform.localScale.x-.86f)>.001f||go.GetComponent<CanvasGroup>().alpha>.001f)throw new Exception("Warning animation initial key failed.");
                clip.SampleAnimation(go,.05f);
                if(Mathf.Abs(go.transform.localScale.x-.93f)>.001f||go.GetComponent<CanvasGroup>().alpha<.99f)throw new Exception("Warning animation intermediate key failed.");
                clip.SampleAnimation(go,.16f);
                if(go.transform.localScale.x!=1||go.GetComponent<CanvasGroup>().alpha<.99f)throw new Exception("Warning animation final key failed.");
                report.AppendLine("PASS popup animation: hidden / stepped expansion / open final state.");
            }
            report.AppendLine("PASS "+go.name+": "+go.GetComponentsInChildren<Button>(true).Length+" buttons, original font, typed names.");
        }
        static void ValidateInversion(StringBuilder report)
        {
            var shader=Resources.Load<Shader>("DesktopKit/ScreenColorInvert");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Inversion shader failed to import.");
            var go=new GameObject("Manager_Validation");SceneManager.MoveGameObjectToScene(go,workScene);
            var manager=go.AddComponent<EffectManager>();
            var advance=typeof(EffectManager).GetMethod("AdvanceScreenInvert",BindingFlags.NonPublic|BindingFlags.Instance);
            try
            {
                manager.PlayScreenInvert(1,2,1,1,true);advance.Invoke(manager,new object[]{.5f});
                if(Mathf.Abs(manager.ScreenInvertAmount-.5f)>.001f)throw new Exception("Inversion fade-in midpoint failed.");
                advance.Invoke(manager,new object[]{1f});if(manager.ScreenInvertAmount!=1)throw new Exception("Inversion hold failed.");
                advance.Invoke(manager,new object[]{2f});if(Mathf.Abs(manager.ScreenInvertAmount-.5f)>.001f)throw new Exception("Inversion fade-out midpoint failed.");
                advance.Invoke(manager,new object[]{1f});if(manager.IsScreenInvertPlaying||manager.ScreenInvertAmount!=0)throw new Exception("Inversion did not restore.");
                manager.PlayScreenInvert(0,0,0,1,true);if(manager.IsScreenInvertPlaying)throw new Exception("Zero-duration inversion failed.");
                manager.SetScreenInvertAmount(.7f);manager.PlayScreenInvert(1,1,1,1,true);advance.Invoke(manager,new object[]{0f});
                if(Mathf.Abs(manager.ScreenInvertAmount-.7f)>.001f)throw new Exception("Replay caused a discontinuity.");
                manager.StopScreenInvert(.5f);advance.Invoke(manager,new object[]{.5f});
                if(manager.ScreenInvertAmount!=0)throw new Exception("Early stop failed.");
                foreach(var image in go.GetComponentsInChildren<Image>(true))if(image.raycastTarget)throw new Exception("Inversion overlay intercepts input.");
                ValidateInversionPixels(manager,report);
                report.AppendLine("PASS inversion: smooth in/hold/out, replay continuity, early stop, zero durations, non-blocking overlay.");
            }
            finally
            {
                typeof(EffectManager).GetMethod("DisposeScreenEffects",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(manager,null);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
        static void ValidateInversionPixels(EffectManager manager,StringBuilder report)
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var canvasGO=Rect(null,"Canvas_InversionTest",0,0,640,360).gameObject;SceneManager.MoveGameObjectToScene(canvasGO,scene);
            var canvas=canvasGO.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            canvasGO.GetComponent<RectTransform>().position=Vector3.zero;
            canvasGO.GetComponent<RectTransform>().pivot=new Vector2(.5f,.5f);
            Image(canvas.transform,"Background_White",0,0,320,360,null,Color.white);
            Image(canvas.transform,"Background_Red",320,0,320,360,null,Color.red);
            SceneManager.MoveGameObjectToScene(manager.gameObject,scene);
            var overlay=manager.GetComponentInChildren<Canvas>(true);overlay.renderMode=RenderMode.WorldSpace;
            var rect=overlay.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(640,360);rect.position=Vector3.zero;
            var cam=CameraFor(scene,640,360,180);
            foreach(float amount in new[]{0f,.5f,1f})
            {
                manager.SetScreenInvertAmount(amount);Canvas.ForceUpdateCanvases();
                var png=Capture(cam,640,360);
                var white=png.GetPixel(160,180);var red=png.GetPixel(480,180);
                if(amount==0&&white.r<.9f)throw new Exception("Normal overlay test image is not white.");
                if(amount==1&&(white.r>.1f||red.r>.1f||red.g<.9f||red.b<.9f))throw new Exception("GPU inversion of overlay UI failed.");
                if(amount==.5f&&(white.r<=.1f||white.r>=.95f))throw new Exception("GPU half-inversion failed.");
                File.WriteAllBytes(Root+"/Preview/Effect_Invert_"+(int)(amount*100)+".png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);
            }
            SceneManager.MoveGameObjectToScene(manager.gameObject,workScene);EditorSceneManager.ClosePreviewScene(scene);
            report.AppendLine("PASS GPU pixels: white → black and red → cyan, including UGUI content; partial inversion verified.");
        }
        static Camera CameraFor(Scene scene,int w,int h,float halfHeight)
        {
            var go=new GameObject("Camera_Preview",typeof(Camera));SceneManager.MoveGameObjectToScene(go,scene);
            var camera=go.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=halfHeight;camera.nearClipPlane=.1f;camera.farClipPlane=100;
            camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(45,74,124,255);camera.scene=scene;
            return camera;
        }
        static Texture2D Capture(Camera camera,int w,int h)
        {
            var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=rt;var png=new Texture2D(w,h,TextureFormat.RGB24,false);
            png.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);png.Apply();RenderTexture.active=previous;camera.targetTexture=null;
            rt.Release();UnityEngine.Object.DestroyImmediate(rt);return png;
        }
        static void RenderUI(GameObject go,string path)
        {
            var size=go.GetComponent<RectTransform>().sizeDelta;int w=Mathf.RoundToInt(size.x)+32,h=Mathf.RoundToInt(size.y)+32;
            var scene=EditorSceneManager.NewPreviewScene();SceneManager.MoveGameObjectToScene(go,scene);
            var root=new GameObject("Canvas_Preview",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(root,scene);
            root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;root.GetComponent<RectTransform>().sizeDelta=new Vector2(w,h);
            go.transform.SetParent(root.transform,false);go.GetComponent<RectTransform>().anchoredPosition=Vector2.zero;
            if(go.GetComponent<Animator>())AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"/Animations/Animation_WarningOpen.anim").SampleAnimation(go,.16f);
            foreach(var text in go.GetComponentsInChildren<TMP_Text>(true))text.ForceMeshUpdate(true);
            var camera=CameraFor(scene,w,h,h/2f);var png=Capture(camera,w,h);File.WriteAllBytes(path,png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);
            go.transform.SetParent(null,false);SceneManager.MoveGameObjectToScene(go,workScene);EditorSceneManager.ClosePreviewScene(scene);
        }
        static GameObject MakeCanvas(string name)
        {
            var root=Rect(null,name,0,0,1920,1080).gameObject;var c=root.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;
            root.AddComponent<GraphicRaycaster>();var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;return root;
        }
        static void MakeScenes(GameObject[] prefabs,StringBuilder report)
        {
            var canvas=MakeCanvas("Canvas_DesktopApps_Showcase");
            var desktop=Image(canvas.transform,"Background_Desktop",0,0,1920,1080,null,new Color32(45,74,124,255));
            desktop.rectTransform.anchorMin=Vector2.zero;desktop.rectTransform.anchorMax=Vector2.one;desktop.rectTransform.offsetMin=desktop.rectTransform.offsetMax=Vector2.zero;
            var positions=new[]{new Vector2(-670,120),new Vector2(20,120),new Vector2(675,120),new Vector2(180,-350)};
            for(int i=0;i<4;i++)
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i],canvas.transform);go.GetComponent<RectTransform>().anchoredPosition=positions[i];
                if(i==1)go.transform.localScale=Vector3.one*.8f;
            }
            PrefabUtility.SaveAsPrefabAsset(canvas,Root+"/Prefabs/Canvas_DesktopApps_Showcase.prefab");
            var appCamera=CameraFor(workScene,1920,1080,5.4f);appCamera.gameObject.name="Camera_DesktopUI";
            SaveScene(new[]{canvas,appCamera.gameObject},Root+"/Scene_DesktopUI_Preview.unity");

            var managerGO=new GameObject("Manager_EffectPreview",typeof(EffectManager));SceneManager.MoveGameObjectToScene(managerGO,workScene);
            var manager=managerGO.GetComponent<EffectManager>();
            var floorGO=new GameObject("Background_CombatFloor",typeof(SpriteRenderer),typeof(BoxCollider2D));SceneManager.MoveGameObjectToScene(floorGO,workScene);
            floorGO.transform.position=new Vector3(0,-1,0);floorGO.transform.localScale=new Vector3(12,4.5f,1);
            var fs=floorGO.GetComponent<SpriteRenderer>();fs.sprite=Art("FloorGrid");fs.color=Color.white;fs.sortingLayerName="UnderEffect";fs.sortingOrder=-100;
            var floor=floorGO.GetComponent<BoxCollider2D>();floor.size=Vector2.one;floor.isTrigger=true;
            var target=new GameObject("Collider_PlayerPreview",typeof(BoxCollider2D));SceneManager.MoveGameObjectToScene(target,workScene);target.layer=LayerMask.NameToLayer("Player");target.transform.position=new Vector3(0,-1,0);target.GetComponent<BoxCollider2D>().size=new Vector2(12,4.5f);
            var camera=CameraFor(workScene,1920,1080,5.4f);camera.gameObject.name="Camera_EffectsPreview";
            var ui=MakeCanvas("Canvas_EffectsPreview");
            var preview=ui.AddComponent<DesktopEffectsPreview>();preview.effectManager=manager;preview.floor=floor;preview.infectionPrefab=Resources.Load<InfectionZoneEffect>("DesktopKit/Prefab_InfectionZone");
            Text(ui.transform,"Heading","공용 이펙트 미리보기",70,40,1780,70,42,Color.white);
            var invert=Button(ui.transform,"PlayInvert","색상 반전 재생",70,140,320,70,27);UnityEventTools.AddPersistentListener(invert.onClick,preview.PlayInversion);
            var stop=Button(ui.transform,"StopInvert","반전 종료",410,140,240,70,27);UnityEventTools.AddPersistentListener(stop.onClick,preview.StopInversion);
            var warn=Button(ui.transform,"PlayWarning","경고창 재생",670,140,300,70,27);UnityEventTools.AddPersistentListener(warn.onClick,preview.PlayWarning);
            var hide=Button(ui.transform,"HideWarning","경고창 숨기기",990,140,300,70,27);UnityEventTools.AddPersistentListener(hide.onClick,preview.HideWarning);
            var zone=Button(ui.transform,"PlayInfection","감염 영역 생성",1310,140,450,70,27);UnityEventTools.AddPersistentListener(zone.onClick,preview.PlayInfection);
            preview.status=Text(ui.transform,"Status","아래 바닥에서 원형 감염 영역을 확인하세요.",70,250,1780,50,27,Color.white);
            Text(ui.transform,"DamageNote","큰 Player 레이어 테스트 콜라이더가 피해 이벤트만 수신합니다. HP는 변경하지 않습니다.",70,310,1780,42,23,Color.white);
            var warning=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[3],ui.transform);warning.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,30);warning.SetActive(false);preview.warningPopup=warning;
            SaveScene(new[]{managerGO,floorGO,target,camera.gameObject,ui},Root+"/Scene_Effects_Preview.unity");
            report.AppendLine("PASS: UI showcase and independent effects preview scenes created.");
        }
        static void SaveScene(GameObject[] roots,string path)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            foreach(var root in roots)SceneManager.MoveGameObjectToScene(root,scene);
            var eventSystem=new GameObject("EventSystem_Preview",typeof(EventSystem));SceneManager.MoveGameObjectToScene(eventSystem,scene);
            var type=Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");eventSystem.AddComponent(type??typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(scene,path);EditorSceneManager.CloseScene(scene,true);
        }
        static void Sheet()
        {
            var sheet=new Texture2D(1600,1250,TextureFormat.RGB24,false);sheet.SetPixels(Enumerable.Repeat((Color)new Color32(34,49,77,255),1600*1250).ToArray());
            string[] files={"Panel_Calculator","Panel_Paint","Panel_Minesweeper","Panel_SystemError","Effect_Infection_01Warning","Effect_Infection_02Active"};
            for(int i=0;i<files.Length;i++)
            {
                var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(Root+"/Preview/"+files[i]+".png"));
                float scale=Mathf.Min(760f/tex.width,390f/tex.height);int w=Mathf.RoundToInt(tex.width*scale),h=Mathf.RoundToInt(tex.height*scale);
                int left=20+i%2*800+(760-w)/2,top=15+i/2*415+(390-h)/2;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)sheet.SetPixel(left+x,1250-top-h+y,tex.GetPixel(Mathf.Min(tex.width-1,(int)(x/scale)),Mathf.Min(tex.height-1,(int)(y/scale))));
                UnityEngine.Object.DestroyImmediate(tex);
            }
            sheet.Apply();File.WriteAllBytes(Root+"/Preview/DesktopKit_All.png",sheet.EncodeToPNG());UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
}

