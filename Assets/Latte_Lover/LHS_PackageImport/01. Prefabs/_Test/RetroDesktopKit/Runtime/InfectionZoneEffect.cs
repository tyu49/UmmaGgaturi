using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace LatteLover.DesktopKit
{
    [Serializable] public sealed class InfectionDamageTick : UnityEvent<Collider2D,float> { }

    // Standalone prefab. EffectManager deliberately has no infection-zone ownership or API.
    [DisallowMultipleComponent]
    public sealed class InfectionZoneEffect : MonoBehaviour
    {
        public enum ZonePhase{Warning,Active,Fading,Finished}
        [Header("Authored particle layers")]
        public Transform visualRoot;
        public ParticleSystem[] warningSystems;
        public ParticleSystem[] activeSystems;
        public CircleCollider2D areaTrigger;
        [Header("Optional Canvas rendering")]
        public Material canvasCompositeMaterial;
        [Header("Programmer hooks")]
        public InfectionDamageTick onDamageTick=new InfectionDamageTick();
        public UnityEvent onBecameActive=new UnityEvent();
        public UnityEvent onFinished=new UnityEvent();

        public ZonePhase Phase{get;private set;}=ZonePhase.Finished;
        public float Elapsed{get;private set;}
        public float Radius{get;private set;}
        public bool IsDamageActive=>Phase==ZonePhase.Active;
        public bool IsPlaying=>playing;
        private float warning,active,fade,nextTick,tickInterval,damage;
        private bool unscaled,playing,damageEnabled,activeStarted,destroyAtEnd;
        private LayerMask targets;
        private ParticleSystem[] all;
        private ParticleSystemRenderer[] renderers;
        private MaterialPropertyBlock block;
        private readonly Collider2D[] hits=new Collider2D[128];
        private readonly HashSet<UnityEngine.Object> ticked=new HashSet<UnityEngine.Object>();
        private static int nextCanvasSlot;
        private GameObject canvasStage;
        private Camera canvasCamera;
        private RenderTexture canvasTexture;
        private RawImage canvasImage;

        /// <summary>All behavior values come from the caller; radius is in this prefab's local units.</summary>
        public void Play(float radius,float warningSeconds,float activeSeconds,float fadeOutSeconds,bool useUnscaledTime,bool autoDestroy=true)
        {
            Cache();StopParticles(true);
            Radius=Mathf.Max(.001f,radius);warning=Mathf.Max(0,warningSeconds);active=Mathf.Max(0,activeSeconds);fade=Mathf.Max(0,fadeOutSeconds);unscaled=useUnscaledTime;
            Elapsed=0;nextTick=warning;activeStarted=false;playing=true;destroyAtEnd=autoDestroy;Phase=ZonePhase.Warning;
            if(canvasStage)canvasStage.SetActive(true);
            if(areaTrigger){areaTrigger.radius=Radius;areaTrigger.enabled=false;}
            foreach(var ps in all){var main=ps.main;main.useUnscaledTime=unscaled;}
            Resize();SetOpacity(1);
            foreach(var ps in warningSystems)if(ps)ps.Play(false);
            Advance(0,false);
        }
        /// <summary>Optional damage event only. No HP or combat manager is modified.</summary>
        public void ConfigureDamage(float interval,float damagePerTick,LayerMask targetLayers)
        {
            tickInterval=Mathf.Max(.02f,interval);damage=Mathf.Max(0,damagePerTick);targets=targetLayers;damageEnabled=damage>0;
        }
        public void DisableDamage(){damageEnabled=false;}
        private void Cache()
        {
            all=visualRoot.GetComponentsInChildren<ParticleSystem>(true);
            renderers=visualRoot.GetComponentsInChildren<ParticleSystemRenderer>(true);
            block??=new MaterialPropertyBlock();
        }
        private void Update(){if(playing)Advance(unscaled?Time.unscaledDeltaTime:Time.deltaTime,true);}
        public void Advance(float deltaTime,bool processDamage)
        {
            if(!playing)return;
            Elapsed+=Mathf.Max(0,deltaTime);
            if(Elapsed<warning){Phase=ZonePhase.Warning;SetOpacity(Mathf.SmoothStep(.35f,1,Mathf.Clamp01(Elapsed/Mathf.Max(.001f,warning))));return;}
            StartActive();
            if(Elapsed<warning+active)
            {
                Phase=ZonePhase.Active;if(areaTrigger)areaTrigger.enabled=true;SetOpacity(1);
                if(processDamage&&damageEnabled&&Elapsed>=nextTick){nextTick=Elapsed+tickInterval;DamageTick();}
                return;
            }
            if(areaTrigger)areaTrigger.enabled=false;
            if(Phase!=ZonePhase.Fading)foreach(var ps in activeSystems)if(ps)ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            Phase=ZonePhase.Fading;
            float t=fade<=0?1:Mathf.Clamp01((Elapsed-warning-active)/fade);SetOpacity(1-Mathf.SmoothStep(0,1,t));
            if(t>=1){playing=false;Phase=ZonePhase.Finished;StopParticles(true);onFinished.Invoke();if(Application.isPlaying&&destroyAtEnd)Destroy(gameObject);}
        }
        private void StartActive()
        {
            if(activeStarted)return;activeStarted=true;
            foreach(var ps in warningSystems)if(ps)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var ps in activeSystems)if(ps)ps.Play(false);
            onBecameActive.Invoke();
        }
        public void StopAndFade()
        {
            if(!playing)return;
            if(!activeStarted)
            {
                activeStarted=true;
                foreach(var ps in warningSystems)if(ps)ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            }
            Elapsed=warning+active;Advance(0,false);
        }
        private void SetOpacity(float amount)
        {
            if(renderers==null)return;
            foreach(var renderer in renderers)
            {
                renderer.GetPropertyBlock(block);block.SetFloat("_Opacity",Mathf.Clamp01(amount));block.SetFloat("_EffectTime",Elapsed);renderer.SetPropertyBlock(block);
            }
        }
        private void DamageTick()
        {
            var filter=new ContactFilter2D{useLayerMask=true,layerMask=targets,useTriggers=true};
            float radius=Radius*Mathf.Max(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.y));
            int count=Physics2D.OverlapCircle(transform.position,radius,filter,hits);ticked.Clear();
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];if(!hit||hit==areaTrigger)continue;
                UnityEngine.Object actor=hit.attachedRigidbody?(UnityEngine.Object)hit.attachedRigidbody:hit.transform.root;
                if(ticked.Add(actor))onDamageTick.Invoke(hit,damage);
            }
        }
        private void Resize()
        {
            if(visualRoot)visualRoot.localScale=Vector3.one*(canvasStage?1:Radius);
            if(canvasImage)canvasImage.rectTransform.sizeDelta=Vector2.one*(Radius*2.8f);
        }
        /// <summary>Optional: renders these same ParticleSystems into a Canvas, including Overlay UI.</summary>
        public void AttachToCanvas(Transform parent,int textureSize)
        {
            if(!parent||!parent.GetComponentInParent<Canvas>())return;
            Cache();transform.SetParent(parent,true);
            if(!canvasStage)
            {
                canvasStage=new GameObject("Effect_ParticleCanvasStage");
                SceneManager.MoveGameObjectToScene(canvasStage,gameObject.scene);
                canvasStage.transform.position=new Vector3(30000+(nextCanvasSlot++%10000)*16,30000,0);
                visualRoot.SetParent(canvasStage.transform,false);visualRoot.localScale=Vector3.one;
                foreach(var child in visualRoot.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
                var cameraGO=new GameObject("Camera_ParticleCanvas",typeof(Camera));cameraGO.transform.SetParent(canvasStage.transform,false);cameraGO.transform.localPosition=new Vector3(0,0,-5);
                canvasCamera=cameraGO.GetComponent<Camera>();canvasCamera.orthographic=true;canvasCamera.orthographicSize=1.4f;canvasCamera.nearClipPlane=.01f;canvasCamera.farClipPlane=10;canvasCamera.clearFlags=CameraClearFlags.SolidColor;canvasCamera.backgroundColor=Color.clear;canvasCamera.cullingMask=1<<31;canvasCamera.allowHDR=true;canvasCamera.scene=gameObject.scene;
                int resolution=Mathf.Clamp(Mathf.ClosestPowerOfTwo(textureSize),128,1024);
                canvasTexture=new RenderTexture(resolution,resolution,24,RenderTextureFormat.ARGBHalf){name="Texture_InfectionParticles_Runtime"};canvasTexture.Create();canvasCamera.targetTexture=canvasTexture;
                var imageGO=new GameObject("Background_InfectionParticles",typeof(RectTransform),typeof(RawImage));imageGO.layer=5;imageGO.transform.SetParent(transform,false);
                canvasImage=imageGO.GetComponent<RawImage>();canvasImage.raycastTarget=false;canvasImage.texture=canvasTexture;canvasImage.material=canvasCompositeMaterial;
                var rt=canvasImage.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.anchoredPosition=Vector2.zero;
            }
            canvasStage.SetActive(true);Resize();
        }
        private void StopParticles(bool clear)
        {
            if(all==null)return;foreach(var ps in all)if(ps)ps.Stop(false,clear?ParticleSystemStopBehavior.StopEmittingAndClear:ParticleSystemStopBehavior.StopEmitting);
        }
        private void OnDisable(){playing=false;if(areaTrigger)areaTrigger.enabled=false;StopParticles(true);if(canvasStage)canvasStage.SetActive(false);}
        private void OnDestroy(){DisposeCanvas();}
        private void DisposeCanvas()
        {
            if(canvasStage){if(Application.isPlaying)Destroy(canvasStage);else DestroyImmediate(canvasStage);}
            if(canvasTexture){canvasTexture.Release();if(Application.isPlaying)Destroy(canvasTexture);else DestroyImmediate(canvasTexture);}
            canvasStage=null;canvasTexture=null;canvasCamera=null;
        }
        #if UNITY_EDITOR
        public void SamplePreview(float seconds)
        {
            float r=Radius,w=warning,a=active,f=fade;bool u=unscaled;
            Play(r,w,a,f,u);Advance(seconds,false);
            var systems=seconds<w?warningSystems:activeSystems;
            float t=seconds<w?seconds:seconds-w;
            foreach(var ps in systems)if(ps)ps.Simulate(Mathf.Max(0,t),false,true,false);
            SetOpacity(seconds<w?1:seconds<w+a?1:1-Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-w-a)/Mathf.Max(.001f,f))));
        }
        public void RenderCanvasPreview(){if(canvasCamera)canvasCamera.Render();}
        #endif
    }
}
