using System;
using System.Collections.Generic;

namespace AircraftController.CombatAI
{
    public class CombatStateMachine
    {
        public CombatState CurrentState { get; private set; }

        /// <summary>
        /// Raised after a state change with (previous, current).
        /// </summary>
        public event Action<CombatState, CombatState> StateChanged;

        private readonly Dictionary<CombatState, List<CombatTransition>> transitionsByState = new Dictionary<CombatState, List<CombatTransition>>();
        private static readonly List<CombatTransition> noTransitions = new List<CombatTransition>();

        public void Initialize(CombatState initState)
        {
            CurrentState = initState;
            CurrentState.TimeInState = 0f;
            CurrentState.Enter();
        }

        /// <summary>
        /// Transitions are evaluated in the order they are added, so the one added first wins.
        /// </summary>
        public void AddTransition(CombatState from, CombatTransition transition)
        {
            if (transitionsByState.TryGetValue(from, out List<CombatTransition> transitions) == false)
            {
                transitions = new List<CombatTransition>();
                transitionsByState.Add(from, transitions);
            }

            transitions.Add(transition);
        }

        public void ChangeState(CombatState newState)
        {
            if (newState == CurrentState)
            {
                return;
            }

            CombatState previous = CurrentState;
            previous?.Exit();

            CurrentState = newState;
            CurrentState.TimeInState = 0f;
            CurrentState.Enter();

            StateChanged?.Invoke(previous, CurrentState);
        }

        /// <summary>
        /// Updates the current state, then takes the first triggered transition out of it.
        /// </summary>
        public void Update(float simulationDeltaTime)
        {
            CurrentState.TimeInState += simulationDeltaTime;
            CurrentState.Update(simulationDeltaTime);

            List<CombatTransition> transitions = GetTransitions(CurrentState);
            for (int i = 0; i < transitions.Count; i++)
            {
                if (transitions[i].IsTriggered())
                {
                    ChangeState(transitions[i].To);
                    return;
                }
            }
        }

        private List<CombatTransition> GetTransitions(CombatState state)
        {
            return transitionsByState.TryGetValue(state, out List<CombatTransition> transitions) ? transitions : noTransitions;
        }
    }
}
