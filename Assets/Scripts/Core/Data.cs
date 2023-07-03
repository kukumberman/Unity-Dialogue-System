using System.Collections.Generic;

public sealed class Character
{
    public string Id;
    public string Title;
    public ImageElement Avatar;
}

public sealed class DialogueStorage
{
    public List<Character> characters;
}

public sealed class SerializedDialogue<T>
{
    public string StartNode;
    public T CustomData;
    public List<SerializedNode> Nodes;
}

public sealed class SerializedNode
{
    public string Id;
    public string Text;
    public string Tags;
}

public sealed class RuntimeNode
{
    public string Id;
    public List<string> Tags;
    public List<NodeBodyElement> BodyElements;
    public List<RuntimeChoice> Choices;
}

public sealed class RuntimeChoice
{
    public string Text;
    public string Next;
}

public enum ImageLocationType
{
    File,
    Resource,
}

public enum NodeJumpStatus
{
    Success,
    NotFound,
    Same,
}
