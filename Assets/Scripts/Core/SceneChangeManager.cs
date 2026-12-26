using System.Collections.Generic;
using UnityEngine;


/// <summary>遷移先のシーンを表す。</summary>
public enum SceneName { Title, Game }

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class SceneChangeManager : SceneSingleton<SceneChangeManager>
{
    static Dictionary<SceneName, string> scenePaths = new Dictionary<SceneName, string>()
    {
        { SceneName.Title, "TitleScene" },
        { SceneName.Game, "GameScene" }
    };

    /// <summary>共通のロード画面を経由して指定シーンへ遷移する。</summary>
    public static void ChangeScene(SceneName name)
    {
        if (!scenePaths.TryGetValue(name, out string path))
        {
            Debug.LogError($"遷移先が未登録です。{name}");
            return;
        }
        SceneLoadingScreen.Load(path);
    }
}
