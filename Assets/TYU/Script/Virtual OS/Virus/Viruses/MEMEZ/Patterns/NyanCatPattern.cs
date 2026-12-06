using System.Collections;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class NyanCatPattern : AbstractMemezPattern
    {
        [SerializeField] private NyanCatRunner catPrefab;
        [SerializeField] private Color warnColor = new(1f, 0.2f, 0.3f, 0.6f);
        [SerializeField] private float warnWidth = 8f;
        [SerializeField] private float warnBlinkSpeed = 12f;

        private PoolManager<NyanCatRunner> _pool;
        private NyanCatRunner _cat;
        private Image _warnLine;
        private bool _locked;
        private bool _busy;

        public override float Cooldown => Settings.CatCooldown;

        public override void Init(MemezPatternRunner runner)
        {
            base.Init(runner);
            if (catPrefab != null && _pool == null && UIEffectCamera.Instance != null)
                _pool = new PoolManager<NyanCatRunner>(catPrefab, 1, UIEffectCamera.Instance.StageRoot);
            if (_warnLine == null)
            {
                _warnLine = AbstractWeapon.CreateImage("NyanCatWarning", runner.PopupLayer, warnColor);
                _warnLine.gameObject.SetActive(false);
            }
        }

        public override bool CanUse() => base.CanUse() && !_busy && _pool != null && Runner.Player != null;

        protected override void Execute()
        {
            StartCoroutine(RunRoutine());
        }

        private IEnumerator RunRoutine()
        {
            _busy = true;
            float y = Runner.Player.transform.position.y;
            float margin = Settings.CatScreenMargin;

            // 예고선
            _warnLine.gameObject.SetActive(true);
            SoundManager.Play(SoundType.Warning);
            _warnLine.transform.SetAsLastSibling();
            AbstractWeapon.SetLine(_warnLine.rectTransform, new Vector2(0f, y), new Vector2(Screen.width, y), warnWidth);
            for (float t = 0f; t < Settings.CatWarnTime; t += Time.deltaTime)
            {
                Color c = warnColor;
                c.a *= Mathf.Repeat(t * warnBlinkSpeed, 1f) < 0.6f ? 1f : 0.3f;
                _warnLine.color = c;
                yield return null;
            }
            _warnLine.gameObject.SetActive(false);

            // 등장부터 퇴장까지 창 이동 금지
            Lock(true);
            _cat = _pool.GetPoolItem();
            int damage = Mathf.RoundToInt(Settings.CatDamage * Runner.DamageRate);
            SoundManager.Play(SoundType.NyanCat);
            _cat.Run(new Vector2(-margin, y), Screen.width + margin, Settings.CatSpeed, Runner.Player, damage,
                Settings.CatHitRadius, Settings.CatScale, OnCatFinished);

            while (_cat != null) yield return null;
            _busy = false;
        }

        private void OnCatFinished(NyanCatRunner cat)
        {
            _pool.Return(cat);
            if (_cat == cat) _cat = null;
            Lock(false);
        }

        private void Lock(bool value)
        {
            if (_locked == value || Runner == null || Runner.Player == null) return;
            _locked = value;
            if (value) Runner.Player.LockWindowMove();
            else Runner.Player.UnlockWindowMove();
        }

        public override void Stop()
        {
            base.Stop();
            if (_warnLine != null) _warnLine.gameObject.SetActive(false);
            if (_cat != null) _cat.Finish();
            _busy = false;
        }

        public override void ClearSpawned()
        {
            if (_cat != null) _cat.Finish();
            Lock(false);
        }

        private void OnDisable()
        {
            Lock(false);
        }

        private void OnDestroy()
        {
            _pool?.Clear(); // FX 공간에 남은 고양이 정리
        }
    }
}
