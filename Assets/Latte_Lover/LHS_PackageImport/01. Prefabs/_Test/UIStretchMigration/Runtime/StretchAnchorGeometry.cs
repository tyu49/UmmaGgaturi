using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace LatteLover.UIAnchors
{
    public static class StretchAnchorGeometry
    {
        // Unity's native setter drives both anchors and serializes point-anchor defaults.
        // Use the same layout calculation but write actual size/position with stretch anchors.
        public static void Layout(HorizontalOrVerticalLayoutGroup group, IList<RectTransform> children, int axis, bool vertical,
            Func<int,float> totalMin, Func<int,float> totalPreferred, Func<int,float> totalFlexible, Func<int,float,float> startOffset)
        {
            var parent=(RectTransform)group.transform;
            float size=parent.rect.size[axis];
            bool control=axis==0?group.childControlWidth:group.childControlHeight;
            bool scale=axis==0?group.childScaleWidth:group.childScaleHeight;
            bool expand=axis==0?group.childForceExpandWidth:group.childForceExpandHeight;
            float alignment=(axis==0?(int)group.childAlignment%3:(int)group.childAlignment/3)*.5f;
            bool other=vertical^(axis==1);
            float padding=axis==0?group.padding.horizontal:group.padding.vertical;
            float pos=axis==0?group.padding.left:group.padding.top;
            float surplus=size-totalPreferred(axis),flexMultiplier=0;
            if(surplus>0){if(totalFlexible(axis)==0)pos=startOffset(axis,totalPreferred(axis)-padding);else flexMultiplier=surplus/totalFlexible(axis);}
            float lerp=totalMin(axis)==totalPreferred(axis)?0:Mathf.Clamp01((size-totalMin(axis))/(totalPreferred(axis)-totalMin(axis)));
            for(int k=0;k<children.Count;k++)
            {
                var child=children[group.reverseArrangement?children.Count-1-k:k];
                float min=control?LayoutUtility.GetMinSize(child,axis):child.rect.size[axis];
                float preferred=control?LayoutUtility.GetPreferredSize(child,axis):min;
                float flexible=control?LayoutUtility.GetFlexibleSize(child,axis):0;
                if(expand)flexible=Mathf.Max(flexible,1);
                float factor=scale?child.localScale[axis]:1;
                float allocation=other?Mathf.Clamp(size-padding,min,flexible>0?size:preferred):Mathf.Lerp(min,preferred,lerp)+flexible*flexMultiplier;
                // Respect explicit child maximum sizes when the parent forces expansion.
                var limit=child.GetComponent<LayoutElement>();
                if(control&&limit&&limit.isActiveAndEnabled)
                {
                    float maximum=axis==0?limit.maxWidth:limit.maxHeight;
                    if(maximum>=0)allocation=Mathf.Max(min,Mathf.Min(allocation,maximum));
                }
                float offset=other?startOffset(axis,allocation*factor):pos;
                float childSize=control?allocation:child.rect.size[axis];
                if(!control)offset+=(allocation-childSize)*alignment;
                Stretch(child);
                if(control)child.SetSizeWithCurrentAnchors((RectTransform.Axis)axis,childSize);
                var p=child.localPosition;
                p[axis]=axis==0?parent.rect.xMin+offset+childSize*child.pivot.x*factor:parent.rect.yMax-offset-childSize*(1-child.pivot.y)*factor;
                child.localPosition=p;
                if(!other)pos+=allocation*factor+group.spacing;
            }
        }
        public static void Stretch(RectTransform rect)
        {
            if(!rect||(rect.anchorMin==Vector2.zero&&rect.anchorMax==Vector2.one))return;
            var position=rect.localPosition;var size=rect.rect.size;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);
            rect.localPosition=position;
        }
        public static void PointChildren(Transform parent)
        {
            for(int i=0;i<parent.childCount;i++)
            {
                var r=parent.GetChild(i) as RectTransform;if(!r||!r.gameObject.activeSelf)continue;
                var p=r.localPosition;var s=r.rect.size;r.anchorMin=r.anchorMax=Vector2.up;
                r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,s.x);r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,s.y);r.localPosition=p;
            }
        }
        public static void StretchChildren(Transform parent){for(int i=0;i<parent.childCount;i++)Stretch(parent.GetChild(i) as RectTransform);}
    }
    [Serializable] public struct NativeRectOffsets
    {
        public Vector2 min,max,size,position;
        public static NativeRectOffsets Read(RectTransform r)=>r?new NativeRectOffsets{min=r.anchorMin,max=r.anchorMax,size=r.sizeDelta,position=r.anchoredPosition}:default;
        public void Apply(RectTransform r,Vector2 a,Vector2 b){if(!r)return;r.anchorMin=a;r.anchorMax=b;r.sizeDelta=size;r.anchoredPosition=position;}
    }
}
