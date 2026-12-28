using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>Cinemachineの振動を戦闘演出に合わせて再生する。</summary>
[RequireComponent(typeof(CinemachineBasicMultiChannelPerlin))]
public class CameraShake : SceneSingleton<CameraShake>
{
    const float DefaultAmplitude = 0.3f;
    const float DefaultFrequency = 0.01f;
    CinemachineBasicMultiChannelPerlin perlin;
    Coroutine cor_PlayShake;

    /// <summary>Cinemachineのノイズ制御を取得する。</summary>
    protected override void OnSingletonAwake()
    {
        perlin = GetComponent<CinemachineBasicMultiChannelPerlin>();
    }

    /// <summary>指撃命中の振動を再生する。</summary>
    public void ShakeFingerStrike() => Shake(0.2f, 2f, 1f);
    /// <summary>Counter成功の振動を再生する。</summary>
    public void ShakeCounter() => Shake(0.4f, 2.5f, 0.5f);
    /// <summary>技をCounterした際の振動を再生する。初期値は通常Counterと共通にする。</summary>
    public void ShakeTechniqueCounter() => Shake(0.4f, 2.5f, 0.5f);
    /// <summary>被ダメージの振動を再生する。</summary>
    public void ShakeTakeDamage() => Shake(0.1f, 2f, 1f);
    /// <summary>技命中の振動を再生する。</summary>
    public void ShakeTechnique() => Shake(0.6f, 1.2f, 1.2f);
    /// <summary>ブレイク成立の振動を再生する。</summary>
    public void ShakeBreakOut() => Shake(0.5f, 1.2f, 1.5f);

    /// <summary>
    /// カメラ振動
    /// </summary>
    /// <param name="time">効果時間</param>
    /// <param name="amplitudeGain">振幅</param>
    /// <param name="frequencyGain">周波数</param>
    void Shake(float time, float amplitudeGain, float frequencyGain)
    {
        if (cor_PlayShake != null)
        {
            StopCoroutine(cor_PlayShake);
        }

        cor_PlayShake = StartCoroutine(PlayShake(time, amplitudeGain, frequencyGain));
    }

    /// <summary>指定時間だけ振動を適用し、既定値へ戻す。</summary>
    IEnumerator PlayShake(float time, float amplitudeGain, float frequencyGain)
    {
        float _time = time;
        while (_time > 0)
        {
            SetGain(amplitudeGain, frequencyGain);
            _time -= Time.deltaTime;
            yield return null;
        }

        SetGain(DefaultAmplitude, DefaultFrequency);
        cor_PlayShake = null;
    }

    /// <summary>振動の振幅と周波数を設定する。</summary>
    void SetGain(float amplitudeGain, float frequencyGain)
    {
        perlin.AmplitudeGain = amplitudeGain;
        perlin.FrequencyGain = frequencyGain;
    }
}
