using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>シーン用BGMを一覧と再生側で共有する識別名。</summary>
public static class BgmTags
{
    public const string Home = "home";
    public const string Game = "game";
}

/// <summary>効果音とBGMの再生を管理する。</summary>
public class AudioManager : SceneSingleton<AudioManager>
{
    [SerializeField] AudioSource source_SE;
    [SerializeField] AudioSource source_BGM;
    [SerializeField] AudioSource source_Rest;
    [SerializeField] AudioSource source_Taunt;

    [SerializeField] AudioListSO audioList;
    [SerializeField] string bgmTag;

#if UNITY_WEBGL && !UNITY_EDITOR
    bool checkedFirstInput;
#endif

    /// <summary>各シーンの再生開始時に保存済みの音量をMixerへ復元する。</summary>
    void Start()
    {
        var group = source_SE != null ? source_SE.outputAudioMixerGroup : null;
        if (group == null && source_BGM != null) group = source_BGM.outputAudioMixerGroup;
        if (group != null) AudioVolumeSettings.Restore(group.audioMixer);
        if (!string.IsNullOrEmpty(bgmTag)) PlayBGM(bgmTag);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>ブラウザーの初回入力後に、開始できていないBGMの再生を再試行する。</summary>
    void Update()
    {
        if (checkedFirstInput || string.IsNullOrEmpty(bgmTag)) return;
        bool pressed = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
        if (!pressed) return;
        checkedFirstInput = true;
        if (source_BGM != null && !source_BGM.isPlaying) PlayBGM(bgmTag);
    }
#endif

    /// <summary>休憩中はオーラ1をループ再生し、休憩終了時に停止する。</summary>
    public void SetRestRest(bool active)
    {
        if (source_Rest == null) return;
        if (active)
        {
            source_Rest.loop = true;
            if (!source_Rest.isPlaying) source_Rest.Play();
        }
        else source_Rest.Stop();
    }

    /// <summary>煽り中は専用音声をループ再生し、終了時は即座に停止する。</summary>
    public void SetTauntAudio(bool active)
    {
        if (source_Taunt == null) return;
        if (active)
        {
            source_Taunt.loop = true;
            if (!source_Taunt.isPlaying) source_Taunt.Play();
        }
        else source_Taunt.Stop();
    }

    /// <summary>
    /// 効果音再生
    /// </summary>
    /// <param name="tag">効果音のタグ</param>
    public void PlaySE(string tag)
    {
        AudioClip clip = audioList.GetSE(tag);
        if (clip == null)
        {
            Debug.LogWarning("設定されたSEがありません");
            return;
        }

        source_SE.PlayOneShot(clip);
    }

    /// <summary>
    /// BGM再生
    /// </summary>
    /// <param name="tag">BGMのタグ</param>
    public void PlayBGM(string tag)
    {
        if (source_BGM == null || audioList == null) return;
        AudioClip clip = audioList.GetBGM(tag);
        if (clip == null)
        {
            Debug.LogWarning("設定されたBGMがありません");
            return;
        }

        // 同じ曲の再要求では先頭へ戻さず、曲が変わるときだけ切り替える。
        if (source_BGM.clip == clip && source_BGM.isPlaying) return;
        source_BGM.Stop();
        source_BGM.clip = clip;
        source_BGM.loop = true;
        source_BGM.Play();
    }

    /// <summary>Counterの開始音を再生する。</summary>
    public void Counter_Before() => PlaySE("counter_before");
    /// <summary>Counter成立音を再生する。</summary>
    public void Counter_Success() => PlaySE("counter_success");
    /// <summary>通常の被弾音を再生する。</summary>
    public void Hit() => PlaySE("hit");
    /// <summary>指撃の開始音を再生する。</summary>
    public void FingerStrikeButtonClick() => PlaySE("finger_strike");
    /// <summary>技成功音を再生する。</summary>
    public void Technique_Success() => PlaySE("technique_success");
    /// <summary>技の初撃が命中した際の衝撃音を再生する。</summary>
    public void Technique_Impacted() => PlaySE("technique_impacted");
    /// <summary>ブレイク成立音を再生する。</summary>
    public void BreakOut() => PlaySE("break_out");

}

/// <summary>音量の保存キーとMixerのdB変換を共有する。</summary>
public static class AudioVolumeSettings
{
    public const float MinDb = -80f;
    public const string Master = "Master", Bgm = "BGM", Se = "SE";
    public const string PrefPrefix = "AudioVolume.";

    /// <summary>線形音量をMixerのdB値に変換する。</summary>
    public static float ToDb(float volume) => volume <= 0f ? MinDb : Mathf.Max(MinDb, 20f * Mathf.Log10(volume));

    /// <summary>保存済みの項目だけをMixerに適用する。</summary>
    public static void Restore(UnityEngine.Audio.AudioMixer mixer)
    {
        if (mixer == null) return;
        foreach (string parameter in new[] { Master, Bgm, Se })
        {
            string key = PrefPrefix + parameter;
            if (PlayerPrefs.HasKey(key)) mixer.SetFloat(parameter, ToDb(PlayerPrefs.GetFloat(key)));
        }
    }
}
