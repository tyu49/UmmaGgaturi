
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using UnityEngine;

namespace UnityMyNotePad
{
    public sealed partial class MyNotePadWindow : MonoBehaviour, IMemoActions
    {
        private const string NewFileName = "noname.txt";
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        private bool modifyFlag = false;
        private string fileName = NewFileName;

        private readonly List<string> recentFiles = new List<string>();

        private enum MenuAction
        {
            None,
            New,
            Open,
            Close
        }

        private MenuAction nextAction;

        public void NewMemo()
        {
            새로만들기ToolStripMenuItem_Click();
        }

        public void OpenMemoFile()
        {
            열기ToolStripMenuItem_Click();
        }

        public void SaveMemoFile()
        {
            저장ToolStripMenuItem_Click();
        }

        private void RememberFile(string path)
        {
            recentFiles.Remove(path);
            recentFiles.Insert(0, path);

            if (recentFiles.Count > 5)
                recentFiles.RemoveAt(5);
        }

        public void txtMemo_TextChanged(string text)
        {
            modifyFlag = true;
            UpdateTitle();
        }

        public void 새로만들기ToolStripMenuItem_Click()
        {
            BeforeClose(MenuAction.New);
        }

        public void 열기ToolStripMenuItem_Click()
        {
            BeforeClose(MenuAction.Open);
        }

        public void 저장ToolStripMenuItem_Click()
        {
            CloseMenus();
            SaveMemo();
            txtMemo.FocusMemo();
        }

        public void 끝내기ToolStripMenuItem_Click()
        {
            BeforeClose(MenuAction.Close);
        }

        private void BeforeClose(MenuAction action)
        {
            CloseMenus();
            nextAction = action;

            if (modifyFlag)
            {
                txtMemo.interactable = false;
                confirmPanel.SetActive(true);
                return;
            }

            ContinueMenuAction();
        }

        public void SaveAndContinue()
        {
            if (SaveMemo())
                ContinueMenuAction();
        }

        public void ContinueMenuAction()
        {
            MenuAction action = nextAction;
            nextAction = MenuAction.None;

            confirmPanel.SetActive(false);
            txtMemo.interactable = true;

            switch (action)
            {
                case MenuAction.New:
                    SetMemo(NewFileName, "");
                    status.text = "";
                    txtMemo.FocusMemo();
                    break;

                case MenuAction.Open:
                    OpenMemo();
                    break;

                case MenuAction.Close:
                    SetMemo(NewFileName, "");
                    status.text = "";
                    gameObject.SetActive(false);
                    onClosed.Invoke();
                    break;
            }
        }

        public void CancelPendingAction()
        {
            nextAction = MenuAction.None;
            confirmPanel.SetActive(false);
            txtMemo.interactable = true;
            txtMemo.FocusMemo();
        }

        private void OpenMemo()
        {
            try
            {
                string path = WindowsTextFileDialog.Open();

                if (!string.IsNullOrEmpty(path))
                {
                    using (StreamReader sr = new StreamReader(path, Utf8))
                    {
                        SetMemo(path, sr.ReadToEnd());
                    }

                    RememberFile(path);

                    SetStatusMessage(
                        "파일을 열었습니다. 최근 파일 " +
                        recentFiles.Count + "개");
                }
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                SetStatusMessage("열기 오류: " + ex.Message);
            }

            txtMemo.FocusMemo();
        }

        private bool SaveMemo()
        {
            try
            {
                string path = fileName;

                if (path == NewFileName)
                    path = WindowsTextFileDialog.Save(NewFileName);

                if (string.IsNullOrEmpty(path))
                    return false;

                WriteMemo(path);

                fileName = path;
                modifyFlag = false;

                RememberFile(path);

                SetStatusMessage(
                    "저장했습니다. 최근 파일 " +
                    recentFiles.Count + "개");

                UpdateTitle();
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                SetStatusMessage("저장 오류: " + ex.Message);
                return false;
            }
        }

        private void WriteMemo(string path)
        {
            string tempPath = Path.Combine(
                Path.GetDirectoryName(path),
                Guid.NewGuid() + ".tmp");

            try
            {
                using (StreamWriter sw = new StreamWriter(
                    tempPath, false, Utf8))
                {
                    sw.Write(txtMemo.text);
                }

                if (File.Exists(path))
                    File.Replace(tempPath, path, null);
                else
                    File.Move(tempPath, path);
            }
            finally
            {
                File.Delete(tempPath);
            }
        }

        private static bool IsFileError(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is ArgumentException
                || ex is NotSupportedException
                || ex is Win32Exception;
        }

        private void SetMemo(string path, string text)
        {
            fileName = path;

            string memoText = text.Replace("\r\n", "\n")
                                  .Replace('\r', '\n');

            txtMemo.SetTextWithoutNotify(memoText);
            txtMemo.ResetSelection();

            modifyFlag = false;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            string mark = modifyFlag ? "*" : "";
            title.text = mark + Path.GetFileName(fileName) + " - MyNotePad";
        }
    }
}
