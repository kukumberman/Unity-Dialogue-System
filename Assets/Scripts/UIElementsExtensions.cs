using System;
using UnityEngine.UIElements;

public static class UIElementsExtensions
{
    public static void RegisterCallbackOnce<TEventType>(
        this VisualElement element,
        EventCallback<TEventType> callback,
        TrickleDown useTrickleDown = TrickleDown.NoTrickleDown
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
        element.RegisterCallback(callbackWrapper, useTrickleDown);
    }
}
