using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public abstract class BaseWindow : MonoBehaviour
{
    [SerializeField]
    protected VisualTreeAsset _treeAsset;

    protected VisualElement _parent;
    protected VisualElement _root;

    public abstract void RegisterCallback();

    public abstract void UnregisterCallback();

    public void Create(VisualElement parent)
    {
        _parent = parent;
        _root = _treeAsset.Instantiate().ElementAt(0);

        LoadStyleSheets();

        _parent.Add(_root);
    }

    public void SetActive(bool active)
    {
        _root.style.display = new StyleEnum<DisplayStyle>(
            active ? DisplayStyle.Flex : DisplayStyle.None
        );
    }

    private void LoadStyleSheets()
    {
        var styleSheets = _treeAsset.stylesheets.ToArray();
        for (int i = 0, length = styleSheets.Length; i < length; i++)
        {
            var styleSheet = styleSheets[i];
            _parent.styleSheets.Add(styleSheet);
        }
    }
}
