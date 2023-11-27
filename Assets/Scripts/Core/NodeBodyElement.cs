using System;
using System.Xml.Linq;

public class NodeBodyElement { }

public sealed class TextElement : NodeBodyElement
{
    public string Value;
}

public class XmlBodyElement : NodeBodyElement
{
    private static readonly string ClassAttributeName = "class";

    public string Class;

    protected XElement _xmlElement;

    public virtual void FromElement(XElement element)
    {
        _xmlElement = element;
        var classAttribute = element.Attribute(ClassAttributeName);
        Class = classAttribute != null ? classAttribute.Value : null;
    }

    public string[] ClassList()
    {
        return Class.Split(" ");
    }

    public bool HasAttribute(string name)
    {
        if (_xmlElement == null)
        {
            return false;
        }

        return _xmlElement.Attribute(name) != null;
    }

    public bool TryGetAttribute(string name, out string value)
    {
        value = null;

        if (_xmlElement == null)
        {
            return false;
        }

        var attribute = _xmlElement.Attribute(name);

        if (attribute != null)
        {
            value = attribute.Value;
            return true;
        }

        return false;
    }
}

public sealed class ImageElement : XmlBodyElement
{
    private static readonly string SrcAttributeName = "src";

    public string Source;

    public override void FromElement(XElement element)
    {
        base.FromElement(element);
        Source = element.Attribute(SrcAttributeName).Value;
    }
}
