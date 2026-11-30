using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Joufflu.FileExplorer.FileSystem
{
    /// <summary>
    /// The "Open with" dialog of Windows : the applications able to open a file, the others to browse for, and the file
    /// opened with the one chosen.
    /// </summary>
    internal static class ShellOpenWith
    {
        private static class Interop
        {
            /// <summary>Lets the dialog associate the file type with the application chosen ("Always use").</summary>
            public const int OAIF_ALLOW_REGISTRATION = 0x00000001;
            /// <summary>Opens the file once an application is chosen.</summary>
            public const int OAIF_EXEC = 0x00000004;

            /// <summary>HRESULT of a dialog closed without choosing, HRESULT_FROM_WIN32(ERROR_CANCELLED).</summary>
            public const int Cancelled = unchecked((int)0x800704C7);

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            public struct OPENASINFO
            {
                public string pcszFile;
                public string? pcszClass;
                public int oaifInFlags;
            }

            [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
            public static extern int SHOpenWithDialog(IntPtr hwndParent, ref OPENASINFO poainfo);
        }

        /// <summary>
        /// Shows the dialog for <paramref name="path"/> above the active window. Closing it without choosing isn't an
        /// error ; any other failure throws.
        /// </summary>
        public static void Show(string path)
        {
            var info = new Interop.OPENASINFO
            {
                pcszFile = path,
                oaifInFlags = Interop.OAIF_ALLOW_REGISTRATION | Interop.OAIF_EXEC,
            };

            int result = Interop.SHOpenWithDialog(GetOwner(), ref info);
            if (result < 0 && result != Interop.Cancelled)
                Marshal.ThrowExceptionForHR(result);
        }

        private static IntPtr GetOwner()
        {
            Window? owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
                ?? Application.Current?.MainWindow;
            return owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle;
        }
    }
}
