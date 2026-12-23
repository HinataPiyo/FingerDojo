using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineBasicMultiChannelPerlin))]
public class CameraShake : SceneSingleton<CameraShake>
{

    CinemachineBasicMultiChannelPerlin perlin;
    Coroutine cor_PlayShake;

    protected override void OnSingletonAwake()
    {
        perlin = GetComponent<CinemachineBasicMultiChannelPerlin>();
    }

    public void ShakeFingerStrike() => Shake(0.2f, 1f, 1f);
    public void ShakeCounter() => Shake(1f, 0.5f, 1f);

    /// <summary>
    /// カメラ振動
    /// </summary>
    void Shake(float time, float amplitudeGain, float frequencyGain)
    {
        if (cor_PlayShake != null)
        {
            StopCoroutine(cor_PlayShake);
        }

        cor_PlayShake = StartCoroutine(PlayShake(time, amplitudeGain, frequencyGain));
    }

    IEnumerator PlayShake(float time, float amplitudeGain, float frequencyGain)
    {
        float _time = time;
        while (_time > 0)
        {
            SetGain(amplitudeGain, frequencyGain);
            _time -= Time.deltaTime;
            yield return null;
        }

        SetGain(0, 0);
        cor_PlayShake = null;
    }

    void SetGain(float amplitudeGain, float frequencyGain)
    {
        perlin.AmplitudeGain = amplitudeGain;
        perlin.FrequencyGain = frequencyGain;
    }
}
