using CommandSystem;
using TargetingSystem;

namespace Game.Commands
{
    /// <summary>
    /// Orders the commandable's combat AI to engage the target.
    /// </summary>
    public class AttackCommand : ICommand
    {
        private readonly ITargetable target;

        public AttackCommand(ITargetable target)
        {
            this.target = target;
        }

        public void Execute(ICommandable commandable)
        {
            if (commandable is AircraftFacade aircraftFacade)
            {
                aircraftFacade.CombatController.Engage(target);
            }
        }
        
    }

}
