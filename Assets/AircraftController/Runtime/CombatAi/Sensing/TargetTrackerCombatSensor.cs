using System.Collections.Generic;
using TargetingSystem;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Uses the aircraft's radar <see cref="TargetTracker"/> as the combat AI's eyes.
    /// </summary>
    public class TargetTrackerCombatSensor : ICombatSensor
    {
        private readonly TargetTracker tracker;

        public TargetTrackerCombatSensor(TargetTracker tracker)
        {
            this.tracker = tracker;
        }

        public IReadOnlyList<ITargetable> Contacts => tracker.TargetsList;

        public ITargetable SelectedTarget
        {
            get => tracker.SelectedTarget;
            set => tracker.SelectedTarget = value;
        }
    }
}
