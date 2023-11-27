using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Cysharp.Threading.Tasks;
#if UNITY_WEBGL
using System.Runtime.InteropServices;
#endif

public sealed class ManifestManager
{
#if UNITY_WEBGL
    [DllImport("__Internal")]
    private extern static string WEBGL_getQueryParam(string name);
#endif

    private MyZipArchive _zipArchive;
    private Manifest _manifest;

    private IPathResolver _pathResolver = null;
    private IResourceLoader _loader = null;

    private SvgRuntimeFactoryBehaviour _svg;

    public ManifestManager()
    {
        _svg = UnityEngine.Object.FindObjectOfType<SvgRuntimeFactoryBehaviour>();

        Setup();
    }

    public static string BasePath()
    {
        // android - jar:file:///data/app/com.company.product/base.apk!/assets
        // webgl - http://127.0.0.1:5500/StreamingAssets
        return System.IO.Path.Combine(Application.streamingAssetsPath, "stories");
    }

    private void Setup()
    {
        if (
            Application.platform == RuntimePlatform.WindowsPlayer
            || Application.platform == RuntimePlatform.WindowsEditor
        )
        {
            _pathResolver = new FilePathResolver(BasePath());
            _loader = new FileLoader();
        }
        else if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            _pathResolver = new WebPathResolver(BasePath());
            _loader = new WebResourceLoader();
        }
        else if (Application.platform == RuntimePlatform.Android)
        {
            _pathResolver = new AndroidPathResolver(BasePath());
            _loader = new WebResourceLoader();
        }
        else
        {
            throw new Exception($"Unsupported platform - {Application.platform}");
        }
    }

    public async UniTask<Dialogue> LoadStory(string storyName)
    {
        // Dima:
        // if app is running in webgl and url contains query parameter "zipUrl",
        // then ignore "storyName" and download from given parameter

#if UNITY_WEBGL
        var debugZipUrl = "";
        var zipUrl = Application.isEditor ? debugZipUrl : WEBGL_getQueryParam("zipUrl");
        if (zipUrl != "")
        {
            return await LoadStoryFromHttpUrlAsZip(zipUrl);
        }
#endif
        if (storyName.EndsWith(".zip"))
        {
            return await LoadStoryFromZip(storyName);
        }

        return await LoadStoryFromFile(storyName);
    }

    private async UniTask<Dialogue> LoadStoryFromZip(string storyName)
    {
        var pathToZip = _pathResolver.ResolveRelativePathToManifest(
            _pathResolver.ResolveManifestPath(storyName),
            ""
        );
        await _loader.DownloadBytesAsync(pathToZip);

        return CreateDialogueFromZipBytes(_loader.Data);
    }

    private async UniTask<Dialogue> LoadStoryFromFile(string storyName)
    {
        var pathToManifest = _pathResolver.ResolveManifestPath(storyName);
        await _loader.DownloadBytesAsync(pathToManifest);
        if (!_loader.Ok())
        {
            // todo: custom error
            throw new Exception($"Failed to load manifest at {pathToManifest}");
        }

        var manifestJson = _loader.Text();

        _manifest = new Manifest(pathToManifest);
        _manifest.LoadFromJson(manifestJson);
        Debug.Log(_manifest.Data.Name);

        var pathToDialogueTextAsset = _pathResolver.ResolveRelativePathToManifest(
            pathToManifest,
            _manifest.Data.PathToDialogue
        );
        await _loader.DownloadBytesAsync(pathToDialogueTextAsset);
        if (!_loader.Ok())
        {
            // todo: custom error
            throw new Exception($"Failed to load dialogue at {pathToDialogueTextAsset}");
        }

        var dialogueText = _loader.Text();

        return CreateDialogueFromText(dialogueText, pathToDialogueTextAsset);
    }

    private async UniTask<Dialogue> LoadStoryFromHttpUrlAsZip(string url)
    {
        var httpClient = new WebResourceLoader();
        await httpClient.DownloadBytesAsync(url);

        return CreateDialogueFromZipBytes(httpClient.Data);
    }

    private Dialogue CreateDialogueFromZipBytes(byte[] bytes)
    {
        // todo: crash on android
        _zipArchive = MyZipArchive.FromBytes(bytes);
        _manifest = new Manifest("not_used");

        var manifestEntry = FindZipEntry(_zipArchive, "manifest.json");
        if (manifestEntry == null)
        {
            // todo: custom error
            throw new Exception($"Failed to load manifest from zip");
        }

        _manifest.LoadFromJson(manifestEntry.GetText());

        // todo: read more at "ResolveImageFullPath"
        if (_manifest.Data.PathToDialogue.StartsWith("./"))
        {
            _manifest.Data.PathToDialogue = _manifest.Data.PathToDialogue[2..];
        }

        var dialogueEntry = FindZipEntry(_zipArchive, _manifest.Data.PathToDialogue);
        if (dialogueEntry == null)
        {
            // todo: custom error
            throw new Exception($"Failed to load dialogue from zip");
        }

        var dialogueText = dialogueEntry.GetText();
        return CreateDialogueFromText(dialogueText, _manifest.Data.PathToDialogue);
    }

    private Dialogue CreateDialogueFromText(string dialogueText, string pathToDialogueTextAsset)
    {
        var parser = new DialogueNodeParser();
        parser.DefineElementFactory("x-img", () => new ImageElement());

        var reader = new DialogueReader(parser);

        var fileExtension = pathToDialogueTextAsset.Substring(
            pathToDialogueTextAsset.LastIndexOf(".")
        );

        if (fileExtension == ".json")
        {
            return reader.FromJson(dialogueText);
        }

        if (fileExtension == ".twee" || fileExtension == ".tw")
        {
            return reader.FromTwee(dialogueText);
        }

        if (fileExtension == ".yarn")
        {
            return reader.FromYarn(dialogueText);
        }

        throw new Exception($"Unsupported story file format with extension {fileExtension}");
    }

    public string ResolveImageFullPath(string source)
    {
        if (_zipArchive != null)
        {
            // todo:
            // handle case when "source" is just an image filename like "image.png"
            // but image exists in relative folder like "./" + "./images" + "image.png"
            return source;
        }

        return _pathResolver.ResolveRelativePathToManifest(
            _manifest.PathToManifest,
            _manifest.Data.PathToImages,
            source
        );
    }

    public async UniTask<AssetCache<Sprite>> PreloadImages(Dialogue dialogue)
    {
        var imageSources = new List<string>();

        var imageElements = new List<ImageElement>();

        foreach (var node in dialogue.Nodes)
        {
            foreach (var element in node.BodyElements)
            {
                if (element is ImageElement imageElement)
                {
                    imageElements.Add(imageElement);
                }
            }
        }

        if (dialogue.CustomData != null)
        {
            imageSources.AddRange(dialogue.CustomData.Characters.Select(c => c.Avatar));
            imageSources.AddRange(
                dialogue.CustomData.Quizzes.SelectMany(q => q.Entries.Select(e => e.ImageSource))
            );
        }

        imageSources.AddRange(imageElements.Select(element => element.Source));
        var uniqueImages = new HashSet<string>(imageSources).ToArray();

        var spriteResources = await UniTask.WhenAll(uniqueImages.Select(LoadSpriteAsync));
        var cache = new AssetCache<Sprite>(
            (sprite) =>
            {
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            },
            spriteResources
        );

        return cache;
    }

    private async UniTask<LoadedAsset<Sprite>> LoadSpriteAsync(string source)
    {
        var asset = new LoadedAsset<Sprite>
        {
            Source = source,
            FullPath = ResolveImageFullPath(source),
            Value = null,
        };

        bool result;
        byte[] bytes;

        if (_zipArchive != null)
        {
            var imageEntry = FindZipEntry(_zipArchive, asset.FullPath);
            result = imageEntry != null;
            bytes = imageEntry != null ? imageEntry.Bytes : null;
        }
        else
        {
            await _loader.DownloadBytesAsync(asset.FullPath);
            result = _loader.Ok();
            bytes = _loader.Data;
        }

        if (!result)
        {
            Debug.LogWarning($"Failed to load texture at {asset.FullPath}");
            return asset;
        }

        var texture = CreateTexture(asset.FullPath, bytes);
        if (texture == null)
        {
            Debug.LogWarning($"Failed to create texture from {asset.FullPath}");
            return asset;
        }

        var sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );
        asset.Value = sprite;
        return asset;
    }

    private Texture2D CreateTexture(string fullPath, byte[] bytes)
    {
        if (fullPath.EndsWith(".svg") && _svg != null)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(fullPath);
            return _svg.CreateFromBytes(bytes, name);
        }

        var texture = new Texture2D(1, 1);
        if (texture.LoadImage(bytes, true))
        {
            return texture;
        }

        return null;
    }

    private static MyZipArchiveEntry FindZipEntry(MyZipArchive zipArchive, string name)
    {
        var entry = zipArchive.FindEntry(name);

        if (entry != null)
        {
            return entry;
        }

        if (zipArchive.Entries[0].IsDirectory)
        {
            var path = zipArchive.Entries[0].FullName + name;
            return zipArchive.FindEntry(path);
        }

        return null;
    }
}
