public interface IPlayerModule
{
    PlayerStateController p_module { get; }
    void Initialize(PlayerStateController p);
}