using UnityEngine;
using UnityEngine.Serialization;

/// <summary>エフェクトの寿命とアニメーションイベントによる破棄を管理する。</summary>
public class EffectEvents : MonoBehaviour
{
    [FormerlySerializedAs("delayDestroyTime")]
    [SerializeField, Min(0f)] float destroyDelaySeconds;
    [FormerlySerializedAs("isAwakeDeth")]
    [SerializeField] bool destroyOnStart = true;

    /// <summary>自動破棄が有効なら指定時間後に対象を破棄する。</summary>
    void Start()
    {
        if (destroyOnStart)
        {
            Destroy(gameObject, destroyDelaySeconds);
        }
    }

    /// <summary>
    /// 任意のタイミングで破棄
    /// </summary>
    public void EventDestroy()
    {
        Destroy(gameObject);
    }
}
