using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

public sealed class DialogueNodeParser
{
    private static readonly string XPrefix = "x-";

    private Dictionary<string, Func<XmlBodyElement>> _factoryMap = new();

    public void DefineElementFactory(string xtag, Func<XmlBodyElement> func)
    {
        if (!xtag.StartsWith(XPrefix))
        {
            throw new ArgumentException($"Prefix should starts with {XPrefix}", nameof(xtag));
        }

        _factoryMap[xtag] = func;
    }

    public RuntimeNode ParseNode(string id, string text, bool parseXml = true)
    {
        var node = new RuntimeNode();
        node.Id = id;
        node.BodyElements = new List<NodeBodyElement>();
        node.Choices = new List<RuntimeChoice>();

        var lines = text.Split("\n\n");

        for (int i = 0, length = lines.Length; i < length; i++)
        {
            var line = lines[i].Trim();

            if (line.StartsWith("<") && line.EndsWith(">") && parseXml)
            {
                if (ParseHtmlBodyElement(line, out var element))
                {
                    node.BodyElements.Add(element);

                    continue;
                }
            }

            if (line.StartsWith("[[") && line.EndsWith("]]"))
            {
                node.Choices.AddRange(ParseChoices(line));
                continue;
            }

            node.BodyElements.Add(new TextElement() { Value = line });
        }

        return node;
    }

    private static List<RuntimeChoice> ParseChoices(string lineWithMultipleChoices)
    {
        var choices = new List<RuntimeChoice>();

        var lines = lineWithMultipleChoices.Split("\n");

        for (int i = 0; i < lines.Length; i++)
        {
            var content = lines[i][2..^2];

            var indexOfDelimiter = content.IndexOf("|");

            var choice = new RuntimeChoice();
            choices.Add(choice);

            if (indexOfDelimiter != -1)
            {
                choice.Text = content[..indexOfDelimiter];
                choice.Next = content[(indexOfDelimiter + 1)..];
            }
            else
            {
                choice.Text = content;
                choice.Next = content;
            }
        }

        return choices;
    }

    public bool ParseHtmlBodyElement(string htmlLine, out XmlBodyElement element)
    {
        element = null;

        XDocument doc;
        try
        {
            doc = XDocument.Parse(htmlLine, LoadOptions.None);
        }
        catch (XmlException e)
        {
            var imageElement = HtmlImgFallback(htmlLine);
            if (imageElement != null)
            {
                element = imageElement;
                return true;
            }

            // todo: custom error
            UnityEngine.Debug.Log(htmlLine);
            throw e;
        }

        var rootElement = doc.Root;
        var tag = rootElement.Name.ToString();

        if (!tag.StartsWith(XPrefix))
        {
            return false;
        }

        if (!_factoryMap.ContainsKey(tag))
        {
            return false;
        }

        element = _factoryMap[tag]();
        element.FromElement(rootElement);

        return true;
    }

    private static ImageElement HtmlImgFallback(string htmlLine)
    {
        var srcNullableString = ExtractSrcFromImgTag(htmlLine);

        if (srcNullableString != null)
        {
            var element = new ImageElement();
            element.Source = srcNullableString;
            element.Class = null;
            return element;
        }

        return null;

        static string ExtractSrcFromImgTag(string htmlString)
        {
            string pattern = @"<img[^>]+src=[""']([^""']+)[""'][^>]*>";
            Regex regex = new Regex(pattern);
            Match match = regex.Match(htmlString);

            if (match.Success && match.Groups.Count > 1)
            {
                return match.Groups[1].Value;
            }
            else
            {
                return null;
            }
        }
    }
}
