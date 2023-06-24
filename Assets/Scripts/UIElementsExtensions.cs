using UnityEngine.UIElements;

public static class UIElementsExtensions
{
    public static void ChangeOpacity(VisualElement element, float value01)
    {
        element.style.opacity = new StyleFloat(value01);
    }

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
}
