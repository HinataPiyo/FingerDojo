using System.Collections;
using UnityEngine;

/// <summary>戦闘演出中の時間倍率を一時的に変更し、復元する。</summary>
public class TimeStop : SceneSingleton<TimeStop>
{
    const float SlowTimeScale = 0.1f;
    Coroutine effect;
    float previousTimeScale;
    float endTime;

    /// <summary>指撃命中の低速演出を開始する。</summary>
    public void FingerStrike() => StartStop(0.01f);
    /// <summary>Counter成功の低速演出を開始する。</summary>
    public void Counter() => StartStop(0.1f);
    /// <summary>被ダメージの低速演出を開始する。</summary>
    public void TakeDamage() => StartStop(0.1f);
    /// <summary>技命中の低速演出を開始する。</summary>
    public void Technique() => StartStop(0.3f);
    /// <summary>ブレイク成立の低速演出を開始する。</summary>
    public void BreakOut() => StartStop(0.3f);

    /// <summary>実時間の終了予定を更新し、必要なら時間倍率を下げる。</summary>
    void StartStop(float duration = 0)
    {
        if (duration <= 0f || Time.timeScale <= 0f) return;
        endTime = Mathf.Max(endTime, Time.realtimeSinceStartup + duration);
        if (effect != null) return;
        previousTimeScale = Time.timeScale;
        Time.timeScale = Mathf.Min(previousTimeScale, SlowTimeScale);
        effect = StartCoroutine(TimeStopEffect());
    }

    /// <summary>実時間の終了予定まで待ち、時間倍率を復元する。</summary>
    IEnumerator TimeStopEffect()
    {
        while (Time.realtimeSinceStartup < endTime) yield return null;
        RestoreTime();
    }

    /// <summary>演出開始前の時間倍率を復元する。</summary>
    void RestoreTime()
    {
        if (effect == null) return;
        Time.timeScale = previousTimeScale;
        effect = null;
        endTime = 0f;
    }

    /// <summary>低速演出を中断し、変更前の時間倍率に戻す。</summary>
    public void Cancel()
    {
        if (effect == null) return;
        StopCoroutine(effect);
        RestoreTime();
    }

    /// <summary>無効化時に低速演出を停止して時間倍率を復元する。</summary>
    void OnDisable()
    {
        Cancel();
    }
}
