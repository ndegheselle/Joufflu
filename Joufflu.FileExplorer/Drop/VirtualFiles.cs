using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using IDataObject = System.Windows.IDataObject;
using DataFormats = System.Windows.DataFormats;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace Joufflu.FileExplorer.Drop;

/// <summary>
/// Files dragged without existing on the disk : Outlook attachments and mails, files inside a zip opened in the Windows
/// explorer... The source gives their names (<c>FileGroupDescriptorW</c>) and their contents one by one
/// (<c>FileContents</c>), only readable while the drop is happening.
/// </summary>
public static class VirtualFiles
{
    public const string DescriptorFormat = "FileGroupDescriptorW";
    public const string AnsiDescriptorFormat = "FileGroupDescriptor";
    public const string ContentsFormat = "FileContents";

    /// <summary>Whether the data holds virtual files. Cheap : only checks the formats.</summary>
    public static bool IsPresent(IDataObject data)
        => (data.GetDataPresent(DescriptorFormat) || data.GetDataPresent(AnsiDescriptorFormat))
            && data.GetDataPresent(ContentsFormat);

    /// <summary>
    /// Writes the virtual files into <paramref name="directory"/>, created when missing, and returns the paths of what
    /// is directly in it (a directory of the zip, not each of its files). A name already taken gets a number,
    /// "Report (2).pdf". Must run while the drop is happening, before any <c>await</c>.
    /// </summary>
    public static IReadOnlyList<string> Extract(IDataObject data, string directory)
    {
        IReadOnlyList<VirtualFile> files = ReadDescriptors(data);
        var comData = (ComDataObject)data;
        Directory.CreateDirectory(directory);

        List<string> topLevel = [];
        // The descriptor of a directory comes before its files : its renamed top level name applies to them.
        Dictionary<string, string> renamedRoots = new(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < files.Count; index++)
        {
            VirtualFile file = files[index];
            string? relative = SafeRelativePath(file.Name);
            if (relative == null)
                continue;

            string root = relative.Split(Path.DirectorySeparatorChar)[0];
            // Two attachments can share a name : a file at the top level is never one already seen.
            bool isTopLevelFile = !file.IsDirectory && relative == root;
            if (isTopLevelFile || !renamedRoots.TryGetValue(root, out string? renamedRoot))
            {
                renamedRoot = UniqueName(root, name => File.Exists(Path.Combine(directory, name)) || Directory.Exists(Path.Combine(directory, name)));
                if (!isTopLevelFile)
                    renamedRoots[root] = renamedRoot;
                topLevel.Add(Path.Combine(directory, renamedRoot));
            }

            string path = Path.Combine(directory, renamedRoot + relative[root.Length..]);
            if (file.IsDirectory)
            {
                Directory.CreateDirectory(path);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteContents(comData, index, path);
        }

        return topLevel;
    }

    #region Descriptors

    /// <summary>A virtual file as its descriptor gives it : a relative path, which can be a directory.</summary>
    internal readonly record struct VirtualFile(string Name, bool IsDirectory);

    // Offsets in a FILEDESCRIPTOR : dwFlags, clsid, sizel, pointl, then dwFileAttributes and the times, sizes and name.
    private const int AttributesOffset = 36;
    private const int NameOffset = 72;
    private const int NameLength = 260;
    private const int FD_ATTRIBUTES = 0x4;
    private const int FILE_ATTRIBUTE_DIRECTORY = 0x10;

    private static IReadOnlyList<VirtualFile> ReadDescriptors(IDataObject data)
    {
        bool isUnicode = data.GetDataPresent(DescriptorFormat);
        object? descriptor = data.GetData(isUnicode ? DescriptorFormat : AnsiDescriptorFormat);
        if (descriptor is not MemoryStream stream)
            return [];

        return ParseDescriptors(stream.ToArray(), isUnicode);
    }

    /// <summary>The files a FILEGROUPDESCRIPTOR lists, in the order of their contents.</summary>
    internal static IReadOnlyList<VirtualFile> ParseDescriptors(byte[] bytes, bool isUnicode)
    {
        int recordSize = NameOffset + NameLength * (isUnicode ? 2 : 1);
        int count = BitConverter.ToInt32(bytes, 0);
        Encoding encoding = isUnicode ? Encoding.Unicode : AnsiEncoding();

        List<VirtualFile> files = [];
        for (int index = 0; index < count; index++)
        {
            int offset = sizeof(int) + index * recordSize;
            if (offset + recordSize > bytes.Length)
                break;

            int flags = BitConverter.ToInt32(bytes, offset);
            int attributes = BitConverter.ToInt32(bytes, offset + AttributesOffset);
            string name = encoding.GetString(bytes, offset + NameOffset, recordSize - NameOffset);
            int end = name.IndexOf('\0');
            name = end >= 0 ? name[..end] : name;

            bool isDirectory = (flags & FD_ATTRIBUTES) != 0 && (attributes & FILE_ATTRIBUTE_DIRECTORY) != 0;
            files.Add(new VirtualFile(name, isDirectory));
        }

        return files;
    }

    /// <summary>The ANSI code page of Windows, the one the older descriptor writes its names in.</summary>
    private static Encoding AnsiEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
    }

    /// <summary>
    /// The name given by the source as a path relative to the target, null when nothing is left of it : no drive, no
    /// "..", and the characters Windows refuses in a name replaced by "_".
    /// </summary>
    internal static string? SafeRelativePath(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string[] segments = [.. name
            .Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => new string([.. segment.Select(c => invalid.Contains(c) ? '_' : c)]).Trim())
            .Where(segment => segment.Length > 0 && segment != "." && segment != "..")];

        return segments.Length == 0 ? null : Path.Combine(segments);
    }

    /// <summary>"Report.pdf", then "Report (2).pdf" while <paramref name="isTaken"/>.</summary>
    internal static string UniqueName(string name, Func<string, bool> isTaken)
    {
        if (!isTaken(name))
            return name;

        string bareName = Path.GetFileNameWithoutExtension(name);
        string extension = Path.GetExtension(name);
        for (int number = 2; ; number++)
        {
            string candidate = $"{bareName} ({number}){extension}";
            if (!isTaken(candidate))
                return candidate;
        }
    }

    #endregion

    #region Contents

    /// <summary>Writes the contents of the file at <paramref name="index"/> to <paramref name="path"/>.</summary>
    private static void WriteContents(ComDataObject data, int index, string path)
    {
        var format = new FORMATETC
        {
            cfFormat = (short)DataFormats.GetDataFormat(ContentsFormat).Id,
            dwAspect = DVASPECT.DVASPECT_CONTENT,
            lindex = index,
            ptd = IntPtr.Zero,
            tymed = TYMED.TYMED_ISTREAM | TYMED.TYMED_ISTORAGE | TYMED.TYMED_HGLOBAL,
        };

        data.GetData(ref format, out STGMEDIUM medium);
        try
        {
            switch (medium.tymed)
            {
                case TYMED.TYMED_HGLOBAL:
                    WriteGlobal(medium.unionmember, path);
                    break;
                case TYMED.TYMED_ISTREAM:
                    WriteStream((IStream)Marshal.GetObjectForIUnknown(medium.unionmember), path);
                    break;
                case TYMED.TYMED_ISTORAGE:
                    // An Outlook mail : a compound file, saved as a .msg.
                    WriteStorage((Interop.IStorage)Marshal.GetObjectForIUnknown(medium.unionmember), path);
                    break;
                default:
                    throw new NotSupportedException($"The contents of \"{Path.GetFileName(path)}\" come in an unsupported form ({medium.tymed}).");
            }
        }
        finally
        {
            Interop.ReleaseStgMedium(ref medium);
        }
    }

    private static void WriteGlobal(IntPtr global, string path)
    {
        IntPtr pointer = Interop.GlobalLock(global);
        try
        {
            byte[] bytes = new byte[(int)Interop.GlobalSize(global)];
            Marshal.Copy(pointer, bytes, 0, bytes.Length);
            File.WriteAllBytes(path, bytes);
        }
        finally
        {
            Interop.GlobalUnlock(global);
        }
    }

    private static void WriteStream(IStream stream, string path)
    {
        byte[] buffer = new byte[81920];
        IntPtr read = Marshal.AllocHGlobal(sizeof(int));
        try
        {
            using FileStream file = File.Create(path);
            while (true)
            {
                stream.Read(buffer, buffer.Length, read);
                int count = Marshal.ReadInt32(read);
                if (count == 0)
                    break;

                file.Write(buffer, 0, count);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(read);
            Marshal.ReleaseComObject(stream);
        }
    }

    private static void WriteStorage(Interop.IStorage storage, string path)
    {
        Interop.IStorage? file = null;
        try
        {
            Marshal.ThrowExceptionForHR(Interop.StgCreateDocfile(path, Interop.STGM_CREATE_READWRITE_EXCLUSIVE, 0, out file));
            storage.CopyTo(0, IntPtr.Zero, IntPtr.Zero, file);
            file.Commit(0);
        }
        finally
        {
            if (file != null)
                Marshal.ReleaseComObject(file);
            Marshal.ReleaseComObject(storage);
        }
    }

    private static class Interop
    {
        /// <summary>STGM_CREATE | STGM_READWRITE | STGM_SHARE_EXCLUSIVE.</summary>
        public const uint STGM_CREATE_READWRITE_EXCLUSIVE = 0x1012;

        /// <summary>
        /// The structured storage of a compound file. Every method is declared, in the order of the interface, for the
        /// slots to match ; only <see cref="CopyTo"/> and <see cref="Commit"/> are called.
        /// </summary>
        [ComImport]
        [Guid("0000000B-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IStorage
        {
            void CreateStream();
            void OpenStream();
            void CreateStorage();
            void OpenStorage();
            void CopyTo(int ciidExclude, IntPtr rgiidExclude, IntPtr snbExclude, IStorage pstgDest);
            void MoveElementTo();
            void Commit(int grfCommitFlags);
            void Revert();
            void EnumElements();
            void DestroyElement();
            void RenameElement();
            void SetElementTimes();
            void SetClass();
            void SetStateBits();
            void Stat();
        }

        [DllImport("ole32.dll", CharSet = CharSet.Unicode)]
        public static extern int StgCreateDocfile(string pwcsName, uint grfMode, uint reserved, out IStorage ppstgOpen);

        [DllImport("ole32.dll")]
        public static extern void ReleaseStgMedium(ref STGMEDIUM pmedium);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("kernel32.dll")]
        public static extern UIntPtr GlobalSize(IntPtr hMem);
    }

    #endregion
}
