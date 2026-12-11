using UnityEngine;
using Zenject;
using WeaponSystem;
using TargetingSystem;
using AircraftController.CombatAI;

namespace Game
{
    public class ProjectileGunMonobehaviour : WeaponMonoBehaviour, ICombatWeapon
    {
        [Header("Combat AI")]
        [SerializeField]
        private float range = 300f;
        [SerializeField]
        private float maxFiringAngle = 5f;

        [Header("Player Aim Assist")]
        [SerializeField, Tooltip("Parallel hit casts a player's bullet makes, spread across a vertical plane.")]
        private int playerHitRayCount = 7;
        [SerializeField, Tooltip("Height in metres of the vertical plane a player's bullet checks for hits.")]
        private float playerHitPlaneHeight = 6f;

        private bool isPlayerShot;

        public float Range => range;
        public float MaxFiringAngle => maxFiringAngle;
        public bool HasAmmo => weapon.RemainingAmmo > 0;

        [Inject]
        public void Init(ITimeProvider timeProvider, IProjectileFactory projectileFactory)
        {
            weapon = new ProjectileLauncher(barrelGO.transform, timeProvider, maxAmmo, bulletsPerSecond, new ShotFactory(this, projectileFactory));
        }

        /// <summary>The player's trigger: bullets get the vertical hit plane.</summary>
        public void Fire()
        {
            isPlayerShot = true;
            weapon.Fire();
        }

        /// <summary>
        /// The AI's trigger. The gun shoots along its barrel, so the target is only used by the AI to decide when to pull the trigger.
        /// </summary>
        public bool Fire(ITargetable target)
        {
            isPlayerShot = false;
            return weapon.Fire();
        }

        private void ConfigureBullet(IProjectile projectile)
        {
            if (projectile is BulletFacade bullet)
            {
                if (isPlayerShot)
                    bullet.SetHitPlane(playerHitRayCount, playerHitPlaneHeight);
                else
                    bullet.SetHitPlane(1, 0f);
            }
        }

        /// <summary>Hands out pooled bullets, set up for whoever pulled the trigger.</summary>
        private class ShotFactory : IProjectileFactory
        {
            private readonly ProjectileGunMonobehaviour gun;
            private readonly IProjectileFactory pool;

            public ShotFactory(ProjectileGunMonobehaviour gun, IProjectileFactory pool)
            {
                this.gun = gun;
                this.pool = pool;
            }

            public IProjectile GetProjectile()
            {
                IProjectile projectile = pool.GetProjectile();
                gun.ConfigureBullet(projectile);
                return projectile;
            }

            public IGuidedProjectile GetHomingProjectile()
            {
                return pool.GetHomingProjectile();
            }
        }
    }
}
