using System;
using System.Collections;
using UnityEngine;

/// <summary>現在値から目標値へ移動し、指定時間後に基準値へ戻す。</summary>
public static class EffectTween
{
    /// <summary>目標値を保持した後、基準値へ戻す。</summary>
    public static IEnumerator Pulse(Func<float> read, Action<float> write, float target,
        float baseline, float speed, float hold)
    {
        yield return To(read, write, target, speed);
        if (hold > 0f) yield return new WaitForSeconds(hold);
        yield return To(read, write, baseline, speed);
    }

    /// <summary>現在値から目標値へ時間をかけて補間する。</summary>
    public static IEnumerator To(Func<float> read, Action<float> write, float target, float duration)
    {
        float start = read();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            write(Mathf.Lerp(start, target, EasingConst.EaseOutPow(elapsed / duration)));
            elapsed += Time.deltaTime;
            yield return null;
        }
        write(target);
    }
}
