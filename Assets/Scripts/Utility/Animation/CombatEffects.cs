using System;
using System.Collections;
using UnityEngine;

/// <summary>戦闘イベントに対応する演出の種類を表す。</summary>
public enum CombatEffectCue { FingerStrike, Counter, TakeDamage, Technique, BreakOut }

/// <summary>戦闘演出を各コンポーネントへ通知する。</summary>
public static class CombatEffects
{
    /// <summary>技成功前の照明演出を通知する。</summary>
    public static void TechniqueBeforeSuccess() => GlobalLightEffect.Instance.TechniqueBeforeSuccess();

    /// <summary>戦闘演出をカメラ、照明、Volume、時間制御へ通知する。</summary>
    public static void Play(CombatEffectCue cue, bool slowTime = true)
    {
        switch (cue)
        {
            case CombatEffectCue.FingerStrike:
                CameraShake.Instance.ShakeFingerStrike();
                CameraZoom.Instance.FingerStrike();
                GlobalLightEffect.Instance.FingerStrike();
                GlobalVolumeEffect.Instance.FingerStrike();
                if (slowTime) TimeStop.Instance.FingerStrike();
                break;
            case CombatEffectCue.Counter:
                CameraShake.Instance.ShakeCounter();
                CameraZoom.Instance.Counter();
                GlobalLightEffect.Instance.Counter();
                GlobalVolumeEffect.Instance.Counter();
                if (slowTime) TimeStop.Instance.Counter();
                break;
            case CombatEffectCue.TakeDamage:
                CameraShake.Instance.ShakeTakeDamage();
                CameraZoom.Instance.TakeDamage();
                GlobalLightEffect.Instance.TakeDamage();
                GlobalVolumeEffect.Instance.TakeDamage();
                if (slowTime) TimeStop.Instance.TakeDamage();
                break;
            case CombatEffectCue.Technique:
                CameraShake.Instance.ShakeTechnique();
                CameraZoom.Instance.Technique();
                GlobalLightEffect.Instance.Technique();
                GlobalVolumeEffect.Instance.Technique();
                if (slowTime) TimeStop.Instance.Technique();
                break;
            case CombatEffectCue.BreakOut:
                CameraShake.Instance.ShakeBreakOut();
                CameraZoom.Instance.BreakOut();
                GlobalLightEffect.Instance.BreakOut();
                GlobalVolumeEffect.Instance.BreakOut();
                if (slowTime) TimeStop.Instance.BreakOut();
                break;
        }
    }
}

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
