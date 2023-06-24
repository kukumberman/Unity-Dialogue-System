using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class DialogueNodeDropdownAttribute : PropertyAttribute
{
    public readonly string FieldName;
    public readonly string ActionName;

    public DialogueNodeDropdownAttribute(string fieldName, string actionName = null)
    {
        FieldName = fieldName;
        ActionName = actionName;
    }
}

#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(DialogueNodeDropdownAttribute))]
public sealed class DialogueNodeDropdownAttributeDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        label = EditorGUI.BeginProperty(position, label, property);
        var contentRect = EditorGUI.PrefixLabel(position, label);

        var thisAttribute = attribute as DialogueNodeDropdownAttribute;
        var target = property.serializedObject.targetObject;
        var bindingFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var dialogueFieldInfo = target.GetType().GetField(thisAttribute.FieldName, bindingFlags);

        var dialogue = dialogueFieldInfo.GetValue(target) as Dialogue;
        var nodes = dialogue?.Nodes;

        if (dialogue != null && nodes.Count > 0)
        {
            var displayedOptions = new List<string>();
            for (int i = 0; i < nodes.Count; i++)
            {
                displayedOptions.Add(nodes[i].Id);
            }

            int selectedIndex = displayedOptions.IndexOf(property.stringValue);
            if (selectedIndex == -1)
            {
                selectedIndex = 0;
            }

            var drawButton = false;
            var buttonWidth = 100;

            var dropdownRect = contentRect;

            if (drawButton)
            {
                dropdownRect.width -= buttonWidth;
            }

            selectedIndex = EditorGUI.Popup(
                dropdownRect,
                selectedIndex,
                displayedOptions.ToArray()
            );
            property.stringValue = displayedOptions[selectedIndex];

            if (drawButton)
            {
                var buttonRect = contentRect;
                buttonRect.width = buttonWidth;
                buttonRect.x += dropdownRect.width;

                if (GUI.Button(buttonRect, "Click me"))
                {
                    Debug.Log("Clicked");
                }
            }
        }
        else
        {
            EditorGUI.LabelField(position, ""); // draw default label
            EditorGUI.HelpBox(
                contentRect,
                "Dropdown will be accessible in playmode",
                MessageType.Info
            );
        }

        EditorGUI.EndProperty();
    }
}

#endif
