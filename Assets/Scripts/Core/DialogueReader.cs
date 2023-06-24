using System.Collections.Generic;
using Newtonsoft.Json;

public sealed class DialogueReader
{
    private readonly DialogueNodeParser _parser;

    public DialogueReader(DialogueNodeParser parser)
    {
        _parser = parser;
    }

    public Dialogue Read(string json)
    {
        var dialogue = new Dialogue();

        var data = JsonConvert.DeserializeObject<SerializedDialogue<DialogueStorage>>(json);

        dialogue.StartNodeId = data.StartNode;
        dialogue.VariableStorage = data.Variables;

        foreach (var node in data.Nodes)
        {
            var runtimeNode = _parser.ParseNode(node.Id, node.Text);
            runtimeNode.Tags = new List<string>(node.Tags.Split(" "));
            dialogue.Nodes.Add(runtimeNode);
        }

        return dialogue;
    }
}
