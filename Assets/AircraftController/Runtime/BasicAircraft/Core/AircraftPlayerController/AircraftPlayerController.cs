
namespace AircraftController
{
    public class AircraftPlayerController : IAircraftController
    {
        private IAircraft aircraft;
        public IAircraft Aircraft 
        { 
            get 
            { 
                return aircraft; 
            } 
            set 
            { 
                aircraft = value; 
            } 
        }

        private const float DefaultDesiredSpeed = 80f;

        private bool isAfterBurnerOn;

        private float desiredSpeed = DefaultDesiredSpeed;

        private IPlayerSpeedAssist speedAssist;
        /// <summary>
        /// Optional speed control for the aircraft being flown, e.g. its combat AI during a pursuit.
        /// Set it together with <see cref="Aircraft"/>.
        /// </summary>
        public IPlayerSpeedAssist SpeedAssist
        {
            get => speedAssist;
            set
            {
                EndAssist();
                speedAssist = value;
            }
        }

        private bool isAssisted;

        private float turnInput;

        public bool IsAfterBurnerOn { get => isAfterBurnerOn; }
        
        public float AltitudeOffset { get => 0; }
        public bool IsActive { get => throw new System.NotSupportedException(); set => throw new System.NotSupportedException(); }

        private IAircraftPlayerInputManager inputController;

        public AircraftPlayerController(IAircraftPlayerInputManager inputController)
        {
            this.inputController = inputController;
        }

        public float GetDesiredSpeed()
        {
            return desiredSpeed;
        }

        public float GetTurn()
        {
            return turnInput;
        }

        public void Update(float simulationDeltaTime)
        {
            if(aircraft == null)
            {
                return;
            }

            turnInput = inputController.SteerDirection;
            isAfterBurnerOn = inputController.IsAfterBurnerOn;
            aircraft.TurnInput = turnInput;
            aircraft.AfterBurnerInput = isAfterBurnerOn;
            aircraft.DesiredSpeed = desiredSpeed = GetSpeed();
        }

        private float GetSpeed()
        {
            if (speedAssist != null && speedAssist.TryGetDesiredSpeed(out float assistedSpeed))
            {
                isAssisted = true;
                return assistedSpeed;
            }

            EndAssist();
            return DefaultDesiredSpeed;
        }

        private void EndAssist()
        {
            if (isAssisted)
            {
                isAssisted = false;
                speedAssist?.OnAssistEnded();
            }
        }
    }
}
