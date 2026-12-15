using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

// A player build never needs the old test targets or their initial NavMesh.
public class BriarBuildScene : IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (scene.name != "SampleScene") return;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<EnemyAI>()) root.SetActive(false);
            if (root.GetComponent<ChampionController>()) root.GetComponent<NavMeshAgent>().enabled=false;
        }
    }
}

public static class BriarBuild
{
    [MenuItem("Briarwick/Build Windows game")]
    public static void Windows() => Build(false);
    public static void TestPlayer() => Build(true);

    static void Build(bool test)
    {
        string folder=test?"TestPlayer":"Briarwick";
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{"Assets/Scenes/SampleScene.unity"},
            locationPathName="Builds/"+folder+"/Briarwick.exe",
            target=BuildTarget.StandaloneWindows64,
            options=test?BuildOptions.Development:BuildOptions.None
        });
        if(result.summary.result!=BuildResult.Succeeded)
            throw new System.Exception("Briarwick build failed. See editor log.");
    }
}
