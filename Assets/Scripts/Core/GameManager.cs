using System.Collections;
using UnityEngine;

public enum GameState { None = -1, Playing, Pause, GameClear, GameOver }
public partial class GameManager : SceneSingleton<GameManager>
{

    public bool isGameEnd;

    /// <summary>
    /// GameOver処理
    /// </summary>
    public void GameOver()
    {
        if (isGameEnd) return;

        isGameEnd = true;
        GameUIManager.Instance?.GameOver();
    }

    /// <summary>
    /// GameClear処理
    /// </summary>
    public void GameClear()
    {
        if (isGameEnd) return;

        isGameEnd = true;
        GameUIManager.Instance?.GameClear();
    }
}