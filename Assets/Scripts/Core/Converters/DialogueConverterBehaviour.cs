using System.IO;
using UnityEngine;

public class DialogueConverterBehaviour : MonoBehaviour
{
    // It would be easier to setup paths using similar attribute
    // https://odininspector.com/attributes/folder-path-attribute

    [SerializeField]
    private string _pathToRawText;

    [SerializeField]
    private string _pathToOutput;

    [SerializeField]
    private Vector2 _scaleSize = new Vector2(2.0f, 1.5f);

    [ContextMenu(nameof(FillPathInput))]
    private void FillPathInput()
    {
#if UNITY_EDITOR
        _pathToRawText = UnityEditor.EditorUtility.OpenFilePanel("Open", Application.dataPath, "*");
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

    [ContextMenu(nameof(ConvertJsonToYarn))]
    private void ConvertJsonToYarn()
    {
        var json = File.ReadAllText(_pathToRawText);

        var converter = new DialogueConverterJsonToYarn();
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

    [ContextMenu(nameof(ConvertTweeToYarn))]
    private void ConvertTweeToYarn()
    {
        var twee = File.ReadAllText(_pathToRawText);

        var converter = new StoryConverterTweeToYarn();
        converter.ScaleSize = _scaleSize;

        var result = converter.ConvertRawText(twee);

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
