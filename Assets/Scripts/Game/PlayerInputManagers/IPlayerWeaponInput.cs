namespace Game
{
    public interface IPlayerWeaponInput
    {
        bool IsFireCannonHeld { get; }
        bool WasFireMissilePressed { get; }
    }
}
