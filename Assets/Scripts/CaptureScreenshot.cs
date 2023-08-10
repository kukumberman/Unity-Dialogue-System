using System;
using System.IO;
using System.Collections;
using UnityEngine;

public sealed class CaptureScreenshot : MonoBehaviour
{
    [SerializeField]
    private KeyCode _keycode = KeyCode.Keypad5;

    private string _basePath;

    private void Awake()
    {
        var dir = Application.isEditor
            ? Path.Combine(Application.dataPath, "..")
            : Application.persistentDataPath;

        _basePath = Path.Combine(dir, "Screenshots");
        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(_keycode))
        {
            StartCoroutine(MyCoroutine());
        }
    }

    private IEnumerator MyCoroutine()
    {
        yield return new WaitForEndOfFrame();

        var texture = ScreenCapture.CaptureScreenshotAsTexture(1);
        var bytes = texture.EncodeToPNG();

        var dt = DateTime.Now.ToString().Replace(".", "-").Replace(":", "-");

        var path = CreatePath($"{dt}.png");
        var index = 0;

        while (File.Exists(path))
        {
            path = CreatePath($"{dt} ({++index}).png");
        }

        File.WriteAllBytes(path, bytes);
    }

    private string CreatePath(string filename)
    {
        return Path.Combine(_basePath, filename);
    }
}
