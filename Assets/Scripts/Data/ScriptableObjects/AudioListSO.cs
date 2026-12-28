using UnityEngine;
using System.Collections.Generic;

/// <summary>タグで検索できる効果音とBGMを保持する。</summary>
[CreateAssetMenu(fileName = "AudioListSO", menuName = "AudioListSO")]
public class AudioListSO : ScriptableObject
{
    [SerializeField] AudioTag[] se;
    [SerializeField] AudioTag[] bgm;

    /// <summary>戦闘開始前に準備する効果音を列挙する。長いBGMは対象に含めない。</summary>
    public IEnumerable<AudioClip> GetPreloadEffects()
    {
        if (se == null) yield break;
        var seen = new HashSet<AudioClip>();
        foreach (var item in se)
            if (item?.clip != null && seen.Add(item.clip)) yield return item.clip;
    }

    /// <summary>
    /// 設定したタグのSEを返す
    /// </summary>
    public AudioClip GetSE(string tag)
    {
        for (int i = 0; i < se.Length; i++)
        {
            if (se[i].tag == tag)
            {
                return se[i].clip;
            }
        }
        return null;
    }

    /// <summary>
    /// 設定したタグのBGMを返す
    /// </summary>
    public AudioClip GetBGM(string tag)
    {
        if (bgm == null) return null;
        for (int i = 0; i < bgm.Length; i++)
        {
            if (bgm[i] != null && bgm[i].tag == tag)
            {
                return bgm[i].clip;
            }
        }
        return null;
    }
}
