using UnityEngine;
using UnityEngine.Serialization;
using System.Collections;

/// <summary>エフェクトの寿命とアニメーションイベントによる破棄を管理する。</summary>
public class EffectEvents : MonoBehaviour
{
    [FormerlySerializedAs("delayDestroyTime")]
    [SerializeField, Min(0f)] float destroyDelaySeconds;
    [FormerlySerializedAs("isAwakeDeth")]
    [SerializeField] bool destroyOnStart = true;

    Coroutine lifetime;
    WaitForSeconds delay;
    float cachedDelaySeconds = -1f;

    /// <summary>再利用時も有効化ごとに寿命を開始する。</summary>
    void OnEnable()
    {
        if (destroyOnStart)
        {
            if (delay == null || cachedDelaySeconds != destroyDelaySeconds)
            {
                cachedDelaySeconds = destroyDelaySeconds;
                delay = new WaitForSeconds(cachedDelaySeconds);
            }
            lifetime = StartCoroutine(WaitForLifetime());
        }
    }

    /// <summary>指定時間後にプールへ返すか、通常の生成物を破棄する。</summary>
    IEnumerator WaitForLifetime()
    {
        yield return delay;
        lifetime = null;
        EventDestroy();
    }

    /// <summary>無効化時に古い寿命の通知を残さない。</summary>
    void OnDisable()
    {
        if (lifetime != null) StopCoroutine(lifetime);
        lifetime = null;
    }

    /// <summary>
    /// 任意のタイミングで破棄
    /// </summary>
    public void EventDestroy()
    {
        var item = GetComponent<CombatPresentationItem>();
        if (item != null) item.ReturnToPool();
        else Destroy(gameObject);
    }
}
