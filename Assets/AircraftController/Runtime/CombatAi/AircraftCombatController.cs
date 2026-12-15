using System;
using System.Collections.Generic;
using Common;
using TargetingSystem;
using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Flies the aircraft in combat, and hands control to a fallback controller (normally the formation/waypoint
    /// <see cref="AircraftAI.AircraftAIController"/>) whenever it is not engaged.
    ///
    /// The fallback keeps being updated every frame, so it stays aware of the situation and can pick up
    /// where it left off. While combat is engaged the fallback is deactivated, the same way the player takes over.
    /// Set <see cref="IsActive"/> on this controller only; it is passed on to the fallback.
    /// </summary>
    public class AircraftCombatController : IAircraftController, IPlayerSpeedAssist
    {
        public IAircraft Aircraft { get; }
        public Transform Transform => Aircraft.Transform;
        public CombatAISettings Settings { get; }
        public CombatAwareness Awareness { get; }
        public IReadOnlyList<ICombatWeapon> Weapons { get; }

        private readonly IAircraftController fallbackController;
        private readonly ICombatSensor sensor;

        private readonly CombatStateMachine stateMachine = new CombatStateMachine();
        public CombatStateMachine StateMachine => stateMachine;

        public StateIdle StateIdle { get; private set; }
        public StatePursuit StatePursuit { get; private set; }
        public StateAttack StateAttack { get; private set; }
        public StateEvade StateEvade { get; private set; }

        /// <summary>True in every state except <see cref="StateIdle"/>.</summary>
        public bool IsEngaged => stateMachine.CurrentState != StateIdle;

        /// <summary>Raised with the new value whenever <see cref="IsEngaged"/> changes.</summary>
        public event Action<bool> EngagementChanged;

        // Inputs decided by the current combat state.
        private float turnInput;
        private float desiredSpeed;
        private float altitudeOffset;
        private bool afterBurner;

        private bool isActive = true;

        // Speed for the player while they chase their selected target. See TryGetDesiredSpeed.
        private bool isAssistingPlayer;
        private float playerAssistSpeed;

        /// <summary>
        /// False while the player flies this aircraft. The AI keeps thinking but gives no input and does not fire.
        /// </summary>
        public bool IsActive
        {
            get => isActive;
            set
            {
                isActive = value;
                SyncFallbackActivity();
            }
        }

        public bool IsAfterBurnerOn => IsEngaged ? afterBurner : fallbackController.IsAfterBurnerOn;
        public float AltitudeOffset => IsEngaged ? altitudeOffset : fallbackController.AltitudeOffset;
        public float GetDesiredSpeed() => IsEngaged ? desiredSpeed : fallbackController.GetDesiredSpeed();
        public float GetTurn() => IsEngaged ? turnInput : fallbackController.GetTurn();

        public float MaxSpeed => Aircraft.MovementHandler.AerodynamicMovementData.maxSpeed;
        public float LowSpeed => Aircraft.MovementHandler.AerodynamicMovementData.lowAirSpeed;
        public float CurrentSpeed => Aircraft.MovementHandler.CurrSpeed;

        public AircraftCombatController(IAircraft aircraft, IAircraftController fallbackController, Team team,
            ICombatSensor sensor, IReadOnlyList<ICombatWeapon> weapons, CombatAISettings settings)
        {
            Aircraft = aircraft;
            this.fallbackController = fallbackController;
            this.sensor = sensor;
            Weapons = weapons;
            Settings = settings;
            Awareness = new CombatAwareness(sensor, team, aircraft.Transform, settings);

            StateIdle = new StateIdle(this);
            StatePursuit = new StatePursuit(this);
            StateAttack = new StateAttack(this);
            StateEvade = new StateEvade(this);
            SetUpTransitions();

            stateMachine.StateChanged += OnStateChanged;
            stateMachine.Initialize(StateIdle);
            SyncFallbackActivity();
        }

        /// <summary>
        /// Every way the combat AI moves between states. The transitions of a state are evaluated in the order
        /// they are added here, so the first one added wins.
        /// </summary>
        protected virtual void SetUpTransitions()
        {
            stateMachine.AddTransition(StateIdle, new TransitionOnTargetAcquired(StatePursuit, this));

            stateMachine.AddTransition(StatePursuit, new TransitionOnTargetLost(StateIdle, this));
            stateMachine.AddTransition(StatePursuit, new TransitionOnThreatOnTail(StateEvade, this));
            stateMachine.AddTransition(StatePursuit, new TransitionOnEnteredWeaponEnvelope(StateAttack, this));

            stateMachine.AddTransition(StateAttack, new TransitionOnTargetLost(StateIdle, this));
            stateMachine.AddTransition(StateAttack, new TransitionOnThreatOnTail(StateEvade, this));
            stateMachine.AddTransition(StateAttack, new TransitionOnLeftWeaponEnvelope(StatePursuit, this));

            stateMachine.AddTransition(StateEvade, new TransitionOnThreatCleared(StatePursuit, this));
        }

        /// <summary>Attack a specific target, e.g. from a player's attack command.</summary>
        public void Engage(ITargetable target)
        {
            Awareness.SetTarget(target);
        }

        /// <summary>
        /// Drop the target and hand control back to the fallback controller.
        /// With <see cref="CombatAISettings.autoAcquireTargets"/> on, a hostile in range is picked up again on the next update.
        /// </summary>
        public void Disengage()
        {
            Awareness.ClearTarget();
            stateMachine.ChangeState(StateIdle);
        }

        public void Update(float simulationDeltaTime)
        {
            if (isActive == false)
            {
                // The player flies and picks the target; follow their choice so the AI picks up that fight when it takes over.
                Awareness.SetTarget(sensor.SelectedTarget);
            }

            Awareness.Update(simulationDeltaTime);

            if (isActive == false)
            {
                SelectAcquiredTargetForPlayer();
            }

            stateMachine.Update(simulationDeltaTime);
            UpdatePlayerSpeedAssist();

            // The fallback writes its own inputs when it is active, so it is updated before ours are applied.
            fallbackController.Update(simulationDeltaTime);

            if (isActive == false || IsEngaged == false)
            {
                return;
            }

            Aircraft.TurnInput = turnInput;
            Aircraft.DesiredSpeed = desiredSpeed;
            Aircraft.AfterBurnerInput = afterBurner;
            Aircraft.AltitudeOffset = altitudeOffset;
        }

        /// <summary>
        /// When the player has no target, or theirs is gone, the one the awareness picked becomes their selection.
        /// A valid target the player picked is never replaced.
        /// </summary>
        private void SelectAcquiredTargetForPlayer()
        {
            ITargetable acquired = Awareness.Target?.Targetable;
            if (acquired != null && acquired != sensor.SelectedTarget)
            {
                sensor.SelectedTarget = acquired;
            }
        }

        #region Pilot actions used by the combat states

        public void SteerTowards(Vector3 point)
        {
            SteerTowards(point, Settings.staminaReserve);
        }

        /// <summary>
        /// Steers towards <paramref name="point"/> while chasing the target, pulling no harder than
        /// <see cref="CombatAISettings.pursuitTurnHardness"/>.
        /// </summary>
        public void ChaseTowards(Vector3 point)
        {
            Debug.DrawLine(Transform.position, point, Color.red);
            float hardness = Settings.pursuitTurnHardness;
            float turn = Mathf.Clamp(CombatManeuvers.TurnInputTowards(Transform, point), -hardness, hardness);
            SetTurnInput(turn, Settings.staminaReserve);
        }

        /// <summary>
        /// Steers towards <paramref name="point"/>, pulling only as hard as the pilot can afford: once stamina falls
        /// below <paramref name="staminaReserve"/>, turns are eased off towards the G load the pilot can hold.
        /// </summary>
        public void SteerTowards(Vector3 point, float staminaReserve)
        {
            Debug.DrawLine(Transform.position, point, Color.red);
            SetTurnInput(CombatManeuvers.TurnInputTowards(Transform, point), staminaReserve);
        }

        /// <summary>
        /// Sets the turn input directly, in [-1, 1] with positive turning right, eased off the same way as
        /// <see cref="SteerTowards(Vector3, float)"/> when the pilot is low on stamina.
        /// </summary>
        public void SetTurnInput(float requestedTurn, float staminaReserve)
        {
            float limit = GetAffordableTurnInput(staminaReserve);
            turnInput = Mathf.Clamp(requestedTurn, -limit, limit);
        }

        private float GetAffordableTurnInput(float staminaReserve)
        {
            PilotStamina pilot = Aircraft.Pilot;
            float spare = Mathf.InverseLerp(staminaReserve * 0.5f, staminaReserve, pilot.StaminaFraction);
            return Mathf.Lerp(GetSustainableTurnInput(pilot), 1f, spare);
        }

        /// <summary>The largest turn input that keeps the G load within the pilot's tolerance at the current speed.</summary>
        private float GetSustainableTurnInput(PilotStamina pilot)
        {
            float turnRate = Aircraft.MovementHandler.AerodynamicMovementData.maxTurn * Mathf.Max(CurrentSpeed, 1f);
            if (turnRate <= 0f)
            {
                return 1f;
            }
            return Mathf.Clamp01(pilot.GetAccelerationAtLoad(pilot.Settings.gTolerance) / turnRate);
        }

        public void SetDesiredSpeed(float speed)
        {
            desiredSpeed = Mathf.Clamp(speed, LowSpeed, MaxSpeed);
        }

        /// <summary>
        /// The point <see cref="CombatAISettings.sixDistance"/> behind the target, along its nose.
        /// </summary>
        public Vector3 GetSixPoint(TrackedTarget target)
        {
            return target.Position - CombatManeuvers.Flatten(target.Forward).normalized * Settings.sixDistance;
        }

        /// <summary>
        /// Controls speed, and the airbrake, to sit on the target's six: closes in at full speed, then matches
        /// the target's speed in time to arrive without overshooting. Steering is left to the caller.
        /// </summary>
        public void HoldSixOf(TrackedTarget target)
        {
            if (isActive == false)
            {
                // While the player flies, the airbrake is only touched through the player speed assist.
                SetDesiredSpeed(target.Speed);
                return;
            }

            SetDesiredSpeed(GetSpeedToHoldSix(target));
        }

        private float GetSpeedToHoldSix(TrackedTarget target)
        {
            float speed = FollowSpeedUtility.GetSpeedToFollow(Aircraft, GetSixPoint(target), target.Position, target.Velocity);
            return Mathf.Clamp(speed, LowSpeed, MaxSpeed);
        }

        public void ReleaseBrake()
        {
            if (isActive)
            {
                Aircraft.MovementHandler.SetBrake(0f);
            }
        }

        public void SetAfterBurner(bool isOn)
        {
            afterBurner = isOn;
        }

        /// <summary>Climbs or descends towards the altitude of <paramref name="point"/>, within the allowed offset.</summary>
        public void MatchAltitudeOf(Vector3 point)
        {
            float offset = point.y - GlobalAircraftControllerSettings.flightAltitude;
            altitudeOffset = Mathf.Clamp(offset, -Settings.maxAltitudeOffset, Settings.maxAltitudeOffset);
        }

        /// <summary>
        /// True if at least one weapon with ammo can be fired at the target.
        /// A <paramref name="margin"/> above 1 makes the envelope bigger, for leaving it later than entering it.
        /// </summary>
        public bool IsInWeaponEnvelope(TrackedTarget target, float margin = 1f)
        {
            for (int i = 0; i < Weapons.Count; i++)
            {
                if (CanHit(Weapons[i], target, margin))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Fires every weapon that can hit the target. Does nothing while the player is in control or the pilot is blacked out.</summary>
        public void FireWeaponsAt(TrackedTarget target)
        {
            if (isActive == false || Aircraft.Pilot.IsBlackedOut)
            {
                return;
            }

            for (int i = 0; i < Weapons.Count; i++)
            {
                if (CanHit(Weapons[i], target, 1f))
                {
                    Weapons[i].Fire(target.Targetable);
                }
            }
        }

        #endregion

        #region Player speed assist

        /// <summary>
        /// While the player flies and chases their selected target, gives the pursuit speed:
        /// full speed when far, then controlled speed (and airbrake) to settle on the target's six.
        /// </summary>
        public bool TryGetDesiredSpeed(out float speed)
        {
            speed = playerAssistSpeed;
            return isAssistingPlayer;
        }

        public void OnAssistEnded()
        {
            isAssistingPlayer = false;
            Aircraft.MovementHandler.SetBrake(0f);
        }

        private void UpdatePlayerSpeedAssist()
        {
            TrackedTarget target = Awareness.Target;
            bool isChasing = isActive == false
                && target != null
                && CombatManeuvers.AngleOff(Transform, target.Position) <= Settings.playerAssistMaxAngleOff;

            if (isChasing == false)
            {
                // The player controller calls OnAssistEnded when it notices, which releases the airbrake.
                isAssistingPlayer = false;
                return;
            }

            bool isFar = Vector3.Distance(Transform.position, target.Position) > Settings.closeDistance;
            if (isFar)
            {
                Aircraft.MovementHandler.SetBrake(0f);
                playerAssistSpeed = MaxSpeed;
            }
            else
            {
                playerAssistSpeed = GetSpeedToHoldSix(target);
            }
            isAssistingPlayer = true;
        }

        #endregion

        private bool CanHit(ICombatWeapon weapon, TrackedTarget target, float margin)
        {
            if (weapon.HasAmmo == false)
            {
                return false;
            }

            float distance = Vector3.Distance(Transform.position, target.Position);
            float angleOff = CombatManeuvers.AngleOff(Transform, target.Position);
            return distance <= weapon.Range * margin && angleOff <= weapon.MaxFiringAngle * margin;
        }

        private void OnStateChanged(CombatState previous, CombatState current)
        {
            bool wasEngaged = previous != StateIdle;
            bool isEngaged = current != StateIdle;
            if (wasEngaged == isEngaged)
            {
                return;
            }

            SyncFallbackActivity();
            EngagementChanged?.Invoke(isEngaged);
        }

        private void SyncFallbackActivity()
        {
            fallbackController.IsActive = isActive && IsEngaged == false;
        }
    }
}
