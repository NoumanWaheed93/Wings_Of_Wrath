using System;
using System.Collections.Generic;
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

        public event Action<bool> NavigateHomeChanged;

        public bool IsNavigatingHome => homeToggle != null && homeToggle.value;

        public Transform Target { set => SetAircraft(value); }

        private VisualElement panel;
        private Button openButton;
        private Button closeButton;
        private Toggle homeToggle;
        private Label currentLabel;
        private ScrollView waypointList;

        private readonly List<Button> waypointButtons = new List<Button>();

        private StateFollowWaypoints followWaypoints;
        private IReadOnlyList<Vector3> shownWaypoints;
        private int shownIndex = -1;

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
        }

        private void Update()
        {
            if (followWaypoints == null)
            {
                return;
            }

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

        private void SetAircraft(Transform aircraftTransform)
        {
            AircraftFacade facade = aircraftTransform != null ? aircraftTransform.GetComponentInParent<AircraftFacade>() : null;
            followWaypoints = facade != null ? facade.AIController.stateFollowWaypoints : null;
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
