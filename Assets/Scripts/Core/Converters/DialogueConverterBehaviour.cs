using System.IO;
using UnityEngine;

public class DialogueConverterBehaviour : MonoBehaviour
{
    // It would be easier to setup paths using similar attribute
    // https://odininspector.com/attributes/folder-path-attribute

    [SerializeField]
    private string _pathToJsonDialogue;

    [SerializeField]
    private string _pathToOutput;

    [ContextMenu(nameof(FillPathInput))]
    private void FillPathInput()
    {
#if UNITY_EDITOR
        _pathToJsonDialogue = UnityEditor.EditorUtility.OpenFilePanel(
            "Open",
            Application.dataPath,
            "json"
        );
#endif
    }

    [ContextMenu(nameof(FillPathOutput))]
    private void FillPathOutput()
    {
#if UNITY_EDITOR
        _pathToOutput = UnityEditor.EditorUtility.SaveFilePanel(
            "Save",
            Application.dataPath,
            "dialogue",
            "yarn"
        );
#endif
    }

    [ContextMenu(nameof(ConvertToYarn))]
    private void ConvertToYarn()
    {
        var json = File.ReadAllText(_pathToJsonDialogue);

        var converter = new DialogueConverterYarnToJson();
        var result = converter.ConvertRawText(json);

        if (!string.IsNullOrEmpty(_pathToOutput))
        {
            File.WriteAllText(_pathToOutput, result);
        }
        else
        {
            Debug.LogWarning("No output path specified");
        }
    }
}
