using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

public class WindowLayerReplace : MonoBehaviour, IPointerDownHandler
{
    public void Replace()
    {
        if (!isActiveAndEnabled) return;
        transform.SetAsLastSibling();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled) return;
        transform.SetAsLastSibling();
    }
}
