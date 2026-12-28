using UnityEditor;
using UnityEngine;

/// <summary>Editorで保存済みのゲームデータを初期化する。</summary>
public static class PlayerPrefsResetMenu
{
    /// <summary>確認後、PlayerPrefsの保存内容をすべて削除する。</summary>
    [MenuItem("Tools/FingerDojo/PlayerPrefsを初期化")]
    public static void ResetAll()
    {
        if (!EditorUtility.DisplayDialog(
            "保存データの初期化",
            "難易度解放・音量設定などの保存データを削除します。",
            "初期化する", "キャンセル"))
            return;

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log("PlayerPrefsを初期化しました。");
    }
}