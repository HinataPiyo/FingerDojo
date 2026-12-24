using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SliderController : MonoBehaviour
{
    [SerializeField] Slider frontSlider;
    [SerializeField] Slider beforSlider;

    [SerializeField] float updateWaitTime = 1f;
    Coroutine cor;

    float beforHP;
    WaitForSeconds updateWait;

    void Awake()
    {
        updateWait = new WaitForSeconds(updateWaitTime);
    }

    /// <summary>
    /// スライダーを更新
    /// </summary>
    public void HitSetHealthUI(float now, float max)
    {
        beforHP = frontSlider.value;
        beforSlider.value = beforHP;
        frontSlider.value = now / max;

        if (cor != null)
        {
            StopCoroutine(cor);
            cor = null;
        }

        cor = StartCoroutine(HealthSliderMotion());
    }

    public void RefreshSetHealthUI(float now, float max)
    {
        frontSlider.value = now / max;
    }

    /// <summary>
    /// 体力スライダーのアニメーション
    /// </summary>
    IEnumerator HealthSliderMotion()
    {
        yield return updateWait;

        float elapsed = 1;
        while (elapsed > 0)
        {
            elapsed -= Time.deltaTime;
            float val = Mathf.LerpUnclamped(frontSlider.value, beforHP, elapsed);
            beforSlider.value = val;

            yield return null;
        }
    }
}