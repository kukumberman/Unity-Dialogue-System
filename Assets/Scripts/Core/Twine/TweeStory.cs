using System;
using System.Collections.Generic;

public sealed class TweeStory
{
    public string Id;
    public string Ifid;
    public DateTime LastUpdate;
    public string Name;
    public List<TweePassage> Passages;
    public string Script;
    public string Stylesheet;
    public string StoryFormat;
    public string StoryFormatVersion;
    public string StartPassage;
    public List<TagColor> TagColors = new();
    public float Zoom;
}
