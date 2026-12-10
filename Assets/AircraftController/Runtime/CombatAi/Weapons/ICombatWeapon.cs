using TargetingSystem;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// A weapon as the combat AI sees it: where it can hit, and a trigger.
    /// The game layer can implement this over any weapon, e.g. a MonoBehaviour that also plays effects.
    /// </summary>
    public interface ICombatWeapon
    {
        /// <summary>Furthest distance the weapon is fired at.</summary>
        float Range { get; }

        /// <summary>Largest angle between the nose and the target the weapon is fired at, in degrees.</summary>
        float MaxFiringAngle { get; }

        bool HasAmmo { get; }

        /// <summary>Returns true if a shot was actually fired.</summary>
        bool Fire(ITargetable target);
    }
}
