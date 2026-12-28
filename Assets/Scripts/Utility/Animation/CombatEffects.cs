/// <summary>戦闘イベントに対応する演出の種類を表す。</summary>
public enum CombatEffectCue { FingerStrike, Counter, TakeDamage, Technique, BreakOut, TechniqueCounter }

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
            case CombatEffectCue.TechniqueCounter:
                // 技への反撃は専用の入口から通知し、通常Counterと独立して調整できるようにする。
                CameraShake.Instance.ShakeTechniqueCounter();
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
