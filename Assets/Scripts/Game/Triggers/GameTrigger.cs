using System;
using System.Collections.Generic;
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

#if UNITY_EDITOR
        private static readonly Color ListenerLinkColor = new Color(1f, 0.45f, 0.1f, 1f);
        // Length of each dash and gap, on screen.
        private const float ListenerLinkDashPixels = 4f;
        private const float ArrowHeadSize = 0.15f;

        // Draws an arrow from this trigger to every object its On Triggered calls, labelled with what is called on it.
        private void OnDrawGizmos()
        {
            UnityEditor.SerializedProperty calls = new UnityEditor.SerializedObject(this).FindProperty("onTriggered.m_PersistentCalls.m_Calls");
            if (calls == null)
                return;

            // One arrow per target object, so several calls on the same object share a stacked label.
            Dictionary<Transform, string> labels = new Dictionary<Transform, string>();
            for (int i = 0; i < calls.arraySize; i++)
            {
                UnityEditor.SerializedProperty call = calls.GetArrayElementAtIndex(i);
                UnityEngine.Object target = call.FindPropertyRelative("m_Target").objectReferenceValue;
                string method = call.FindPropertyRelative("m_MethodName").stringValue;
                Transform targetTransform = GetTransform(target);
                if (targetTransform == null || string.IsNullOrEmpty(method))
                    continue;

                string line = $"{target.GetType().Name}.{method}({FormatArgument(call)})";
                labels[targetTransform] = labels.TryGetValue(targetTransform, out string existing) ? existing + "\n" + line : line;
            }

            GUIStyle labelStyle = new GUIStyle(UnityEditor.EditorStyles.boldLabel);
            labelStyle.normal.textColor = ListenerLinkColor;
            labelStyle.alignment = TextAnchor.LowerCenter;

            UnityEditor.Handles.color = ListenerLinkColor;
            Vector3 from = transform.position;
            foreach (KeyValuePair<Transform, string> link in labels)
            {
                Vector3 to = link.Key.position;
                Vector3 direction = to - from;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    float headSize = UnityEditor.HandleUtility.GetHandleSize(to) * ArrowHeadSize;
                    UnityEditor.Handles.DrawDottedLine(from, to, ListenerLinkDashPixels);
                    UnityEditor.Handles.ConeHandleCap(0, to - direction.normalized * headSize * 0.7f, Quaternion.LookRotation(direction), headSize, EventType.Repaint);
                }
                UnityEditor.Handles.Label(Vector3.Lerp(from, to, 0.5f), link.Value, labelStyle);
            }
        }

        private static Transform GetTransform(UnityEngine.Object target)
        {
            if (target is Component component && component != null)
                return component.transform;
            if (target is GameObject gameObject && gameObject != null)
                return gameObject.transform;
            return null;
        }

        private static string FormatArgument(UnityEditor.SerializedProperty call)
        {
            UnityEditor.SerializedProperty arguments = call.FindPropertyRelative("m_Arguments");
            switch ((PersistentListenerMode)call.FindPropertyRelative("m_Mode").intValue)
            {
                case PersistentListenerMode.Object:
                    UnityEngine.Object argument = arguments.FindPropertyRelative("m_ObjectArgument").objectReferenceValue;
                    return argument != null ? argument.name : "None";
                case PersistentListenerMode.Int:
                    return arguments.FindPropertyRelative("m_IntArgument").intValue.ToString();
                case PersistentListenerMode.Float:
                    return arguments.FindPropertyRelative("m_FloatArgument").floatValue.ToString();
                case PersistentListenerMode.String:
                    return "\"" + arguments.FindPropertyRelative("m_StringArgument").stringValue + "\"";
                case PersistentListenerMode.Bool:
                    return arguments.FindPropertyRelative("m_BoolArgument").boolValue ? "true" : "false";
                default:
                    return "";
            }
        }
#endif
    }
}
