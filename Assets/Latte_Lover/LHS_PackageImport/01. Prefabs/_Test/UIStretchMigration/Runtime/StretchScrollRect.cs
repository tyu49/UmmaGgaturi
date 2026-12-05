using UnityEngine;
using UnityEngine.UI;

namespace LatteLover.UIAnchors
{
    [AddComponentMenu("UI/Stretch Scroll Rect")]
    public sealed class StretchScrollRect : ScrollRect
    {
        bool ExpandHorizontal => horizontalScrollbar && horizontalScrollbar.transform.parent==transform && viewRect.parent==transform && horizontalScrollbarVisibility==ScrollbarVisibility.AutoHideAndExpandViewport;
        bool ExpandVertical => verticalScrollbar && verticalScrollbar.transform.parent==transform && viewRect.parent==transform && verticalScrollbarVisibility==ScrollbarVisibility.AutoHideAndExpandViewport;
        float BarWidth => verticalScrollbar?((RectTransform)verticalScrollbar.transform).rect.width:0;
        float BarHeight => horizontalScrollbar?((RectTransform)horizontalScrollbar.transform).rect.height:0;
        bool Needs(int axis)
        {
            if(!content)return false;
            if(!Application.isPlaying)return true; // Matches Unity's editor preview.
            var corners=new Vector3[4];content.GetWorldCorners(corners);
            var bounds=new Bounds(viewRect.InverseTransformPoint(corners[0]),Vector3.zero);
            for(int i=1;i<4;i++)bounds.Encapsulate(viewRect.InverseTransformPoint(corners[i]));
            return bounds.size[axis]>viewRect.rect.size[axis]+.01f;
        }
        public override void SetLayoutHorizontal()
        {
            bool h=ExpandHorizontal,v=ExpandVertical;
            if(h||v)
            {
                viewRect.anchorMin=Vector2.zero;viewRect.anchorMax=Vector2.one;
                viewRect.sizeDelta=Vector2.zero;viewRect.anchoredPosition=Vector2.zero;
                if(content)LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                if(v&&Needs(1))
                {
                    viewRect.sizeDelta=new Vector2(-(BarWidth+verticalScrollbarSpacing),viewRect.sizeDelta.y);
                    if(content)LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                }
                if(h&&Needs(0))viewRect.sizeDelta=new Vector2(viewRect.sizeDelta.x,-(BarHeight+horizontalScrollbarSpacing));
                if(v&&Needs(1)&&viewRect.sizeDelta.x==0&&viewRect.sizeDelta.y<0)
                    viewRect.sizeDelta=new Vector2(-(BarWidth+verticalScrollbarSpacing),viewRect.sizeDelta.y);
            }
        }
        public override void SetLayoutVertical()
        {
            if(ExpandVertical&&horizontalScrollbar)SetBar((RectTransform)horizontalScrollbar.transform,0,Needs(1)?-(BarWidth+verticalScrollbarSpacing):0);
            if(ExpandHorizontal&&verticalScrollbar)SetBar((RectTransform)verticalScrollbar.transform,1,Needs(0)?-(BarHeight+horizontalScrollbarSpacing):0);
            StretchAnchorGeometry.Stretch(viewRect);
            UpdateBounds();
        }
        static void SetBar(RectTransform bar,int axis,float delta)
        {
            StretchAnchorGeometry.Stretch(bar);
            bar.SetSizeWithCurrentAnchors((RectTransform.Axis)axis,((RectTransform)bar.parent).rect.size[axis]+delta);
            var position=bar.anchoredPosition;position[axis]=0;bar.anchoredPosition=position;
        }
    }
}
