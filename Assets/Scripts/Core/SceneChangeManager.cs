using System.Collections.Generic;
using UnityEngine;


public enum SceneName { Title, Game }

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class SceneChangeManager : SceneSingleton<SceneChangeManager>
{
    static Dictionary<SceneName, string> scenePaths = new Dictionary<SceneName, string>()
    {
        { SceneName.Title, "TitleScene" },
        { SceneName.Game, "GameScene" }
    };

    public static void ChangeScene(SceneName name) => UnityEngine.SceneManagement.SceneManager.LoadScene(scenePaths[name]);
}