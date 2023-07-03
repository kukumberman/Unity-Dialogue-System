using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public interface ILogger
{
    void Log(string message);

    void LogWarning(string message);

    void LogError(string message);
}

/// <summary>
/// <see href="https://github.com/klembot/twinejs/blob/develop/src/util/twee.ts"/>
/// </summary>
public static class TweeParser
{
    public static ILogger Logger = null;

    /// <summary>
    /// Converts a story to Twee.
    /// </summary>
    /// <param name="story"></param>
    /// <returns></returns>
    public static string StoryToTwee(TweeStory story)
    {
        string storyTitle = $":: StoryTitle\n{EscapeForTweeText(story.Name)}";
        TweePassage startPassage = story.Passages.FirstOrDefault(p => p.Id == story.StartPassage);

        var tagColors = new JObject();
        foreach (var tag in story.TagColors)
        {
            tagColors[tag.Name] = tag.Color;
        }

        var storyData = new JObject();
        storyData["ifid"] = story.Ifid;
        storyData["format"] = story.StoryFormat;
        storyData["format-version"] = story.StoryFormatVersion;
        storyData["start"] = startPassage != null ? startPassage.Name : null;
        storyData["tag-colors"] = story.TagColors.Count > 0 ? tagColors : null;
        storyData["zoom"] = story.Zoom;
        string storyDataText = $":: StoryData\n{JsonConvert.SerializeObject(storyData, Formatting.Indented)}";

        var passagesText = string.Join(
            "\n\n",
            story.Passages
                .OrderBy((passage) => passage.Name, StringComparer.Ordinal)
                .Select((passage) => PassageToTwee(passage))
        );
        var result = $"{storyTitle}\n\n\n{storyDataText}\n\n\n{passagesText}";

        // If the story has script or stylesheet, they need to be converted to tagged
        // passages. These passage names are not part of the Twee spec.

        var passageNames = story.Passages.Select((passage) => passage.Name).ToList();

        if (story.Script.Trim() != string.Empty)
        {
            var scriptPassageName = UnusedName("StoryScript", passageNames);
            result += $"\n\n:: {scriptPassageName} [script]\n{EscapeForTweeText(story.Script)}";
        }

        if (story.Stylesheet.Trim() != string.Empty)
        {
            var stylesheetPassageName = UnusedName("StoryStylesheet", passageNames);
            result += $"\n\n:: {stylesheetPassageName} [stylesheet]\n{EscapeForTweeText(story.Stylesheet)}";
        }

        return result;
    }

    /// <summary>
    /// Converts a story from Twee source.
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    public static TweeStory StoryFromTwee(string source)
    {
        var story = new TweeStory();
        story.Id = Uuid();
        story.Ifid = Uuid();
        story.LastUpdate = DateTime.Now;
        story.Script = string.Empty;
        story.Stylesheet = string.Empty;
        story.Passages = Regex
            .Split(source, @"^::", RegexOptions.Multiline)
            .Where(s => !string.IsNullOrWhiteSpace(s.Trim()))
            .Select(s => ":: " + s)
            .Select(PassageFromTwee)
            .ToList();

        // Remove all passages with a script or stylesheet tags and put them in the story's properties instead.

        story.Passages = story.Passages
            .Where(
                (passage) =>
                {
                    var isScript = passage.Tags.Contains("script");
                    var isStylesheet = passage.Tags.Contains("stylesheet");

                    // If the passage has neither *or* both tags, treat it as normal.
                    // Behavior when a passage is tagged with both is not currently spec'd, but let's assume the user is confused.

                    if ((!isScript && !isStylesheet) || (isScript && isStylesheet))
                    {
                        return true;
                    }

                    if (isScript)
                    {
                        story.Script += passage.Text + "\n";
                    }
                    else if (isStylesheet)
                    {
                        story.Stylesheet += passage.Text + "\n";
                    }

                    return false;
                }
            )
            .ToList();

        // Trim any extra whitespace in the script and stylesheet we created above.

        story.Script = story.Script.Trim();
        story.Stylesheet = story.Stylesheet.Trim();

        // If there is a StoryTitle passage, remove it and set the story name.

        var titlePassageIndex = story.Passages.FindIndex((passage) => passage.Name == "StoryTitle");

        if (titlePassageIndex != -1)
        {
            story.Name = story.Passages[titlePassageIndex].Text.Trim();
            story.Passages.RemoveAt(titlePassageIndex);
        }

        // If there is a StoryData passage, remove it and apply properties contained there.

        var dataPassageIndex = story.Passages.FindIndex((passage) => passage.Name == "StoryData");

        if (dataPassageIndex != -1)
        {
            var dataPassage = story.Passages[dataPassageIndex];
            story.Passages.RemoveAt(dataPassageIndex);

            try
            {
                var parsedData = JsonConvert.DeserializeObject<Dictionary<string, object>>(dataPassage.Text);

                if (parsedData.TryGetValue("ifid", out var ifid) && ifid is string ifidString)
                {
                    story.Ifid = ifidString;
                }

                if (parsedData.TryGetValue("format", out var format) && format is string formatString)
                {
                    story.StoryFormat = formatString;
                }

                if (
                    parsedData.TryGetValue("format-version", out var formatVersion)
                    && formatVersion is string formatVersionString
                )
                {
                    story.StoryFormatVersion = formatVersionString;
                }

                if (parsedData.TryGetValue("start", out var start) && start is string startString)
                {
                    var startPassage = story.Passages.FirstOrDefault(passage => passage.Name == startString);

                    if (startPassage != null)
                    {
                        story.StartPassage = startPassage.Id;
                    }
                    else
                    {
                        Logger.LogWarning($"Couldn't find start passage with name \"{startString}\"");
                    }
                }

                if (parsedData.TryGetValue("tag-colors", out var tagColors) && tagColors is JObject tagColorsAsDict)
                {
                    foreach (var kvp in tagColorsAsDict.ToObject<Dictionary<string, string>>())
                    {
                        if (kvp.Value is string color)
                        {
                            story.TagColors.Add(new TagColor { Name = kvp.Key, Color = color });
                        }
                        else
                        {
                            Logger.LogWarning($"Tag \"{kvp.Key}\" has non-string color");
                        }
                    }
                }

                if (parsedData.TryGetValue("zoom", out var zoom) && zoom is double zoomValue)
                {
                    story.Zoom = (float)zoomValue;
                }
            }
            catch
            {
                Logger.LogWarning($"Couldn't parse story data: ${dataPassage.Text}");
            }
        }
        else
        {
            Logger.LogWarning("No StoryData passage is present in Twee");
        }

        // Detect old Twee format, which would have no passage metadata, and put passages in a grid.

        if (story.Passages.All((passage) => passage.Left == 0 && passage.Top == 0))
        {
            story.Passages = story.Passages
                .Select(
                    (passage, index) =>
                    {
                        passage.Left = 25 + 125 * (index % 10);
                        passage.Top = 25 + 125 * (int)Math.Floor((double)index / 10);
                        return passage;
                    }
                )
                .ToList();
        }

        return story;
    }

    /// <summary>
    /// Converts Twee source to a passage. If it can't be parsed, then an error is thrown. If it can partially parse the passage, it will do so.
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    public static TweePassage PassageFromTwee(string source)
    {
        // The first line should be the header, with name, tags, and metadata.
        // Name needs to capture a trailing `\ `.
        // Repeated trailing spaces should get captured by the main group, since they include non-whitespace.
        // Roughly translating this regexp: ::, whitespace, name, whitespace, [tags]?, whitespace, {metadata}?, whitespace

        var linebreakRegExp = new Regex(@"\r?\n", RegexOptions.Compiled);
        var lines = linebreakRegExp.Split(source);
        var headerLine = lines.First();
        var headerBits = Regex.Match(headerLine, @"^::\s*(.*?(?:\\\s)?)\s*(\[.*?\])?\s*(\{.*?\})?\s*$");

        if (!headerBits.Success)
        {
            throw new Exception($"Header line couldn't be parsed: {headerLine}");
        }

        var rawName = headerBits.Groups[1].Value;
        var rawTags = headerBits.Groups[2].Value;
        var rawMetadata = headerBits.Groups[3].Value;

        if (rawName.Trim() == "")
        {
            throw new Exception($"Passage name couldn't be found in header line: {headerLine}");
        }

        var passage = new TweePassage
        {
            Id = Guid.NewGuid().ToString(),
            Name = UnescapeForTweeHeader(
                Regex.Replace(
                    Regex.Replace(rawName, @"^(\\\s)+", match => new string(' ', match.Length / 2)),
                    @"(\\\s)+$",
                    match => new string(' ', match.Length / 2)
                )
            ),
            Tags = new List<string>(),
            Text = string.Join("\n", lines.Skip(1).Select(UnescapeForTweeText)).Trim(),
            Left = 0,
            Top = 0,
            Width = 0,
            Height = 0
        };

        if (!string.IsNullOrEmpty(rawTags))
        {
            // Remove enclosing brackets and split on whitespace.
            passage.Tags = Regex
                .Replace(rawTags, @"^\[(.*)\]$", "$1")
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(UnescapeForTweeHeader)
                .ToList();
        }

        if (!string.IsNullOrEmpty(rawMetadata))
        {
            // Try to parse it as JSON.
            try
            {
                var metadata = JsonConvert.DeserializeObject<Dictionary<string, object>>(rawMetadata);

                if (metadata.TryGetValue("position", out var position) && position is string positionString)
                {
                    var positionParts = positionString.Split(',').Select(int.Parse).ToArray();

                    if (positionParts.Length == 2)
                    {
                        passage.Left = positionParts[0];
                        passage.Top = positionParts[1];
                    }
                    else
                    {
                        Logger.LogWarning($"Couldn't parse passage position metadata {position}");
                    }
                }

                if (metadata.TryGetValue("size", out var size) && size is string sizeString)
                {
                    var sizeParts = sizeString.Split(',').Select(int.Parse).ToArray();

                    if (sizeParts.Length == 2)
                    {
                        passage.Width = sizeParts[0];
                        passage.Height = sizeParts[1];
                    }
                    else
                    {
                        Logger.LogWarning($"Couldn't parse passage size metadata {size}");
                    }
                }
            }
            catch
            {
                Logger.LogWarning($"Couldn't parse passage metadata {rawMetadata}");
            }
        }

        return passage;
    }

    /// <summary>
    /// Converts a single passage to Twee.
    /// </summary>
    /// <param name="passage"></param>
    /// <returns></returns>
    public static string PassageToTwee(TweePassage passage)
    {
        static string Repeat(string value, int count)
        {
            return string.Concat(Enumerable.Repeat(value, count));
        }

        string escapedName = EscapeForTweeHeader(passage.Name);
        escapedName = Regex.Replace(escapedName, @"^\s+", (match) => Repeat("\\ ", match.Length));
        escapedName = Regex.Replace(escapedName, @"\s+$", (match) => Repeat("\\ ", match.Length));

        string tags = passage.Tags.Count > 0 ? $"[{string.Join(" ", passage.Tags.Select(EscapeForTweeHeader))}]" : null;
        var metadataObject = new
        {
            position = $"{passage.Left},{passage.Top}",
            size = $"{passage.Width},{passage.Height}"
        };
        string metadata = Regex.Replace(JsonConvert.SerializeObject(metadataObject), @"\s+", "");
        string escapedText = EscapeForTweeText(passage.Text);
        return $":: {escapedName}{(tags != null ? " " + tags : "")} {metadata}\n{escapedText}\n";
    }

    /// <summary>
    /// Returns an unique name among an array of existing, making it unique if need be by adding a number at the end.
    /// </summary>
    /// <param name="name"></param>
    /// <param name="existing"></param>
    /// <returns></returns>
    private static string UnusedName(string name, List<string> existing)
    {
        if (existing.Contains(name))
        {
            int suffix = 1;
            while (existing.Contains($"{name} {suffix}"))
            {
                suffix++;
            }
            return $"{name} {suffix}";
        }
        return name;
    }

    private static string Uuid()
    {
        return Guid.NewGuid().ToString();
    }

    /// <summary>
    /// Escapes characters with special meanings in a Twee passage header (brackets, curly quotes, and backslashes).
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static string EscapeForTweeHeader(string value)
    {
        value = Regex.Replace(value, @"\\", @"\\\\", RegexOptions.Multiline);
        value = Regex.Replace(value, @"([[\]{}])", @"\\$1", RegexOptions.Multiline);
        return value;
    }

    /// <summary>
    /// Escapes characters that would disrupt parsing of passage text, i.e. `::` at the start of a line.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static string EscapeForTweeText(string value)
    {
        return Regex.Replace(value, "^::", @"\\::", RegexOptions.Multiline);
    }

    /// <summary>
    /// Unescapes characters with special meanings in a Twee passage header (brackets, curly quotes, and backslashes).
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static string UnescapeForTweeHeader(string value)
    {
        value = Regex.Replace(value, @"\\([[\]{}])", "$1", RegexOptions.Multiline);
        value = Regex.Replace(value, @"\\\\", @"\\", RegexOptions.Multiline);
        return value;
    }

    /// <summary>
    /// Unescapes characters that would disrupt parsing of passage text, i.e. `::` at the start of a line.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static string UnescapeForTweeText(string value)
    {
        return Regex.Replace(value, @"^\\:", ":", RegexOptions.Multiline);
    }
}
