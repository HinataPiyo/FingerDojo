using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>VolumeのBloom、色収差、レンズ歪みを戦闘演出に合わせて変化させる。</summary>
public partial class GlobalVolumeEffect : SceneSingleton<GlobalVolumeEffect>
{
    const float ChangeSpeed = 0.05f;
    const float DefaultHold = 0.1f;
    Bloom bloom;
    ChromaticAberration chromatic;
    LensDistortion lens;
    float defaultBloom, defaultChromatic, defaultLens;
    Coroutine bloomEffect, chromaticEffect, lensEffect;
    bool ready;

    /// <summary>実行時のVolume Profileから演出対象を取得する。</summary>
    protected override void OnSingletonAwake()
    {
        var volume = GetComponent<Volume>();
        if (volume == null || !volume.profile.TryGet(out bloom)
            || !volume.profile.TryGet(out chromatic) || !volume.profile.TryGet(out lens))
        {
            Debug.LogError("GlobalVolumeEffect requires Bloom, ChromaticAberration and LensDistortion.", this);
            return;
        }
        defaultBloom = bloom.intensity.value;
        defaultChromatic = chromatic.intensity.value;
        defaultLens = lens.intensity.value;
        ready = true;
    }

    /// <summary>指撃命中のVolume演出を再生する。</summary>
    public void FingerStrike() { SetBloom(1f); SetChromatic(0.1f); }
    /// <summary>Counter成功のVolume演出を再生する。</summary>
    public void Counter() { SetBloom(0.2f); SetChromatic(0.1f, 0.3f); SetLens(0.1f); }
    /// <summary>被ダメージのVolume演出を再生する。</summary>
    public void TakeDamage() { SetBloom(0.3f); SetChromatic(0.3f); }
    /// <summary>技命中のVolume演出を再生する。</summary>
    public void Technique() { SetBloom(5f, 0.2f); SetChromatic(0.4f, 0.25f); SetLens(-0.5f); }
    /// <summary>ブレイク成立のVolume演出を再生する。</summary>
    public void BreakOut() { SetBloom(0.9f); SetChromatic(0.4f); SetLens(0.2f); }

    /// <summary>Bloom強度の演出を開始する。</summary>
    void SetBloom(float target, float hold = DefaultHold)
    {
        if (!ready) return;
        Pulse(ref bloomEffect, () => bloom.intensity.value, v => bloom.intensity.value = v,
            target, defaultBloom, hold);
    }

    /// <summary>色収差の演出を指定時間保持する。</summary>
    void SetChromatic(float target, float hold = DefaultHold)
    {
        if (!ready) return;
        Pulse(ref chromaticEffect, () => chromatic.intensity.value, v => chromatic.intensity.value = v,
            target, defaultChromatic, hold);
    }

    /// <summary>レンズ歪みの演出を開始する。</summary>
    void SetLens(float target)
    {
        if (!ready) return;
        Pulse(ref lensEffect, () => lens.intensity.value, v => lens.intensity.value = v,
            target, defaultLens, DefaultHold);
    }

    /// <summary>既存の補間を止め、指定したVolume値の演出を開始する。</summary>
    void Pulse(ref Coroutine effect, Func<float> read, Action<float> write, float target, float baseline, float hold)
    {
        if (effect != null) StopCoroutine(effect);
        effect = StartCoroutine(EffectTween.Pulse(read, write, target, baseline, ChangeSpeed, hold));
    }
}
