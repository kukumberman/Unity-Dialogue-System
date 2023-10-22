using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class QuizWindow : BaseWindow
{
    private const string CORRECT_OPTION_FORMAT = "{0} *";
    private const string YES = "YES";
    private const string NO = "NO";

    public event Action OnYesButtonClicked;
    public event Action OnNoButtonClicked;

    private float _delay;
    private bool _displayCorrectOption;

    private VisualElement _quizImage;
    private VisualElement _voteButtonsContainer;
    private Button _btnYes;
    private Button _btnNo;
    private Label _labelQueueCount;

    private bool _clickAllowed = true;

    public void Initialize(float delay, bool displayCorrectOption)
    {
        _delay = delay;
        _displayCorrectOption = displayCorrectOption;

        _quizImage = _root.Q<VisualElement>("image");
        _voteButtonsContainer = _root.Q<VisualElement>("vote-button-container");
        _btnYes = _voteButtonsContainer.Q<Button>("button-yes");
        _btnNo = _voteButtonsContainer.Q<Button>("button-no");
        _labelQueueCount = _root.Q<Label>("label-queue-count");

        Debug.Assert(_quizImage != null);
        Debug.Assert(_voteButtonsContainer != null);
        Debug.Assert(_btnYes != null);
        Debug.Assert(_btnNo != null);
        Debug.Assert(_labelQueueCount != null);
    }

    public override void RegisterCallback()
    {
        _btnYes.RegisterCallback<ClickEvent>(YesButtonClickHandler);
        _btnNo.RegisterCallback<ClickEvent>(NoButtonClickHandler);
    }

    public override void UnregisterCallback()
    {
        _btnYes.UnregisterCallback<ClickEvent>(YesButtonClickHandler);
        _btnNo.UnregisterCallback<ClickEvent>(NoButtonClickHandler);
    }

    public void Display(Sprite sprite, string bottomText, bool status)
    {
        _quizImage.style.backgroundImage = new StyleBackground(sprite);
        _labelQueueCount.text = bottomText;
        _btnYes.text = _displayCorrectOption && status ? string.Format(CORRECT_OPTION_FORMAT, YES) : YES;
        _btnNo.text = _displayCorrectOption && !status ? string.Format(CORRECT_OPTION_FORMAT, NO) : NO;
    }

    public IEnumerator ShowQuizCardRoutine()
    {
        _clickAllowed = false;

        var elements = new List<VisualElement>();
        elements.Add(_quizImage);
        elements.Add(_labelQueueCount);
        elements.Add(_voteButtonsContainer);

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

        _voteButtonsContainer.RegisterCallbackOnce<TransitionEndEvent>(
            (evt) =>
            {
                evt.StopPropagation();
                _clickAllowed = true;
            }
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
                }
            );
        }
    }

    private void NoButtonClickHandler(ClickEvent evt)
    {
        if (_clickAllowed)
        {
            OnNoButtonClicked?.Invoke();
        }
    }

    private void YesButtonClickHandler(ClickEvent evt)
    {
        if (_clickAllowed)
        {
            OnYesButtonClicked?.Invoke();
        }
    }
}
