#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public static class SpriteAnimationConverter
    {
        [MenuItem("Assets/Animation/Convert To UI Image")]
        private static void ConvertSelectedClips()
        {
            foreach (var obj in Selection.objects)
            {
                if (obj is not AnimationClip clip) continue;
                if (!AssetDatabase.GetAssetPath(clip).EndsWith(".anim")) continue;

                ConvertClip(clip);
            }

            AssetDatabase.SaveAssets();
        }

        private static void ConvertClip(AnimationClip clip)
        {
            Undo.RegisterCompleteObjectUndo(clip, "Convert Sprite Animation");

            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

            foreach (var binding in bindings)
            {
                if (binding.type != typeof(SpriteRenderer)) continue;
                if (binding.propertyName != "m_Sprite") continue;

                var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);

                var newBinding = EditorCurveBinding.PPtrCurve(
                    binding.path,
                    typeof(Image),
                    "m_Sprite"
                );

                AnimationUtility.SetObjectReferenceCurve(clip, newBinding, keyframes);
                AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
            }

            EditorUtility.SetDirty(clip);

            Debug.Log($"Converted: {clip.name}");
        }
    }
}
#endif