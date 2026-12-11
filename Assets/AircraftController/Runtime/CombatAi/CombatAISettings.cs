using System;
using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Tunables for the combat AI. Serializable so an installer can expose it in the inspector.
    /// </summary>
    [Serializable]
    public class CombatAISettings
    {
        [Header("Target acquisition")]
        [Tooltip("Pick a hostile from the sensor by itself when no target was given.")]
        public bool autoAcquireTargets = true;
        public float acquireRange = 1500f;

        [Header("Threat detection")]
        [Tooltip("A hostile closer than this, behind us and pointing at us, is a threat.")]
        public float threatRange = 600f;
        [Tooltip("Half-angle of the cone behind our tail, in degrees.")]
        public float threatTailCone = 60f;
        [Tooltip("Half-angle the hostile's nose must be within to be aiming at us, in degrees.")]
        public float threatAimCone = 30f;
        [Tooltip("The evade state lasts at least this long, so it does not flicker.")]
        public float minEvadeTime = 2f;

        [Header("Defensive maneuvers")]
        [Tooltip("How hard the AI pulls in a defensive maneuver: 1 is full stick, lower is wider turns that cost less stamina. Low stamina can still ease it off.")]
        [Range(0f, 1f)]
        public float evadeTurnHardness = 0.8f;
        [Tooltip("How often a 180 degree turn away from the threat is picked, relative to the other maneuvers. 0 never picks it.")]
        [Min(0f)]
        public float turn180Weight = 1f;
        [Tooltip("How often a 90 degree turn away from the threat is picked, relative to the other maneuvers. 0 never picks it.")]
        [Min(0f)]
        public float turn90Weight = 1f;
        [Tooltip("How often a zig-zag is picked, relative to the other maneuvers. 0 never picks it.")]
        [Min(0f)]
        public float zigZagWeight = 1f;
        [Tooltip("How far each zig-zag leg turns off the original heading, in degrees.")]
        public float zigZagAngle = 45f;
        [Tooltip("Number of legs in a zig-zag.")]
        [Min(1)]
        public int zigZagLegs = 4;

        [Header("Pursuit")]
        [Tooltip("Within this distance the aircraft stops lead pursuit and flies onto the target's six.")]
        public float closeDistance = 300f;
        [Tooltip("How far behind the target to sit. Speed is controlled to hold this point. Keep it inside the gun range.")]
        public float sixDistance = 150f;
        [Tooltip("Upper limit for how far ahead the lead pursuit predicts, in seconds.")]
        public float maxLeadTime = 3f;
        [Tooltip("How hard the AI pulls to get onto and stay on the target's six, in pursuit and attack: 1 is full stick, lower is wider turns, so a hard-turning target can get away. Low stamina can still ease it off.")]
        [Range(0f, 1f)]
        public float pursuitTurnHardness = 1f;

        [Header("Attack")]
        [Tooltip("How far ahead of the target to aim while attacking, in seconds. 0 aims straight at it.")]
        public float attackLeadTime = 0f;
        [Tooltip("The weapon envelope is left only past range/angle times this, so it does not flicker.")]
        public float envelopeExitMargin = 1.15f;

        [Header("Player speed assist")]
        [Tooltip("While the player flies, speed is controlled for the pursuit when the selected target is within this angle off the nose, in degrees.")]
        public float playerAssistMaxAngleOff = 60f;

        [Header("Pilot stamina")]
        [Tooltip("Below this share of stamina the AI eases its turns off towards a G load the pilot can hold, keeping the rest for emergencies.")]
        [Range(0f, 1f)]
        public float staminaReserve = 0.5f;
        [Tooltip("The same while breaking from a threat on the tail. Lower, as being shot is worse than greying out.")]
        [Range(0f, 1f)]
        public float evadeStaminaReserve = 0.15f;

        [Header("Altitude")]
        [Tooltip("Largest altitude change from the normal flight altitude used to follow a target.")]
        public float maxAltitudeOffset = 50f;
    }
}
