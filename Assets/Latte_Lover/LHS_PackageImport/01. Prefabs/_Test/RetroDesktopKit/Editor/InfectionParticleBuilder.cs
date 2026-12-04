using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LatteLover.DesktopKit;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LatteLover.DesktopKit.Editor
{
    [InitializeOnLoad]
    public static class InfectionParticleBuilder
    {
        const string Root=DesktopKitBuilder.Root;
        const string Canonical=Root+"/Prefabs/Prefab_InfectionZone_Particles.prefab";
        static Scene scene;
        static InfectionParticleBuilder(){EditorApplication.delayCall+=AutoBuild;}
        static void AutoBuild()
        {
            if(!File.Exists(Root+"/PARTICLE_BUILD_REQUEST.txt")||EditorApplication.isPlaying)return;
            File.Delete(Root+"/PARTICLE_BUILD_REQUEST.txt");var report=new StringBuilder();
            try{BuildAndValidate(report);File.WriteAllText(Root+"/ParticleValidation.txt",report.ToString());Debug.Log("[InfectionParticles] BUILD SUCCESS\n"+report);}
            catch(Exception ex){File.WriteAllText(Root+"/ParticleValidation.txt",report+"\nFAILED\n"+ex);Debug.LogException(ex);}
            finally{AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);}
        }
        [MenuItem("Tools/Latte Lover/Desktop Kit/Rebuild particle infection effect")]
        public static void Rebuild(){var r=new StringBuilder();BuildAndValidate(r);File.WriteAllText(Root+"/ParticleValidation.txt",r.ToString());Debug.Log(r.ToString());}
        public static void BuildAndValidate(StringBuilder report)
        {
            Directory.CreateDirectory(Root+"/Materials/Particles");Directory.CreateDirectory(Root+"/Preview/Particles");
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Shaders/InfectionParticle.shader");
                if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Particle energy shader failed.");
                var surface=Material("SurfaceFlow",shader,0,new Color(.65f,.12f,1.45f,.9f),0);
                var surface2=Material("SecondaryFlow",shader,0,new Color(.22f,.42f,1f,.55f),3.8f);
                var arc=Material("VioletArcs",shader,1,new Color(2.2f,.65f,4,.85f),.5f);
                var blueArc=Material("BlueFilaments",shader,1,new Color(.45f,1.4f,3.4f,.65f),2.3f);
                var spark=Material("EnergyMotes",shader,2,new Color(.8f,1.7f,3.5f,.9f),0);
                var pink=Material("MagentaGlitch",shader,3,new Color(2.5f,.18f,2.4f,.85f),2);
                var cyanGlitch=Material("CyanGlitch",shader,3,new Color(.2f,2.5f,3.5f,.8f),4);
                var trail=Material("OrbitTrails",shader,4,new Color(1.4f,.4f,3.1f,.75f),0);
                var compositeShader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Shaders/ParticleCanvasComposite.shader");
                if(!compositeShader||ShaderUtil.ShaderHasError(compositeShader))throw new Exception("Particle Canvas shader failed.");
                var composite=Material("CanvasComposite",compositeShader,0,Color.white,0);
                var root=new GameObject("Effect_InfectionParticles");SceneManager.MoveGameObjectToScene(root,scene);
                var fx=root.AddComponent<InfectionZoneEffect>();
                var visual=new GameObject("Container_ParticleLayers");visual.transform.SetParent(root.transform,false);fx.visualRoot=visual.transform;
                fx.areaTrigger=root.AddComponent<CircleCollider2D>();fx.areaTrigger.radius=1;fx.areaTrigger.isTrigger=true;fx.areaTrigger.enabled=false;fx.canvasCompositeMaterial=composite;
                var warning=Single(visual.transform,"Warning_ThinBrokenArcs",arc,2.128f,.30f,2);
                var active=new List<ParticleSystem>();
                active.Add(Single(visual.transform,"Surface_CurlingNebula",surface,2.16f,.14f,8));
                active.Add(Single(visual.transform,"Surface_CounterFlow",surface2,1.94f,-.22f,8));
                active.Add(Single(visual.transform,"Edge_FragmentedViolet",arc,2.128f,.42f,8));
                active.Add(Single(visual.transform,"Edge_BlueOrbit",blueArc,2.07f,-.36f,8));
                active.Add(Single(visual.transform,"Core_SpiralingCurrent",surface,1.04f,-.7f,8));
                active.Add(Single(visual.transform,"Core_FineVortex",blueArc,.55f,1.1f,8));
                var motes=Stream(visual.transform,"Motes_OrbitingEnergy",spark,28,.65f,1.5f,.035f,.09f,.87f);
                Orbit(motes,1.1f,.02f);active.Add(motes);
                var sparks=Stream(visual.transform,"Sparks_FloatingFlecks",spark,25,.3f,.85f,.016f,.045f,.95f);
                Orbit(sparks,-.65f,.10f);AddNoise(sparks,.10f,1.5f);active.Add(sparks);
                var fragments=Stream(visual.transform,"Glitch_DigitalShards",pink,52,.18f,.55f,.02f,.09f,.92f);
                var fm=fragments.main;fm.startSize3D=true;fm.startSizeX=new ParticleSystem.MinMaxCurve(.035f,.14f);fm.startSizeY=new ParticleSystem.MinMaxCurve(.008f,.035f);fm.startSizeZ=1;
                AddNoise(fragments,.12f,3);Orbit(fragments,.4f,0);active.Add(fragments);
                var blueBits=Stream(visual.transform,"Glitch_CyanDataBits",cyanGlitch,25,.15f,.5f,.02f,.07f,.84f);
                var bb=blueBits.main;bb.startSize3D=true;bb.startSizeX=new ParticleSystem.MinMaxCurve(.02f,.075f);bb.startSizeY=new ParticleSystem.MinMaxCurve(.006f,.02f);bb.startSizeZ=1;AddNoise(blueBits,.09f,2.4f);active.Add(blueBits);
                var wisps=Stream(visual.transform,"Wisps_RisingCurrent",spark,15,.7f,1.5f,.025f,.07f,.8f);
                var wr=wisps.GetComponent<ParticleSystemRenderer>();wr.renderMode=ParticleSystemRenderMode.Stretch;wr.lengthScale=1.5f;wr.velocityScale=.8f;
                Orbit(wisps,.6f,-.36f);AddNoise(wisps,.07f,1.3f);active.Add(wisps);
                var trails=Stream(visual.transform,"Trails_TangentialLight",spark,7,1.1f,1.9f,.01f,.022f,.89f);
                Orbit(trails,1.6f,-.05f);var tm=trails.trails;tm.enabled=true;tm.ratio=1;tm.lifetime=new ParticleSystem.MinMaxCurve(.35f);tm.minVertexDistance=.015f;tm.worldSpace=false;tm.dieWithParticles=true;tm.sizeAffectsWidth=true;
                tm.widthOverTrail=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));trails.GetComponent<ParticleSystemRenderer>().trailMaterial=trail;active.Add(trails);
                var ripples=Stream(visual.transform,"Ripples_SoftScanningArcs",blueArc,1.1f,.7f,1.2f,2,2,0);
                var rs=ripples.sizeOverLifetime;rs.enabled=true;rs.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.35f,1,1.15f));active.Add(ripples);
                var burst=Stream(visual.transform,"Burst_ActivationFragments",spark,0,.25f,.7f,.02f,.06f,.72f);
                var bm=burst.main;bm.loop=false;bm.duration=1;bm.startSpeed=new ParticleSystem.MinMaxCurve(.15f,.8f);
                var be=burst.emission;be.SetBursts(new[]{new ParticleSystem.Burst(0,42)});active.Add(burst);
                fx.warningSystems=new[]{warning};fx.activeSystems=active.ToArray();
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Canonical);
                // Legacy asset paths remain valid, but now reference the particle prefab as variants.
                SaveVariant(prefab,Root+"/Resources/DesktopKit/Prefab_InfectionZone.prefab","Effect_InfectionParticles");
                SaveVariant(prefab,Root+"/Prefabs/Panel_InfectionZone_UI.prefab","Panel_InfectionParticles_UI");
                UnityEngine.Object.DestroyImmediate(root);
                Validate(prefab,report);RenderPreviews(prefab,report);ValidateCanvas(prefab,report);RepairPreviewScene(prefab);
                File.Copy(Root+"/Preview/Particles/01_Warning.png",Root+"/Preview/Effect_Infection_01Warning.png",true);
                File.Copy(Root+"/Preview/Particles/03_Active.png",Root+"/Preview/Effect_Infection_02Active.png",true);
                File.Copy(Root+"/Preview/Particles/04_Fading.png",Root+"/Preview/Effect_Infection_03Fading.png",true);
                typeof(DesktopKitBuilder).GetMethod("Sheet",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                AssetDatabase.SaveAssets();
                report.AppendLine("PASS: standalone prefab; EffectManager contains screen inversion only and has no infection methods or serialized effect settings.");
            }
            finally{if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
        }
        static Material Material(string name,Shader shader,int mode,Color tint,float seed)
        {
            string path=Root+"/Materials/Particles/Material_"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
            if(material.HasProperty("_Mode"))material.SetFloat("_Mode",mode);
            if(material.HasProperty("_Tint"))material.SetColor("_Tint",tint);
            if(material.HasProperty("_Seed"))material.SetFloat("_Seed",seed);
            EditorUtility.SetDirty(material);return material;
        }
        static ParticleSystem Base(Transform parent,string name,Material material)
        {
            var go=new GameObject("ParticleSystem_"+name,typeof(ParticleSystem));go.transform.SetParent(parent,false);
            var ps=go.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(71+parent.childCount*991);
            var main=ps.main;main.playOnAwake=false;main.loop=true;main.duration=8;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.startSpeed=0;main.maxParticles=160;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.alignment=ParticleSystemRenderSpace.Local;renderer.sortingLayerName="Default";renderer.sortingOrder=0;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
            var color=ps.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.65f,.5f,1),0),new GradientColorKey(Color.white,.45f),new GradientColorKey(new Color(.5f,.75f,1),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.12f),new GradientAlphaKey(.65f,.7f),new GradientAlphaKey(0,1)});
            color.color=new ParticleSystem.MinMaxGradient(gradient);return ps;
        }
        static ParticleSystem Single(Transform parent,string name,Material material,float size,float spin,float lifetime)
        {
            var ps=Base(parent,name,material);var main=ps.main;main.startLifetime=lifetime;main.startSize=size;main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);main.maxParticles=3;
            var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,1)});var shape=ps.shape;shape.enabled=false;
            var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(spin);return ps;
        }
        static ParticleSystem Stream(Transform parent,string name,Material material,float rate,float minLife,float maxLife,float minSize,float maxSize,float radius)
        {
            var ps=Base(parent,name,material);var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(minLife,maxLife);main.startSize=new ParticleSystem.MinMaxCurve(minSize,maxSize);main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            var emission=ps.emission;emission.rateOverTime=rate;var shape=ps.shape;shape.enabled=radius>0;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=radius;shape.radiusThickness=.75f;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.3f),new Keyframe(.2f,1),new Keyframe(1,0)));
            return ps;
        }
        static void Orbit(ParticleSystem ps,float orbital,float lift)
        {
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.orbitalX=new ParticleSystem.MinMaxCurve(0,0);velocity.orbitalY=new ParticleSystem.MinMaxCurve(0,0);
            velocity.x=new ParticleSystem.MinMaxCurve(-.025f,.025f);velocity.y=new ParticleSystem.MinMaxCurve(-.025f,.025f);velocity.z=new ParticleSystem.MinMaxCurve(lift-.025f,lift+.025f);velocity.orbitalZ=new ParticleSystem.MinMaxCurve(Mathf.Min(orbital*.8f,orbital*1.2f),Mathf.Max(orbital*.8f,orbital*1.2f));
        }
        static void AddNoise(ParticleSystem ps,float strength,float speed)
        {
            var noise=ps.noise;noise.enabled=true;noise.quality=ParticleSystemNoiseQuality.Medium;noise.strength=new ParticleSystem.MinMaxCurve(strength);noise.frequency=1.4f;noise.scrollSpeed=new ParticleSystem.MinMaxCurve(speed);noise.octaveCount=2;
        }
        static void SaveVariant(GameObject prefab,string path,string name)
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);copy.name=name;PrefabUtility.SaveAsPrefabAsset(copy,path);UnityEngine.Object.DestroyImmediate(copy);
        }
        static void Validate(GameObject prefab,StringBuilder report)
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);var fx=copy.GetComponent<InfectionZoneEffect>();
            try
            {
                int count=copy.GetComponentsInChildren<ParticleSystem>(true).Length;if(count<8)throw new Exception("Expected multiple authored ParticleSystems.");
                if(copy.GetComponentsInChildren<SpriteRenderer>(true).Length>0)throw new Exception("Old circle renderer remains in prefab.");
                fx.Play(2,.4f,1.6f,.5f,true,false);fx.Advance(.2f,false);
                if(fx.Phase!=InfectionZoneEffect.ZonePhase.Warning||fx.areaTrigger.enabled)throw new Exception("Warning phase failed.");
                fx.Advance(.3f,false);if(!fx.IsDamageActive||!fx.areaTrigger.enabled)throw new Exception("Caller-supplied activation time failed.");
                if(Mathf.Abs(fx.visualRoot.localScale.x-2)>.001f)throw new Exception("Radius parameter failed.");
                fx.Advance(1.6f,false);if(fx.Phase!=InfectionZoneEffect.ZonePhase.Fading||fx.areaTrigger.enabled)throw new Exception("Fade phase failed.");
                fx.Advance(.5f,false);if(fx.IsPlaying||fx.Phase!=InfectionZoneEffect.ZonePhase.Finished)throw new Exception("Completion failed.");
                fx.Play(1,0,2,1,false,false);fx.SamplePreview(.8f);
                if(copy.GetComponentsInChildren<ParticleSystem>(true).Sum(p=>p.particleCount)<20)throw new Exception("Particle simulation is empty.");
                fx.StopAndFade();fx.Advance(1,false);if(fx.IsPlaying)throw new Exception("Early fade failed.");
                int activated=0;UnityEngine.Events.UnityAction activation=()=>activated++;fx.onBecameActive.AddListener(activation);
                fx.Play(1,1,2,1,false,false);fx.Advance(.2f,false);fx.StopAndFade();if(activated!=0)throw new Exception("Cancelling a warning activated the effect.");fx.onBecameActive.RemoveListener(activation);
                ValidateDamage(fx,report);
                var type=typeof(EffectManager);
                if(type.GetMethods().Any(m=>m.Name.Contains("Infection")))throw new Exception("Infection still belongs to EffectManager.");
                foreach(var field in type.GetFields(BindingFlags.Instance|BindingFlags.NonPublic))
                    if((field.Name.StartsWith("invert")||field.Name.Contains("infection"))&&field.GetCustomAttributes(typeof(SerializeField),true).Length>0)throw new Exception("Manager still owns serialized behavior settings.");
                var managerGO=new GameObject("Manager_ParameterCheck");SceneManager.MoveGameObjectToScene(managerGO,scene);var manager=managerGO.AddComponent<EffectManager>();
                try
                {
                    manager.PlayScreenInvert(.2f,.4f,.6f,.8f,false);
                    var advance=type.GetMethod("AdvanceScreenInvert",BindingFlags.Instance|BindingFlags.NonPublic);
                    advance.Invoke(manager,new object[]{.1f});if(Mathf.Abs(manager.ScreenInvertAmount-.4f)>.001f)throw new Exception("Parameterized inversion failed.");
                    manager.StopScreenInvert(.2f);advance.Invoke(manager,new object[]{.2f});if(manager.ScreenInvertAmount!=0)throw new Exception("Parameterized stop failed.");
                    manager.PlayScreenInvert(.2f,.4f,.6f,.8f,true);
                    if(!(bool)type.GetField("invertUseUnscaledTime",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(manager))throw new Exception("Time mode argument was ignored.");
                    type.GetMethod("DisposeScreenEffects",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(manager,null);
                }
                finally{UnityEngine.Object.DestroyImmediate(managerGO);}
                report.AppendLine("PASS: "+count+" authored ParticleSystems; native emission, velocity, noise, trails, activation burst; simulated particle population verified.");
                report.AppendLine("PASS: caller-supplied radius/timings, warning/active/fade, early stop, clean completion, parameter-only inversion API.");
            }
            finally{UnityEngine.Object.DestroyImmediate(copy);}
        }
        static void ValidateDamage(InfectionZoneEffect fx,StringBuilder report)
        {
            var normal=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.MoveGameObjectToScene(fx.gameObject,normal);fx.transform.position=new Vector3(10000,10000,0);
            var probe=new GameObject("Collider_Probe",typeof(BoxCollider2D));SceneManager.MoveGameObjectToScene(probe,normal);probe.layer=LayerMask.NameToLayer("Player");probe.transform.position=fx.transform.position;
            var child=new GameObject("Collider_Extra",typeof(BoxCollider2D));child.layer=probe.layer;child.transform.SetParent(probe.transform,false);
            int ticks=0;UnityEngine.Events.UnityAction<Collider2D,float> listener=(c,d)=>{ticks++;};fx.onDamageTick.AddListener(listener);
            try
            {
                Physics2D.SyncTransforms();fx.ConfigureDamage(.2f,7,LayerMask.GetMask("Player"));fx.Play(1,.5f,1,.5f,false,false);fx.Advance(.25f,true);if(ticks!=0)throw new Exception("Warning ticked damage.");
                fx.Advance(.3f,true);if(ticks!=1)throw new Exception("Active tick or collider deduplication failed.");
                fx.StopAndFade();fx.Advance(.2f,true);if(ticks!=1)throw new Exception("Fade ticked damage.");
                report.AppendLine("PASS: optional damage callbacks occur only while active; multiple colliders deduplicated.");
            }
            finally{fx.onDamageTick.RemoveListener(listener);fx.transform.position=Vector3.zero;SceneManager.MoveGameObjectToScene(fx.gameObject,scene);EditorSceneManager.CloseScene(normal,true);Physics2D.SyncTransforms();}
        }
        static void RenderPreviews(GameObject prefab,StringBuilder report)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);var fx=go.GetComponent<InfectionZoneEffect>();fx.Play(1,1,5,1,false,false);
            var floor=new GameObject("Background_CheckerFloor",typeof(SpriteRenderer));SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.position=new Vector3(0,0,.1f);floor.transform.localScale=new Vector3(7,5,1);
            var floorRenderer=floor.GetComponent<SpriteRenderer>();floorRenderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/FloorGrid.png");floorRenderer.sortingLayerName="UnderEffect";floorRenderer.color=new Color(.65f,.65f,.65f,1);
            var floorShader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");if(!floorShader)floorShader=Shader.Find("Sprites/Default");floorRenderer.sharedMaterial=Material("PreviewFloor",floorShader,0,Color.white,0);
            var cameraGO=new GameObject("Camera_ParticlePreview",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraGO,scene);
            var camera=cameraGO.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.55f;camera.transform.position=new Vector3(0,-3.5f,-6);camera.transform.LookAt(Vector3.zero,Vector3.up);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.017f,.021f,.03f,1);camera.allowHDR=true;camera.scene=scene;
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.volumeLayerMask=1<<30;
            var volumeGO=new GameObject("Volume_PreviewBloom",typeof(Volume));volumeGO.layer=30;SceneManager.MoveGameObjectToScene(volumeGO,scene);
            var volume=volumeGO.GetComponent<Volume>();volume.isGlobal=true;volume.priority=100;var profile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=profile;
            var bloom=profile.Add<Bloom>(true);bloom.threshold.Override(.75f);bloom.intensity.Override(.7f);bloom.scatter.Override(.65f);
            try
            {
                float[] times={.65f,1.25f,3.2f,6.5f};string[] phases={"01_Warning","02_Activation","03_Active","04_Fading"};
                for(int i=0;i<times.Length;i++){fx.SamplePreview(times[i]);var png=Capture(camera,960,640);File.WriteAllBytes(Root+"/Preview/Particles/"+phases[i]+".png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);}
                camera.transform.position=new Vector3(0,0,-6);camera.transform.rotation=Quaternion.identity;camera.orthographicSize=1.4f;fx.SamplePreview(3.2f);
                var top=Capture(camera,800,800);File.WriteAllBytes(Root+"/Preview/Particles/05_TopDown.png",top.EncodeToPNG());UnityEngine.Object.DestroyImmediate(top);
                camera.transform.position=new Vector3(0,-3.5f,-6);camera.transform.LookAt(Vector3.zero,Vector3.up);camera.orthographicSize=1.55f;
                using(var animation=new ApngWriter(Root+"/Preview/Particles/Infection_Animated.png",64,20))
                    for(int i=0;i<64;i++){fx.SamplePreview(1.15f+i*.05f);var frame=Capture(camera,640,420);animation.Add(frame.EncodeToPNG());UnityEngine.Object.DestroyImmediate(frame);}
                report.AppendLine("PASS: warning/activation/active/fade and top-down renders; lossless animated particle preview produced.");
            }
            finally{UnityEngine.Object.DestroyImmediate(profile);UnityEngine.Object.DestroyImmediate(volumeGO);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(floor);UnityEngine.Object.DestroyImmediate(cameraGO);}
        }
        static Texture2D Capture(Camera camera,int width,int height)
        {
            var texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf);camera.targetTexture=texture;camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=texture;var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();
            RenderTexture.active=previous;camera.targetTexture=null;texture.Release();UnityEngine.Object.DestroyImmediate(texture);return png;
        }
        static void ValidateCanvas(GameObject prefab,StringBuilder report)
        {
            var root=new GameObject("Canvas_ParticleProbe",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(root,scene);
            root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;root.GetComponent<RectTransform>().sizeDelta=new Vector2(640,440);
            var background=new GameObject("Background_Probe",typeof(RectTransform),typeof(UnityEngine.UI.Image));background.transform.SetParent(root.transform,false);
            var br=background.GetComponent<RectTransform>();br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;
            background.GetComponent<UnityEngine.UI.Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/FloorGrid.png");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);var fx=go.GetComponent<InfectionZoneEffect>();
            PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var cameraGO=new GameObject("Camera_CanvasProbe",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraGO,scene);var camera=cameraGO.GetComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.orthographicSize=220;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.03f,.04f,1);camera.cullingMask=~(1<<31);
            try
            {
                fx.AttachToCanvas(root.transform,512);fx.Play(100,1,5,1,false,false);fx.SamplePreview(3.2f);fx.RenderCanvasPreview();
                var image=go.GetComponentInChildren<UnityEngine.UI.RawImage>();if(!image||image.raycastTarget||!image.texture)throw new Exception("Particle Canvas bridge failed.");
                var previous=RenderTexture.active;RenderTexture.active=(RenderTexture)image.texture;var probe=new Texture2D(512,512,TextureFormat.RGBA32,false);probe.ReadPixels(new Rect(0,0,512,512),0,0);probe.Apply();RenderTexture.active=previous;
                float peak=probe.GetPixels().Max(c=>Mathf.Max(c.r,Mathf.Max(c.g,c.b)));File.WriteAllBytes(Root+"/Preview/Particles/CanvasRenderTarget.png",probe.EncodeToPNG());UnityEngine.Object.DestroyImmediate(probe);
                var stageCam=(Camera)typeof(InfectionZoneEffect).GetField("canvasCamera",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(fx);
                report.AppendLine("Canvas diagnostic: peak="+peak+", camera="+stageCam.transform.position+", visual="+fx.visualRoot.position+", particles="+fx.visualRoot.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount)+", active bounds="+fx.activeSystems[0].GetComponent<ParticleSystemRenderer>().bounds);
                if(peak<.05f)throw new Exception("Canvas particle render target is empty.");
                Canvas.ForceUpdateCanvases();var png=Capture(camera,640,440);File.WriteAllBytes(Root+"/Preview/Particles/06_CanvasParticles.png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);
                report.AppendLine("PASS Canvas: same native ParticleSystems rendered into non-blocking Canvas view; independent render target per effect.");
            }
            finally
            {
                typeof(InfectionZoneEffect).GetMethod("DisposeCanvas",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(fx,null);
                UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraGO);
            }
        }
        static void RepairPreviewScene(GameObject prefab)
        {
            string path=Root+"/Scene_Effects_Preview.unity";if(!File.Exists(path))return;
            var preview=SceneManager.GetSceneByPath(path);bool alreadyOpen=preview.IsValid()&&preview.isLoaded;
            if(!alreadyOpen)preview=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            foreach(var root in preview.GetRootGameObjects())foreach(var demo in root.GetComponentsInChildren<DesktopEffectsPreview>(true)){demo.infectionPrefab=prefab.GetComponent<InfectionZoneEffect>();EditorUtility.SetDirty(demo);}
            if(alreadyOpen)EditorSceneManager.MarkSceneDirty(preview);
            else{EditorSceneManager.SaveScene(preview,path);EditorSceneManager.CloseScene(preview,true);}
        }
    }

    // PNG animation wrapper: preserves the actual rendered frames without palette reduction.
    internal sealed class ApngWriter:IDisposable
    {
        readonly BinaryWriter writer;readonly int frames,fps;uint sequence;bool started;
        public ApngWriter(string path,int frames,int fps){writer=new BinaryWriter(File.Create(path));this.frames=frames;this.fps=fps;}
        static uint Read(byte[] b,int p)=>(uint)(b[p]<<24|b[p+1]<<16|b[p+2]<<8|b[p+3]);
        static void Big(BinaryWriter w,uint n){w.Write(new[]{(byte)(n>>24),(byte)(n>>16),(byte)(n>>8),(byte)n});}
        void Chunk(string type,byte[] data)
        {
            var name=Encoding.ASCII.GetBytes(type);Big(writer,(uint)data.Length);writer.Write(name);writer.Write(data);
            uint crc=0xffffffff;foreach(byte b in name.Concat(data)){crc^=b;for(int i=0;i<8;i++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0);}
            Big(writer,crc^0xffffffff);
        }
        public void Add(byte[] png)
        {
            byte[] header=null;var content=new MemoryStream();
            for(int p=8;p<png.Length;){int length=(int)Read(png,p);string type=Encoding.ASCII.GetString(png,p+4,4);if(type=="IHDR")header=png.Skip(p+8).Take(length).ToArray();if(type=="IDAT")content.Write(png,p+8,length);p+=length+12;}
            if(!started)
            {
                writer.Write(png.Take(8).ToArray());Chunk("IHDR",header);using(var data=new MemoryStream()){using(var w=new BinaryWriter(data,trueEncoding(),true)){Big(w,(uint)frames);Big(w,0);}Chunk("acTL",data.ToArray());}
            }
            using(var frame=new MemoryStream())
            {
                using(var w=new BinaryWriter(frame,trueEncoding(),true)){Big(w,sequence++);w.Write(header.Take(8).ToArray());Big(w,0);Big(w,0);w.Write((byte)0);w.Write((byte)1);w.Write((byte)(fps>>8));w.Write((byte)fps);w.Write((byte)0);w.Write((byte)0);}Chunk("fcTL",frame.ToArray());
            }
            if(!started)Chunk("IDAT",content.ToArray());else using(var data=new MemoryStream()){using(var w=new BinaryWriter(data,trueEncoding(),true)){Big(w,sequence++);w.Write(content.ToArray());}Chunk("fdAT",data.ToArray());}
            started=true;content.Dispose();
        }
        static Encoding trueEncoding()=>Encoding.UTF8;
        public void Dispose(){if(started)Chunk("IEND",Array.Empty<byte>());writer.Dispose();}
    }
}

