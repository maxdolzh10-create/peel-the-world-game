using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using UnityEditor.Build;
using UnityEngine.Rendering;

public static class IslandSetup
{
    static bool smallBuild;
    static bool visualBuild;
    [MenuItem("Peel the World/Build Windows with MK-II")]
    public static void BuildVisualWindows()
    {
        VisualAssets.Generate();
        YumeImporter.Generate();
        ScraperImporter.Generate();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var game=Object.FindFirstObjectByType<PeelGame>();
        if(!game) throw new System.Exception("PeelGame missing from scene");
        game.oceanShader=Shader.Find("Peel/Ocean");
        game.skyShader=Shader.Find("Skybox/Procedural");
        if(!game.oceanShader) throw new System.Exception("Ocean shader missing");
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        visualBuild=true;
        BuildWindows();
    }
    public static void BuildSmallWindows()
    {
        smallBuild=true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.High);
        BuildWindows();
    }
    public static void GenerateAndBuild()
    {
        CreateScene();
        BuildWindows();
    }
    public static void UpgradeAndBuild()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var game=Object.FindFirstObjectByType<PeelGame>();
        if(!game) throw new System.Exception("PeelGame missing from scene");
        game.skyShader=Shader.Find("Skybox/Procedural");
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        BuildWindows();
    }
    [MenuItem("Peel the World/Create island scene")]
    public static void CreateScene()
    {
        const string folder = "Assets/Scenes";
        const string scenePath = folder + "/Island.unity";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Peel the World");
        var game = root.AddComponent<PeelGame>();
        game.surfaceShader = Shader.Find("Peel/Surface");
        game.standardShader = Shader.Find("Standard");
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.productName = "Peel the World";
        PlayerSettings.companyName = "Island Workshop";
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Peel the World/Build Windows")]
    public static void BuildWindows()
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath,
            visualBuild ? "../../PeelTheWorld-Windows-MKII" : smallBuild ? "../../PeelTheWorld-Windows-small" : "../../PeelTheWorld-Windows-v2"));
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/Island.unity" },
            locationPathName = Path.Combine(output, "PeelTheWorld.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result);
    }
}
