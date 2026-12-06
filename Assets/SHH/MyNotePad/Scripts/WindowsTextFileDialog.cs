using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace UnityMyNotePad
{
    internal static class WindowsTextFileDialog
    {
        private const uint NoChangeDirectory = 0x00000008;
        private const uint OverwritePrompt = 0x00000002;
        private const uint PathMustExist = 0x00000800;
        private const uint FileMustExist = 0x00001000;
        private const uint Explorer = 0x00080000;
        private const uint NoReadOnlyReturn = 0x00008000;
        private const int PathCapacity = 32768;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int Size;
            public IntPtr Owner;
            public IntPtr Instance;
            public IntPtr Filter;
            public IntPtr CustomFilter;
            public int MaxCustomFilter;
            public int FilterIndex;
            public IntPtr File;
            public int MaxFile;
            public IntPtr FileTitle;
            public int MaxFileTitle;
            public string InitialDirectory;
            public string Title;
            public uint Flags;
            public ushort FileOffset;
            public ushort FileExtension;
            public string DefaultExtension;
            public IntPtr CustomData;
            public IntPtr Hook;
            public IntPtr Template;
            public IntPtr Reserved;
            public uint ExtendedReserved;
            public uint ExtendedFlags;
        }

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileNameW(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSaveFileNameW(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern uint CommDlgExtendedError();

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetActiveWindow();

        public static string Open()
        {
            return Pick(false, "");
        }

        public static string Save(string fileName)
        {
            return Pick(true, fileName);
        }

        private static string Pick(bool save, string defaultName)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                throw new PlatformNotSupportedException("파일 선택창은 Windows에서 사용할 수 있습니다.");

            IntPtr file = IntPtr.Zero;
            IntPtr filter = IntPtr.Zero;
            try
            {
                file = Marshal.AllocHGlobal(PathCapacity * sizeof(char));
                filter = Marshal.StringToHGlobalUni("텍스트 파일 (*.txt)\0*.txt\0모든 파일 (*.*)\0*.*\0\0");
                char[] initialName = defaultName.ToCharArray();
                if (initialName.Length >= PathCapacity)
                    throw new ArgumentException("파일 이름이 너무 길어요.", nameof(defaultName));

                Marshal.Copy(initialName, 0, file, initialName.Length);
                Marshal.WriteInt16(file, initialName.Length * sizeof(char), 0);

                var dialog = new OpenFileName
                {
                    Size = Marshal.SizeOf<OpenFileName>(),
                    Owner = GetActiveWindow(),
                    Filter = filter,
                    FilterIndex = 1,
                    File = file,
                    MaxFile = PathCapacity,
                    Title = save ? "메모 저장" : "메모 열기",
                    DefaultExtension = "txt",
                    Flags = Explorer | NoChangeDirectory | PathMustExist |
                            (save ? OverwritePrompt | NoReadOnlyReturn : FileMustExist)
                };

                bool selected = save ? GetSaveFileNameW(ref dialog) : GetOpenFileNameW(ref dialog);
                if (selected)
                    return Marshal.PtrToStringUni(file);

                uint error = CommDlgExtendedError();
                if (error != 0)
                    throw new Win32Exception($"파일 선택 창을 열 수 없어요. (0x{error:X})");

                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(filter);
                Marshal.FreeHGlobal(file);
            }
        }
    }
}
