using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>値の表示と補助スライダーの追従を管理する。</summary>
public class SliderController : MonoBehaviour
{
    [SerializeField] Slider frontSlider;

    [Header("任意")]
    [SerializeField] Slider beforSlider;
    [SerializeField] TextMeshProUGUI text;

    [SerializeField] float updateWaitTime = 1f;
    Coroutine cor;

    float befor;
    float lastValue;
    WaitForSeconds updateWait;

    /// <summary>補助スライダーの待機時間を準備する。</summary>
    void Awake()
    {
        updateWait = new WaitForSeconds(updateWaitTime);
    }

    /// <summary>
    /// 現在値と最大値を反映し、補助スライダーがある場合は変化前の値から追従させる。
    /// </summary>
    public void HitSetSliderUI(float now, float max)
    {
        lastValue = now;
        befor = frontSlider.value;
        frontSlider.minValue = 0f;
        frontSlider.maxValue = max;
        frontSlider.value = now;

        if (beforSlider == null) return;
        beforSlider.minValue = 0f;
        beforSlider.maxValue = max;
        beforSlider.value = befor;

        if (cor != null)
        {
            StopCoroutine(cor);
            cor = null;
        }

        cor = StartCoroutine(SliderMotion());
    }

    /// <summary>指定した最小値・最大値と現在値でスライダーを初期化する。</summary>
    public void RefreshSetSliderUI(float now, float max, float min = 0)
    {
        lastValue = now;
        if (cor != null)
        {
            StopCoroutine(cor);
            cor = null;
        }

        frontSlider.minValue = min;
        frontSlider.maxValue = max;
        frontSlider.value = now;

        if (beforSlider != null)
        {
            beforSlider.minValue = min;
            beforSlider.maxValue = max;
            beforSlider.value = frontSlider.value;
        }
    }

    /// <summary>追従演出を使わず、値と範囲が変わった部分だけを反映する。</summary>
    public void SetImmediateValue(float now, float max, float min = 0)
    {
        if (cor != null)
        {
            StopCoroutine(cor);
            cor = null;
        }
        lastValue = now;
        if (frontSlider.minValue != min) frontSlider.minValue = min;
        if (frontSlider.maxValue != max) frontSlider.maxValue = max;
        if (frontSlider.value != now) frontSlider.value = now;
        if (beforSlider == null) return;
        if (beforSlider.minValue != min) beforSlider.minValue = min;
        if (beforSlider.maxValue != max) beforSlider.maxValue = max;
        if (beforSlider.value != frontSlider.value) beforSlider.value = frontSlider.value;
    }

    /// <summary>減少時だけ追従演出を開始し、回復時は前面の値を直接更新する。</summary>
    public void SetAnimatedValue(float now, float max)
    {
        // Sliderの整数丸めや範囲補正に影響されないよう、受け取った実値で増減を判定する。
        if (now < lastValue)
        {
            HitSetSliderUI(now, max);
            return;
        }
        lastValue = now;

        // 回復のたびに追従コルーチンを作り直さず、被弾の追従は最後まで維持する。
        frontSlider.maxValue = max;
        frontSlider.value = now;
        if (beforSlider != null && cor == null)
        {
            beforSlider.maxValue = max;
            beforSlider.value = frontSlider.value;
        }
    }

    /// <summary>
    /// 体力スライダーのアニメーション
    /// </summary>
    IEnumerator SliderMotion()
    {
        yield return updateWait;

        float elapsed = 1;
        while (elapsed > 0)
        {
            elapsed -= Time.deltaTime;
            float val = Mathf.LerpUnclamped(frontSlider.value, befor, elapsed);
            beforSlider.value = val;

            yield return null;
        }
        beforSlider.value = frontSlider.value;
        cor = null;
    }

    /// <summary>
    /// スライダーのテキスト更新
    /// </summary>
    public void SetText(string s) 
    {
        if(text == null) return;
        text.text = s;
    }
}
