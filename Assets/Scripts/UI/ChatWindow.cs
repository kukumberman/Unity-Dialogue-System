using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class ChatWindow : BaseWindow
{
    public event Action<int> OnChoiceButtonClicked;

    // todo: remove it from here
    public static Func<string, Sprite> LoadSprite;

    private float _delay;
    private Dialogue _dialogue;

    private VisualElement _card;
    private VisualElement _profileImage;
    private Label _txtProfileName;
    private VisualElement _bodyEntriesContainer;
    private VisualElement _choiceEntriesContainer;

    private bool _clickAllowed = true;

    public void Initialize(float delay, Dialogue dialogue)
    {
        _delay = delay;
        _dialogue = dialogue;

        _card = _root.Q<VisualElement>("card");
        _profileImage = _root.Q<VisualElement>("profile-image");
        _txtProfileName = _root.Q<Label>("profile-name");
        _bodyEntriesContainer = _root.Q<VisualElement>("text-container");
        _choiceEntriesContainer = _root.Q<VisualElement>("choices-container");

        Debug.Assert(_card != null);
        Debug.Assert(_profileImage != null);
        Debug.Assert(_txtProfileName != null);
        Debug.Assert(_bodyEntriesContainer != null);
        Debug.Assert(_choiceEntriesContainer != null);
    }

    public override void RegisterCallback() { }

    public override void UnregisterCallback() { }

    public IEnumerator ShowChatCardRoutine()
    {
        _clickAllowed = false;

        var bodyEntries = _bodyEntriesContainer.Children().ToList();

        var elements = new List<VisualElement>();
        elements.Add(_card);
        elements.AddRange(bodyEntries);
        elements.Add(_choiceEntriesContainer);

        foreach (var element in elements)
        {
            WindowBehaviour.ChangeOpacity(element, 0);
        }

        foreach (var element in elements)
        {
            WindowBehaviour.AddAnimatedClass(element);
        }

        yield return null;

        var wait = new WaitForSeconds(_delay);

        _choiceEntriesContainer.RegisterCallbackOnce<TransitionEndEvent>(
            (evt) =>
            {
                evt.StopPropagation();
                _clickAllowed = true;
            },
            TrickleDown.TrickleDown
        );

        foreach (var element in elements)
        {
            yield return wait;
            WindowBehaviour.ChangeOpacity(element, 1);

            element.RegisterCallbackOnce<TransitionEndEvent>(
                (evt) =>
                {
                    evt.StopPropagation();
                    var element = evt.target as VisualElement;
                    WindowBehaviour.RemoveAnimatedClass(element);
                },
                TrickleDown.TrickleDown
            );
        }

        yield return null;

        _choiceEntriesContainer[0].Focus();
    }

    public void DisplayNode(RuntimeNode node)
    {
        Clear();
        CreateNode(node);
    }

    public void Clear()
    {
        var toRemove = new List<VisualElement>();
        toRemove.AddRange(_bodyEntriesContainer.Children());
        toRemove.AddRange(_choiceEntriesContainer.Children());

        for (int i = toRemove.Count - 1; i >= 0; i--)
        {
            var element = toRemove[i];
            element.RemoveFromHierarchy();
            toRemove.RemoveAt(i);
        }
    }

    public void AddMessageWithText(string text)
    {
        var label = CreateLabel(text);
        _bodyEntriesContainer.Add(label);
    }

    public void AddMessageWithSprite(Sprite sprite)
    {
        var element = new VisualElement();

        element.style.unityBackgroundScaleMode = new StyleEnum<ScaleMode>(ScaleMode.StretchToFill);
        element.style.backgroundImage = new StyleBackground(sprite);

        var parentWidth = _bodyEntriesContainer.resolvedStyle.width;
        var aspectRatio = sprite.rect.width / sprite.rect.height;
        var height = parentWidth / aspectRatio;

        element.style.width = new Length(parentWidth, LengthUnit.Pixel);
        element.style.height = new Length(height, LengthUnit.Pixel);

        _bodyEntriesContainer.Add(element);
    }

    public void AddOptions(IList<string> options)
    {
        for (int i = 0, length = options.Count; i < length; i++)
        {
            var button = CreateChoiceButton(options[i], i);
            _choiceEntriesContainer.Add(button);
        }
    }

    private void CreateNode(RuntimeNode node)
    {
        var tag = node.Tags[0];
        var characterName = tag.Split(":")[1];

        GetProfileDisplayData(characterName, out var profileSprite, out var profileText);

        _profileImage.style.backgroundImage = new StyleBackground(profileSprite);
        _txtProfileName.text = profileText;

        for (int i = 0; i < node.BodyElements.Count; i++)
        {
            var element = node.BodyElements[i];

            if (element is TextElement textElement)
            {
                var label = CreateLabel(textElement.Value);
                _bodyEntriesContainer.Add(label);
            }
            else if (element is ImageElement imageElement)
            {
                var visualElement = CreateImage(imageElement);
                _bodyEntriesContainer.Add(visualElement);
            }
            else
            {
                Debug.LogWarning($"Unsupported body element in node with id \"{node.Id}\"");
            }
        }

        for (int i = 0; i < node.Choices.Count; i++)
        {
            var choice = node.Choices[i];
            var button = CreateChoiceButton(choice.Text, i);
            _choiceEntriesContainer.Add(button);
        }
    }

    private void GetProfileDisplayData(
        string characterName,
        out Sprite profileSprite,
        out string profileText
    )
    {
        profileSprite = LoadSprite("");
        profileText = "[Not found]";

        if (_dialogue.CustomData == null)
        {
            return;
        }

        var character = _dialogue.CustomData.Characters.Find(c => c.Id == characterName);

        if (character == null)
        {
            return;
        }

        var loadedSprite = LoadSprite(character.Avatar);
        if (loadedSprite != null)
        {
            profileSprite = loadedSprite;
        }
        profileText = character.Title;
    }

    private static Label CreateLabel(string text)
    {
        var label = new Label();
        label.enableRichText = true;
        label.text = text;

        label.AddToClassList("text-element");

        return label;
    }

    private static VisualElement CreateImage(ImageElement imageElement)
    {
        var sprite = LoadSprite(imageElement.Source);

        var element = new VisualElement();

        element.style.unityBackgroundScaleMode = new StyleEnum<ScaleMode>(ScaleMode.StretchToFill);
        element.style.backgroundImage = new StyleBackground(sprite);

        element.RegisterCallbackOnce<GeometryChangedEvent>(
            (evt) =>
            {
                ApplyDimensions(imageElement, element);
            }
        );

        if (imageElement.Class != null)
        {
            var classList = imageElement.ClassList();
            for (int i = 0; i < classList.Length; i++)
            {
                element.AddToClassList(classList[i]);
            }
        }

        return element;
    }

    private Button CreateChoiceButton(string text, int index)
    {
        var button = new Button(() =>
        {
            if (_clickAllowed)
            {
                OnChoiceButtonClicked?.Invoke(index);
            }
        });

        button.text = text;
        button.AddToClassList("choice-button");

        return button;
    }

    // todo: separate class
    private static void ApplyDimensions(ImageElement imageElement, VisualElement element)
    {
        var sprite = element.style.backgroundImage.value.sprite;
        var rect = sprite.rect;
        var aspectRatio = rect.width / rect.height;

        var selfWidth = element.resolvedStyle.width;
        var selfHeight = element.resolvedStyle.height;

        if (imageElement.HasAttribute("expand-width"))
        {
            if (imageElement.TryGetAttribute("height", out var heightRawValue))
            {
                var height = int.Parse(heightRawValue);
                var width = selfHeight * aspectRatio;
                element.style.width = new StyleLength(new Length(width, LengthUnit.Pixel));
                element.style.height = new StyleLength(new Length(height, LengthUnit.Pixel));
            }
            else
            {
                var height = selfWidth / aspectRatio;
                element.style.width = new StyleLength(new Length(100, LengthUnit.Percent));
                element.style.height = new StyleLength(new Length(height, LengthUnit.Pixel));
            }
        }
        else if (imageElement.HasAttribute("expand-height"))
        {
            if (imageElement.TryGetAttribute("width", out var widthRawValue))
            {
                var width = int.Parse(widthRawValue);
                var height = width / aspectRatio;
                element.style.height = new StyleLength(new Length(height, LengthUnit.Pixel));
                element.style.width = new StyleLength(new Length(width, LengthUnit.Pixel));
            }
            else
            {
                var width = selfHeight * aspectRatio;
                element.style.height = new StyleLength(new Length(100, LengthUnit.Percent));
                element.style.width = new StyleLength(new Length(width, LengthUnit.Pixel));
            }
        }
        else
        {
            if (imageElement.TryGetAttribute("width", out var widthRawValue))
            {
                var width = int.Parse(widthRawValue);
                element.style.width = new StyleLength(new Length(width, LengthUnit.Pixel));
            }
            else
            {
                element.style.width = new StyleLength(new Length(rect.width, LengthUnit.Pixel));
            }

            if (imageElement.TryGetAttribute("height", out var heightRawValue))
            {
                var height = int.Parse(heightRawValue);
                element.style.height = new StyleLength(new Length(height, LengthUnit.Pixel));
            }
            else
            {
                element.style.height = new StyleLength(new Length(rect.height, LengthUnit.Pixel));
            }
        }
    }
}
