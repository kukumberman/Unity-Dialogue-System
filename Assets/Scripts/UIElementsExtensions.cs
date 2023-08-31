using System;
using UnityEngine.UIElements;

public static class UIElementsExtensions
{
    public static void RegisterCallbackOnce<TEventType>(
        this VisualElement element,
        EventCallback<TEventType> callback
    )
        where TEventType : EventBase<TEventType>, new()
    {
        EventCallback<TEventType> callbackWrapper = null;
        callbackWrapper = (evt) =>
        {
            callback(evt);
            var element = evt.target as VisualElement;
            element.UnregisterCallback(callbackWrapper);
        };
        element.RegisterCallback(callbackWrapper);
    }

    public static VisualElement NotNull(this VisualElement element)
    {
        if (element == null)
        {
            throw new NullReferenceException();
        }

        return element;
    }
}
