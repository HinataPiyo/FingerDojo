using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FingerDojo.EnemyAI.Core;
using FingerDojo.EnemyAI.Data;
using System.Collections.Generic;

/// <summary>
/// 各々の難易度ボタン
/// </summary>
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class DifficultyButton : TransitionButtonBase
{
    [SerializeField] int difficultyId;
    [SerializeField] GameObject restrictionUI;
    [SerializeField] TMP_Text restrictionDescription;

    static Dictionary<EnemyDifficulty, string> names = new Dictionary<EnemyDifficulty, string>()
    {
        { EnemyDifficulty.Easy, "易しい" },
        { EnemyDifficulty.Normal, "普通" },
        { EnemyDifficulty.Hard, "難しい" },
        { EnemyDifficulty.Master, "達人" },
        { EnemyDifficulty.Transcendent, "超越者" }
    };

    /// <summary>保存済みの解放状況をボタンと制限表示へ反映する。</summary>
    protected override void Initialize()
    {
        bool unlocked = DifficultyProgress.IsUnlocked(difficultyId);
        if (restrictionUI != null) restrictionUI.SetActive(!unlocked);
        // 解放に必要な直前の難易度を表示し、条件と保存ルールの食い違いを防ぐ。
        if (!unlocked && restrictionDescription != null && difficultyId > 0 && difficultyId <= (int)EnemyDifficulty.Transcendent)
            restrictionDescription.text = $"{names[(EnemyDifficulty)(difficultyId - 1)]}を\nクリアする";
    }

    /// <summary>
    /// ボタンが押された時の処理(難易度設定)
    /// </summary>
    protected override void OnClick()
    {
        if (!DifficultyProgress.IsUnlocked(difficultyId)) return;
        int index = Mathf.Clamp(difficultyId, 0, 4);
        EnemyDifficultySelection.Selected = (EnemyDifficulty)index;
        // ビルド設定に登録されたゲームシーン名を共通の遷移処理から取得する。
        SceneChangeManager.ChangeScene(SceneName.Game);
    }
}

/// <summary>難易度のクリア順と解放状態を保存する。</summary>
public static class DifficultyProgress
{
    const string HighestUnlockedKey = "Difficulty.HighestUnlocked";
    const int LastDifficulty = (int)EnemyDifficulty.Transcendent;

    /// <summary>Easyは最初から解放し、保存値を有効範囲に収める。</summary>
    public static bool IsUnlocked(int id) => id >= 0 && id <= Mathf.Clamp(PlayerPrefs.GetInt(HighestUnlockedKey, 0), 0, LastDifficulty);

    /// <summary>解放済み難易度での勝利時に次の難易度を解放する。</summary>
    public static void RecordWin(EnemyDifficulty difficulty)
    {
        int id = (int)difficulty;
        if (!IsUnlocked(id)) return;
        int next = Mathf.Min(id + 1, LastDifficulty);
        if (next <= PlayerPrefs.GetInt(HighestUnlockedKey, 0)) return;
        PlayerPrefs.SetInt(HighestUnlockedKey, next);
        PlayerPrefs.Save();
    }
}
