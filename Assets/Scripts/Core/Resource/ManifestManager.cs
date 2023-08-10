using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Cysharp.Threading.Tasks;

public sealed class ManifestManager
{
    private Manifest _manifest;

    private IPathResolver _pathResolver = null;
    private IResourceLoader _loader = null;

    public ManifestManager()
    {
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

        throw new Exception($"Unsupported story file format with extension {fileExtension}");
    }

    public string ResolveImageFullPath(string source)
    {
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

        await _loader.DownloadBytesAsync(asset.FullPath);

        if (!_loader.Ok())
        {
            Debug.LogWarning($"Failed to load texture at {asset.FullPath}");
            return asset;
        }

        var texture = new Texture2D(1, 1);
        if (!texture.LoadImage(_loader.Data, true))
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
}
