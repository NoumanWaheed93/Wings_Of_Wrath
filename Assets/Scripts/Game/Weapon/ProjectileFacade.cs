using UnityEngine;
using HealthSystem;
using Zenject;
using WeaponSystem;

namespace Game
{
    public class ProjectileFacade : MonoBehaviour, IProjectile
    {
        [SerializeField]
        private TrailRenderer trail;

        [SerializeField, Tooltip("Seconds before a projectile that hit nothing returns to the pool. 0 keeps it flying until it hits something.")]
        private float lifetime;

        private Projectile projectile;
        private IMemoryPool pool;
        protected bool isActive;
        private float despawnTime;
        
        public Transform Transform => transform;

        protected virtual void Awake()
        {
            projectile = GetComponent<Projectile>();
            if (TryGetComponent<CollisionDamager>(out var collisionDamager))
            {
                collisionDamager.OnCollided += OnCollided;
            }
        }

        public void SetPool(IMemoryPool pool)
        {
            this.pool = pool;
        }

        private void Update()
        {
            if (isActive && lifetime > 0f && Time.time >= despawnTime)
            {
                Despawn();
            }
        }

        private void OnCollided()
        {
            Despawn();
        }

        protected void Despawn()
        {
            // A single impact can raise this event more than once (e.g. the missile's collision
            // and a trigger overlap both firing), so guard against despawning the same item twice.
            if (!isActive)
                return;

            isActive = false;
            pool.Despawn(this);
        }

        public virtual void Launch(Transform barrel)
        {
            isActive = true;
            despawnTime = Time.time + lifetime;
            projectile.Launch(barrel);
            if (trail != null)
            {
                trail.Clear();
            }
        }
    }
}
