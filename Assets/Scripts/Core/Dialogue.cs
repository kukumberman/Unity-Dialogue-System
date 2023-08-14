using System;
using System.Collections.Generic;

public sealed class Dialogue
{
    public event Action<RuntimeNode> OnTransitionToNode;

    public string StartNodeId;
    public string CurrentNodeId;
    public DialogueStorage CustomData;

    private List<SerializedNode> _rawNodes = new();
    private List<RuntimeNode> _nodes = new();
    private Stack<string> _history = new();

    public List<SerializedNode> RawNodes => _rawNodes;
    public List<RuntimeNode> Nodes => _nodes;

    public bool TryGetNode(string id, out RuntimeNode node)
    {
        node = _nodes.Find(node => node.Id == id);

        if (node == null)
        {
            return false;
        }

        return true;
    }

    public bool TryJumpTo(string id, out RuntimeNode node, out NodeJumpStatus jumpStatus)
    {
        var found = TryGetNode(id, out node);

        if (!found)
        {
            jumpStatus = NodeJumpStatus.NotFound;
            return false;
        }

        if (node.Id == CurrentNodeId)
        {
            jumpStatus = NodeJumpStatus.Same;
            return false;
        }

        CurrentNodeId = node.Id;
        _history.Push(node.Id);
        OnTransitionToNode?.Invoke(node);

        jumpStatus = NodeJumpStatus.Success;
        return true;
    }

    public bool CanUseUndo()
    {
        return _history.Count > 1;
    }

    public bool TryUndo()
    {
        if (CanUseUndo())
        {
            var current = _history.Pop();
            var previous = _history.Pop();
            TryJumpTo(previous, out var _, out var _);
            return true;
        }

        return false;
    }

    private void Clear()
    {
        _nodes.Clear();
        _nodes.TrimExcess();
    }
}
