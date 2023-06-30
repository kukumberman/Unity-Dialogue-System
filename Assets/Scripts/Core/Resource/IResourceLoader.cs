using System.IO;
using System.Text;
using UnityEngine.Networking;
using Cysharp.Threading.Tasks;

public interface IResourceLoader
{
    UnityWebRequest.Result Result { get; }

    byte[] Data { get; }

    string Text()
    {
        return Encoding.UTF8.GetString(Data);
    }

    bool Ok()
    {
        return Result == UnityWebRequest.Result.Success;
    }

    UniTask DownloadBytesAsync(string path);
}

public sealed class FileLoader : IResourceLoader
{
    public UnityWebRequest.Result Result { get; private set; }

    public byte[] Data { get; private set; }

    public async UniTask DownloadBytesAsync(string path)
    {
        try
        {
            Data = await File.ReadAllBytesAsync(path);
            Result = UnityWebRequest.Result.Success;
        }
        catch
        {
            Result = UnityWebRequest.Result.ConnectionError;
            Data = null;
        }
    }
}

public sealed class WebResourceLoader : IResourceLoader
{
    public UnityWebRequest.Result Result { get; private set; }

    public byte[] Data { get; private set; }

    public async UniTask DownloadBytesAsync(string path)
    {
        var request = UnityWebRequest.Get(path);
        try
        {
            await request.SendWebRequest();
            Data = request.downloadHandler.data;
            Result = request.result;
        }
        catch
        {
            Result = request.result;
            Data = null;
        }
    }
}
