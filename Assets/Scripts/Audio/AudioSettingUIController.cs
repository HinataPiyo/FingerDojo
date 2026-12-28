using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>音量SliderとAudioMixerの公開パラメーターを接続する。</summary>
public class AudioSettingUIController : MonoBehaviour
{
    [SerializeField] Slider slider_Master;
    [SerializeField] Slider slider_BGM;
    [SerializeField] Slider slider_SE;
    [SerializeField] AudioMixer mixer;

    bool initialized;
    bool dirty;

    /// <summary>Sliderの変更を音量に反映するため登録する。</summary>
    void OnEnable()
    {
        if (slider_Master != null) slider_Master.onValueChanged.AddListener(SetMaster);
        if (slider_BGM != null) slider_BGM.onValueChanged.AddListener(SetBgm);
        if (slider_SE != null) slider_SE.onValueChanged.AddListener(SetSe);
    }

    /// <summary>保存済み音量を読み込み、未保存ならMixerの現在値を表示する。</summary>
    void Start()
    {
        if (mixer == null)
        {
            Debug.LogError("AudioMixerが未設定です。", this);
            return;
        }
        Initialize(slider_Master, AudioVolumeSettings.Master);
        Initialize(slider_BGM, AudioVolumeSettings.Bgm);
        Initialize(slider_SE, AudioVolumeSettings.Se);
        initialized = true;
    }

    /// <summary>保存値またはMixerのdB値をSliderの範囲に変換する。</summary>
    void Initialize(Slider slider, string parameter)
    {
        if (!mixer.GetFloat(parameter, out float db))
        {
            Debug.LogWarning($"AudioMixerの公開パラメーターがありません。{parameter}", this);
            return;
        }
        float volume = PlayerPrefs.GetFloat(AudioVolumeSettings.PrefPrefix + parameter,
            db <= AudioVolumeSettings.MinDb ? 0f : Mathf.Pow(10f, db / 20f));
        volume = Mathf.Clamp01(volume);
        if (slider != null) slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, volume));
        Apply(parameter, volume);
    }

    /// <summary>Master音量を変更する。</summary>
    void SetMaster(float value) => SetVolume(slider_Master, AudioVolumeSettings.Master);
    /// <summary>BGM音量を変更する。</summary>
    void SetBgm(float value) => SetVolume(slider_BGM, AudioVolumeSettings.Bgm);
    /// <summary>SE音量を変更する。</summary>
    void SetSe(float value) => SetVolume(slider_SE, AudioVolumeSettings.Se);

    /// <summary>Sliderの値を0〜1に換算して適用し、保存対象にする。</summary>
    void SetVolume(Slider slider, string parameter)
    {
        if (!initialized || slider == null) return;
        float volume = slider.normalizedValue;
        if (!Apply(parameter, volume)) return;
        PlayerPrefs.SetFloat(AudioVolumeSettings.PrefPrefix + parameter, volume);
        dirty = true;
    }

    /// <summary>線形音量をdBに変換し、0では無音にする。</summary>
    bool Apply(string parameter, float volume)
    {
        return mixer.SetFloat(parameter, AudioVolumeSettings.ToDb(volume));
    }

    /// <summary>UI終了時に変更を保存し、イベント登録を解除する。</summary>
    void OnDisable()
    {
        if (slider_Master != null) slider_Master.onValueChanged.RemoveListener(SetMaster);
        if (slider_BGM != null) slider_BGM.onValueChanged.RemoveListener(SetBgm);
        if (slider_SE != null) slider_SE.onValueChanged.RemoveListener(SetSe);
        Save();
    }

    /// <summary>アプリ中断時にも変更を保存する。</summary>
    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    /// <summary>変更がある場合だけ設定を永続化する。</summary>
    void Save()
    {
        if (!dirty) return;
        PlayerPrefs.Save();
        dirty = false;
    }
}
