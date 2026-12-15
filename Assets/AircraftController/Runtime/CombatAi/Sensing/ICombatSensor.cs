using System.Collections.Generic;
using TargetingSystem;

namespace AircraftController.CombatAI
{
    /// <summary>
    /// Everything the combat AI can currently perceive, friend or foe. Filtering by team is done by <see cref="CombatAwareness"/>.
    /// </summary>
    public interface ICombatSensor
    {
        IReadOnlyList<ITargetable> Contacts { get; }

        /// <summary>
        /// The target the player picked, or null. Followed instead of picking one while the player flies.
        /// Set by the combat AI when the player has none, so the player gets a target picked for them.
        /// </summary>
        ITargetable SelectedTarget { get; set; }
    }
}
