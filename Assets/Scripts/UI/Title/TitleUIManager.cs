using UnityEngine;
using UnityEngine.SceneManagement;


/// <summary>
/// タイトルシーンの全てのUIを管理するクラス
/// </summary>
public class TitleUIManager : SceneSingleton<TitleUIManager>
{
    [SerializeField] Canvas homeCnavas;
    [SerializeField] Canvas difficultyCanvas;

    /// <summary>タイトル画面の初期表示を設定する。</summary>
    protected override void OnSingletonAwake()
    {
        Initialize();
    }

    /// <summary>
    /// 初期化処理
    /// </summary>
    void Initialize()
    {
        homeCnavas.enabled = true;
        difficultyCanvas.enabled = false;
    }

    /// <summary>
    /// タイトルシーンから難易度選択画面へ遷移する処理
    /// </summary>
    public void ChangeTitleToDifficulty()
    {
        homeCnavas.enabled = false;
        difficultyCanvas.enabled = true;
    }

    /// <summary>
    /// 難易度選択画面からタイトル画面へ遷移する処理
    /// </summary>
    public void ChangeDifficultyToTitle()
    {
        homeCnavas.enabled = true;
        difficultyCanvas.enabled = false;
    }
}