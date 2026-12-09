using UnityEngine;

namespace Game.Triggers
{
    /// <summary>Fires when every aircraft the formation spawned has been destroyed.</summary>
    public class FormationDestroyedTrigger : GameTrigger
    {
        [SerializeField]
        private FormationCreator formation;

        private void OnEnable()
        {
            if (formation == null)
                return;

            formation.Destroyed += Fire;
            if (formation.IsDestroyed)
                Fire();
        }

        private void OnDisable()
        {
            if (formation != null)
                formation.Destroyed -= Fire;
        }
    }
}
