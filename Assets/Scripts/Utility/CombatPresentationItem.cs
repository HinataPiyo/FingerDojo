using UnityEngine;

/// <summary>一時表示の貸出状態を保持し、既存の終了イベントをプールへ接続する。</summary>
public sealed class CombatPresentationItem : MonoBehaviour
{
    CombatPresentationPool owner;
    GameObject prefab;
    Animator[] animators;
    ParticleSystem[] particles;
    bool rented;
    /// <summary>ダメージ表示のある項目で再利用するコンポーネント参照。</summary>
    public TakeDamageUI DamageUI { get; private set; }

    /// <summary>初回生成時に再生対象を取得する。</summary>
    internal void Initialize(CombatPresentationPool pool, GameObject source)
    {
        owner = pool;
        prefab = source;
        animators = GetComponentsInChildren<Animator>(true);
        particles = GetComponentsInChildren<ParticleSystem>(true);
        DamageUI = GetComponent<TakeDamageUI>();
    }

    /// <summary>配置を戻してから表示を再生する。</summary>
    internal void Show(Transform parent, Vector3 position, Vector3 scale)
    {
        rented = true;
        transform.SetParent(parent, false);
        transform.SetPositionAndRotation(position, Quaternion.identity);
        transform.localScale = scale;
        gameObject.SetActive(true);
        foreach (var animator in animators)
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }
        foreach (var particle in particles)
            if (particle != null && particle.main.playOnAwake) particle.Play(false);
    }

    /// <summary>表示を停止し、次の貸出に粒子を残さない。</summary>
    internal void Hide(Transform storage)
    {
        foreach (var particle in particles)
            if (particle != null) particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        gameObject.SetActive(false);
        transform.SetParent(storage, false);
    }

    /// <summary>貸出中なら所有プールへ一度だけ返す。</summary>
    public void ReturnToPool()
    {
        if (!rented || owner == null) return;
        rented = false;
        owner.Return(this, prefab);
    }
}
