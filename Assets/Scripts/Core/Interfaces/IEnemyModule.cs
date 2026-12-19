public interface IEnemyModule
{
    EnemyStateController e_ctrl { get; }
    void Initialize(EnemyStateController e);
}