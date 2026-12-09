using UnityEngine;

namespace Game.Triggers
{
    /// <summary>
    /// Put this on a waypoint object. Fires when the chosen formation reaches this waypoint.
    /// A waypoint shared by several formations can carry one trigger per formation.
    /// </summary>
    public class FormationReachedWaypointTrigger : GameTrigger
    {
        [SerializeField, Tooltip("The formation to watch. This object must be in its Way Points list.")]
        private FormationCreator formation;
        public FormationCreator Formation => formation;

        private void OnEnable()
        {
            if (formation == null)
                return;

            if (!formation.UsesWaypoint(transform))
                Debug.LogWarning($"[Trigger] {name}: {formation.name} does not fly through this waypoint, so this trigger never fires.", this);

            formation.WaypointReached += OnWaypointReached;
        }

        private void OnDisable()
        {
            if (formation != null)
                formation.WaypointReached -= OnWaypointReached;
        }

        private void OnWaypointReached(int index)
        {
            if (formation.GetWaypoint(index) == transform)
                Fire();
        }

#if UNITY_EDITOR
        // Picks a formation that flies through this waypoint when the component is added from the Inspector.
        private void Reset()
        {
            foreach (FormationCreator creator in FindObjectsByType<FormationCreator>(FindObjectsInactive.Include))
            {
                if (creator.UsesWaypoint(transform))
                {
                    formation = creator;
                    return;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.45f, 0.1f, 1f);
            Gizmos.DrawWireSphere(transform.position, AircraftController.GlobalAircraftControllerSettings.wayPointReachedDistance);
        }
#endif
    }
}
