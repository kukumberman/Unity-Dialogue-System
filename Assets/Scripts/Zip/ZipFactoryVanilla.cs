using System.IO;
using System.IO.Compression;

public sealed class ZipFactoryVanilla : IZipFactory
{
    public MyZipArchive CreateFromBytes(byte[] bytes)
    {
        var instance = new MyZipArchive();

        using var memoryStream = new MemoryStream();
        memoryStream.Write(bytes);

        using var zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read, false);
        foreach (var entry in zipArchive.Entries)
        {
            using var stream = entry.Open();

            instance.Entries.Add(
                new MyZipArchiveEntry
                {
                    FullName = entry.FullName,
                    Bytes = MyZipArchive.ReadBytesFromStream(stream),
                    ExternalAttributes = entry.ExternalAttributes
                }
            );
        }

        return instance;
    }
}
