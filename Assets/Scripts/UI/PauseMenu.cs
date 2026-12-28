using UnityEngine;

/// <summary>途中退出の確認パネルが表示されている間、試合を停止する。</summary>
public sealed class PauseMenu : MonoBehaviour
{
    GameManager owner;
    bool ownsPause;

    /// <summary>パネル表示時に停止を要求し、停止できない場合は閉じる。</summary>
    void OnEnable()
    {
        owner = GameManager.Instance;
        ownsPause = owner != null && owner.PauseGame();
        if (!ownsPause) gameObject.SetActive(false);
    }

    /// <summary>パネルを閉じたとき、自分が開始した停止だけを解除する。</summary>
    void OnDisable()
    {
        if (ownsPause && owner != null) owner.ResumeGame();
        ownsPause = false;
        owner = null;
    }
}
