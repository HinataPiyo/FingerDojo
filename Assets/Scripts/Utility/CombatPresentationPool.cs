using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>戦闘の一時表示をプレハブ単位で再利用し、所有者の終了時に破棄する。</summary>
public sealed class CombatPresentationPool : IDisposable
{
    const int MaxInactivePerPrefab = 32;
    readonly Dictionary<GameObject, Stack<CombatPresentationItem>> available = new();
    readonly HashSet<CombatPresentationItem> all = new();
    readonly Transform storage;
    bool disposed;

    /// <summary>非表示の保管先を所有者の下に作る。</summary>
    public CombatPresentationPool(Transform owner)
    {
        var root = new GameObject("Combat Presentation Pool");
        storage = root.transform;
        storage.SetParent(owner, false);
        root.SetActive(false);
    }

    /// <summary>指定位置に表示物を貸し出し、アニメーションと粒子を再開する。</summary>
    public GameObject Rent(GameObject prefab, Vector3 position, Transform parent = null)
        => RentItem(prefab, position, parent)?.gameObject;

    /// <summary>貸出項目を返し、呼び出し側が初期化済みの表示参照を利用できるようにする。</summary>
    public CombatPresentationItem RentItem(GameObject prefab, Vector3 position, Transform parent = null)
    {
        if (disposed || prefab == null) return null;
        if (!available.TryGetValue(prefab, out var items))
            available.Add(prefab, items = new Stack<CombatPresentationItem>());

        CombatPresentationItem item = null;
        while (items.Count > 0 && item == null) item = items.Pop();
        if (item == null)
            item = CreateItem(prefab);
        item.Show(parent, position, prefab.transform.localScale);
        return item;
    }

    /// <summary>貸出を行わず、指定数まで非表示の項目を準備する。</summary>
    public void Prewarm(GameObject prefab, int count)
    {
        if (disposed || prefab == null || count <= 0) return;
        if (!available.TryGetValue(prefab, out var items))
            available.Add(prefab, items = new Stack<CombatPresentationItem>());
        int target = Mathf.Min(count, MaxInactivePerPrefab);
        while (items.Count < target) items.Push(CreateItem(prefab));
    }

    /// <summary>非表示の保管先で生成し、初回貸出前に参照を取得する。</summary>
    CombatPresentationItem CreateItem(GameObject prefab)
    {
        // 準備中は表示や粒子再生を開始しない。
        var instance = UnityEngine.Object.Instantiate(prefab, storage, false);
        instance.SetActive(false);
        var item = instance.AddComponent<CombatPresentationItem>();
        item.Initialize(this, prefab);
        all.Add(item);
        return item;
    }

    /// <summary>貸出中の表示物を保管先へ戻し、上限を超えた分を破棄する。</summary>
    internal void Return(CombatPresentationItem item, GameObject prefab)
    {
        if (disposed || item == null || !all.Contains(item)) return;
        var items = available[prefab];
        item.Hide(storage);
        if (items.Count < MaxInactivePerPrefab) items.Push(item);
        else
        {
            all.Remove(item);
            UnityEngine.Object.Destroy(item.gameObject);
        }
    }

    /// <summary>貸出中と保管中の表示物を破棄する。</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        foreach (var item in all)
            if (item != null) UnityEngine.Object.Destroy(item.gameObject);
        all.Clear();
        available.Clear();
        if (storage != null) UnityEngine.Object.Destroy(storage.gameObject);
    }
}
