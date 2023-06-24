using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class DialogueLoader : MonoBehaviour
{
    public event Action OnDialogueLoaded;

    [SerializeField]
    [DialogueStoryDropdown]
    private string _storyName;

    [SerializeField]
    private bool _overrideStartNode;

    [SerializeField]
    private string _overridenStartNodeId;

    [SerializeField]
    [DialogueNodeDropdown(nameof(_dialogue))]
    private string _debugJumpNodeId;

    private Manifest _manifest;
    private Dialogue _dialogue;

    private Sprite _undefinedSprite;

    private List<Sprite> _loadedSprites = new();

    public Dialogue ActiveDialogue => _dialogue;

    private void Awake()
    {
        // todo: move to other class
        CreateErrorSprite();
        ChatWindow.UndefinedSprite = _undefinedSprite;
        ChatWindow.LoadSprite = LoadSprite;
    }

    private void Start()
    {
        LoadDialogue();

        if (_overrideStartNode)
        {
            NavigateToNode(_overridenStartNodeId);
        }
        else
        {
            NavigateToNode(_dialogue.StartNodeId);
        }
    }

    private void OnDestroy()
    {
        DestroyImmediate(_undefinedSprite.texture);

        for (int i = _loadedSprites.Count - 1; i >= 0; i--)
        {
            DestroyImmediate(_loadedSprites[i].texture);
        }
    }

    private void CreateErrorSprite()
    {
        var texture = new Texture2D(100, 100);
        var colors = new Color32[texture.width * texture.height];
        Array.Fill(colors, Color.magenta);
        texture.SetPixels32(colors);
        texture.Apply();
        _undefinedSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );
    }

    private void LoadDialogue()
    {
        var pathToManifest = ResolveManifestFullPath(_storyName);
        if (!File.Exists(pathToManifest))
        {
            // todo: custom error
            throw new Exception($"Manifest not found at {pathToManifest}");
        }

        _manifest = new Manifest();
        _manifest.LoadFromFile(pathToManifest);
        Debug.Log(_manifest.Data.Name);

        var pathToDialogueJson = _manifest.ResolvePath(_manifest.Data.PathToDialogue);
        if (!File.Exists(pathToDialogueJson))
        {
            // todo: custom error
            throw new Exception($"Dialogue not found at {pathToDialogueJson}");
        }

        var json = File.ReadAllText(pathToDialogueJson);

        var parser = new DialogueNodeParser();
        parser.DefineElementFactory("x-img", () => new ImageElement());

        var reader = new DialogueReader(parser);
        _dialogue = reader.Read(json);

        OnDialogueLoaded?.Invoke();
    }

    private static string ResolveManifestFullPath(string storyName)
    {
        var path = Path.Combine(Application.dataPath, "..", "stories", storyName, "manifest.json");
        return Path.GetFullPath(path);
    }

    // todo: move to other class
    private Sprite LoadSprite(ImageElement imageElement)
    {
        if (imageElement.LocationType == ImageLocationType.Resource)
        {
            return Resources.Load<Sprite>(imageElement.Source);
        }
        else if (imageElement.LocationType == ImageLocationType.File)
        {
            // todo: texture cache for each "imageElement.Source"
            var pathToTexture = _manifest.ResolvePath(
                _manifest.Data.PathToImages,
                imageElement.Source
            );
            if (!File.Exists(pathToTexture))
            {
                Debug.LogWarning($"File not found at {pathToTexture}");
                return null;
            }

            var bytes = File.ReadAllBytes(pathToTexture);
            var texture = new Texture2D(1, 1);
            if (!texture.LoadImage(bytes, true))
            {
                Debug.LogWarning($"Failed to load texture at {pathToTexture}");
                return null;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
            _loadedSprites.Add(sprite);
            return sprite;
        }
        else
        {
            Debug.LogWarning($"Unknown image location type {imageElement.LocationType}");
            return null;
        }
    }

    public bool NavigateToNode(string id)
    {
        if (!_dialogue.TryJumpTo(id, out var _, out var jumpStatus))
        {
            Debug.LogError($"Failed to jump to node with id \"{id}\", reason - {jumpStatus}");
            return false;
        }

        return true;
    }

    [ContextMenu(nameof(DebugJumpToNode))]
    private void DebugJumpToNode()
    {
        NavigateToNode(_debugJumpNodeId);
    }
}
