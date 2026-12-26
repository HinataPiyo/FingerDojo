using System;
using UnityEngine;

/// <summary>Animator上のFingerStrike AnimationEventを戦闘モデルへ中継する。</summary>
public sealed class FingerStrikeImpactRelay : MonoBehaviour
{
    Action<int> commitImpact;
    Action<int> completeSequence;
    int sequenceId;

    /// <summary>Animatorイベントの通知先を設定する。</summary>
    public void Bind(Action<int> commitImpact, Action<int> completeSequence)
    {
        this.commitImpact = commitImpact;
        this.completeSequence = completeSequence;
    }

    /// <summary>次のImpactと完了に使用する攻撃番号を記録する。</summary>
    public void ExpectSequence(int id) => sequenceId = id;
    /// <summary>Impactイベントを戦闘モデルへ中継する。</summary>
    public void OnFingerStrikeImpact() => commitImpact?.Invoke(sequenceId);
    /// <summary>指撃アニメーション完了を戦闘モデルへ中継する。</summary>
    public void OnFingerStrikeAnimationComplete() => completeSequence?.Invoke(sequenceId);
}
