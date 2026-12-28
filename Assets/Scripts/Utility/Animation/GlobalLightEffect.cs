using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>2Dライトの色と強度を戦闘演出に合わせて変化させる。</summary>
public class GlobalLightEffect : SceneSingleton<GlobalLightEffect>
{
    Light2D globalLight;
    [SerializeField] Light2D light_1;
    [SerializeField] Light2D light_2;

    const float DefaultNormalLightIntensity = 2f;
    const float DefaultGlobalLightIntensity = 1f;
    const float IntensityFadeInSpeed = 0.05f;
    const float IntensityFadeOutSpeed = 0.2f;

    /// <summary>行動状態に対応する照明色と強度を保持する。</summary>
    [System.Serializable]
    public class EffectData
    {
        public StateType state;
        [Range(0f, 2f)] public float intensity;
        public Color color;
    }

    [SerializeField] EffectData[] effects = new EffectData[]
    {
        new EffectData{state = StateType.FingerStrike, intensity = 1.5f},
        new EffectData{state = StateType.Counter, intensity = 1.2f},
        new EffectData{state = StateType.Hit, intensity = 0.8f},
        new EffectData{state = StateType.Technique, intensity = 1.3f},
        new EffectData{state = StateType.BreakOut, intensity = 0.5f}
    };

    Coroutine currentEffect;

    /// <summary>演出対象のLight2Dを取得する。</summary>
    protected override void OnSingletonAwake()
    {
        globalLight = GetComponent<Light2D>();
    }

    /// <summary>指定状態の照明色を設定から取得する。</summary>
    Color GetColor(StateType state)
    {
        foreach(var e in effects)
            if(e.state == state) return e.color;
        return Color.white;
    }

    /// <summary>指定状態の照明強度を設定から取得する。</summary>
    float GetIntensity(StateType state)
    {
        foreach(var e in effects)
            if(e.state == state) return e.intensity;
        return DefaultGlobalLightIntensity;
    }

    /// <summary>指撃命中の照明を再生する。</summary>
    public void FingerStrike() => PlayEffect(GetIntensity(StateType.FingerStrike), GetColor(StateType.FingerStrike));
    /// <summary>Counter成功の照明を再生する。</summary>
    public void Counter() => PlayEffect(GetIntensity(StateType.Counter), GetColor(StateType.Counter));
    /// <summary>被ダメージの照明を再生する。</summary>
    public void TakeDamage() => PlayEffect(GetIntensity(StateType.Hit), GetColor(StateType.Hit));
    /// <summary>技命中の照明を再生する。</summary>
    public void Technique() => PlayEffect(GetIntensity(StateType.Technique), GetColor(StateType.Technique));
    /// <summary>技成功前の照明を再生する。</summary>
    public void TechniqueBeforeSuccess() => PlayEffect(1.5f, new Color(0.933f, 0.910f, 0.667f));
    /// <summary>ブレイク成立の照明を再生する。</summary>
    public void BreakOut() => PlayEffect(GetIntensity(StateType.BreakOut), GetColor(StateType.BreakOut));

    /// <summary>進行中の照明演出を置き換える。</summary>
    void PlayEffect(float intensity, Color color, float duration = 0.1f)
    {
        if (currentEffect != null) StopCoroutine(currentEffect);
        currentEffect = StartCoroutine(IntensityEffect(intensity, duration, color));
    }

    /// <summary>照明を目標値へ移し、保持後に標準値へ戻す。</summary>
    IEnumerator IntensityEffect(float intensity, float duration, Color color)
    {
        // 子処理を別起動せず、演出を停止した際に古い補間が残らないようにする。
        yield return GlobalLight(intensity, color);
        
        yield return new WaitForSeconds(duration);
        yield return RestoreLights();
        currentEffect = null;
    }

    /// <summary>照明の強度と色を目標値へ補間する。</summary>
    IEnumerator GlobalLight(float intensity, Color color)
    {
        float start = globalLight.intensity;
        Color startColor = globalLight.color;
        float progress = 0f;
        yield return EffectTween.To(() => progress, t =>
        {
            progress = t;
            globalLight.intensity = Mathf.Lerp(start, intensity, t);
            globalLight.color = Color.Lerp(startColor, color, t);
        }, 1f, IntensityFadeInSpeed);
    }

    /// <summary>全照明を一つの補間で標準値へ戻す。</summary>
    IEnumerator RestoreLights()
    {
        float startGlobal = globalLight.intensity;
        Color startGlobalColor = globalLight.color;
        float start_light_1 = light_1.intensity;
        float start_light_2 = light_2.intensity;
        Color startColor_1 = light_1.color;
        Color startColor_2 = light_2.color;
        float progress = 0f;
        yield return EffectTween.To(() => progress, t =>
        {
            progress = t;
            globalLight.intensity = Mathf.Lerp(startGlobal, DefaultGlobalLightIntensity, t);
            globalLight.color = Color.Lerp(startGlobalColor, Color.white, t);
            light_1.intensity = Mathf.Lerp(start_light_1, DefaultNormalLightIntensity, t);
            light_2.intensity = Mathf.Lerp(start_light_2, DefaultNormalLightIntensity, t);
            light_1.color = Color.Lerp(startColor_1, Color.white, t);
            light_2.color = Color.Lerp(startColor_2, Color.white, t);
        }, 1f, IntensityFadeOutSpeed);
    }
}
