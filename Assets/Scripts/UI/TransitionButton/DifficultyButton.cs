using UnityEngine;
using UnityEngine.UI;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;

/// <summary>
/// 各々の難易度ボタン
/// </summary>
public class DifficultyButton : TransitionButtonBase
{
    [SerializeField] int difficultyId;

    /// <summary>
    /// ボタンが押された時の処理(難易度設定)
    /// </summary>
    protected override void OnClick()
    {
        int index = Mathf.Clamp(difficultyId, 0, 4);
        EnemyDifficultySelection.Selected = (EnemyDifficulty)index;
        // ビルド設定に登録されたゲームシーン名を共通の遷移処理から取得する。
        SceneChangeManager.ChangeScene(SceneName.Game);
    }
}
