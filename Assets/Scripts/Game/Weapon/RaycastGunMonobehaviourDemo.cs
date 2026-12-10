using UnityEngine;
using WeaponSystem;
using HealthSystem;
using TargetingSystem;
using AircraftController.CombatAI;

namespace Game
{
    public class RaycastGunMonobehaviourDemo : WeaponMonoBehaviour, ICombatWeapon
    {
        [SerializeField]
        private float range;

        [SerializeField]
        private float damageAmount;

        [SerializeField]
        private GameObject bulletLine;

        [Header("Combat AI")]
        [SerializeField]
        private float maxFiringAngle = 5f;

        private float bulletLife = 0;

        public float Range => range;
        public float MaxFiringAngle => maxFiringAngle;
        public bool HasAmmo => weapon.RemainingAmmo > 0;

        private class GunRaycastDemo : GunRaycastBased
        {
            public GunRaycastDemo(Transform barrel, ITimeProvider timeProvider, int maximumAmmo, float bulletsPerSecond, float range, float damageAmount) : base(barrel, timeProvider, maximumAmmo, bulletsPerSecond, range, damageAmount)
            {
            }

            public override void ApplyDamage(RaycastHit hitInfo, float damageAmount)
            {
                if(hitInfo.collider.TryGetComponent<IDamageable>(out var damageable))
                {
                    Debug.Log($"Raycast hit {hitInfo.collider.name} at distance {hitInfo.distance}, applying {damageAmount} damage.");
                    damageable.Damage(damageAmount);
                }
            }
        }

        private void Awake()
        {
            weapon = new GunRaycastDemo(transform, new GameTimeProvider(), maxAmmo, bulletsPerSecond, range, damageAmount);
        }

        private void Update()
        {
            bulletLife -= Time.deltaTime;
            if (bulletLife <= 0)
            {
                bulletLine.SetActive(false);
            }
        }

        public void Fire()
        {
            Debug.Log("Firing Raycast Gun");
            FireAndShowBullet();
        }

        /// <summary>
        /// The gun shoots along its barrel, so the target is only used by the AI to decide when to pull the trigger.
        /// </summary>
        public bool Fire(ITargetable target)
        {
            return FireAndShowBullet();
        }

        private bool FireAndShowBullet()
        {
            if (weapon.Fire())
            {
                bulletLife = 0.035f;
                bulletLine.SetActive(true);
                return true;
            }
            return false;
        }
    }
}
