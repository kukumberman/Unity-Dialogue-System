using System;
using System.Collections.Generic;
using System.IO;
using Unity.VectorGraphics;
using UnityEngine;

public sealed class SvgRuntimeFactoryBehaviour : MonoBehaviour
{
    /// <summary>An enum describing how SVG files are imported.</summary>
    private enum SVGType
    {
        /// <summary>The SVG file will be imported as a tessellated sprite</summary>
        VectorSprite = 0,

        /// <summary>The SVG file will be imported as a textured sprite</summary>
        TexturedSprite = 1,

        /// <summary>The SVG file will be imported as a Texture2D</summary>
        Texture2D = 2,

#if UNITY_2019_3_OR_NEWER
        /// <summary>The SVG file will be imported as a UIElements Vector Image asset (deprecated)</summary>
        [Obsolete("Use UIToolkit instead")]
        UIElement = 3,

        /// <summary>The SVG file will be imported as a UI Toolkit Vector Image asset</summary>
        UIToolkit = 3,
#endif

        /// <summary>The SVG file will be imported as a tessellated sprite, compatible with the UI canvas masking system</summary>
        UISVGImage = 4,
    }

    [SerializeField]
    private bool _debugCreateOnLoad;

    [SerializeField]
    private string _debugPathToSvg;

    [SerializeField]
    private Material[] _materials;

    private SVGType SvgType = SVGType.TexturedSprite;
    private int SvgPixelsPerUnit = 100;
    private ushort GradientResolution = 64;
    private VectorUtils.Alignment Alignment = VectorUtils.Alignment.Center;
    private Vector2 CustomPivot = Vector2.zero;
    private ViewportOptions ViewportOptions = ViewportOptions.PreserveViewport;

    private bool AdvancedMode = false;
    private int TargetResolution = 1080;

    private float ResolutionMultiplier = 1;
    private float StepDistance = 10;
    private float SamplingStepDistance = 100;
    private bool MaxCordDeviationEnabled = false;
    private float MaxCordDeviation = 1;
    private bool MaxTangentAngleEnabled = false;
    private float MaxTangentAngle = 5;

    private FilterMode FilterMode = FilterMode.Bilinear;
    private int SampleCount = 4;

    private void Start()
    {
        if (_debugCreateOnLoad)
        {
            DebugCreateTexture();
        }
    }

    /// <summary>
    /// This method will log an error in editor due to problem with Sprite.OverrideGeometry - "Not allowed to override geometry on sprite"
    /// </summary>
    [ContextMenu(nameof(DebugCreateTexture))]
    private void DebugCreateTexture()
    {
        var svgBytes = File.ReadAllBytes(_debugPathToSvg);
        var name = Path.GetFileNameWithoutExtension(_debugPathToSvg);

        var startedAt = DateTime.Now;
        var tex = CreateFromBytes(svgBytes, name);
        var elapsedTime = (DateTime.Now - startedAt).Milliseconds;
        Debug.Log(elapsedTime);

        var textureBytes = tex.EncodeToPNG();
        var path = Path.Combine(Application.dataPath, $"{name}.png");
        File.WriteAllBytes(path, textureBytes);
    }

    public Texture2D CreateFromBytes(byte[] bytes, string name)
    {
        using var memoryStream = new MemoryStream();
        memoryStream.Write(bytes);
        memoryStream.Seek(0, SeekOrigin.Begin);

        // We're using a hardcoded window size of 100x100. This way, using a pixels per point value of 100
        // results in a sprite of size 1 when the SVG file has a viewbox specified.
        SVGParser.SceneInfo sceneInfo;
        using (var stream = new StreamReader(memoryStream))
            sceneInfo = SVGParser.ImportSVG(stream, ViewportOptions, 0, 1, 100, 100);

        float stepDist = StepDistance;
        float samplingStepDist = SamplingStepDistance;
        float maxCord = MaxCordDeviationEnabled ? MaxCordDeviation : float.MaxValue;
        float maxTangent = MaxTangentAngleEnabled ? MaxTangentAngle : Mathf.PI * 0.5f;

        if (!AdvancedMode)
        {
            // Automatically compute sensible tessellation options from the
            // vector scene's bouding box and target resolution
            ComputeTessellationOptions(
                sceneInfo,
                TargetResolution,
                ResolutionMultiplier,
                out stepDist,
                out maxCord,
                out maxTangent
            );
        }

        var tessOptions = new VectorUtils.TessellationOptions();
        tessOptions.MaxCordDeviation = maxCord;
        tessOptions.MaxTanAngleDeviation = maxTangent;
        tessOptions.SamplingStepSize = 1.0f / (float)samplingStepDist;
        tessOptions.StepDistance = stepDist;

        var rect = Rect.zero;
        if (ViewportOptions == ViewportOptions.PreserveViewport)
            rect = sceneInfo.SceneViewport;

        var geometry = VectorUtils.TessellateScene(
            sceneInfo.Scene,
            tessOptions,
            sceneInfo.NodeOpacity
        );

        var sprite = BuildSpriteFromGeometry(geometry, rect);
        var tex = BuildTexture(sprite, name);
        return tex;
    }

    private void ComputeTessellationOptions(
        SVGParser.SceneInfo sceneInfo,
        int targetResolution,
        float multiplier,
        out float stepDist,
        out float maxCord,
        out float maxTangent
    )
    {
        // These tessellation options were found by trial and error to find values that made
        // visual sense with a variety of SVG assets.

        // "Pixels per Unit" doesn't make sense for UI Toolkit since it will be displayed in
        // a pixels space.  We adjust the magic values below accordingly.
#if UNITY_2019_3_OR_NEWER
        float ppu = (SvgType == SVGType.UIToolkit) ? 1.0f : SvgPixelsPerUnit;
#else
        float ppu = SvgPixelsPerUnit;
#endif

        var bbox = VectorUtils.ApproximateSceneNodeBounds(sceneInfo.Scene.Root);
        float maxDim = Mathf.Max(bbox.width, bbox.height) / ppu;

        // The scene ratio gives a rough estimate of coverage % of the vector scene on the screen.
        // Higher values should result in a more dense tessellation.
        float sceneRatio = maxDim / (targetResolution * multiplier);

        stepDist = float.MaxValue; // No need for uniform step distance
#if UNITY_2019_3_OR_NEWER
        if (SvgType == SVGType.UIToolkit)
        {
            maxCord = Mathf.Max(0.01f, 2.0f * sceneRatio);
            maxTangent = Mathf.Max(0.1f, 3.0f * sceneRatio);
        }
        else
#endif
        {
            maxCord = Mathf.Max(0.01f, 75.0f * sceneRatio);
            maxTangent = Mathf.Max(0.1f, 100.0f * sceneRatio);
        }
    }

    private Sprite BuildSpriteFromGeometry(List<VectorUtils.Geometry> geometry, Rect rect)
    {
        return VectorUtils.BuildSprite(
            geometry,
            rect,
            SvgPixelsPerUnit,
            Alignment,
            CustomPivot,
            GradientResolution,
            true
        );
    }

    private Texture2D BuildTexture(Sprite sprite, string name)
    {
        int textureWidth = (int)sprite.rect.width;
        int textureHeight = (int)sprite.rect.height;

        Material mat = MaterialForSVGSprite(sprite);

        // Expand edges to avoid bilinear filter "edge outlines" caused by transparent black background.
        // Not necessary when using point filtering with 1 sample.
        bool expandEdges = FilterMode != FilterMode.Point || SampleCount > 1;

        // Dima:
        // disable manually since no shader in build ("Hidden/VectorExpandEdges")
        // or add this shader as reference in inspector to include in build
        // otherwise texture will be null
        expandEdges = false;

        var tex = VectorUtils.RenderSpriteToTexture2D(
            sprite,
            textureWidth,
            textureHeight,
            mat,
            SampleCount,
            expandEdges
        );
        tex.name = name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        return tex;
    }

    private Material MaterialForSVGSprite(Sprite sprite)
    {
        string path;
        if (sprite.texture != null)
            // When texture is present, use the VectorGradient shader
            path = "Unlit_VectorGradient";
        else
            path = "Unlit_Vector";

        if (SvgType == SVGType.UISVGImage)
            path += "UI";

        return Array.Find(_materials, m => m.name == path);
    }
}
