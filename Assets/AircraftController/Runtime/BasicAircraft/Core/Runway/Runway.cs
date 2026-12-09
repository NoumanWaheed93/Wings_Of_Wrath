using UnityEngine;
using Common;

namespace AircraftController
{
    public class Runway : MonoBehaviour
    {
        [SerializeField]
        private Team team;
        public Team Team 
        { 
            get => team; 
        }


        [SerializeField]
        private Transform initialApproach;
        public Transform InitialApproach { get => initialApproach; }


        [SerializeField]
        private Transform finalApproach;
        public Transform FinalApproach { get => finalApproach; }


        [SerializeField]
        private Transform touchDownPoint;
        public Transform TouchDownPoint { get => touchDownPoint; }

        //--------------- ChangeableFields------------------------//

        private bool isInUse = false;
        public bool IsInUse
        {
            get
            {
                return isInUse;
            }
            set
            {
                isInUse = value;
            }
        }

        //-------------- Init for testing ----------------------//
        public void Init(Team team, Transform initialApproach, Transform finalApproach, Transform touchDownPoint)
        {
            this.team = team;
            this.initialApproach = initialApproach;
            this.finalApproach = finalApproach;
            this.touchDownPoint = touchDownPoint;
        }

#if UNITY_EDITOR
        private static readonly Color ApproachColor = new Color(0.2f, 0.9f, 1f, 0.35f);
        private static readonly Color SelectedApproachColor = new Color(0.2f, 0.9f, 1f, 1f);
        private const float SelectedApproachWidth = 4f;

        private void OnDrawGizmos()
        {
            DrawApproachPath(ApproachColor, 1f);
        }

        private void OnDrawGizmosSelected()
        {
            DrawApproachPath(SelectedApproachColor, SelectedApproachWidth);
        }

        private void DrawApproachPath(Color color, float width)
        {
            Transform[] approachPoints = { initialApproach, finalApproach, touchDownPoint };
            string[] labels = { "Initial", "Final", "Touchdown" };

            System.Collections.Generic.List<Vector3> points = new System.Collections.Generic.List<Vector3>(approachPoints.Length);
            GUIStyle labelStyle = new GUIStyle(UnityEditor.EditorStyles.boldLabel);
            labelStyle.normal.textColor = color;
            labelStyle.alignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < approachPoints.Length; i++)
            {
                if (approachPoints[i] == null)
                    continue;

                points.Add(approachPoints[i].position);
                UnityEditor.Handles.Label(approachPoints[i].position, labels[i], labelStyle);
            }

            if (points.Count < 2)
                return;

            UnityEditor.Handles.color = color;
            UnityEditor.Handles.DrawAAPolyLine(width, points.ToArray());
        }
#endif

    }

}
