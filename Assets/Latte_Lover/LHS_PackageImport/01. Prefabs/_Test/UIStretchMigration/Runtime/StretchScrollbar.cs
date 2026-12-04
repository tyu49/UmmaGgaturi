using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LatteLover.UIAnchors
{
    [AddComponentMenu("UI/Stretch Scrollbar")]
    public sealed class StretchScrollbar:Scrollbar
    {
        [SerializeField,HideInInspector] private bool nativeOffsetsConfigured;
        [SerializeField,HideInInspector] private NativeRectOffsets nativeHandle;
        private bool updating;
        public void Configure(NativeRectOffsets handle){nativeHandle=handle;nativeOffsetsConfigured=true;if(IsActive())RefreshStretch();}
        private void EnsureData(){if(nativeOffsetsConfigured)return;nativeHandle=NativeRectOffsets.Read(handleRect);nativeOffsetsConfigured=true;}
        private void NativeParts()
        {
            EnsureData();int axis=direction==Direction.LeftToRight||direction==Direction.RightToLeft?0:1;bool reverse=direction==Direction.RightToLeft||direction==Direction.TopToBottom;
            Vector2 min=Vector2.zero,max=Vector2.one;float movement=Mathf.Clamp01(value)*(1-size);
            if(reverse){min[axis]=1-movement-size;max[axis]=1-movement;}else{min[axis]=movement;max[axis]=movement+size;}
            nativeHandle.Apply(handleRect,min,max);
        }
        public void RefreshStretch(){if(updating)return;updating=true;try{NativeParts();StretchAnchorGeometry.Stretch(handleRect);}finally{updating=false;}}
        protected override void OnEnable(){EnsureData();base.OnEnable();Canvas.willRenderCanvases+=RefreshStretch;RefreshStretch();}
        protected override void OnDisable(){Canvas.willRenderCanvases-=RefreshStretch;base.OnDisable();}
        protected override void Update(){if(updating)return;updating=true;try{NativeParts();base.Update();StretchAnchorGeometry.Stretch(handleRect);}finally{updating=false;}}
        protected override void OnRectTransformDimensionsChange(){if(updating||!IsActive())return;base.OnRectTransformDimensionsChange();RefreshStretch();}
        public override void OnPointerDown(PointerEventData e){NativeParts();base.OnPointerDown(e);RefreshStretch();}
        public override void OnBeginDrag(PointerEventData e){NativeParts();base.OnBeginDrag(e);RefreshStretch();}
        public override void OnDrag(PointerEventData e){NativeParts();base.OnDrag(e);RefreshStretch();}
    }
}
