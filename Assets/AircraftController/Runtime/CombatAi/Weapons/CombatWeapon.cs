using TargetingSystem;
using WeaponSystem;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Adapts a <see cref="Weapon"/> from the weapon system. Guided launchers are pointed at the target before firing.
    /// The weapon system has no notion of range or firing angle, so they are given here.
    /// </summary>
    public class CombatWeapon : ICombatWeapon
    {
        private readonly Weapon weapon;

        public float Range { get; }
        public float MaxFiringAngle { get; }
        public bool HasAmmo => weapon.RemainingAmmo > 0;

        public CombatWeapon(Weapon weapon, float range, float maxFiringAngle)
        {
            this.weapon = weapon;
            Range = range;
            MaxFiringAngle = maxFiringAngle;
        }

        public bool Fire(ITargetable target)
        {
            if (weapon is GuidedProjectileLauncher launcher)
            {
                launcher.Target = target.Transform;
            }
            return weapon.Fire();
        }
    }
}
