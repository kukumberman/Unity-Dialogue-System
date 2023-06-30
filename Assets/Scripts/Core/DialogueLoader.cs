using System;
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

    private Dialogue _dialogue;

    private Sprite _undefinedSprite;

    private ManifestManager _manifestManager;
    private AssetCache<Sprite> _spriteCache;

    public Dialogue ActiveDialogue => _dialogue;

    private void Awake()
    {
        // todo: move to other class
        CreateErrorSprite();
        ChatWindow.UndefinedSprite = _undefinedSprite;
        ChatWindow.LoadSprite = GetSprite;
    }

    private async void Start()
    {
        _manifestManager = new();
        _dialogue = await _manifestManager.LoadStory(_storyName);
        _spriteCache = await _manifestManager.PreloadImages(_dialogue);

        OnDialogueLoaded?.Invoke();

        NavigateToEntryNode();
    }

    private void OnDestroy()
    {
        DestroyImmediate(_undefinedSprite.texture);
        _spriteCache.Dispose();
    }

    private void NavigateToEntryNode()
    {
        if (_overrideStartNode)
        {
            NavigateToNode(_overridenStartNodeId);
        }
        else
        {
            NavigateToNode(_dialogue.StartNodeId);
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

    // todo: move to other class
    private Sprite GetSprite(ImageElement imageElement)
    {
        if (imageElement.LocationType == ImageLocationType.Resource)
        {
            return Resources.Load<Sprite>(imageElement.Source);
        }
        else if (imageElement.LocationType == ImageLocationType.File)
        {
            if (
                _spriteCache.TryGetValue(
                    _manifestManager.ResolveImageFullPath(imageElement.Source),
                    out var sprite
                )
            )
            {
                return sprite;
            }
            return null;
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
