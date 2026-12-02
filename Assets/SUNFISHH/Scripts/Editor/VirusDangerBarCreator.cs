using SUNFISHH.Scripts.Install;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.EditorTools
{
    public static class VirusDangerBarCreator
    {
        [MenuItem("GameObject/SUNFISHH/Virus Danger Bar", false, 10)]
        private static void Create(MenuCommand command)
        {
            var parent = GetParent(command.context as GameObject);
            if (parent == null)
            {
                Debug.LogWarning("Canvas가 없습니다.");
                return;
            }

            var root = new GameObject("VirusDangerBar", typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(root, parent.gameObject);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -20f);
            rootRect.sizeDelta = new Vector2(400f, 36f);

            var label = CreateText("Label", rootRect, "위험도", TextAlignmentOptions.Left);
            SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(0.2f, 1f));

            var slider = CreateSlider(rootRect, out var fill);
            SetRect((RectTransform)slider.transform, new Vector2(0.2f, 0.2f), new Vector2(0.85f, 0.8f));

            var percent = CreateText("Percent", rootRect, "0%", TextAlignmentOptions.Right);
            SetRect(percent.rectTransform, new Vector2(0.85f, 0f), new Vector2(1f, 1f));

            var bar = root.AddComponent<VirusDangerBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("bar").objectReferenceValue = slider;
            so.FindProperty("fillImage").objectReferenceValue = fill;
            so.FindProperty("percentText").objectReferenceValue = percent;
            so.FindProperty("fillColor").gradientValue = DefaultGradient();
            so.ApplyModifiedPropertiesWithoutUndo();

            Undo.RegisterCreatedObjectUndo(root, "Create Virus Danger Bar");
            Selection.activeGameObject = root;
        }

        private static RectTransform GetParent(GameObject selected)
        {
            if (selected != null && selected.GetComponentInParent<Canvas>() != null)
                return selected.transform as RectTransform;

            var canvas = Object.FindAnyObjectByType<Canvas>();
            return canvas == null ? null : canvas.transform as RectTransform;
        }

        private static Slider CreateSlider(RectTransform parent, out Image fill)
        {
            var sliderObj = new GameObject("Bar", typeof(RectTransform), typeof(Slider));
            sliderObj.transform.SetParent(parent, false);

            var background = CreateImage("Background", (RectTransform)sliderObj.transform, new Color(0.15f, 0.15f, 0.15f, 0.9f));
            SetRect(background.rectTransform, Vector2.zero, Vector2.one);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObj.transform, false);
            SetRect((RectTransform)fillArea.transform, Vector2.zero, Vector2.one);

            fill = CreateImage("Fill", (RectTransform)fillArea.transform, Color.green);
            SetRect(fill.rectTransform, Vector2.zero, Vector2.one);

            var slider = sliderObj.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            return slider;
        }

        private static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, RectTransform parent, string text, TextAlignmentOptions alignment)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 20f;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Gradient DefaultGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.3f, 0.85f, 0.3f), 0f),
                    new GradientColorKey(new Color(1f, 0.8f, 0.2f), 0.5f),
                    new GradientColorKey(new Color(0.9f, 0.2f, 0.2f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }
    }
}
