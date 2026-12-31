using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ParcelbotSetup
{
    const string Root = "Assets/Parcelbot", ArtPath = Root + "/Resources/Art/", ScenePath = Root + "/Scenes/Main.unity";

    [MenuItem("Parcelbot/Build Scene")]
    public static void BuildScene()
    {
        Directory.CreateDirectory(Root + "/Resources/Art");
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var palette = Mat("M_Palette", lit);
        palette.SetTexture("_BaseMap", Tex("palette"));
        palette.SetTexture("_EmissionMap", Tex("palette_glow"));
        palette.SetColor("_EmissionColor", Color.white * 0.55f);
        palette.EnableKeyword("_EMISSION");
        palette.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        Matte(palette);
        Matte(Mat("M_Flat", lit));
        Mat("M_Sky", Shader.Find("Parcelbot/Sky"));
        Mat("M_Spark", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        var pixel = Mat("M_Pixel", Shader.Find("Parcelbot/Pixel"));
        pixel.SetFloat("_Steps", 44f);
        PixelPass(pixel);

        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        rp.shadowDistance = 60f;
        rp.shadowCascadeCount = 1;
        rp.renderScale = 0.25f;
        rp.upscalingFilter = UpscalingFilterSelection.Point;
        rp.msaaSampleCount = 1;
        EditorUtility.SetDirty(rp);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        var sun = new GameObject("Moon").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.88f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = 0.75f;
        sun.transform.rotation = Quaternion.Euler(48f, 28f, 0f);
        RenderSettings.sun = sun;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.gameObject.AddComponent<AudioListener>();
        var extra = cam.GetUniversalAdditionalCameraData();
        extra.renderPostProcessing = false;
        extra.antialiasing = AntialiasingMode.None;
        new GameObject("Parcelbot").AddComponent<Game>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.bundleVersion = "2.0.0";
        AssetDatabase.SaveAssets();
        Debug.Log("Parcelbot scene built");
    }

    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/Models/{name}.png");

    static Material Mat(string name, Shader shader)
    {
        string path = ArtPath + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) { m.shader = shader; EditorUtility.SetDirty(m); return m; }
        m = new Material(shader);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Matte(Material m)
    {
        m.SetFloat("_Smoothness", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.enableInstancing = true;
    }

    static void PixelPass(Material mat)
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        foreach (var f in data.rendererFeatures) if (f is not FullScreenPassRendererFeature) f.SetActive(false);
        if (data.rendererFeatures.Exists(f => f is FullScreenPassRendererFeature { name: "Pixel" })) return;
        var feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
        feature.name = "Pixel";
        feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        feature.fetchColorBuffer = true;
        feature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
        feature.passMaterial = mat;
        AssetDatabase.AddObjectToAsset(feature, data);
        data.rendererFeatures.Add(feature);
        typeof(ScriptableRendererData).GetMethod("ValidateRendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(data, null);
        data.SetDirty();
        EditorUtility.SetDirty(data);
    }

    [MenuItem("Parcelbot/Build Windows")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Parcelbot.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Parcelbot build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    [MenuItem("Parcelbot/Clear Progress")]
    public static void ClearProgress() => PlayerPrefs.DeleteAll();
}
