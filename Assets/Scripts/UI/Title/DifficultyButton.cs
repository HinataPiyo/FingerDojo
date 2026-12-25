using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;

/// <summary>
/// 各々の難易度ボタン
/// </summary>
public class DifficultyButton : MonoBehaviour
{
    [System.Serializable]
    struct DifficultyData
    {
        public string tag;
        public ScriptableObject profileSO;
        public int difficultyId;
    }

    [SerializeField] DifficultyData difficulty;
    Button button;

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
        SceneManager.LoadScene("BattleScene");
    }
}
