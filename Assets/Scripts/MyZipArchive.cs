using System.Collections.Generic;
using System.IO;
using System.Text;

public sealed class MyZipArchiveEntry
{
    public string FullName;
    public byte[] Bytes;
    public int ExternalAttributes;

    public bool IsDirectory
    {
        get
        {
            // https://stackoverflow.com/questions/40223451/how-to-tell-if-a-ziparchiveentry-is-directory
            var lowerByte = (byte)(ExternalAttributes & 0x00FF);
            var attributes = (FileAttributes)lowerByte;
            return attributes.HasFlag(FileAttributes.Directory);
        }
    }

    public override string ToString()
    {
        return FullName;
    }

    public string GetText()
    {
        return Encoding.UTF8.GetString(Bytes);
    }
}

public sealed class MyZipArchive
{
    private List<MyZipArchiveEntry> _entries;

    public List<MyZipArchiveEntry> Entries => _entries;

    public MyZipArchive()
    {
        _entries = new List<MyZipArchiveEntry>();
    }

    public static MyZipArchive FromBytes(byte[] bytes)
    {
        return new ZipFactorySharpZipLib().CreateFromBytes(bytes);
    }

    public MyZipArchiveEntry FindEntry(string entryName)
    {
        return _entries.Find(entry => entry.FullName == entryName);
    }

    public static byte[] ReadBytesFromStream(Stream stream)
    {
        using (var memoryStream = new MemoryStream())
        {
            stream.CopyTo(memoryStream);
            return memoryStream.ToArray();
        }
    }
}
