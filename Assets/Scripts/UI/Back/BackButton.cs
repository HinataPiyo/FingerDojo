using UnityEngine;
/// <summary>画面を戻るボタンの操作を処理する。</summary>
public class BackButton : MonoBehaviour
{
    /// <summary>
    /// 難易度選択画面からホーム画面へ遷移
    /// </summary>
    public void DifficultyToHome()
    {
        TitleUIManager.Instance.ChangeDifficultyToTitle();
    }

    /// <summary>バトル画面から共通のロード画面を経由してホームへ戻る。</summary>
    public void BattleToHome()
    {
        SceneChangeManager.ChangeScene(SceneName.Title);
    }
}
