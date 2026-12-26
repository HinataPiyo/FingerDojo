using UnityEngine;

/// <summary>アニメーションイベントから対象を無効化または破棄する。</summary>
public class AnimationDisable : MonoBehaviour
{
    /// <summary>アニメーションイベントから対象を破棄する。</summary>
    public void Destroy()
    {
        var item = GetComponent<CombatPresentationItem>();
        if (item != null) item.ReturnToPool();
        else UnityEngine.Object.Destroy(gameObject);
    }
    
    /// <summary>対象のGameObjectを非表示にする。</summary>
    public void Disable()
    {
        var item = GetComponent<CombatPresentationItem>();
        if (item != null) item.ReturnToPool();
        else gameObject.SetActive(false);
    }
}
