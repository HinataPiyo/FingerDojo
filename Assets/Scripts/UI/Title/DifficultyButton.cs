using UnityEngine;
using UnityEngine.UI;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;

/// <summary>
/// 各々の難易度ボタン
/// </summary>
public class DifficultyButton : MonoBehaviour
{
    /// <summary>難易度ボタンに対応する設定を保持する。</summary>
    [System.Serializable]
    struct DifficultyData
    {
        public string tag;
        public ScriptableObject profileSO;
        public int difficultyId;
    }

    [SerializeField] DifficultyData difficulty;
    Button button;

    /// <summary>難易度ボタンのクリックを登録する。</summary>
    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(ButtonOnClick);
    }

    /// <summary>
    /// ボタンが押された時の処理(難易度設定)
    /// </summary>
    void ButtonOnClick()
    {
        int index = Mathf.Clamp(difficulty.difficultyId, 0, 4);
        EnemyDifficultySelection.Selected = (EnemyDifficulty)index;
        // ビルド設定に登録されたゲームシーン名を共通の遷移処理から取得する。
        SceneChangeManager.ChangeScene(SceneName.Game);
    }
}
