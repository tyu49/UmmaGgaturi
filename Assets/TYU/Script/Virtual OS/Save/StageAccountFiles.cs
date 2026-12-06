using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TYU.Script.Virtual_OS.Save
{
    public enum StageAccountResult
    {
        Success,
        InvalidCredentials,
        DuplicateUsername,
        StorageUnavailable
    }

    public sealed class StageAccountFiles
    {
        private const string Suffix = "_" + TextFileStageProgressStorage.DefaultFileName;
        private const string EscapedCharacters = "%<>:\"/\\|?*";
        private static readonly Regex DevicePrefix = new(
            @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]|CONIN\$|CONOUT\$)\.",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly string _directory;

        public StageAccountFiles(string directory) => _directory = directory;

        public StageAccountResult LogIn(string username, string password, out TextFileStageProgressStorage storage)
        {
            storage = null;
            if (!TryGetFileParts(username, password, out string name, out string secret))
                return StageAccountResult.InvalidCredentials;

            try
            {
                if (!Directory.Exists(_directory))
                    return StageAccountResult.InvalidCredentials;

                if (!TryFindByUsername(name, out string path, out string storedSecret)
                    || !string.Equals(storedSecret, secret, StringComparison.Ordinal))
                    return StageAccountResult.InvalidCredentials;

                storage = new TextFileStageProgressStorage(path);
                return StageAccountResult.Success;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return StageAccountResult.StorageUnavailable;
            }
        }

        public StageAccountResult SignUp(string username, string password)
        {
            if (!TryGetFileParts(username, password, out string name, out string secret))
                return StageAccountResult.InvalidCredentials;

            try
            {
                Directory.CreateDirectory(_directory);
                using var registration = new FileStream(Path.Combine(_directory, ".stage-signup.lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                if (TryFindByUsername(name, out _, out _))
                    return StageAccountResult.DuplicateUsername;

                string path = Path.Combine(_directory, name + "_" + secret + Suffix);
                new TextFileStageProgressStorage(path).CreateNew();
                return StageAccountResult.Success;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return StageAccountResult.StorageUnavailable;
            }
        }

        private bool TryFindByUsername(string name, out string matchedPath, out string storedSecret)
        {
            matchedPath = null;
            storedSecret = null;

            foreach (string path in Directory.EnumerateFiles(_directory, "*" + Suffix))
            {
                string file = Path.GetFileName(path);
                if (!TrySplitAccountFileName(file, out string storedName, out string candidateSecret))
                    continue;

                if (string.Equals(storedName, name, StringComparison.OrdinalIgnoreCase))
                {
                    matchedPath = path;
                    storedSecret = candidateSecret;
                    return true;
                }
            }

            return false;
        }

        private static bool TrySplitAccountFileName(string fileName, out string storedName, out string storedSecret)
        {
            storedName = null;
            storedSecret = null;
            if (string.IsNullOrEmpty(fileName)
                || !fileName.EndsWith(Suffix, StringComparison.Ordinal)
                || fileName.Length <= Suffix.Length)
            {
                return false;
            }

            string account = fileName.Substring(0, fileName.Length - Suffix.Length);
            int separator = account.LastIndexOf('_');
            if (separator <= 0 || separator >= account.Length - 1)
                return false;

            storedName = account.Substring(0, separator);
            storedSecret = account.Substring(separator + 1);
            return true;
        }

        private static bool TryGetFileParts(string username, string password, out string name, out string secret)
        {
            name = secret = string.Empty;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return false;

            name = EscapeFilePart(username.Trim(), false);
            name = DevicePrefix.Replace(name, "$1%2E", 1);
            secret = EscapeFilePart(password, true);
            return Encoding.UTF8.GetByteCount(name + "_" + secret + Suffix) <= 255;
        }

        private static string EscapeFilePart(string value, bool isPassword)
        {
            var result = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsControl(c) || EscapedCharacters.IndexOf(c) >= 0 || (isPassword && c == '_'))
                    result.Append('%').Append(((int)c).ToString("X2"));
                else
                    result.Append(c);
            }
            return result.ToString();
        }
    }
}
