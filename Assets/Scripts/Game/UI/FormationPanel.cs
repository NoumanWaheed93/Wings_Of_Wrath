using System.Collections.Generic;
using AircraftController;
using FormationSystem;
using SelectableEntitySystem;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace Game
{
    /// <summary>
    /// UI Toolkit panel listing the player's formations, with a top-down map of their aircraft.
    /// Clicking a formation gives the player control of it; its aircraft are highlighted on the map.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class FormationPanel : MonoBehaviour
    {
        private const string HIDDEN_CLASS = "form-panel--hidden";
        private const string FORMATION_CLASS = "form-formation";
        private const string SELECTED_FORMATION_CLASS = "form-formation--selected";
        private const string ICON_CLASS = "form-map-icon";
        private const string SELECTED_ICON_CLASS = "form-map-icon--selected";

        private class Entry
        {
            public SelectableEntity entity;
            public Formation<AircraftFormationMember> formation;
            public Button button;
            public int shownMemberCount = -1;
            public readonly List<VisualElement> icons = new List<VisualElement>();
        }

        [Tooltip("Icon drawn on the map for each aircraft. It should point up (north).")]
        [SerializeField]
        private Sprite aircraftIcon;

        [Tooltip("The map never zooms in closer than this many metres across its shorter side.")]
        [SerializeField]
        private float minMapExtent = 600f;

        [Tooltip("Empty margin around the aircraft, as a fraction of the area they cover.")]
        [SerializeField]
        private float mapPadding = 0.15f;

        [Tooltip("How quickly the map pans and zooms to keep every aircraft in view.")]
        [SerializeField]
        private float mapFitSpeed = 2f;

        private VisualElement panel;
        private Button openButton;
        private Button closeButton;
        private VisualElement map;
        private ScrollView formationList;

        private readonly List<Entry> entries = new List<Entry>();

        private ControllableAircraftManager controllableAircraftManager;
        private SelectableEntityManager selectableEntityManager;

        private bool hasMapView;
        private Vector2 mapCenter;
        private float pixelsPerMetre;

        [Inject]
        private void Init(ControllableAircraftManager controllableAircraftManager, SelectableEntityManager selectableEntityManager)
        {
            this.controllableAircraftManager = controllableAircraftManager;
            this.selectableEntityManager = selectableEntityManager;
        }

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;

            panel = root.Q<VisualElement>("panel");
            openButton = root.Q<Button>("btn-open");
            closeButton = root.Q<Button>("btn-close");
            map = root.Q<VisualElement>("map");
            formationList = root.Q<ScrollView>("formation-list");

            openButton.clicked += OnClick_Open;
            closeButton.clicked += OnClick_Close;

            SetPanelOpen(false);
            hasMapView = false;

            // The UIDocument rebuilds its tree when re-enabled, so the old buttons and icons are gone.
            foreach (Entry entry in entries)
            {
                CreateEntryVisuals(entry);
            }
        }

        private void OnDisable()
        {
            openButton.clicked -= OnClick_Open;
            closeButton.clicked -= OnClick_Close;
        }

        private void Start()
        {
            selectableEntityManager.OnSelectableEntityAdded += OnSelectableEntityAdded;
            selectableEntityManager.OnSelectableEntityRemoved += OnSelectableEntityRemoved;
            selectableEntityManager.OnEntitySelected += OnEntitySelected;

            foreach (SelectableEntity entity in selectableEntityManager.SelectableEntities)
            {
                OnSelectableEntityAdded(entity);
            }
        }

        private void OnDestroy()
        {
            if (selectableEntityManager == null)
            {
                return;
            }

            selectableEntityManager.OnSelectableEntityAdded -= OnSelectableEntityAdded;
            selectableEntityManager.OnSelectableEntityRemoved -= OnSelectableEntityRemoved;
            selectableEntityManager.OnEntitySelected -= OnEntitySelected;
        }

        private void Update()
        {
            if (panel.ClassListContains(HIDDEN_CLASS))
            {
                return;
            }

            foreach (Entry entry in entries)
            {
                UpdateEntryButton(entry);
            }

            UpdateMap();
        }

        private void OnSelectableEntityAdded(SelectableEntity entity)
        {
            Formation<AircraftFormationMember> formation = controllableAircraftManager.GetFormation(entity);
            if (formation == null)
            {
                return;
            }

            Entry entry = new Entry { entity = entity, formation = formation };
            entries.Add(entry);
            CreateEntryVisuals(entry);
        }

        private void OnSelectableEntityRemoved(SelectableEntity entity)
        {
            Entry entry = entries.Find(e => e.entity == entity);
            if (entry == null)
            {
                return;
            }

            entry.button.RemoveFromHierarchy();
            foreach (VisualElement icon in entry.icons)
            {
                icon.RemoveFromHierarchy();
            }
            entries.Remove(entry);
        }

        private void OnEntitySelected(SelectableEntity entity)
        {
            foreach (Entry entry in entries)
            {
                RefreshSelection(entry);
            }
        }

        private void CreateEntryVisuals(Entry entry)
        {
            entry.button = new Button(() => selectableEntityManager.SelectEntity(entry.entity));
            entry.button.AddToClassList(FORMATION_CLASS);
            formationList.Add(entry.button);

            entry.icons.Clear();
            entry.shownMemberCount = -1;
            UpdateEntryButton(entry);
            RefreshSelection(entry);
        }

        private void UpdateEntryButton(Entry entry)
        {
            int memberCount = entry.formation.MemberCount;
            if (memberCount == entry.shownMemberCount)
            {
                return;
            }

            entry.shownMemberCount = memberCount;
            entry.button.text = memberCount > 0 ? $"{entry.entity.Name} ({memberCount})" : $"{entry.entity.Name} (lost)";
            // A destroyed formation has no leader to take control of.
            entry.button.SetEnabled(memberCount > 0);
        }

        private void RefreshSelection(Entry entry)
        {
            bool selected = entry.entity == selectableEntityManager.SelectedEntity;
            entry.button.EnableInClassList(SELECTED_FORMATION_CLASS, selected);

            foreach (VisualElement icon in entry.icons)
            {
                icon.EnableInClassList(SELECTED_ICON_CLASS, selected);
                // Drawn last, so other formations' icons never cover the selected ones.
                if (selected)
                {
                    icon.BringToFront();
                }
            }
        }

        private void UpdateMap()
        {
            float width = map.resolvedStyle.width;
            float height = map.resolvedStyle.height;
            if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
            {
                return;
            }

            if (TryGetAircraftBounds(out Vector2 min, out Vector2 max))
            {
                FitMapView(min, max, width, height);
            }

            foreach (Entry entry in entries)
            {
                SyncIconCount(entry);

                int i = 0;
                foreach (AircraftFormationMember member in entry.formation.Members)
                {
                    PlaceIcon(entry.icons[i++], member.aircraft.Transform, width, height);
                }
            }
        }

        private bool TryGetAircraftBounds(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            bool any = false;

            foreach (Entry entry in entries)
            {
                foreach (AircraftFormationMember member in entry.formation.Members)
                {
                    Vector3 position = member.aircraft.Transform.position;
                    Vector2 point = new Vector2(position.x, position.z);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                    any = true;
                }
            }

            return any;
        }

        // Pans and zooms towards the view that fits every aircraft, so the map stays steady while they move.
        private void FitMapView(Vector2 min, Vector2 max, float width, float height)
        {
            Vector2 size = (max - min) * (1f + 2f * mapPadding);
            float fitScale = Mathf.Min(width / Mathf.Max(size.x, 0.01f), height / Mathf.Max(size.y, 0.01f));
            float targetScale = Mathf.Min(fitScale, Mathf.Min(width, height) / minMapExtent);
            Vector2 targetCenter = (min + max) * 0.5f;

            if (!hasMapView)
            {
                hasMapView = true;
                mapCenter = targetCenter;
                pixelsPerMetre = targetScale;
                return;
            }

            float t = 1f - Mathf.Exp(-mapFitSpeed * Time.unscaledDeltaTime);
            mapCenter = Vector2.Lerp(mapCenter, targetCenter, t);
            pixelsPerMetre = Mathf.Lerp(pixelsPerMetre, targetScale, t);
        }

        private void SyncIconCount(Entry entry)
        {
            int memberCount = entry.formation.MemberCount;
            if (entry.icons.Count == memberCount)
            {
                return;
            }

            while (entry.icons.Count < memberCount)
            {
                VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList(ICON_CLASS);
                icon.style.backgroundImage = new StyleBackground(aircraftIcon);
                map.Add(icon);
                entry.icons.Add(icon);
            }

            while (entry.icons.Count > memberCount)
            {
                int last = entry.icons.Count - 1;
                entry.icons[last].RemoveFromHierarchy();
                entry.icons.RemoveAt(last);
            }

            RefreshSelection(entry);
        }

        // North (+Z) is up on the map, and each icon turns with its aircraft's heading.
        private void PlaceIcon(VisualElement icon, Transform aircraft, float width, float height)
        {
            Vector3 position = aircraft.position;
            icon.style.left = width * 0.5f + (position.x - mapCenter.x) * pixelsPerMetre;
            icon.style.top = height * 0.5f - (position.z - mapCenter.y) * pixelsPerMetre;
            icon.style.rotate = new Rotate(Angle.Degrees(aircraft.eulerAngles.y));
        }

        private void OnClick_Open()
        {
            // The map is not updated while closed, so it snaps to the current view instead of sliding there.
            hasMapView = false;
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
