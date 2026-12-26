using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>難易度一覧を左右に移動し、両端で対応する矢印を無効化する。</summary>
public class MoveDifficultyButtons : MonoBehaviour
{
    [SerializeField] float offsetX = 800f;
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] Button leftArrow;
    [SerializeField] Button rightArrow;
    [SerializeField] RectTransform target;

    Coroutine moveCoroutine;
    Vector2 firstPosition;
    int currentIndex;

    /// <summary>初期位置を記録し、矢印の入力と端の表示を設定する。</summary>
    void Awake()
    {
        firstPosition = target.anchoredPosition;
        currentIndex = 0;
        leftArrow.onClick.AddListener(MoveLeft);
        rightArrow.onClick.AddListener(MoveRight);
        RefreshArrows();
    }

    /// <summary>左側の難易度へ移動する。</summary>
    void MoveLeft() => MoveToIndex(currentIndex - 1);

    /// <summary>右側の難易度へ移動する。</summary>
    void MoveRight() => MoveToIndex(currentIndex + 1);

    /// <summary>範囲内の難易度へ移動し、移動先に合わせて矢印を更新する。</summary>
    void MoveToIndex(int index)
    {
        if (index < 0 || index >= target.childCount || index == currentIndex) return;

        // アニメーション中の連続入力も移動先の番号を基準にし、端を超えないようにする。
        currentIndex = index;
        RefreshArrows();
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        // 右へ進むと一覧を左へ動かし、次の難易度を表示する。
        Vector2 end = firstPosition + Vector2.left * (Mathf.Abs(offsetX) * currentIndex);
        moveCoroutine = StartCoroutine(MoveCoroutine(end));
    }

    /// <summary>現在の移動先が端の場合、その方向の矢印を押せなくする。</summary>
    void RefreshArrows()
    {
        leftArrow.interactable = currentIndex > 0;
        rightArrow.interactable = currentIndex < target.childCount - 1;
    }

    /// <summary>現在位置から指定位置までイーズアウトで移動する。</summary>
    IEnumerator MoveCoroutine(Vector2 end)
    {
        Vector2 start = target.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed = Mathf.Min(1f, elapsed + Time.deltaTime * Mathf.Max(0.01f, moveSpeed));
            target.anchoredPosition = Vector2.Lerp(start, end, EasingConst.EaseOutPow(elapsed));
            yield return null;
        }
        target.anchoredPosition = end;
        moveCoroutine = null;
    }

    /// <summary>破棄時に矢印の入力登録を解除する。</summary>
    void OnDestroy()
    {
        if (leftArrow != null) leftArrow.onClick.RemoveListener(MoveLeft);
        if (rightArrow != null) rightArrow.onClick.RemoveListener(MoveRight);
    }
}
