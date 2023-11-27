using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Events;

public sealed class YarnCustomDialogueView : MonoBehaviour
{
    public UnityEvent<int> OnOptionSelected;

    [SerializeField]
    private UIDocument _document;

    [SerializeField]
    private bool _isAnimated;

    [SerializeField]
    private float _delay;

    [SerializeField]
    private ChatWindow _chatWindow;

    private VisualElement _root;

    private AssetCache<Sprite> _cachedSprites;

    private DialogueNodeParser _parser = new DialogueNodeParser();

    private ManifestManager _manifestManager;

    private void Awake()
    {
        _cachedSprites = new AssetCache<Sprite>(
            (sprite) =>
            {
                Destroy(sprite.texture);
                Destroy(sprite);
            },
            Array.Empty<LoadedAsset<Sprite>>()
        );

        _root = _document.rootVisualElement;
        _root.Clear();

        _chatWindow.Create(_root);
        _chatWindow.Initialize(_delay, null);

        _chatWindow.SetActive(true);
    }

    private void OnEnable()
    {
        _chatWindow.RegisterCallback();
        _chatWindow.OnChoiceButtonClicked += ChatWindow_OnChoiceButtonClicked;
    }

    private void OnDisable()
    {
        _chatWindow.UnregisterCallback();
        _chatWindow.OnChoiceButtonClicked -= ChatWindow_OnChoiceButtonClicked;
    }

    private void OnDestroy()
    {
        _cachedSprites.Dispose();
    }

    public void Setup(ManifestManager manifestManager)
    {
        _manifestManager = manifestManager;
    }

    public async void ShowNode(
        IEnumerable<string> tags,
        IList<string> messages,
        IList<string> options
    )
    {
        //Debug.Log(tags.GetType()); // list

        // Dima: todo
        // check tags
        // proper way of chat display when sprites are dynamically loaded
        // 1. hide (opacity 0%)
        // 2. load if needed
        // 3. show (opacity 100%)

        _chatWindow.Clear();

        for (int i = 0; i < messages.Count; i++)
        {
            if (messages[i].StartsWith("<") && messages[i].EndsWith(">"))
            {
                if (_parser.ParseHtmlBodyElement(messages[i], out var element))
                {
                    if (element is ImageElement imageElement)
                    {
                        var src = imageElement.Source;

                        if (_cachedSprites.TryGetValue(src, out var sprite))
                        {
                            _chatWindow.AddMessageWithSprite(sprite);
                            continue;
                        }

                        var task = _manifestManager.LoadSpriteAsync(src);
                        var loadedSprite = await task;
                        //await Cysharp.Threading.Tasks.UniTask.Delay(1000);

                        if (loadedSprite.Value != null)
                        {
                            _cachedSprites.TryAdd(loadedSprite);
                            _chatWindow.AddMessageWithSprite(loadedSprite.Value);
                            continue;
                        }
                    }
                }
            }

            _chatWindow.AddMessageWithText(messages[i]);
        }

        _chatWindow.AddOptions(options);

        ShowChatCardAsync();
    }

    private void ChatWindow_OnChoiceButtonClicked(int index)
    {
        OnOptionSelected.Invoke(index);
    }

    private void ShowChatCardAsync()
    {
        if (_isAnimated)
        {
            StartCoroutine(_chatWindow.ShowChatCardRoutine());
        }
    }
}
