using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class QuizWindow : BaseWindow
{
    public event Action OnYesButtonClicked;
    public event Action OnNoButtonClicked;

    private float _delay;

    private VisualElement _quizImage;
    private VisualElement _voteButtonsContainer;
    private Button _btnYes;
    private Button _btnNo;
    private Label _labelQueueCount;

    public void Initialize(float delay)
    {
        _delay = delay;

        _quizImage = _root.Q<VisualElement>("image");
        _voteButtonsContainer = _root.Q<VisualElement>("vote-button-container");
        _btnYes = _voteButtonsContainer.Q<Button>("button-yes");
        _btnNo = _voteButtonsContainer.Q<Button>("button-no");
        _labelQueueCount = _root.Q<Label>("label-queue-count");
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

    public IEnumerator ShowQuizCardRoutine()
    {
        UIElementsExtensions.ChangeOpacity(_quizImage, 0);
        UIElementsExtensions.ChangeOpacity(_voteButtonsContainer, 0);
        UIElementsExtensions.ChangeOpacity(_labelQueueCount, 0);

        var wait = new WaitForSeconds(_delay);

        yield return wait;
        UIElementsExtensions.ChangeOpacity(_quizImage, 1);

        yield return wait;
        UIElementsExtensions.ChangeOpacity(_voteButtonsContainer, 1);

        yield return wait;
        UIElementsExtensions.ChangeOpacity(_labelQueueCount, 1);
    }

    private void NoButtonClickHandler(ClickEvent evt)
    {
        OnNoButtonClicked?.Invoke();
    }

    private void YesButtonClickHandler(ClickEvent evt)
    {
        OnYesButtonClicked?.Invoke();
    }
}
