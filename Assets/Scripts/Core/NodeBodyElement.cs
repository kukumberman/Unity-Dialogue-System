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
        return _xmlElement.Attribute(name) != null;
    }

    public bool TryGetAttribute(string name, out string value)
    {
        value = null;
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
    private static readonly string LocationAttributeName = "location";

    public string Source;
    public ImageLocationType LocationType;

    public override void FromElement(XElement element)
    {
        base.FromElement(element);
        Source = element.Attribute(SrcAttributeName).Value;
        LocationType = ParseLocationType();
    }

    private ImageLocationType ParseLocationType()
    {
        var locationAttribute = _xmlElement.Attribute(LocationAttributeName);

        var locationType = ImageLocationType.File;

        if (
            locationAttribute != null
            && Enum.TryParse<ImageLocationType>(locationAttribute.Value, out var parsedLocationType)
        )
        {
            locationType = parsedLocationType;
        }

        return locationType;
    }
}
