using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LatteLover.UIAnchors
{
    [AddComponentMenu("UI/Stretch Slider")]
    public sealed class StretchSlider:Slider
    {
        [SerializeField,HideInInspector] private bool nativeOffsetsConfigured;
        [SerializeField,HideInInspector] private NativeRectOffsets nativeFill,nativeHandle;
        private bool updating;
        public void Configure(NativeRectOffsets fill,NativeRectOffsets handle){nativeFill=fill;nativeHandle=handle;nativeOffsetsConfigured=true;if(IsActive())RefreshStretch();}
        private void EnsureData(){if(nativeOffsetsConfigured)return;nativeFill=NativeRectOffsets.Read(fillRect);nativeHandle=NativeRectOffsets.Read(handleRect);nativeOffsetsConfigured=true;}
        private void NativeParts()
        {
            EnsureData();int axis=direction==Direction.LeftToRight||direction==Direction.RightToLeft?0:1;bool reverse=direction==Direction.RightToLeft||direction==Direction.TopToBottom;
            Vector2 min=Vector2.zero,max=Vector2.one;
            if(fillRect)
            {
                var image=fillRect.GetComponent<Image>();
                if(image&&image.type==Image.Type.Filled)nativeFill.Apply(fillRect,nativeFill.min,nativeFill.max);
                else{if(reverse)min[axis]=1-normalizedValue;else max[axis]=normalizedValue;nativeFill.Apply(fillRect,min,max);}
            }
            min=Vector2.zero;max=Vector2.one;min[axis]=max[axis]=reverse?1-normalizedValue:normalizedValue;nativeHandle.Apply(handleRect,min,max);
        }
        private void EndParts(){StretchAnchorGeometry.Stretch(fillRect);StretchAnchorGeometry.Stretch(handleRect);}
        public void RefreshStretch(){if(updating)return;updating=true;try{NativeParts();EndParts();}finally{updating=false;}}
        protected override void OnEnable(){EnsureData();base.OnEnable();Canvas.willRenderCanvases+=RefreshStretch;RefreshStretch();}
        protected override void OnDisable(){Canvas.willRenderCanvases-=RefreshStretch;base.OnDisable();}
        protected override void Update(){if(updating)return;updating=true;try{NativeParts();base.Update();EndParts();}finally{updating=false;}}
        protected override void Set(float input,bool sendCallback=true)
        {
            if(updating){base.Set(input,sendCallback);return;}updating=true;try{NativeParts();base.Set(input,sendCallback);EndParts();}finally{updating=false;}
        }
        protected override void OnRectTransformDimensionsChange(){if(updating||!IsActive())return;base.OnRectTransformDimensionsChange();RefreshStretch();}
        public override void OnPointerDown(PointerEventData e){NativeParts();base.OnPointerDown(e);RefreshStretch();}
        public override void OnDrag(PointerEventData e){NativeParts();base.OnDrag(e);RefreshStretch();}
    }
}
