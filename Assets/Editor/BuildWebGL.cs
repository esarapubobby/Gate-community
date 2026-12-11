using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWebGL
{
    [MenuItem("Tools/BuildWebGL")]
    public static void Run()
    {
        // WebGL player settings tuned for a small, mobile-friendly build.
        var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
        var so = new SerializedObject(ps);
        SetInt(so, "webGLInitialMemorySize", 128);
        SetInt(so, "webGLMaximumMemorySize", 2048);
        SetInt(so, "webGLCompressionFormat", 1);      // Brotli
        SetInt(so, "webGLDecompressionFallback", 1);  // works on plain static hosts
        SetInt(so, "webGLDebugSymbols", 0);
        SetInt(so, "webGLExceptionSupport", 0);       // full exception support costs size
        so.ApplyModifiedPropertiesWithoutUndo();

        PlayerSettings.SetManagedStrippingLevel(
            UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        // WebGL only supports WebGL2 / GLES3; static batching is on by default for this platform.
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

        var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
        var report = BuildPipeline.BuildPlayer(scenes, "Builds/WebGL", BuildTarget.WebGL, BuildOptions.None);

        Debug.Log("BUILD RESULT " + report.summary.result +
                  " totalSize=" + (report.summary.totalSize / (1024f * 1024f)).ToString("F2") + " MB");
    }

    static void SetInt(SerializedObject so, string name, int value)
    {
        var p = so.FindProperty(name);
        if (p != null) p.intValue = value;
    }
}
