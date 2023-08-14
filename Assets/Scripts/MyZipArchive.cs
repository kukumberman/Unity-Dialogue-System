using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

public sealed class MyZipArchiveEntry
{
    public string FullName;
    public byte[] Bytes;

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

    public static MyZipArchive FromBytes(byte[] bytes)
    {
        var instance = new MyZipArchive();

        using (var memoryStream = new MemoryStream())
        {
            memoryStream.Write(bytes);

            using (var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read, false))
            {
                instance._entries = new();
                foreach (var entry in zipArchive.Entries)
                {
                    instance._entries.Add(
                        new MyZipArchiveEntry
                        {
                            FullName = entry.FullName,
                            Bytes = ReadEntryBytes(entry),
                        }
                    );
                }
            }
        }

        return instance;
    }

    public MyZipArchiveEntry FindEntry(string entryName)
    {
        return _entries.Find(entry => entry.FullName == entryName);
    }

    private static byte[] ReadEntryBytes(ZipArchiveEntry entry)
    {
        using (var memoryStream = new MemoryStream())
        {
            using (var stream = entry.Open())
            {
                stream.CopyTo(memoryStream);
                return memoryStream.ToArray();
            }
        }
    }
}
