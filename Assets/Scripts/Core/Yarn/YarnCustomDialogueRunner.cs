using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Yarn.Unity;
using Yarn;
using Newtonsoft.Json;

public sealed class YarnCustomDialogueRunner : MonoBehaviour
{
    private const string kNodeIdCustomData = "CustomData";

    [SerializeField]
    private string[] _yarnSourceFiles;

    [SerializeField]
    private YarnProject _project;

    [SerializeField]
    private string _startNode;

    [SerializeField]
    private bool _verboseLogging;

    [SerializeField]
    private YarnCustomDialogueView _dialogueView;

    private Yarn.Dialogue _dialogue;

    private LineProviderBehaviour _lineProvider;
    private VariableStorageBehaviour _variableStorage;

    private List<string> _messages = new List<string>();
    private OptionSet.Option[] _options;

    private KeyCode[] _keyCodes = new KeyCode[] { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3 };

    private DialogueStorage _storageWithCustomData;

    private ManifestManager _manifestManager;

    private async void Start()
    {
        if (_project == null)
        {
            var yarnParser = new YarnRuntimeParser();
            for (int i = 0; i < _yarnSourceFiles.Length; i++)
            {
                var source = System.IO.File.ReadAllText(_yarnSourceFiles[i]);
                var fileName = System.IO.Path.GetFileName(_yarnSourceFiles[i]);
                yarnParser.AddSourceFile(source, fileName);
            }

            var yarnProject = yarnParser.CreateProject();
            yarnProject.name = System.IO.Path.GetFileNameWithoutExtension(_yarnSourceFiles[0]);
            _project = yarnProject;
        }

        _lineProvider = gameObject.AddComponent<TextLineProvider>();
        _variableStorage = gameObject.AddComponent<InMemoryVariableStorage>();

        _lineProvider.YarnProject = _project;

        _manifestManager = new ManifestManager();
        _dialogueView.Setup(_manifestManager);

        try
        {
            // Dima:
            // this is used to load images in the future
            // path to images are stored in "manifest.json"
            var unusedNull = await _manifestManager.LoadStory(_project.name);
        }
        catch { }

        _dialogue = new Yarn.Dialogue(_variableStorage);
        _dialogue.LineHandler = LineHandler;
        _dialogue.OptionsHandler = OptionsHandler;
        _dialogue.NodeStartHandler = NodeStartHandler;
        _dialogue.NodeCompleteHandler = NodeCompleteHandler;
        _dialogue.CommandHandler = CommandHandler;
        _dialogue.PrepareForLinesHandler = PrepareForLinesHandler;
        _dialogue.SetProgram(_project.Program);

        if (_dialogue.NodeExists(kNodeIdCustomData))
        {
            var nodeWithCustomData = _project.Program.Nodes[kNodeIdCustomData];
            var id = nodeWithCustomData.Instructions[0].Operands[0].StringValue;

            var textBase64 = _project
                .GetLocalization(_lineProvider.LocaleCode)
                .GetLocalizedString(id);
            var bytesBase64 = Convert.FromBase64String(textBase64);
            var textJson = Encoding.UTF8.GetString(bytesBase64);

            _storageWithCustomData = JsonConvert.DeserializeObject<DialogueStorage>(textJson);
        }

        if (_dialogue.NodeExists(_startNode))
        {
            _dialogue.SetNode(_startNode);
        }
        else
        {
            Debug.LogWarning("start node not found");
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            _dialogue.Continue();
        }

        for (int i = 0; i < _keyCodes.Length; i++)
        {
            if (Input.GetKeyDown(_keyCodes[i]))
            {
                OptionClicked(i);
                break;
            }
        }
    }

    private void NodeStartHandler(string startedNodeName)
    {
        if (_verboseLogging)
        {
            Debug.Log("Start:" + startedNodeName);
        }

        _messages.Clear();
        _options = null;

        _dialogue.Continue();
    }

    private void NodeCompleteHandler(string completedNodeName)
    {
        if (_verboseLogging)
        {
            Debug.Log("Complete:" + completedNodeName);
        }
    }

    private void CommandHandler(Command command)
    {
        // HandleCommand
        // https://github.com/YarnSpinnerTool/YarnSpinner-Unity/blob/main/Runtime/DialogueRunner.cs#L856

        if (_verboseLogging)
        {
            Debug.Log(command.Text);
        }

        var args = DialogueRunner.SplitCommandText(command.Text).ToArray();

        if (args[0] == "open_url")
        {
            Debug.Log(args[1]);
        }

        _dialogue.Continue();
    }

    private void PrepareForLinesHandler(IEnumerable<string> lineIDs)
    {
        _lineProvider.PrepareForLines(lineIDs);
    }

    private void LineHandler(Line line)
    {
        var text = _lineProvider.GetLocalizedLine(line).RawText;

        _messages.Add(text);

        if (_options == null)
        {
            _dialogue.Continue();
        }
    }

    private void OptionsHandler(OptionSet optionSet)
    {
        _options = optionSet.Options;

        var optionList = new List<string>();

        for (int i = 0; i < _options.Length; i++)
        {
            var option = _options[i];
            if (option.IsAvailable)
            {
                var optionText = _lineProvider.GetLocalizedLine(option.Line).RawText;
                optionList.Add(optionText);
            }
        }

        if (_verboseLogging)
        {
            for (int i = 0; i < _messages.Count; i++)
            {
                Debug.Log(_messages[i]);
            }

            for (int i = 0; i < optionList.Count; i++)
            {
                Debug.Log($"{i + 1}: {optionList[i]}");
            }
        }

        var tags = _dialogue.GetTagsForNode(_dialogue.CurrentNode).ToList();
        _dialogueView.ShowNode(tags, _messages, optionList);
    }

    public void OptionClicked(int index)
    {
        if (index < _options.Length)
        {
            var option = _options[index];
            _dialogue.SetSelectedOption(option.ID);
            _dialogue.Continue();
        }
    }
}
