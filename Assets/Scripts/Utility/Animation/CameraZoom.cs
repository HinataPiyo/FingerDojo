using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>Cinemachineの画面サイズを戦闘演出に合わせて変化させる。</summary>
[RequireComponent(typeof(CinemachineCamera))]
public class CameraZoom : SceneSingleton<CameraZoom>
{
    CinemachineCamera cam;
    const float DefaultOrthographicSize = 5f;
    const float ZoomSpeed = 0.05f;

    Coroutine zoomCoroutine;
    /// <summary>ズーム対象のCinemachineCameraを取得する。</summary>
    protected override void OnSingletonAwake()
    {
        cam = GetComponent<CinemachineCamera>();
    }

    /// <summary>指定サイズまでズームし、そのサイズを保持する。</summary>
    public void ZoomTo(float target)
    {
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);
        zoomCoroutine = StartCoroutine(Zoom(target));
    }

    /// <summary>指撃命中のズームを再生する。</summary>
    public void FingerStrike() => PlayEffect(4.8f);
    /// <summary>Counter成功のズームを再生する。</summary>
    public void Counter() => PlayEffect(4.2f);
    /// <summary>被ダメージのズームを再生する。</summary>
    public void TakeDamage() => PlayEffect(4.5f);
    /// <summary>技命中のズームを再生する。</summary>
    public void Technique() => PlayEffect(4.3f);
    /// <summary>ブレイク成立のズームを再生する。</summary>
    public void BreakOut() => PlayEffect(5.2f);

    /// <summary>進行中のズームを置き換えて演出を開始する。</summary>
    void PlayEffect(float target)
    {
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);
        zoomCoroutine = StartCoroutine(ZoomEffect(target));
    }

    /// <summary>目標サイズへ移動した後、標準サイズへ戻す。</summary>
    IEnumerator ZoomEffect(float target)
    {
        yield return Zoom(target);
        yield return Zoom(DefaultOrthographicSize);
        zoomCoroutine = null;
    }

    /// <summary>現在のサイズから指定サイズへ補間する。</summary>
    IEnumerator Zoom(float target)
    {
        yield return EffectTween.To(() => cam.Lens.OrthographicSize,
            value => cam.Lens.OrthographicSize = value, target, ZoomSpeed);
    }
}
