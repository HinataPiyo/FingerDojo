using UnityEngine;

public enum CombatantSide { Self, Opponent }

public enum CommandType { FingerStrikeStandby, FingerStrikeImpact, Counter, Rest, Taunt, Technique }

/// <summary>
/// 戦闘を管理するクラス
/// 
/// sealedは継承不可を意味する
/// </summary>
public sealed class BattleRoot
{
    public CombatantContext Self { get; }
    public CombatantContext Opponent { get; }
    public TechniqueController Technique { get; } = new();

    public BattleRoot(CombatantData self, CombatantData opp)
    {
        Self = new CombatantContext(CombatantSide.Self, self);
        Opponent = new CombatantContext(CombatantSide.Opponent, opp);
    }

    // プレイヤーUIからも、OpponentAIからも同じメソッドを呼ぶ
    public bool TryRequestCommand(CombatantSide actor, CommandType command)
    {
        // 1. 生存・ブレイク・スタミナ・技条件をチェック[cite: 1]
        // 2. 通ったらスタミナ消費＆状態遷移し、イベントを発火[cite: 1]
        if(actor == CombatantSide.Self) SelfSubmitCommand(command);
        else OpponentSubmitCommand(command);

        return true;
    }

    void SelfSubmitCommand(CommandType cmd)
    {
        switch(cmd)
        {
            case CommandType.FingerStrikeStandby:
                Self.PublishFingerStrikeStandby();
                break;
            case CommandType.FingerStrikeImpact:
                Self.PublishFingerStrikeImpact();
                Technique.OnFingerStrikeHit(Self, Opponent);
                break;
        }
    }

    void OpponentSubmitCommand(CommandType cmd)
    {
        switch(cmd)
        {
            case CommandType.FingerStrikeStandby:
                // Opponent.PublishFingerStrikeStandby();
                break;
            case CommandType.FingerStrikeImpact:
                Opponent.PublishFingerStrikeImpact();
                Technique.OnFingerStrikeHit(Opponent, Self);
                break;
        }
    }


    // QTEのボタン押下もロジックへ中継する
    public void SubmitQteInput(CombatantSide actor, int inputId)
    {
    }

    public void Tick(float deltaTime) { /* 状態・タイマー更新 */ }
}
