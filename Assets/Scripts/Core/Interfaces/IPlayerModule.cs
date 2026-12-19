public interface IPlayerModule
{
    PlayerStateController p_ctrl { get; }
    void Initialize(PlayerStateController p);
}