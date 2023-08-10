using System.Collections.Generic;

public sealed class Character
{
    public string Id;
    public string Title;
    public string Avatar;
}

public sealed class Quiz
{
    public string Id;
    public bool Randomize;
    public List<QuizEntry> Entries;
}

public sealed class QuizEntry
{
    public string ImageSource;
    public bool Status;
}

public sealed class DialogueStorage
{
    public List<Character> Characters;
    public List<Quiz> Quizzes;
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

public enum NodeJumpStatus
{
    Success,
    NotFound,
    Same,
}
