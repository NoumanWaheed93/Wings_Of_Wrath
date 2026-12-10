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
    }
}
