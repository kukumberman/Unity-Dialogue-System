using System.IO;
using Unity.SharpZipLib.Zip;

public sealed class ZipFactorySharpZipLib : IZipFactory
{
    public MyZipArchive CreateFromBytes(byte[] bytes)
    {
        var instance = new MyZipArchive();

        using var memoryStream = new MemoryStream();
        memoryStream.Write(bytes);

        using var zipFile = new ZipFile(memoryStream, false);
        foreach (ZipEntry entry in zipFile)
        {
            using var stream = zipFile.GetInputStream(entry);

            instance.Entries.Add(
                new MyZipArchiveEntry
                {
                    FullName = entry.Name,
                    Bytes = MyZipArchive.ReadBytesFromStream(stream),
                    ExternalAttributes = entry.ExternalFileAttributes
                }
            );
        }

        return instance;
    }
}
