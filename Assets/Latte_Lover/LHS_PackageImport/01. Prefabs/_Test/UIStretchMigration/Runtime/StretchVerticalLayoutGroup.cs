using UnityEngine;
using UnityEngine.UI;
namespace LatteLover.UIAnchors
{
    // Original Unity layout calculation; only its final anchors are normalized.
    [AddComponentMenu("Layout/Stretch Vertical Layout Group")]
    public sealed class StretchVerticalLayoutGroup:VerticalLayoutGroup
    {
        public override void CalculateLayoutInputHorizontal(){StretchAnchorGeometry.PointChildren(transform);base.CalculateLayoutInputHorizontal();StretchAnchorGeometry.StretchChildren(transform);}
        public override void CalculateLayoutInputVertical(){StretchAnchorGeometry.PointChildren(transform);base.CalculateLayoutInputVertical();StretchAnchorGeometry.StretchChildren(transform);}
        public override void SetLayoutHorizontal(){StretchAnchorGeometry.Layout(this,rectChildren,0,true,GetTotalMinSize,GetTotalPreferredSize,GetTotalFlexibleSize,GetStartOffset);}
        public override void SetLayoutVertical(){StretchAnchorGeometry.Layout(this,rectChildren,1,true,GetTotalMinSize,GetTotalPreferredSize,GetTotalFlexibleSize,GetStartOffset);}
    }
}
