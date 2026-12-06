using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.Upgrade;
using TYU.Script;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SUNFISHH.Scripts.UI
{
    public class UpgradeSelectUI : MonoBehaviour
    {
        [SerializeField] private UpgradeManager manager;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private RectTransform cardParent;
        [SerializeField] private UpgradeCard cardPrefab;
        [SerializeField] private float fadeDuration = 0.2f;
        [SerializeField] private float cardDelay = 0.06f;

        private static readonly Key[] SelectKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
        private static readonly Key[] NumpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };

        private readonly List<UpgradeDataSO> _choices = new();
        private PoolManager<UpgradeCard> _pool;
        private PlayerLevel _level;
        private PlayerAgent _player;
        private Tween _fade;
        private bool _isOpen;
        private bool _prevPaused;
        private bool _prevCursor;
        private float _inputTime;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (cardPrefab != null && cardParent != null) _pool = new PoolManager<UpgradeCard>(cardPrefab, 3, cardParent);
            SetPanel(false);
        }

        private void Start()
        {
            if (manager == null) manager = FindAnyObjectByType<UpgradeManager>();
            _player = FindAnyObjectByType<PlayerAgent>();
            _level = manager != null && manager.Level != null ? manager.Level : FindAnyObjectByType<PlayerLevel>();
        }

        private void OnEnable() => EventBus<LevelUpEvent>.Subscribe(HandleLevelUp);

        private void OnDisable()
        {
            EventBus<LevelUpEvent>.Unsubscribe(HandleLevelUp);
            if (_isOpen) Close();
        }

        private void HandleLevelUp(LevelUpEvent e)
        {
            if (!_isOpen) Open();
        }

        private void Update()
        {
            if (!_isOpen || Keyboard.current == null) return;

            for (int i = 0; i < SelectKeys.Length; i++)
            {
                if (Keyboard.current[SelectKeys[i]].wasPressedThisFrame || Keyboard.current[NumpadKeys[i]].wasPressedThisFrame)
                {
                    Select(i);
                    return;
                }
            }
        }

        public void Open()
        {
            if (manager == null || _level == null || _pool == null) return;

            manager.PickChoices(_choices);
            if (_choices.Count == 0)
            {
                _level.ClearPending();
                if (_isOpen) Close();
                return;
            }

            if (!_isOpen)
            {
                Lock(true);
                SoundManager.Play(SoundType.UpgradeOpen);
            }
            _isOpen = true;
            _inputTime = Time.unscaledTime + manager.Settings.SelectInputLock;
            BuildCards();
            SetPanel(true);
        }

        private void BuildCards()
        {
            _pool.ReturnAll();
            for (int i = 0; i < _choices.Count; i++)
            {
                var data = _choices[i];
                var card = _pool.GetPoolItem();
                card.transform.SetAsLastSibling();
                card.Bind(data, i, manager.GetRank(data.Id), manager.GetValueText(data, false), manager.GetValueText(data, true), Select);
                card.PlayIn(i * cardDelay);
            }
        }

        public void Select(int index)
        {
            if (!_isOpen || Time.unscaledTime < _inputTime || index < 0 || index >= _choices.Count) return;

            SoundManager.Play(SoundType.UpgradeSelect);
            manager.Apply(_choices[index]);
            _level.ConsumePending();

            if (_level.PendingLevelUps > 0) Open();
            else Close();
        }

        private void Close()
        {
            _isOpen = false;
            if (_pool != null) _pool.ReturnAll();
            SetPanel(false);
            Lock(false);
        }

        private void Lock(bool locked)
        {
            bool pause = manager == null || manager.Settings == null || manager.Settings.PauseOnSelect;
            if (locked)
            {
                _prevPaused = TimeController.IsPaused;
                _prevCursor = Cursor.visible;
                if (pause) TimeController.SetPaused(true);
                Cursor.visible = true;
                if (_player != null) _player.InputLocked = true;
                return;
            }

            if (pause) TimeController.SetPaused(_prevPaused);
            Cursor.visible = _prevCursor;
            if (_player != null && isActiveAndEnabled) StartCoroutine(UnlockNextFrame());
            else if (_player != null) _player.InputLocked = false;
        }
        
        private IEnumerator UnlockNextFrame()
        {
            yield return null;
            if (!_isOpen && _player != null) _player.InputLocked = false;
        }

        private void SetPanel(bool show)
        {
            if (panel == null) return;
            if (_fade.isAlive) _fade.Stop();

            panel.blocksRaycasts = show;
            panel.interactable = show;
            if (show) panel.gameObject.SetActive(true);
            else if (!Application.isPlaying || !isActiveAndEnabled)
            {
                panel.alpha = 0f;
                panel.gameObject.SetActive(false);
                return;
            }

            _fade = Tween.Custom(panel, panel.alpha, show ? 1f : 0f, fadeDuration, (p, v) => p.alpha = v, useUnscaledTime: true);
            if (!show) _fade.OnComplete(panel, p => p.gameObject.SetActive(false));
        }
    }
}
