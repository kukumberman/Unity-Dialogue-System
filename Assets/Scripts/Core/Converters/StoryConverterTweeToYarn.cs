using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public sealed class StoryConverterTweeToYarn
{
    public string ConvertRawText(string text)
    {
        var sb = new StringBuilder();

        TweeParser.Logger = new UnityLoggerImpl();

        var parser = new DialogueNodeParser();
        var tweeStory = TweeParser.StoryFromTwee(text);

        var indexOfStartPassage = tweeStory.Passages.FindIndex(
            passage => passage.Id == tweeStory.StartPassage
        );

        var startPassage = tweeStory.Passages[indexOfStartPassage];
        var firstPassage = tweeStory.Passages[0];

        tweeStory.Passages[0] = startPassage;
        tweeStory.Passages[indexOfStartPassage] = firstPassage;

        foreach (var passage in tweeStory.Passages)
        {
            var runtimeNode = parser.ParseNode(passage.Name, passage.Text, false);
            runtimeNode.Tags = new List<string>(passage.Tags);

            var position = new Vector2Int(passage.Left, passage.Top);
            sb.Append(DialogueConverterJsonToYarn.YarnStringifyNode(runtimeNode, position));
        }

        return sb.ToString();
    }
}
