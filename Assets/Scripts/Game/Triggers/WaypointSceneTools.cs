#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Triggers
{
    /// <summary>
    /// Scene view tools for formation waypoints. Click a waypoint's dot to select it; with a waypoint
    /// selected, a panel next to it adds a "formation reached" trigger for each formation flying through it.
    /// </summary>
    [InitializeOnLoad]
    internal static class WaypointSceneTools
    {
        private static readonly Color DotColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color DotWithTriggerColor = new Color(1f, 0.45f, 0.1f, 1f);
        private const float DotSize = 0.08f;
        private const float PanelWidth = 280f;
        private const float PanelHeight = 120f;

        static WaypointSceneTools()
        {
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            FormationCreator[] formations = Object.FindObjectsByType<FormationCreator>(FindObjectsInactive.Include);

            HashSet<Transform> waypoints = new HashSet<Transform>();
            foreach (FormationCreator formation in formations)
            {
                for (int i = 0; i < formation.WaypointCount; i++)
                {
                    if (formation.GetWaypoint(i) != null)
                        waypoints.Add(formation.GetWaypoint(i));
                }
            }

            foreach (Transform waypoint in waypoints)
                DrawWaypointDot(waypoint);

            Transform selected = Selection.activeTransform;
            if (selected != null && waypoints.Contains(selected))
                DrawTriggerPanel(selected, formations, sceneView);
        }

        // Waypoints are empty objects with nothing to click on, so each gets a dot that selects it.
        private static void DrawWaypointDot(Transform waypoint)
        {
            Vector3 position = waypoint.position;
            float size = HandleUtility.GetHandleSize(position) * DotSize;
            bool hasTrigger = waypoint.GetComponent<FormationReachedWaypointTrigger>() != null;

            Handles.color = hasTrigger ? DotWithTriggerColor : DotColor;
            if (Handles.Button(position, Quaternion.identity, size, size * 1.5f, Handles.DotHandleCap))
                Selection.activeGameObject = waypoint.gameObject;
        }

        private static void DrawTriggerPanel(Transform waypoint, FormationCreator[] formations, SceneView sceneView)
        {
            Vector3 guiPoint = HandleUtility.WorldToGUIPointWithDepth(waypoint.position);
            if (guiPoint.z < 0f)
                return;

            FormationReachedWaypointTrigger[] triggers = waypoint.GetComponents<FormationReachedWaypointTrigger>();

            Handles.BeginGUI();
            // Beside the waypoint, but pulled back inside the view when the waypoint is near its edge.
            float x = Mathf.Min(guiPoint.x + 16f, sceneView.position.width - PanelWidth - 8f);
            float y = Mathf.Min(guiPoint.y + 8f, sceneView.position.height - PanelHeight - 8f);
            GUILayout.BeginArea(new Rect(x, y, PanelWidth, PanelHeight));
            GUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label(waypoint.name, EditorStyles.boldLabel);

            foreach (FormationCreator formation in formations)
            {
                if (!formation.UsesWaypoint(waypoint))
                    continue;

                if (HasTriggerFor(triggers, formation))
                {
                    GUILayout.Label($"✓ {formation.name} reached trigger");
                }
                else if (GUILayout.Button($"Add trigger: {formation.name} reached"))
                {
                    AddTrigger(waypoint, formation);
                }
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private static bool HasTriggerFor(FormationReachedWaypointTrigger[] triggers, FormationCreator formation)
        {
            foreach (FormationReachedWaypointTrigger trigger in triggers)
            {
                if (trigger.Formation == formation)
                    return true;
            }
            return false;
        }

        private static void AddTrigger(Transform waypoint, FormationCreator formation)
        {
            FormationReachedWaypointTrigger trigger = Undo.AddComponent<FormationReachedWaypointTrigger>(waypoint.gameObject);
            SerializedObject serializedTrigger = new SerializedObject(trigger);
            serializedTrigger.FindProperty("formation").objectReferenceValue = formation;
            // Undoing the add removes the component with its formation, so this needs no undo step of its own.
            serializedTrigger.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
