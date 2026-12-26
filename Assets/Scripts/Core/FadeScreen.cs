using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 画面のフェードを行う。
/// 暗転中に行いたい処理は、イベント購読ではなく <see cref="FadeInToFadeOut"/> の引数で渡す。
/// </summary>
public class FadeScreen : SceneSingleton<FadeScreen>
{
    [SerializeField] CanvasGroup canvasGroup;

    const float WAIT_BLACK_SCREEN_DURATION = 0.2f;
    readonly WaitForSecondsRealtime waitBlackScreenDuration = new WaitForSecondsRealtime(WAIT_BLACK_SCREEN_DURATION);
    Coroutine transition;

    /// <summary>初回表示を暗転状態から開始する。</summary>
    protected override void OnSingletonAwake()
    {
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }

    /// <summary>初回表示時に進行中のフェードがなければ画面を開く。</summary>
    void Start()
    {
        if (transition == null) FadeFromBlack();
    }

    /// <summary>進行中のフェードを引き継いで画面を暗転させる。</summary>
    public Coroutine FadeToBlack(Action onBlack = null, float duration = 0.5f)
    {
        return StartTransition(1f, duration, onBlack);
    }

    /// <summary>進行中のフェードを引き継いで画面を表示する。</summary>
    public Coroutine FadeFromBlack(float duration = 0.5f)
    {
        return StartTransition(0f, duration, null);
    }

    /// <summary>同時に複数のフェードが透明度を書き換えないようにする。</summary>
    Coroutine StartTransition(float target, float duration, Action completed)
    {
        if (transition != null) StopCoroutine(transition);
        transition = StartCoroutine(Transition(target, duration, completed));
        return transition;
    }

    /// <summary>指定の透明度に到達してから後続処理を呼ぶ。</summary>
    IEnumerator Transition(float target, float duration, Action completed)
    {
        yield return FadeCanvasGroup(canvasGroup.alpha, target, duration);
        transition = null;
        completed?.Invoke();
    }

    /// <summary>現在の透明度から暗転する。</summary>
    public IEnumerator FadeInCoroutine(float duration = 0.5f)
    {
        yield return FadeCanvasGroup(canvasGroup.alpha, 1f, duration);
    }

    /// <summary>現在の透明度から画面を開く。</summary>
    public IEnumerator FadeOutCoroutine(float duration = 0.5f)
    {
        yield return FadeCanvasGroup(canvasGroup.alpha, 0f, duration);
    }

    /// <summary>
    /// 暗転して、完全に暗くなった時点で onBlackScreen を呼び、待機後にフェードアウトする
    /// </summary>
    /// <param name="onBlackScreen">画面が真っ暗になった瞬間に一度だけ呼ばれる処理</param>
    public IEnumerator FadeInToFadeOut(Action onBlackScreen = null, float duration = 0.5f)
    {
        yield return FadeToBlack(null, duration);
        onBlackScreen?.Invoke();
        yield return waitBlackScreenDuration;
        yield return FadeFromBlack(duration);
    }

    /// <summary>時間停止中も透明度と入力遮断を更新する。</summary>
    IEnumerator FadeCanvasGroup(float start, float end, float duration)
    {
        canvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, end, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = end;
        canvasGroup.blocksRaycasts = end > 0f;
    }

    /// <summary>暗転中に指定処理を実行して画面を開く。</summary>
    public void StartFadeInToFadeOut(Action onBlackScreen = null) => StartCoroutine(FadeInToFadeOut(onBlackScreen, 0.5f));

    /// <summary>暗転を開始する。</summary>
    public void StartFadeIn()
    {
        FadeToBlack();
    }
    /// <summary>画面を開くフェードを開始する。</summary>
    public void StartFadeOut()
    {
        FadeFromBlack();
    }
    /// <summary>暗転と画面表示を続けて行う。</summary>
    public void StartFadeInToFadeOut() => StartCoroutine(FadeInToFadeOut());
}
