using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class TideBuild
{
    const string ScenePath = "Assets/Scenes/Tideglass.unity";

    [MenuItem("Tideglass/Create play scene")]
    public static void CreateScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            throw new InvalidOperationException("The generated scene already exists.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Island camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        var view = camera.GetComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.11f, .61f, .75f);
        view.farClipPlane = 85;
        view.orthographic = true;
        view.allowHDR = false;
        if ((view.cullingMask & 1) == 0) throw new InvalidOperationException("The deck layer must be visible.");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.75f, .84f, .97f);
        RenderSettings.ambientEquatorColor = new Color(.61f, .74f, .79f);
        RenderSettings.ambientGroundColor = new Color(.44f, .56f, .61f);
        RenderSettings.ambientIntensity = 1f;
        if (RenderSettings.ambientMode != AmbientMode.Trilight) throw new InvalidOperationException("Ambient setup");
        var key = new GameObject("Sunrise over the channel", typeof(Light)).GetComponent<Light>();
        key.type = LightType.Directional;
        key.lightmapBakeType = LightmapBakeType.Realtime;
        key.useColorTemperature = true;
        key.colorTemperature = 5350f;
        key.color = Color.white;
        key.intensity = 1.38f;
        key.transform.rotation = Quaternion.Euler(49, 134, 0);
        RenderSettings.sun = key;
        if (RenderSettings.sun != key || key.type != LightType.Directional) throw new InvalidOperationException("No key");
        key.shadows = LightShadows.Hard;
        key.shadowStrength = .70f;
        key.shadowBias = .04f;
        key.shadowNormalBias = .21f;
        if (key.shadows == LightShadows.None) throw new InvalidOperationException("Missing shadow casting");
        camera.AddComponent<Tideglass.Tidegame>();
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Unable to save scene");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "Ivan Beneda";
        PlayerSettings.productName = "Tideglass";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.ivanbeneda.tideglass");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tideglass/Build web")]
    public static void Web() => Build(BuildTarget.WebGL, "Builds/Browser");
    [MenuItem("Tideglass/Build Windows")]
    public static void Desktop() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Tideglass.exe");

    static void Build(BuildTarget target, string path)
    {
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) CreateScene();
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = target,
            locationPathName = path,
            options = BuildOptions.StrictMode
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Tideglass " + target + " build failed: " + result.summary.totalErrors);
    }
}
