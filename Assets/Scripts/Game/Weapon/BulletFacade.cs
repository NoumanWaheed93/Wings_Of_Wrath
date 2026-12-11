using UnityEngine;
using HealthSystem;

namespace Game
{
    /// <summary>
    /// A bullet that finds hits by sphere-casting along the path it travelled each physics step,
    /// so it cannot pass through thin or fast-moving targets the way a collider-based projectile can.
    /// </summary>
    public class BulletFacade : ProjectileFacade
    {
        [SerializeField]
        private float damageAmount = 10f;

        [SerializeField, Tooltip("Radius of the swept hit check. Larger values make hits more forgiving.")]
        private float hitRadius = 0.5f;

        [SerializeField]
        private LayerMask hitLayers = Physics.DefaultRaycastLayers;

        [Header("Debug")]
        [SerializeField, Tooltip("Draw each hit cast's path: green for a miss, red up to the hit point.")]
        private bool drawHitRays;
        [SerializeField, Tooltip("Seconds each drawn cast stays visible.")]
        private float drawDuration = 0.5f;

        private int hitRayCount = 1;
        private float hitPlaneHeight;

        private new Rigidbody rigidbody;
        private Rigidbody shooter;
        private Vector3 lastPosition;

        protected override void Awake()
        {
            base.Awake();
            rigidbody = GetComponent<Rigidbody>();
        }

        /// <summary>
        /// Spreads the hit check over <paramref name="rayCount"/> parallel casts across a vertical plane
        /// <paramref name="height"/> tall, centred on the bullet's path. One ray and zero height is a single cast.
        /// </summary>
        public void SetHitPlane(int rayCount, float height)
        {
            hitRayCount = Mathf.Max(1, rayCount);
            hitPlaneHeight = hitRayCount > 1 ? Mathf.Max(0f, height) : 0f;
        }

        public override void Launch(Transform barrel)
        {
            base.Launch(barrel);
            shooter = barrel.GetComponentInParent<Rigidbody>();
            lastPosition = barrel.position;
        }

        private void FixedUpdate()
        {
            if (!isActive)
                return;

            Vector3 position = rigidbody.position;
            Vector3 travelled = position - lastPosition;
            float distance = travelled.magnitude;
            if (distance > 0f && TryFindHit(travelled / distance, distance, out RaycastHit hit))
            {
                if (hit.collider.TryGetComponent<IDamageable>(out var damageable))
                {
                    damageable.Damage(damageAmount);
                }
                Despawn();
                return;
            }
            lastPosition = position;
        }

        private bool TryFindHit(Vector3 direction, float distance, out RaycastHit closestHit)
        {
            closestHit = default;
            float closestDistance = float.MaxValue;
            Vector3 up = transform.up;
            for (int ray = 0; ray < hitRayCount; ray++)
            {
                Vector3 origin = lastPosition + up * GetRayOffset(ray);
                RaycastHit[] hits = Physics.SphereCastAll(origin, hitRadius, direction, distance, hitLayers, QueryTriggerInteraction.Ignore);
                float rayHitDistance = float.MaxValue;
                foreach (RaycastHit hit in hits)
                {
                    if (shooter != null && hit.rigidbody == shooter)
                        continue;
                    if (hit.rigidbody == rigidbody)
                        continue;
                    rayHitDistance = Mathf.Min(rayHitDistance, hit.distance);
                    if (hit.distance < closestDistance)
                    {
                        closestDistance = hit.distance;
                        closestHit = hit;
                    }
                }
                if (drawHitRays)
                {
                    DrawRay(origin, direction, distance, rayHitDistance);
                }
            }
            return closestHit.collider != null;
        }

        private void DrawRay(Vector3 origin, Vector3 direction, float distance, float hitDistance)
        {
            bool isHit = hitDistance <= distance;
            Vector3 end = origin + direction * (isHit ? hitDistance : distance);
            Debug.DrawLine(origin, end, isHit ? Color.red : Color.green, drawDuration);
        }

        private float GetRayOffset(int ray)
        {
            if (hitRayCount == 1)
                return 0f;
            return Mathf.Lerp(-hitPlaneHeight * 0.5f, hitPlaneHeight * 0.5f, ray / (float)(hitRayCount - 1));
        }
    }
}
