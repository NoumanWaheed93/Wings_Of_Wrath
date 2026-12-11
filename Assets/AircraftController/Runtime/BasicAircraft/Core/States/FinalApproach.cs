using UnityEngine;

namespace AircraftController
{
    public class FinalApproach : AircraftState
    {
        public FinalApproach(AircraftStateMachine stateMachine, Aircraft aircraftController) 
            : base(stateMachine, aircraftController) { }

        public override void Enter()
        {
            //deploy landing gear
            aircraftController.RunwayInUse.IsInUse = true;
        }

        public override void Exit()
        {
        }

        public override void Update(float simulationDeltaTime)
        {
            aircraftController.SeekSpeed(GlobalAircraftControllerSettings.finalApproachSpeed);
            LowerAltitude();
            aircraftController.MovementHandler.Turn(aircraftController.Pilot.LimitTurn(aircraftController.TurnInput));
            if (IsFinalApproachDone())
            {
                MoveToTouchDown();
                Debug.Log("Touching down");
            }
            else if (IsAbortIntended())
            {
                AbortLanding();
                Debug.Log("Aborted Landing");
            }
        }

        private bool IsAbortIntended()
        {
            return aircraftController.HasDeviatedFromLine(aircraftController.RunwayInUse.InitialApproach.position, 
                aircraftController.RunwayInUse.FinalApproach.position, GlobalAircraftControllerSettings.finalApproachAcceptableDeviation);
        }

        private void AbortLanding()
        {
            stateMachine.ChangeState(aircraftController.StateInAir);
            aircraftController.RunwayInUse = null;
            //retract landing gear
        }

        private bool IsFinalApproachDone()
        {
            return (Vector3.Distance(aircraftController.Transform.position,
                aircraftController.RunwayInUse.FinalApproach.position) < GlobalAircraftControllerSettings.wayPointReachedDistance);
        }

        private void MoveToTouchDown()
        {
            stateMachine.ChangeState(aircraftController.StateTouchDown);
        }
        
        private void LowerAltitude()
        {
            aircraftController.PitchAlongGlidePath(aircraftController.RunwayInUse.InitialApproach.position,
                aircraftController.RunwayInUse.FinalApproach.position, GlobalAircraftControllerSettings.glidePathLookAheadDistance);
        }
    }
}
