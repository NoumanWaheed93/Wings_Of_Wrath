using UnityEngine;

namespace AircraftController
{
    public class InitialApproach : MonoBehaviour
    {
        [SerializeField]
        private Runway runway;

        private void OnTriggerEnter(Collider other)
        {
            if(runway.IsInUse == true)
                return;
            AircraftMonoBehaviour landingAircraft = other.GetComponentInParent<AircraftMonoBehaviour>();
            if (landingAircraft == null)
                return;
            if(landingAircraft.Team != runway.Team)
                return;

            //if the aircraft does not have LandingIntent. return
            if (Vector3.Angle(transform.forward, landingAircraft.transform.forward) > GlobalAircraftControllerSettings.maxAngleErrorOnInitialApproach)
                return;

            Debug.Log("Initial Approach done");
            //initial approach done

            runway.IsInUse = true;
            landingAircraft.PrepareToLand(runway);
        }

        /// <summary>
        /// The landing starts closer to the initial approach than this trigger reaches.
        /// An aircraft that leaves the trigger still flying, without having started its landing, missed it,
        /// so the runway is released instead of staying in use forever.
        /// </summary>
        private void OnTriggerExit(Collider other)
        {
            AircraftMonoBehaviour leavingAircraft = other.GetComponentInParent<AircraftMonoBehaviour>();
            if (leavingAircraft == null)
                return;

            IAircraft aircraft = leavingAircraft.Aircraft;
            if (aircraft.RunwayInUse != runway)
                return;
            if (aircraft.StateMachine.currentState != aircraft.StateInAir)
                return;

            Debug.Log("Initial Approach missed");
            aircraft.ReleaseRunway();
        }

    }
}
