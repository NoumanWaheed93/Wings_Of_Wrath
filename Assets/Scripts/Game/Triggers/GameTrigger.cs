using System;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Triggers
{
    /// <summary>
    /// Base for scene triggers. A subclass watches for its condition and calls <see cref="Fire"/>;
    /// what happens then is set up in the Inspector through <see cref="onTriggered"/>.
    /// </summary>
    public abstract class GameTrigger : MonoBehaviour
    {
        [SerializeField, Tooltip("Fire only the first time the condition is met.")]
        private bool fireOnce = true;

        [SerializeField]
        private UnityEvent onTriggered = new UnityEvent();

        public event Action Triggered;

        public bool HasFired { get; private set; }

        protected void Fire()
        {
            if (fireOnce && HasFired)
                return;

            HasFired = true;
            Debug.Log($"[Trigger] {name} fired", this);
            onTriggered.Invoke();
            Triggered?.Invoke();
        }
    }
}
