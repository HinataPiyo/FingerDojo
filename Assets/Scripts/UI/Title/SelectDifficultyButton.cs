using UnityEngine;
using UnityEngine.UI;

/// <summary>難易度選択画面を開くボタンを管理する。</summary>
public class SelectDifficultyButton : MonoBehaviour
{
    Button button;

    /// <summary>難易度選択ボタンのクリックを登録する。</summary>
    void Start()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(ButtonOnClick);
    }

    /// <summary>
    /// タイトルシーンから難易度選択画面へ遷移する処理
    /// </summary>
    void ButtonOnClick()
    {
        TitleUIManager.Instance.ChangeTitleToDifficulty();
    }
}
