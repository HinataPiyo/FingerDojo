using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SliderController : MonoBehaviour
{
    [SerializeField] Slider frontSlider;
    [SerializeField] Slider beforSlider;

    [Header("任意")]
    [SerializeField] TextMeshProUGUI text;

    [SerializeField] float updateWaitTime = 1f;
    Coroutine cor;

    float befor;
    WaitForSeconds updateWait;

    void Awake()
    {
        updateWait = new WaitForSeconds(updateWaitTime);
    }

    /// <summary>
    /// スライダーを更新
    /// </summary>
    public void HitSetSliderUI(float now, float max)
    {
        befor = frontSlider.value;
        beforSlider.value = befor;
        frontSlider.value = now / max;

        if (cor != null)
        {
            StopCoroutine(cor);
            cor = null;
        }

        cor = StartCoroutine(SliderMotion());
    }

    public void RefreshSetSliderUI(float now, float max)
    {
        frontSlider.value = now / max;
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