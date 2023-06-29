using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class DialogueView : MonoBehaviour
{
    private static readonly string QUIZ_STATUS_SUCCESS = "success";
    private static readonly string QUIZ_STATUS_FAILED = "failed";

    [SerializeField]
    private UIDocument _document;

    [SerializeField]
    private bool _isAnimated;

    [SerializeField]
    private float _delay;

    [SerializeField]
    private DialogueLoader _dialogueManager;

    [SerializeField]
    private ChatWindow _chatWindow;

    [SerializeField]
    private QuizWindow _quizWindow;

    private List<BaseWindow> _windows = new();

    private string _quizId;

    private void Awake()
    {
        _dialogueManager.OnDialogueLoaded += DialogueManager_OnDialogueLoaded;

        _windows.Add(_chatWindow);
        _windows.Add(_quizWindow);
    }

    private void DialogueManager_OnDialogueLoaded()
    {
        var dialogue = _dialogueManager.ActiveDialogue;
        dialogue.OnTransitionToNode += Dialogue_OnTransitionToNode;
        CreateWindows(dialogue);
    }

    private void CreateWindows(Dialogue dialogue)
    {
        var root = _document.rootVisualElement;
        root.Clear();

        _chatWindow.Create(root);
        _chatWindow.Initialize(_delay, dialogue);
        _chatWindow.RegisterCallback();
        _chatWindow.OnChoiceButtonClicked += ChatWindow_OnChoiceButtonClicked;

        _quizWindow.Create(root);
        _quizWindow.Initialize(_delay);
        _quizWindow.RegisterCallback();
        _quizWindow.OnYesButtonClicked += QuizWindow_OnYesButtonClicked;
        _quizWindow.OnNoButtonClicked += QuizWindow_OnNoButtonClicked;
    }

    private void SwitchToWindow(BaseWindow window)
    {
        for (int i = 0, length = _windows.Count; i < length; i++)
        {
            var active = _windows[i] == window;
            _windows[i].SetActive(active);
        }
    }

    private void ShowChatCardAsync()
    {
        if (_isAnimated)
        {
            StartCoroutine(_chatWindow.ShowChatCardRoutine());
        }
    }

    private void ShowQuizCardAsync()
    {
        if (_isAnimated)
        {
            StartCoroutine(_quizWindow.ShowQuizCardRoutine());
        }
    }

    private void NavigateToChatAfterQuiz(string status)
    {
        _dialogueManager.NavigateToNode($"quiz {_quizId} {status}");
    }

    private void ChatWindow_OnChoiceButtonClicked(string id)
    {
        _dialogueManager.NavigateToNode(id);
    }

    private void QuizWindow_OnYesButtonClicked()
    {
        // todo: quiz list navigation
        NavigateToChatAfterQuiz(QUIZ_STATUS_SUCCESS);
    }

    private void QuizWindow_OnNoButtonClicked()
    {
        // todo: quiz list navigation
        NavigateToChatAfterQuiz(QUIZ_STATUS_FAILED);
    }

    private void Dialogue_OnTransitionToNode(RuntimeNode node)
    {
        var firstTag = node.Tags[0];

        if (firstTag.StartsWith("chat:"))
        {
            SwitchToWindow(_chatWindow);
            _chatWindow.DisplayNode(node);
            ShowChatCardAsync();
        }
        else if (firstTag == "quiz")
        {
            _quizId = node.Id.Split(" ")[1];
            SwitchToWindow(_quizWindow);
            ShowQuizCardAsync();
        }
        else
        {
            Debug.LogWarning(
                $"Unknown tag \"{firstTag}\" when transition to node with id \"{node.Id}\""
            );
        }
    }
}
