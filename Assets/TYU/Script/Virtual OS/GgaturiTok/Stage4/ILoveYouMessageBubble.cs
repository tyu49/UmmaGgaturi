using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    [RequireComponent(typeof(BoxCollider2D), typeof(Image))]
    public sealed class ILoveYouMessageBubble : AbstractEnemy
    {
        [SerializeField] private EffectPlayer destroyFx;
        [SerializeField, Min(0.05f)] private float destroyFxScale = 0.45f;

        private readonly List<EffectPlayer> _attachedFx = new();

        protected override SoundType KillSound => SoundType.BubblePop;

        public void AttachTrackedFx(EffectPlayer fx)
        {
            if (fx != null && !_attachedFx.Contains(fx))
                _attachedFx.Add(fx);
        }

        public void ClearAttachedFxImmediate()
        {
            for (int i = 0; i < _attachedFx.Count; i++)
                ILoveYouFxPlayer.ReleaseImmediate(_attachedFx[i], transform);
            _attachedFx.Clear();
        }

        /// <summary>
        /// 실제 까투리톡 말풍선 스프라이트(BubbleNpc / BubblePlayer)와 꼬리 방향에 맞춰 외형과 텍스트 여백을 정렬합니다.
        /// </summary>
        public void ApplyBubbleVisual(Sprite sprite, bool rightTail, float sizeScale = 1f)
        {
            if (sprite == null)
                return;

            float scale = Mathf.Max(0.5f, sizeScale);
            var img = GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.pixelsPerUnitMultiplier = 0.5f;
            }

            var noise = transform.Find("GlitchOverlay")?.GetComponent<Image>();
            if (noise != null)
            {
                noise.sprite = sprite;
                noise.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                noise.pixelsPerUnitMultiplier = 0.5f;
            }

            var label = transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.fontSizeMin = Mathf.Round(9f * scale);
                label.fontSizeMax = Mathf.Round(16f * scale);
                var rt = label.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                float sideSmall = 10f * scale;
                float sideTail = 18f * scale;
                float padY = 6f * scale;
                rt.offsetMin = new Vector2(rightTail ? sideSmall : sideTail, padY);
                rt.offsetMax = new Vector2(rightTail ? -sideTail : -sideSmall, -padY);
            }
        }

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage, hitFrom, interrupt: false, isCritical);
            if (IsDead)
            {
                ClearAttachedFxImmediate();
                ILoveYouFxPlayer.Play(destroyFx, transform.position, Random.Range(0f, 360f), destroyFxScale);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private void OnDisable() => ClearAttachedFxImmediate();

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Idle, new WaitingState(this, machine));
        }

        private sealed class WaitingState : EnemyState
        {
            public WaitingState(AbstractEnemy enemy, EnemyStateMachine machine) : base(enemy, machine, "Idle") { }
        }
    }
}
