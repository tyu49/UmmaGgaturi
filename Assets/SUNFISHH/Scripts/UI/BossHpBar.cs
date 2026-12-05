using SUNFISHH.Scripts.Enemy;
using UnityEngine;

namespace SUNFISHH.Scripts.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class BossHpBar : StatusBar
    {
        [SerializeField] private AbstractEnemy boss;

        private CanvasGroup _group;

        protected override float Ratio =>
            boss == null || boss.Data == null || boss.Data.MaxHp <= 0
                ? 0f
                : Mathf.Clamp01((float)boss.Hp / boss.Data.MaxHp);

        private void Awake() => _group = GetComponent<CanvasGroup>();

        protected override void Start()
        {
            base.Start();
            UpdateVisible();
        }

        protected override void Update()
        {
            base.Update();
            UpdateVisible();
        }

        // 보스 등장 시 호출!!!
        public void SetBoss(AbstractEnemy newBoss)
        {
            boss = newBoss;
            Snap();
        }

        private void UpdateVisible() =>
            _group.alpha = boss != null && boss.gameObject.activeInHierarchy ? 1f : 0f;
    }
}
