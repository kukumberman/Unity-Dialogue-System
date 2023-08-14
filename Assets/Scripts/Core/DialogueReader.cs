using System.Collections.Generic;
using Newtonsoft.Json;

public sealed class DialogueReader
{
    private const string kTweeCustomDataPassageId = "*";

    private readonly DialogueNodeParser _parser;

    public DialogueReader(DialogueNodeParser parser)
    {
        _parser = parser;
    }

    public Dialogue FromJson(string json)
    {
        var dialogue = new Dialogue();

        var data = JsonConvert.DeserializeObject<SerializedDialogue<DialogueStorage>>(json);

        dialogue.RawNodes.AddRange(data.Nodes);
        dialogue.StartNodeId = data.StartNode;
        dialogue.CustomData = data.CustomData;

        foreach (var node in data.Nodes)
        {
            var runtimeNode = _parser.ParseNode(node.Id, node.Text);
            runtimeNode.Tags = new List<string>(node.Tags.Split(" "));
            dialogue.Nodes.Add(runtimeNode);
        }

        return dialogue;
    }

    public Dialogue FromTwee(string text)
    {
        TweeParser.Logger = new UnityLoggerImpl();

        var tweeStory = TweeParser.StoryFromTwee(text);

        var dialogue = new Dialogue();

        var startPassage = tweeStory.Passages.Find(passage => passage.Id == tweeStory.StartPassage);
        dialogue.StartNodeId = startPassage.Name;
        dialogue.CustomData = null;

        var passageWithCustomData = tweeStory.Passages.Find(passage => passage.Name == kTweeCustomDataPassageId);
        if (passageWithCustomData != null)
        {
            dialogue.CustomData = JsonConvert.DeserializeObject<DialogueStorage>(passageWithCustomData.Text);
        }

        foreach (var passage in tweeStory.Passages)
        {
            var runtimeNode = _parser.ParseNode(passage.Name, passage.Text);
            runtimeNode.Tags = new List<string>(passage.Tags);
            dialogue.Nodes.Add(runtimeNode);
            dialogue.RawNodes.Add(
                new SerializedNode
                {
                    Id = passage.Id,
                    Tags = string.Join(" ", passage.Tags),
                    Text = passage.Text,
                }
            );
        }

        return dialogue;
    }
}
