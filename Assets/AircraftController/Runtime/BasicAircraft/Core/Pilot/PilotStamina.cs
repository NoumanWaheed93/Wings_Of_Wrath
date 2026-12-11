using System;
using UnityEngine;

namespace AircraftController
{
    [Serializable]
    public class PilotSettings
    {
        [Tooltip("Sideways acceleration, in world units/s², that counts as 1 G. Aircraft here turn far harder than real ones, so this is well above 9.81.")]
        public float accelerationPerG = 33f;
        [Tooltip("G load the pilot can hold for as long as they like. Above it stamina drains; at or below it, it comes back.")]
        public float gTolerance = 4f;
        public float maxStamina = 100f;
        [Tooltip("Stamina lost per second for each G above the tolerance.")]
        public float drainPerExcessG = 8f;
        [Tooltip("Share of max stamina regained per second, at or below the tolerance.")]
        public float recoveryPerSecond = 0.15f;
        [Tooltip("Seconds at or below the tolerance before stamina starts to come back.")]
        public float recoveryDelay = 1f;
        [Tooltip("After a blackout the pilot comes to at this share of max stamina.")]
        [Range(0f, 1f)]
        public float wakeUpStamina = 0.35f;
        [Tooltip("Seconds it takes, after coming to, for vision and control of the stick to fully return.")]
        public float wakeUpDuration = 2f;
        [Tooltip("Below this share of max stamina the pilot's vision starts to grey out.")]
        [Range(0f, 1f)]
        public float greyOutStamina = 0.3f;
        [Tooltip("Max stamina is multiplied by this while the player flies the aircraft.")]
        public float playerStaminaMultiplier = 1.5f;
    }

    /// <summary>
    /// The pilot's endurance against G load. Pulling more G than <see cref="PilotSettings.gTolerance"/> drains stamina;
    /// at zero the pilot blacks out and cannot turn until stamina recovers to <see cref="PilotSettings.wakeUpStamina"/>.
    /// </summary>
    public class PilotStamina
    {
        public PilotSettings Settings { get; }

        public float Stamina { get; private set; }

        public float MaxStamina => Settings.maxStamina * (isPlayer ? Settings.playerStaminaMultiplier : 1f);

        public float StaminaFraction => MaxStamina > 0f ? Stamina / MaxStamina : 0f;

        public float GLoad { get; private set; } = 1f;

        public bool IsBlackedOut { get; private set; }

        /// <summary>
        /// 0 while blacked out, rising to 1 over <see cref="PilotSettings.wakeUpDuration"/> after coming to.
        /// Scales the pilot's control of the stick and clears their vision.
        /// </summary>
        public float Alertness { get; private set; } = 1f;

        /// <summary>
        /// 0 for clear vision, 1 for black. Greys out below <see cref="PilotSettings.greyOutStamina"/>,
        /// and clears gradually after a blackout.
        /// </summary>
        public float VisionDimming
        {
            get
            {
                float greyOut = Settings.greyOutStamina > 0f ? 1f - Mathf.Clamp01(StaminaFraction / Settings.greyOutStamina) : 0f;
                return Mathf.Max(greyOut, 1f - Alertness);
            }
        }

        private bool isPlayer;
        /// <summary>
        /// The player's pilot has <see cref="PilotSettings.playerStaminaMultiplier"/> times the stamina.
        /// Switching keeps the share of stamina left, so the amount grows when the player takes over.
        /// </summary>
        public bool IsPlayer
        {
            get => isPlayer;
            set
            {
                if (isPlayer == value)
                {
                    return;
                }

                float fraction = StaminaFraction;
                isPlayer = value;
                Stamina = fraction * MaxStamina;
            }
        }

        private float timeAtTolerableLoad;

        public PilotStamina(PilotSettings settings)
        {
            Settings = settings ?? new PilotSettings();
            Stamina = MaxStamina;
        }

        /// <param name="acceleration">Sideways acceleration of the aircraft, in world units/s².</param>
        public void Update(float simulationDeltaTime, float acceleration)
        {
            GLoad = GetLoadAtAcceleration(acceleration);

            if (GLoad > Settings.gTolerance)
            {
                timeAtTolerableLoad = 0f;
                Stamina -= (GLoad - Settings.gTolerance) * Settings.drainPerExcessG * simulationDeltaTime;
            }
            else
            {
                timeAtTolerableLoad += simulationDeltaTime;
                if (timeAtTolerableLoad >= Settings.recoveryDelay)
                {
                    Stamina += Settings.recoveryPerSecond * MaxStamina * simulationDeltaTime;
                }
            }

            Stamina = Mathf.Clamp(Stamina, 0f, MaxStamina);

            if (Stamina <= 0f)
            {
                IsBlackedOut = true;
            }
            else if (IsBlackedOut && StaminaFraction >= Settings.wakeUpStamina)
            {
                IsBlackedOut = false;
            }

            if (IsBlackedOut)
            {
                Alertness = 0f;
            }
            else
            {
                Alertness = Settings.wakeUpDuration > 0f
                    ? Mathf.MoveTowards(Alertness, 1f, simulationDeltaTime / Settings.wakeUpDuration)
                    : 1f;
            }
        }

        /// <summary>A blacked out pilot lets go of the stick, and takes it back gradually after coming to.</summary>
        public float LimitTurn(float turnInput)
        {
            return turnInput * Alertness;
        }

        public float GetLoadAtAcceleration(float acceleration)
        {
            float sideways = acceleration / Settings.accelerationPerG;
            return Mathf.Sqrt(1f + sideways * sideways);
        }

        public float GetAccelerationAtLoad(float gLoad)
        {
            return Mathf.Sqrt(Mathf.Max(gLoad * gLoad - 1f, 0f)) * Settings.accelerationPerG;
        }
    }
}
