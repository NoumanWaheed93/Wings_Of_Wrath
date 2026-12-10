using System.Collections.Generic;
using Common;
using TargetingSystem;
using UnityEngine;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// The combat AI's picture of the fight: which hostile it is going after, and which hostile is after it.
    /// States and transitions read from here; only the controller changes the target.
    /// </summary>
    public class CombatAwareness
    {
        private readonly ICombatSensor sensor;
        private readonly Team ownTeam;
        private readonly Transform self;
        private readonly CombatAISettings settings;

        /// <summary>The hostile being attacked, or null.</summary>
        public TrackedTarget Target { get; private set; }

        /// <summary>The hostile on our tail, or null.</summary>
        public TrackedTarget Threat { get; private set; }

        public bool HasTarget => Target != null;
        public bool IsThreatened => Threat != null;

        public CombatAwareness(ICombatSensor sensor, Team ownTeam, Transform self, CombatAISettings settings)
        {
            this.sensor = sensor;
            this.ownTeam = ownTeam;
            this.self = self;
            this.settings = settings;
        }

        public void SetTarget(ITargetable targetable)
        {
            if (Target != null && Target.Targetable == targetable)
            {
                return;
            }
            Target = targetable != null ? new TrackedTarget(targetable) : null;
        }

        public void ClearTarget()
        {
            Target = null;
        }

        /// <param name="mayAcquireTarget">False while the player flies and chooses the target.</param>
        public void Update(float simulationDeltaTime, bool mayAcquireTarget = true)
        {
            if (Target != null && Target.IsValid == false)
            {
                Target = null;
            }

            if (Target == null && mayAcquireTarget && settings.autoAcquireTargets)
            {
                SetTarget(SelectBestTarget());
            }

            Target?.Update(simulationDeltaTime);

            UpdateThreat(simulationDeltaTime);
        }

        private void UpdateThreat(float simulationDeltaTime)
        {
            ITargetable threat = FindThreat();
            if (threat == null)
            {
                Threat = null;
                return;
            }

            if (Threat == null || Threat.Targetable != threat)
            {
                Threat = new TrackedTarget(threat);
            }
            Threat.Update(simulationDeltaTime);
        }

        /// <summary>
        /// The closest hostile in range, with hostiles in front of us counting as closer than ones behind.
        /// </summary>
        private ITargetable SelectBestTarget()
        {
            ITargetable best = null;
            float bestScore = float.MaxValue;

            foreach (ITargetable contact in HostileContacts())
            {
                Vector3 position = contact.Transform.position;
                float distance = Vector3.Distance(self.position, position);
                if (distance > settings.acquireRange)
                {
                    continue;
                }

                float angleOff = CombatManeuvers.AngleOff(self, position);
                float score = distance * (1f + angleOff / 180f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = contact;
                }
            }

            return best;
        }

        /// <summary>
        /// The closest hostile that is behind us, within threat range, and pointing its nose at us.
        /// </summary>
        private ITargetable FindThreat()
        {
            ITargetable closest = null;
            float closestDistance = float.MaxValue;

            foreach (ITargetable contact in HostileContacts())
            {
                Transform contactTransform = contact.Transform;
                Vector3 toContact = CombatManeuvers.Flatten(contactTransform.position - self.position);
                float distance = toContact.magnitude;
                if (distance > settings.threatRange || distance >= closestDistance)
                {
                    continue;
                }

                bool isBehindUs = Vector3.Angle(CombatManeuvers.Flatten(-self.forward), toContact) <= settings.threatTailCone;
                bool isAimingAtUs = Vector3.Angle(CombatManeuvers.Flatten(contactTransform.forward), -toContact) <= settings.threatAimCone;
                if (isBehindUs && isAimingAtUs)
                {
                    closest = contact;
                    closestDistance = distance;
                }
            }

            return closest;
        }

        private IEnumerable<ITargetable> HostileContacts()
        {
            IReadOnlyList<ITargetable> contacts = sensor.Contacts;
            for (int i = 0; i < contacts.Count; i++)
            {
                ITargetable contact = contacts[i];
                if (contact == null || contact.Team == ownTeam)
                {
                    continue;
                }

                Transform contactTransform = contact.Transform;
                if (contactTransform == null || contactTransform.gameObject.activeInHierarchy == false)
                {
                    continue;
                }

                yield return contact;
            }
        }
    }
}
