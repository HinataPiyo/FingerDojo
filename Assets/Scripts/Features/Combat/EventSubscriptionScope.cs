using System;
using System.Collections.Generic;

/// <summary>
/// ひとまとまりのイベント購読を所有し、破棄時に登録した順序の逆順で解除する。
/// Bind/Unbind や OnEnable/OnDisable の対になる購読管理に使用する。
/// </summary>
public sealed class EventSubscriptionScope : IDisposable
{
    readonly List<Action> removals = new();
    bool disposed;

    /// <summary>
    /// 指定されたイベントへハンドラーを登録し、後の <see cref="Dispose"/> で同じハンドラーを解除する。
    /// 購読スコープ破棄後の追加登録は例外にする。
    /// </summary>
    /// <typeparam name="TDelegate">購読するイベントのデリゲート型。</typeparam>
    /// <param name="add">ハンドラーをイベントへ追加する処理。</param>
    /// <param name="remove">同じハンドラーをイベントから削除する処理。</param>
    /// <param name="handler">登録するハンドラー。</param>
    public void Subscribe<TDelegate>(Action<TDelegate> add, Action<TDelegate> remove, TDelegate handler)
        where TDelegate : Delegate
    {
        if (disposed) throw new ObjectDisposedException(nameof(EventSubscriptionScope));
        add(handler);
        removals.Add(() => remove(handler));
    }

    /// <summary>登録済みのイベント購読を解除する。複数回呼び出しても安全。</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        // 購読時と逆順に解除し、二重解除を避ける。
        for (int i = removals.Count - 1; i >= 0; i--)
            removals[i]();
        removals.Clear();
    }
}
