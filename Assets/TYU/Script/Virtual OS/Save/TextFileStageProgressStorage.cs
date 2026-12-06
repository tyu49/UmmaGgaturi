using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// Application.persistentDataPath 하위 txt 파일에 StreamWriter/StreamReader로
    /// 스테이지 진행도 숫자(0~3)만 저장/로드합니다.
    /// try-catch로 경로·파일 미존재 및 입출력 오류를 처리하며 안전하게 ClearedOrNew(0)로 폴백합니다.
    /// </summary>
    public sealed class TextFileStageProgressStorage : IStageProgressStorage
    {
        public const string DefaultFileName = "stage_progress.txt";
        private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

        public string FilePath { get; }

        public TextFileStageProgressStorage(string fullFilePath)
        {
            if (string.IsNullOrWhiteSpace(fullFilePath))
                throw new ArgumentException("저장 파일 경로가 비어 있습니다.", nameof(fullFilePath));

            FilePath = fullFilePath;
        }

        public static TextFileStageProgressStorage CreateDefault(string fileName = DefaultFileName)
        {
            string safeName = string.IsNullOrWhiteSpace(fileName) ? DefaultFileName : fileName.Trim();
            return new TextFileStageProgressStorage(Path.Combine(UnityEngine.Application.persistentDataPath, safeName));
        }

        public bool Exists()
        {
            try
            {
                return File.Exists(FilePath);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public StageProgress Load()
        {
            try
            {
                using var reader = new StreamReader(FilePath, Encoding.UTF8);
                string raw = reader.ReadToEnd().Trim();
                if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    && StageProgressUtility.TryFromInt(value, out StageProgress progress))
                {
                    return progress;
                }

                Debug.LogWarning($"[StageProgressStorage] 잘못된 저장 값 '{raw}'이(가) 감지되어 0(ClearedOrNew)으로 폴백합니다. 경로: {FilePath}");
                return StageProgress.ClearedOrNew;
            }
            catch (DirectoryNotFoundException)
            {
                // 저장 폴더가 아직 생성되지 않은 최초 실행 상태
                return StageProgress.ClearedOrNew;
            }
            catch (FileNotFoundException)
            {
                // 저장 파일이 아직 없는 최초 실행 상태
                return StageProgress.ClearedOrNew;
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogError($"[StageProgressStorage] 저장 파일 읽기 권한이 없습니다 ({FilePath}): {ex.Message}");
                return StageProgress.ClearedOrNew;
            }
            catch (IOException ex)
            {
                Debug.LogError($"[StageProgressStorage] 파일 읽기 오류 ({FilePath}): {ex.Message}");
                return StageProgress.ClearedOrNew;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StageProgressStorage] 진행도 파일 로드 실패 ({FilePath}): {ex.Message}");
                return StageProgress.ClearedOrNew;
            }
        }

        public void Save(StageProgress progress)
        {
            int numeric = (int)progress;
            if (!StageProgressUtility.TryFromInt(numeric, out StageProgress validated))
            {
                Debug.LogWarning($"[StageProgressStorage] 범위 외 값({numeric}) 저장 요청을 0(ClearedOrNew)으로 보정합니다.");
                validated = StageProgress.ClearedOrNew;
            }

            string content = ((int)validated).ToString(CultureInfo.InvariantCulture);

            try
            {
                EnsureDirectoryExists();
                WriteWithStreamWriter(FilePath, content);
            }
            catch (DirectoryNotFoundException)
            {
                // 경로가 사라진 경우 디렉터리를 다시 생성한 뒤 재시도합니다.
                try
                {
                    EnsureDirectoryExists();
                    WriteWithStreamWriter(FilePath, content);
                }
                catch (Exception retryEx)
                {
                    Debug.LogError($"[StageProgressStorage] 저장 경로 생성 후 재시도 실패 ({FilePath}): {retryEx.Message}");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogError($"[StageProgressStorage] 저장 경로 접근 권한이 없습니다 ({FilePath}): {ex.Message}");
            }
            catch (IOException ex)
            {
                Debug.LogError($"[StageProgressStorage] 파일 쓰기 오류 ({FilePath}): {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StageProgressStorage] 진행도 파일 저장 실패 ({FilePath}): {ex.Message}");
            }
        }

        public void ResetToNew() => Save(StageProgress.ClearedOrNew);

        private void EnsureDirectoryExists()
        {
            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        private static void WriteWithStreamWriter(string targetPath, string content)
        {
            // 임시 파일에 StreamWriter로 기록한 뒤 교체해 쓰기 도중 파일 손상을 방지합니다.
            string tempPath = targetPath + ".tmp";
            using (var writer = new StreamWriter(tempPath, append: false, Utf8NoBom))
            {
                writer.Write(content);
                writer.Flush();
            }

            if (File.Exists(targetPath))
                File.Delete(targetPath);
            File.Move(tempPath, targetPath);
        }
    }
}
