using UnityEngine;
using UnityEngine.UI;
namespace LatteLover.UIAnchors
{
    [AddComponentMenu("Layout/Stretch Horizontal Layout Group")]
    public sealed class StretchHorizontalLayoutGroup:HorizontalLayoutGroup
    {
        public override void CalculateLayoutInputHorizontal(){StretchAnchorGeometry.PointChildren(transform);base.CalculateLayoutInputHorizontal();StretchAnchorGeometry.StretchChildren(transform);}
        public override void CalculateLayoutInputVertical(){StretchAnchorGeometry.PointChildren(transform);base.CalculateLayoutInputVertical();StretchAnchorGeometry.StretchChildren(transform);}
        public override void SetLayoutHorizontal(){StretchAnchorGeometry.Layout(this,rectChildren,0,false,GetTotalMinSize,GetTotalPreferredSize,GetTotalFlexibleSize,GetStartOffset);}
        public override void SetLayoutVertical(){StretchAnchorGeometry.Layout(this,rectChildren,1,false,GetTotalMinSize,GetTotalPreferredSize,GetTotalFlexibleSize,GetStartOffset);}
    }
}
