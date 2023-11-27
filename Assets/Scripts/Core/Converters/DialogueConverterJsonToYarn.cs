using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

public sealed class DialogueConverterJsonToYarn
{
    private const string kYarnCustomDataNodeId = "CustomData";
    private const int kVerticalSpacing = 200;

    private static readonly KeyValuePair<string, string>[] ReplacementPairs = new KeyValuePair<
        string,
        string
    >[]
    {
        new(" ", "_"),
        new("-", "_0x2D_"),
        new("!", "_0x21_"),
        new("?", "_0x3F_"),
        new("'", "_0x27_"),
        new("(", "_0x28_"),
        new(")", "_0x29_"),
        new(",", "_0x2C_"),
        new("/", "_0x2F_"),
    };

    public string ConvertRawText(string text)
    {
        var data = JsonConvert.DeserializeObject<SerializedDialogue<DialogueStorage>>(text);

        var parser = new DialogueNodeParser();

        var sb = new StringBuilder();

        PreProcessCustomData(data.CustomData);

        var nodeWithCustomData = new SerializedNode
        {
            Id = kYarnCustomDataNodeId,
            Tags = "",
            Text = StringifyCustomData(data.CustomData),
        };

        data.Nodes.Insert(1, nodeWithCustomData);

        for (int i = 0, length = data.Nodes.Count; i < length; i++)
        {
            var node = data.Nodes[i];

            try
            {
                var position = new Vector2Int(0, i * kVerticalSpacing);
                var runtimeNode = parser.ParseNode(node.Id, node.Text, false);
                runtimeNode.Tags = new(node.Tags.Split(" "));

                if (runtimeNode.Tags[0] == "quiz")
                {
                    PreProcessQuizNode(runtimeNode);
                }

                sb.Append(YarnStringifyNode(runtimeNode, position));
            }
            catch (Exception ex)
            {
                Debug.LogError($"{node.Id}");
                Debug.LogError(ex);
            }
        }

        return sb.ToString();
    }

    private static void PreProcessQuizNode(RuntimeNode runtimeNode)
    {
        for (int i = 0; i < runtimeNode.BodyElements.Count; i++)
        {
            if (runtimeNode.BodyElements[i] is TextElement textElement)
            {
                textElement.Value = YarnSanitizeId(textElement.Value);
            }
        }
    }

    private static void PreProcessCustomData(DialogueStorage storage)
    {
        for (int i = 0; i < storage.Quizzes.Count; i++)
        {
            storage.Quizzes[i].Id = YarnSanitizeId(storage.Quizzes[i].Id);
        }
    }

    private static string StringifyCustomData(DialogueStorage storage)
    {
        var json = JsonConvert.SerializeObject(storage, Formatting.Indented);
        var bytes = Encoding.UTF8.GetBytes(json);
        var b64 = Convert.ToBase64String(bytes);
        return b64;
    }

    public static string YarnStringifyNode(RuntimeNode runtimeNode, Vector2Int position)
    {
        var sb = new StringBuilder();

        var title = YarnSanitizeId(runtimeNode.Id);
        var tagsLine = string.Join(" ", runtimeNode.Tags);

        sb.AppendLine(string.Format("title: {0}", title));
        sb.AppendLine(string.Format("position: {0},{1}", position.x, position.y));
        sb.AppendLine(string.Format("color: {0}", "blue"));
        sb.AppendLine(string.Format("tags: {0}", tagsLine));

        sb.AppendLine("---");
        foreach (var element in runtimeNode.BodyElements)
        {
            if (element is TextElement textElement)
            {
                sb.AppendLine(textElement.Value);
            }
        }

        foreach (var option in runtimeNode.Choices)
        {
            var nextId = YarnSanitizeId(option.Next);
            sb.AppendLine(string.Format("\t-> {0}", option.Text));
            sb.AppendLine(string.Format("\t\t<<jump {0}>>", nextId));
        }
        sb.AppendLine("===");
        sb.AppendLine();

        return sb.ToString();
    }

    private static string YarnSanitizeId(string id)
    {
        for (int i = 0; i < ReplacementPairs.Length; i++)
        {
            var p = ReplacementPairs[i];
            id = id.Replace(p.Key, p.Value);
        }

        if (char.IsNumber(id[0]))
        {
            id = "_" + id;
        }

        return id;
    }
}
