using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>UIの位置移動とイーズアウトを共通管理する。</summary>
public class MoveUIElements : MonoBehaviour
{
    [SerializeField, Min(0.01f), Tooltip("移動の進行速度。5なら約0.2秒で到着します。")]
    float moveSpeed = 5f;
    [SerializeField] protected RectTransform target;
    [SerializeField, Tooltip("項目を切り替える際の横方向の移動間隔。")]
    float offsetX = 800f;
    [FormerlySerializedAs("leftArrow"), SerializeField] Button leftButton;
    [FormerlySerializedAs("rightArrow"), SerializeField] Button rightButton;
    Vector2 firstPosition;
    int currentIndex;
    Coroutine moveCoroutine;

    /// <summary>移動対象と初期位置を取得し、左右ボタンの入力を登録する。</summary>
    protected virtual void Awake()
    {
        if (target == null) target = GetComponent<RectTransform>();
        if (target == null) return;

        firstPosition = target.anchoredPosition;
        currentIndex = 0;
        if (leftButton != null) leftButton.onClick.AddListener(MoveLeft);
        if (rightButton != null) rightButton.onClick.AddListener(MoveRight);
        RefreshButtons();
    }

    /// <summary>左側の項目へ移動する。</summary>
    public void MoveLeft() => MoveToIndex(currentIndex - 1);

    /// <summary>右側の項目へ移動する。</summary>
    public void MoveRight() => MoveToIndex(currentIndex + 1);

    /// <summary>範囲内の項目へ移動し、移動先を基準にボタンの可否を更新する。</summary>
    public void MoveToIndex(int index)
    {
        if (target == null || !isActiveAndEnabled || index < 0 || index >= target.childCount || index == currentIndex) return;

        // 補間中も移動先の番号を基準にし、一覧の端を超えないようにする。
        currentIndex = index;
        RefreshButtons();
        MoveTo(firstPosition + Vector2.left * (Mathf.Abs(offsetX) * currentIndex));
    }

    /// <summary>一覧の端では対応する方向のボタンを無効にする。</summary>
    void RefreshButtons()
    {
        if (leftButton != null) leftButton.interactable = currentIndex > 0;
        if (rightButton != null) rightButton.interactable = target != null && currentIndex < target.childCount - 1;
    }

    /// <summary>アンカー基準の指定位置へ移動する。移動中の要求は現在位置から引き継ぐ。</summary>
    public void MoveTo(Vector2 end)
    {
        if (target == null || !isActiveAndEnabled) return;
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(MoveCoroutine(end));
    }

    /// <summary>現在位置から指定位置へイーズアウトで補間する。</summary>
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

    /// <summary>無効化時に移動処理を停止し、再表示後の要求に備える。</summary>
    protected virtual void OnDisable()
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = null;
    }

    /// <summary>破棄時にボタンの入力登録を解除する。</summary>
    protected virtual void OnDestroy()
    {
        if (leftButton != null) leftButton.onClick.RemoveListener(MoveLeft);
        if (rightButton != null) rightButton.onClick.RemoveListener(MoveRight);
    }
}
