using System;
using System.Collections.Generic;
using AircraftController;
using AircraftController.AircraftAI;
using Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game
{
    /// <summary>
    /// UI Toolkit panel showing the controlled aircraft's waypoints.
    /// Clicking a waypoint makes it the current one. While "Navigate Home" is on, the list is not interactable.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class NavigationPanel : MonoBehaviour, ITargetTransformReceiver
    {
        private const string HIDDEN_CLASS = "nav-panel--hidden";
        private const string WAYPOINT_CLASS = "nav-waypoint";
        private const string CURRENT_WAYPOINT_CLASS = "nav-waypoint--current";

        // Same values StateLanding uses, so the player is guided along the AI's approach.
        private const float APPROACH_PREPARE_DISTANCE = 200f;
        private const float HOME_POINT_REACH_DISTANCE = 60f;
        // InAir starts the final approach only within this distance of the initial approach.
        private const float LANDING_START_DISTANCE = 20f;

        private enum HomeLeg { ApproachPreparation, InitialApproach, FinalApproach }

        public event Action<bool> NavigateHomeChanged;

        public bool IsNavigatingHome => homeToggle != null && homeToggle.value;

        public Transform Target { set => SetAircraft(value); }

        [Tooltip("On-screen indicator that points the player towards the current waypoint.")]
        [SerializeField]
        private PositionIndicator waypointIndicator;

        // PositionIndicator follows a Transform, while waypoints are plain positions.
        private Transform waypointMarker;

        private VisualElement panel;
        private Button openButton;
        private Button closeButton;
        private Toggle homeToggle;
        private Label currentLabel;
        private ScrollView waypointList;

        private readonly List<Button> waypointButtons = new List<Button>();

        private AircraftFacade aircraft;
        private StateFollowWaypoints followWaypoints;
        private HomeLeg homeLeg;
        private IReadOnlyList<Vector3> shownWaypoints;
        private int shownIndex = -1;

        private void Awake()
        {
            waypointMarker = new GameObject("CurrentWaypointMarker").transform;
            waypointIndicator.Target = waypointMarker;
            waypointIndicator.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (waypointMarker != null)
            {
                Destroy(waypointMarker.gameObject);
            }
        }

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;

            panel = root.Q<VisualElement>("panel");
            openButton = root.Q<Button>("btn-open");
            closeButton = root.Q<Button>("btn-close");
            homeToggle = root.Q<Toggle>("toggle-home");
            currentLabel = root.Q<Label>("label-current");
            waypointList = root.Q<ScrollView>("waypoint-list");

            openButton.clicked += OnClick_Open;
            closeButton.clicked += OnClick_Close;
            homeToggle.RegisterValueChangedCallback(OnNavigateHomeToggled);

            SetPanelOpen(false);
            waypointList.SetEnabled(!homeToggle.value);
            shownWaypoints = null;
        }

        private void OnDisable()
        {
            openButton.clicked -= OnClick_Open;
            closeButton.clicked -= OnClick_Close;
            homeToggle.UnregisterValueChangedCallback(OnNavigateHomeToggled);

            // On scene unload the indicator may already be destroyed.
            if (waypointIndicator != null)
            {
                waypointIndicator.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (followWaypoints != null)
            {
                // SetWaypoints replaces the array (e.g. AttackCommand), so a new reference means a new route.
                if (!ReferenceEquals(followWaypoints.Waypoints, shownWaypoints))
                {
                    RebuildList();
                }

                if (followWaypoints.CurrentWaypointIndex != shownIndex)
                {
                    HighlightCurrent(followWaypoints.CurrentWaypointIndex);
                }
            }

            UpdateWaypointIndicator();
        }

        private void UpdateWaypointIndicator()
        {
            bool show = IsNavigatingHome ? TryGetHomePoint(out Vector3 point) : TryGetCurrentWaypoint(out point);

            if (show)
            {
                waypointMarker.position = point;
            }

            if (waypointIndicator.gameObject.activeSelf != show)
            {
                waypointIndicator.gameObject.SetActive(show);
            }
        }

        private bool TryGetCurrentWaypoint(out Vector3 point)
        {
            bool hasCurrent = followWaypoints != null && shownIndex >= 0 && shownIndex < waypointButtons.Count;
            point = hasCurrent ? shownWaypoints[shownIndex] : Vector3.zero;
            return hasCurrent;
        }

        /// <summary>
        /// Guides the player through the home runway's approach: a point before the initial approach,
        /// then the initial approach, then, once the landing has started, the final approach.
        /// </summary>
        private bool TryGetHomePoint(out Vector3 point)
        {
            point = Vector3.zero;
            Runway runway = aircraft != null ? aircraft.Aircraft.HomeRunway : null;
            if (runway == null)
            {
                return false;
            }

            UpdateHomeLeg(runway);
            point = GetHomePoint(runway, homeLeg);
            return true;
        }

        /// <summary>
        /// The final approach leg follows the aircraft's own landing state, so the guidance falls back to the
        /// preparation point whenever the aircraft is flying without a landing in progress.
        /// </summary>
        private void UpdateHomeLeg(Runway runway)
        {
            IAircraft current = aircraft.Aircraft;
            AircraftState state = current.StateMachine.currentState;

            if (state == current.StateFinalApproach || state == current.StateTouchDown)
            {
                homeLeg = HomeLeg.FinalApproach;
                return;
            }

            if (state != current.StateInAir)
            {
                return;
            }

            Vector3 position = aircraft.Transform.position;
            switch (homeLeg)
            {
                case HomeLeg.ApproachPreparation:
                    if (Vector3.Distance(position, GetHomePoint(runway, HomeLeg.ApproachPreparation)) < HOME_POINT_REACH_DISTANCE)
                    {
                        homeLeg = HomeLeg.InitialApproach;
                    }
                    break;

                case HomeLeg.InitialApproach:
                    if (HasPassedInitialApproach(runway, position))
                    {
                        homeLeg = HomeLeg.ApproachPreparation;
                    }
                    break;

                case HomeLeg.FinalApproach:
                    // Flying again after the final approach: the landing was aborted.
                    homeLeg = HomeLeg.ApproachPreparation;
                    break;
            }
        }

        /// <summary>
        /// True once the aircraft is far enough past the initial approach that the landing can no longer start on this pass.
        /// </summary>
        private static bool HasPassedInitialApproach(Runway runway, Vector3 position)
        {
            Vector3 initialApproach = runway.InitialApproach.position;
            Vector3 approachDirection = (runway.FinalApproach.position - initialApproach).normalized;
            return Vector3.Dot(position - initialApproach, approachDirection) > LANDING_START_DISTANCE;
        }

        private static Vector3 GetHomePoint(Runway runway, HomeLeg leg)
        {
            Vector3 initialApproach = runway.InitialApproach.position;
            Vector3 finalApproach = runway.FinalApproach.position;

            switch (leg)
            {
                case HomeLeg.ApproachPreparation:
                    return initialApproach - (finalApproach - initialApproach).normalized * APPROACH_PREPARE_DISTANCE;
                case HomeLeg.InitialApproach:
                    return initialApproach;
                default:
                    return finalApproach;
            }
        }

        private void SetAircraft(Transform aircraftTransform)
        {
            aircraft = aircraftTransform != null ? aircraftTransform.GetComponentInParent<AircraftFacade>() : null;
            followWaypoints = aircraft != null ? aircraft.AIController.stateFollowWaypoints : null;
            homeLeg = HomeLeg.ApproachPreparation;
            RebuildList();
        }

        private void RebuildList()
        {
            waypointList.Clear();
            waypointButtons.Clear();
            shownWaypoints = followWaypoints?.Waypoints;
            shownIndex = -1;

            int count = shownWaypoints?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                Button button = new Button(() => SelectWaypoint(index)) { text = $"WP {i + 1}" };
                button.AddToClassList(WAYPOINT_CLASS);
                waypointList.Add(button);
                waypointButtons.Add(button);
            }

            HighlightCurrent(followWaypoints?.CurrentWaypointIndex ?? -1);
        }

        private void HighlightCurrent(int index)
        {
            if (shownIndex >= 0 && shownIndex < waypointButtons.Count)
            {
                waypointButtons[shownIndex].RemoveFromClassList(CURRENT_WAYPOINT_CLASS);
            }

            shownIndex = index;

            if (index >= 0 && index < waypointButtons.Count)
            {
                waypointButtons[index].AddToClassList(CURRENT_WAYPOINT_CLASS);
                waypointList.ScrollTo(waypointButtons[index]);
                currentLabel.text = $"Current: WP {index + 1}";
            }
            else
            {
                currentLabel.text = "Current: -";
            }
        }

        private void SelectWaypoint(int index)
        {
            if (followWaypoints == null || IsNavigatingHome)
            {
                return;
            }

            followWaypoints.CurrentWaypointIndex = index;
            HighlightCurrent(index);
        }

        private void OnNavigateHomeToggled(ChangeEvent<bool> evt)
        {
            waypointList.SetEnabled(!evt.newValue);
            homeLeg = HomeLeg.ApproachPreparation;
            NavigateHomeChanged?.Invoke(evt.newValue);
        }

        private void OnClick_Open()
        {
            SetPanelOpen(true);
        }

        private void OnClick_Close()
        {
            SetPanelOpen(false);
        }

        private void SetPanelOpen(bool open)
        {
            panel.EnableInClassList(HIDDEN_CLASS, !open);
            openButton.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
