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
    private bool _overrideQuizResult;

    [SerializeField]
    private bool _overridenQuizResult;

    [SerializeField]
    private DialogueLoader _dialogueManager;

    [SerializeField]
    private ChatWindow _chatWindow;

    [SerializeField]
    private QuizWindow _quizWindow;

    private VisualElement _root;
    private List<BaseWindow> _windows = new();

    private Quiz _quiz;
    private List<QuizEntry> _quizEntries;
    private List<bool> _quizAnswers;

    private void Awake()
    {
        _root = _document.rootVisualElement;
        _root.Clear();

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
        _chatWindow.Create(_root);
        _chatWindow.Initialize(_delay, dialogue);
        _chatWindow.RegisterCallback();
        _chatWindow.OnChoiceButtonClicked += ChatWindow_OnChoiceButtonClicked;

        _quizWindow.Create(_root);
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

    private void ShowNextQuizEntry()
    {
        var entry = _quizEntries[_quizAnswers.Count];
        var sprite = ChatWindow.LoadSprite(entry.ImageSource);

        var n1 = _quizAnswers.Count + 1;
        var n2 = _quizEntries.Count;
        var bottomText = $"{n1} / {n2}";
        _quizWindow.Display(sprite, bottomText, entry.Status);
        ShowQuizCardAsync();
    }

    private void HandleQuizAnswer(bool userAnswer)
    {
        _quizAnswers.Add(userAnswer);

        if (_quizAnswers.Count < _quizEntries.Count)
        {
            ShowNextQuizEntry();
        }
        else
        {
            var correct = _overrideQuizResult ? _overridenQuizResult : CompareQuizAnswers();
            var status = correct ? QUIZ_STATUS_SUCCESS : QUIZ_STATUS_FAILED;

            string[] formats = new string[] { "{0} {1}", "{0}_{1}", };
            for (int i = 0; i < formats.Length; i++)
            {
                var nextNodeId = string.Format(formats[i], _quiz.Id, status);
                if (_dialogueManager.ActiveDialogue.TryGetNode(nextNodeId, out var _))
                {
                    _dialogueManager.NavigateToNode(nextNodeId);
                    return;
                }
            }

            // yarn raw node is mostly empty except id field
            var currentRawNode = _dialogueManager.ActiveDialogue.RawNodes.Find(
                node => node.Id == _dialogueManager.ActiveDialogue.CurrentNodeId
            );
            var ids = currentRawNode.Text.Split('\n');
            var nodeId = ids[correct ? 0 : 1];
            nodeId = nodeId.Trim();
            _dialogueManager.NavigateToNode(nodeId);
        }
    }

    private void ChatWindow_OnChoiceButtonClicked(int index)
    {
        _dialogueManager.ActiveDialogue.TryGetNode(
            _dialogueManager.ActiveDialogue.CurrentNodeId,
            out var currentNode
        );
        var option = currentNode.Choices[index];
        _dialogueManager.NavigateToNode(option.Next);
    }

    private void QuizWindow_OnYesButtonClicked()
    {
        HandleQuizAnswer(true);
    }

    private void QuizWindow_OnNoButtonClicked()
    {
        HandleQuizAnswer(false);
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
            _quiz = _dialogueManager.ActiveDialogue.CustomData.Quizzes.Find(q => q.Id == node.Id);
            _quizEntries = new(_quiz.Entries);
            _quizAnswers = new();

            if (_quiz.Randomize)
            {
                var seed = (int)System.DateTime.Now.Ticks;
                _quizEntries.Shuffle(seed);
            }

            SwitchToWindow(_quizWindow);
            ShowNextQuizEntry();
        }
        else
        {
            Debug.LogWarning(
                $"Unknown tag \"{firstTag}\" when transition to node with id \"{node.Id}\""
            );
        }
    }

    private bool CompareQuizAnswers()
    {
        if (_quizAnswers.Count < _quizEntries.Count)
        {
            return false;
        }

        var correct = true;

        for (int i = 0; i < _quizEntries.Count; i++)
        {
            if (_quizAnswers[i] != _quizEntries[i].Status)
            {
                correct = false;
                break;
            }
        }

        return correct;
    }
}
