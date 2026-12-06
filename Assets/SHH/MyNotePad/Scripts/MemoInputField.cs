using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnityMyNotePad
{
    public sealed class MemoInputField : InputField
    {
        private readonly Event keyEvent = new Event();
        private int anchor;
        private int focus;
        private bool restoreSelection;

        public void FocusMemo()
        {
            if (isFocused)
                return;

            Select();
            ActivateInputField();
            restoreSelection = true;
        }

        public void ResetSelection()
        {
            SetSelection(0, 0);
        }

        public void CopySelection()
        {
            GetSelection(out int start, out int end);
            if (start != end)
                GUIUtility.systemCopyBuffer = text.Substring(start, end - start);

            FocusMemo();
        }

        public void PasteSelection()
        {
            GetSelection(out int start, out int end);
            string clipboard = GUIUtility.systemCopyBuffer;
            if (!string.IsNullOrEmpty(clipboard))
            {
                clipboard = clipboard.Replace("\r\n", "\n").Replace('\r', '\n');
                text = text.Remove(start, end - start).Insert(start, clipboard);
                int caret = start + clipboard.Length;
                SetSelection(caret, caret);
            }

            FocusMemo();
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            if (isFocused)
            {
                anchor = selectionAnchorPosition;
                focus = selectionFocusPosition;
            }

            base.OnDeselect(eventData);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (restoreSelection && isFocused)
            {
                restoreSelection = false;
                SetSelection(anchor, focus);
            }
        }

        public override void OnUpdateSelected(BaseEventData eventData)
        {
            if (!isFocused)
                return;

            bool changed = false;
            while (Event.PopEvent(keyEvent))
            {
                // Esc를 눌러도 작성 중인 내용은 남겨 둔다.
                if (keyEvent.rawType == EventType.KeyDown && keyEvent.keyCode != KeyCode.Escape)
                {
                    KeyPressed(keyEvent);
                    changed = true;
                }
                else if (keyEvent.type == EventType.ExecuteCommand && keyEvent.commandName == "SelectAll")
                {
                    SelectAll();
                    changed = true;
                }
            }

            if (changed)
                UpdateLabel();

            eventData.Use();
        }

        private void SetSelection(int start, int end)
        {
            anchor = start;
            focus = end;
            selectionAnchorPosition = start;
            selectionFocusPosition = end;
            ForceLabelUpdate();
        }

        private void GetSelection(out int start, out int end)
        {
            int a = isFocused ? selectionAnchorPosition : anchor;
            int b = isFocused ? selectionFocusPosition : focus;
            start = Mathf.Clamp(Mathf.Min(a, b), 0, text.Length);
            end = Mathf.Clamp(Mathf.Max(a, b), start, text.Length);
        }
    }
}
