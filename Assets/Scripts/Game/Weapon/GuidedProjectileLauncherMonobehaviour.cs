using UnityEngine;
using Zenject;
using WeaponSystem;
using TargetingSystem;
using AircraftController.CombatAI;

namespace Game
{
    public class GuidedProjectileLauncherMonobehaviour : WeaponMonoBehaviour, ICombatWeapon
    {
        [Header("Combat AI")]
        [SerializeField]
        private float combatRange = 800f;
        [SerializeField]
        private float maxFiringAngle = 30f;

        private GuidedProjectileLauncher launcher;

        public float Range => combatRange;
        public float MaxFiringAngle => maxFiringAngle;
        public bool HasAmmo => launcher.RemainingAmmo > 0;

        [Inject]
        public void Init(ITimeProvider timeProvider, IProjectileFactory projectileFactory, TargetTracker targetTracker)
        {
            launcher = new GuidedProjectileLauncher(barrelGO.transform, timeProvider, maxAmmo, bulletsPerSecond, projectileFactory);
            weapon = launcher;
            targetTracker.OnSelectTarget += (targetable) => { launcher.Target = targetable.Transform; };
        }

        public void Fire()
        {
            launcher.Fire();
        }

        public bool Fire(ITargetable target)
        {
            launcher.Target = target.Transform;
            return launcher.Fire();
        }
    }
}
