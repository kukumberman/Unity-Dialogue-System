using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class WindowBehaviour : MonoBehaviour
{
    public static void ChangeOpacity(VisualElement element, float value01)
    {
        element.style.opacity = new StyleFloat(value01);
    }

    public static void AddAnimatedClass(VisualElement element)
    {
        element.AddToClassList("animated-opacity");
    }

    public static void RemoveAnimatedClass(VisualElement element)
    {
        element.RemoveFromClassList("animated-opacity");
    }
}
