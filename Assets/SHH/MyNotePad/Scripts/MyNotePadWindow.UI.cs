
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UnityMyNotePad
{
    public sealed partial class MyNotePadWindow
    {
        [FormerlySerializedAs("memo")]
        [SerializeField] private MemoInputField txtMemo;

        [SerializeField] private Text title;
        [SerializeField] private Text status;
        [SerializeField] private GameObject fileMenu;
        [SerializeField] private GameObject editMenu;
        [SerializeField] private GameObject menuDismiss;
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private UnityEvent onClosed = new UnityEvent();

        [SerializeField] private GameObject menuBar;
        [SerializeField] private GameObject statusBar;

        private Font font;
        private bool minimized;
        private bool maximized;

        private WindowLayout beforeMinimize;
        private WindowLayout beforeMaximize;

        private Action<string> statusMessage;

        private void Awake()
        {
            statusMessage = message => status.text = message;

            font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 16);

            if (font != null)
            {
                foreach (Text label in GetComponentsInChildren<Text>(true))
                    label.font = font;
            }

            UpdateTitle();
        }

        private void SetStatusMessage(string message)
        {
            if (statusMessage != null)
                statusMessage(message);
        }

        private void OnDestroy()
        {
            if (font != null)
                Destroy(font);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            RestoreMinimized();
            txtMemo.FocusMemo();
        }

        public void ToggleFileMenu()
        {
            ToggleMenu(fileMenu);
        }

        public void ToggleEditMenu()
        {
            ToggleMenu(editMenu);
        }

        public void DismissMenusAndFocus()
        {
            CloseMenus();
            txtMemo.FocusMemo();
        }

        public void Copy()
        {
            CloseMenus();
            txtMemo.CopySelection();
        }

        public void Paste()
        {
            CloseMenus();
            txtMemo.PasteSelection();
        }

        private void ToggleMenu(GameObject menu)
        {
            bool open = !menu.activeSelf;

            CloseMenus();
            menu.SetActive(open);
            menuDismiss.SetActive(open);

            if (!open)
                txtMemo.FocusMemo();
        }

        private void CloseMenus()
        {
            fileMenu.SetActive(false);
            editMenu.SetActive(false);
            menuDismiss.SetActive(false);
        }

        public void ToggleMinimize()
        {
            if (confirmPanel.activeSelf)
                return;

            CloseMenus();

            if (minimized)
            {
                RestoreMinimized();
                txtMemo.FocusMemo();
                return;
            }

            RectTransform window = (RectTransform)transform;
            beforeMinimize = new WindowLayout(window);

            float top = window.offsetMax.y;
            const float titleHeight = 28;

            window.anchorMin = new Vector2(
                window.anchorMin.x, window.anchorMax.y);

            window.sizeDelta = new Vector2(
                window.sizeDelta.x, titleHeight);

            window.anchoredPosition = new Vector2(
                window.anchoredPosition.x,
                top - titleHeight * (1 - window.pivot.y));

            menuBar.SetActive(false);
            txtMemo.gameObject.SetActive(false);
            statusBar.SetActive(false);

            minimized = true;
        }

        public void ToggleMaximize()
        {
            if (confirmPanel.activeSelf)
                return;

            CloseMenus();
            RestoreMinimized();

            RectTransform window = (RectTransform)transform;

            if (maximized)
            {
                beforeMaximize.Apply(window);
            }
            else
            {
                beforeMaximize = new WindowLayout(window);

                window.anchorMin = Vector2.zero;
                window.anchorMax = Vector2.one;

                window.offsetMin = new Vector2(8, 8);
                window.offsetMax = new Vector2(-8, -8);
            }

            maximized = !maximized;
            txtMemo.FocusMemo();
        }

        public void CloseFromTitle()
        {
            if (confirmPanel.activeSelf)
                return;

            RestoreMinimized();
            끝내기ToolStripMenuItem_Click();
        }

        private void RestoreMinimized()
        {
            if (!minimized)
                return;

            beforeMinimize.Apply((RectTransform)transform);

            menuBar.SetActive(true);
            txtMemo.gameObject.SetActive(true);
            statusBar.SetActive(true);

            minimized = false;
        }

        private struct WindowLayout
        {
            private readonly Vector2 anchorMin;
            private readonly Vector2 anchorMax;
            private readonly Vector2 size;
            private readonly Vector2 position;

            public WindowLayout(RectTransform window)
            {
                anchorMin = window.anchorMin;
                anchorMax = window.anchorMax;
                size = window.sizeDelta;
                position = window.anchoredPosition;
            }

            public void Apply(RectTransform window)
            {
                window.anchorMin = anchorMin;
                window.anchorMax = anchorMax;
                window.sizeDelta = size;
                window.anchoredPosition = position;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || confirmPanel.activeSelf)
                return;

            if (menuDismiss.activeSelf &&
                keyboard.escapeKey.wasPressedThisFrame)
            {
                DismissMenusAndFocus();
            }

            if (!txtMemo.isFocused && !menuDismiss.activeSelf)
                return;

            if (!keyboard.leftCtrlKey.isPressed &&
                !keyboard.rightCtrlKey.isPressed)
                return;

            IMemoActions memoActions = this;

            if (keyboard.nKey.wasPressedThisFrame)
                memoActions.NewMemo();
            else if (keyboard.oKey.wasPressedThisFrame)
                memoActions.OpenMemoFile();
            else if (keyboard.sKey.wasPressedThisFrame)
                memoActions.SaveMemoFile();
        }
    }
}
