using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class DialogueStoryDropdownAttribute : PropertyAttribute { }

#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(DialogueStoryDropdownAttribute))]
public sealed class DialogueStoryDropdownAttributeDrawer : PropertyDrawer
{
    private static readonly string MessageNoAwailableStory = "Not found any story";
    private static readonly string MessageUnsupportedType =
        "Unsupported property type (use String of Integer)";

    private readonly string[] _directories;

    public DialogueStoryDropdownAttributeDrawer()
    {
        var list = new List<string>();

        var path = ManifestManager.BasePath();
        if (!Directory.Exists(path))
        {
            _directories = new string[0];
            return;
        }
        var directories = Directory.GetDirectories(path);
        for (int i = 0; i < directories.Length; i++)
        {
            list.Add(Path.GetFileName(directories[i]));
        }

        var files = Directory.GetFiles(path, "*.zip");
        for (int i = 0; i < files.Length; i++)
        {
            list.Add(Path.GetFileName(files[i]));
        }

        _directories = list.ToArray();
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        label = EditorGUI.BeginProperty(position, label, property);
        var contentRect = EditorGUI.PrefixLabel(position, label);

        if (_directories.Length == 0)
        {
            EditorGUI.LabelField(position, ""); // draw default label
            EditorGUI.HelpBox(contentRect, MessageNoAwailableStory, MessageType.Info);
        }
        else if (property.propertyType == SerializedPropertyType.String)
        {
            DrawStringTypeProperty(property, contentRect);
        }
        else if (property.propertyType == SerializedPropertyType.Integer)
        {
            DrawIntTypeProperty(property, contentRect);
        }
        else
        {
            EditorGUI.LabelField(position, ""); // draw default label
            EditorGUI.HelpBox(contentRect, MessageUnsupportedType, MessageType.Error);
        }

        EditorGUI.EndProperty();
    }

    private void DrawStringTypeProperty(SerializedProperty property, Rect contentRect)
    {
        int index = Array.IndexOf(_directories, property.stringValue);
        if (index == -1)
        {
            index = 0;
        }
        var selectedIndex = EditorGUI.Popup(contentRect, index, _directories);
        property.stringValue = _directories[selectedIndex];
    }

    private void DrawIntTypeProperty(SerializedProperty property, Rect contentRect)
    {
        int index = property.intValue;
        if (index < 0 || index >= _directories.Length)
        {
            index = 0;
        }
        var selectedIndex = EditorGUI.Popup(contentRect, index, _directories);
        property.intValue = selectedIndex;
    }
}
#endif
