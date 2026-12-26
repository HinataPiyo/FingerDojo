using UnityEngine;

/// <summary>効果音とBGMの再生を管理する。</summary>
public class AudioManager : SceneSingleton<AudioManager>
{
    [SerializeField] AudioSource source_SE;
    [SerializeField] AudioSource source_BGM;
    [SerializeField] AudioSource source_Rest;
    [SerializeField] AudioSource source_Taunt;

    [SerializeField] AudioListSO audioList;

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
    /// <param name="tag">効果音のタグ</param>
    public void PlayBGM(string tag)
    {
        AudioClip clip = audioList.GetBGM(tag);
        if (clip == null)
        {
            Debug.LogWarning("設定されたBGMがありません");
            return;
        }

        source_BGM.PlayOneShot(audioList.GetBGM(tag));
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
