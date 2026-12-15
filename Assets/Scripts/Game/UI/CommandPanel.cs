using System.Collections.Generic;
using AircraftController;
using CommandSystem;
using FormationSystem;
using SelectableEntitySystem;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace Game
{
    /// <summary>
    /// UI Toolkit panel for giving commands to the aircraft of the currently selected formation.
    /// The player's own aircraft is left out. Every other wingman is commanded unless the player deselects it.
    /// Commands that need a target show a list of enemy targets, nearest first.
    /// The formation command changes the whole formation's shape and spacing, whichever wingmen are selected.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class CommandPanel : MonoBehaviour
    {
        [Tooltip("Range of the formation spacing slider, in metres.")]
        [SerializeField]
        private Vector2 spacingRange = new Vector2(5f, 60f);

        private const string HIDDEN_CLASS = "cmd-panel--hidden";
        private const string STEP_HIDDEN_CLASS = "cmd-step--hidden";
        private const string ITEM_CLASS = "cmd-item";
        private const string SELECTED_ITEM_CLASS = "cmd-item--selected";
        private const string COMMAND_CLASS = "cmd-command";
        private const string EMPTY_CLASS = "cmd-empty";

        private VisualElement panel;
        private Button openButton;
        private Button closeButton;
        private Button allButton;
        private Button cancelButton;
        private Label formationLabel;
        private Label targetLabel;
        private Label statusLabel;
        private ScrollView aircraftList;
        private VisualElement commandStep;
        private VisualElement commandList;
        private VisualElement targetStep;
        private ScrollView targetList;
        private VisualElement formationStep;
        private VisualElement shapeList;
        private Slider spacingSlider;
        private Label spacingLabel;
        private Button formationApplyButton;
        private Button formationCancelButton;
        private Button formationButton;

        private readonly List<Button> commandButtons = new List<Button>();
        private readonly Dictionary<FormationShape, Button> shapeButtons = new Dictionary<FormationShape, Button>();
        private FormationShape chosenShape;
        private readonly List<AircraftFacade> wingmen = new List<AircraftFacade>();
        private readonly Dictionary<AircraftFacade, Button> wingmanButtons = new Dictionary<AircraftFacade, Button>();
        // Wingmen are commanded by default, so the panel remembers who was left out rather than who was picked.
        private readonly HashSet<AircraftFacade> deselected = new HashSet<AircraftFacade>();

        private CommandManager commandManager;
        private CommandTargetManager commandTargetManager;
        private ICommandPallette commandPalette;
        private ControllableAircraftManager controllableAircraftManager;
        private SelectableEntityManager selectableEntityManager;
        private AircraftPlayerController playerController;

        private Formation<AircraftFormationMember> formation;
        private ICommandDefinition pendingDefinition;
        private bool isDirty = true;
        private IAircraft shownPlayerAircraft;
        private int shownMemberCount = -1;

        private bool IsOpen => panel != null && !panel.ClassListContains(HIDDEN_CLASS);

        [Inject]
        private void Init(CommandManager commandManager, CommandTargetManager commandTargetManager, ICommandPallette commandPalette,
            ControllableAircraftManager controllableAircraftManager, SelectableEntityManager selectableEntityManager,
            AircraftPlayerController playerController)
        {
            this.commandManager = commandManager;
            this.commandTargetManager = commandTargetManager;
            this.commandPalette = commandPalette;
            this.controllableAircraftManager = controllableAircraftManager;
            this.selectableEntityManager = selectableEntityManager;
            this.playerController = playerController;
        }

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;

            panel = root.Q<VisualElement>("panel");
            openButton = root.Q<Button>("btn-open");
            closeButton = root.Q<Button>("btn-close");
            allButton = root.Q<Button>("btn-all");
            cancelButton = root.Q<Button>("btn-cancel");
            formationLabel = root.Q<Label>("label-formation");
            targetLabel = root.Q<Label>("label-target");
            statusLabel = root.Q<Label>("label-status");
            aircraftList = root.Q<ScrollView>("aircraft-list");
            commandStep = root.Q<VisualElement>("command-step");
            commandList = root.Q<VisualElement>("command-list");
            targetStep = root.Q<VisualElement>("target-step");
            targetList = root.Q<ScrollView>("target-list");
            formationStep = root.Q<VisualElement>("formation-step");
            shapeList = root.Q<VisualElement>("shape-list");
            spacingSlider = root.Q<Slider>("slider-spacing");
            spacingLabel = root.Q<Label>("label-spacing");
            formationApplyButton = root.Q<Button>("btn-formation-apply");
            formationCancelButton = root.Q<Button>("btn-formation-cancel");

            openButton.clicked += OnClick_Open;
            closeButton.clicked += OnClick_Close;
            allButton.clicked += OnClick_All;
            cancelButton.clicked += OnClick_Cancel;
            formationApplyButton.clicked += OnClick_ApplyFormation;
            formationCancelButton.clicked += OnClick_Cancel;
            spacingSlider.lowValue = spacingRange.x;
            spacingSlider.highValue = spacingRange.y;
            spacingSlider.RegisterValueChangedCallback(OnSpacingChanged);

            // The UIDocument rebuilds its tree when re-enabled, so every generated element has to be made again.
            wingmanButtons.Clear();
            CreateCommandButtons();
            CreateShapeButtons();
            ShowCommandStep();
            statusLabel.text = string.Empty;
            SetPanelOpen(false);
            isDirty = true;
        }

        private void OnDisable()
        {
            openButton.clicked -= OnClick_Open;
            closeButton.clicked -= OnClick_Close;
            allButton.clicked -= OnClick_All;
            cancelButton.clicked -= OnClick_Cancel;
            formationApplyButton.clicked -= OnClick_ApplyFormation;
            formationCancelButton.clicked -= OnClick_Cancel;
            spacingSlider.UnregisterValueChangedCallback(OnSpacingChanged);
        }

        private void Start()
        {
            selectableEntityManager.OnEntitySelected += OnEntitySelected;
            commandManager.OnCommandableAdded += OnCommandablesChanged;
            commandManager.OnCommandableRemoved += OnCommandablesChanged;
            commandTargetManager.OnTargetRemoved += OnTargetRemoved;

            OnEntitySelected(selectableEntityManager.SelectedEntity);
        }

        private void OnDestroy()
        {
            if (selectableEntityManager == null)
            {
                return;
            }

            selectableEntityManager.OnEntitySelected -= OnEntitySelected;
            commandManager.OnCommandableAdded -= OnCommandablesChanged;
            commandManager.OnCommandableRemoved -= OnCommandablesChanged;
            commandTargetManager.OnTargetRemoved -= OnTargetRemoved;
        }

        private void Update()
        {
            // Control passes to a new aircraft when the leader dies, and positions shift when any member dies.
            if (playerController.Aircraft != shownPlayerAircraft || (formation?.MemberCount ?? -1) != shownMemberCount)
            {
                isDirty = true;
            }

            if (isDirty && IsOpen)
            {
                RebuildAircraftList();
            }
        }

        private void OnEntitySelected(SelectableEntity entity)
        {
            formation = controllableAircraftManager.GetFormation(entity);
            formationLabel.text = entity != null && formation != null ? $"Formation: {entity.Name}" : "No formation selected";
            deselected.Clear();
            statusLabel.text = string.Empty;
            ShowCommandStep();
            isDirty = true;
        }

        private void OnCommandablesChanged(ICommandable commandable)
        {
            isDirty = true;
        }

        private void OnTargetRemoved(ICommandTarget target)
        {
            if (pendingDefinition != null)
            {
                RebuildTargetList();
            }
        }

        private void RebuildAircraftList()
        {
            isDirty = false;
            shownPlayerAircraft = playerController.Aircraft;
            shownMemberCount = formation?.MemberCount ?? -1;

            wingmen.Clear();
            if (formation != null)
            {
                foreach (ICommandable commandable in commandManager.Commandables)
                {
                    if (commandable is AircraftFacade aircraft && aircraft.FormationMember.Formation == formation
                        && aircraft.Aircraft != shownPlayerAircraft)
                    {
                        wingmen.Add(aircraft);
                    }
                }
            }
            wingmen.Sort((a, b) => a.FormationMember.PositionIndex.CompareTo(b.FormationMember.PositionIndex));
            deselected.RemoveWhere(aircraft => !wingmen.Contains(aircraft));

            aircraftList.Clear();
            wingmanButtons.Clear();
            foreach (AircraftFacade aircraft in wingmen)
            {
                AircraftFacade captured = aircraft;
                Button button = new Button(() => ToggleWingman(captured))
                {
                    text = $"Wing {aircraft.FormationMember.PositionIndex + 1}"
                };
                button.AddToClassList(ITEM_CLASS);
                aircraftList.Add(button);
                wingmanButtons.Add(aircraft, button);
            }

            if (wingmen.Count == 0)
            {
                aircraftList.Add(CreateEmptyLabel(formation == null ? "Select a formation first" : "No wingmen to command"));
            }

            RefreshSelection();
        }

        private void ToggleWingman(AircraftFacade aircraft)
        {
            if (!deselected.Remove(aircraft))
            {
                deselected.Add(aircraft);
            }
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            foreach (KeyValuePair<AircraftFacade, Button> pair in wingmanButtons)
            {
                pair.Value.EnableInClassList(SELECTED_ITEM_CLASS, !deselected.Contains(pair.Key));
            }

            int selectedCount = CountSelected();
            allButton.text = selectedCount < wingmen.Count ? "All" : "None";
            allButton.SetEnabled(wingmen.Count > 0);

            foreach (Button button in commandButtons)
            {
                button.SetEnabled(selectedCount > 0);
            }

            // Reshapes the whole formation, so it only needs wingmen to exist, not to be selected.
            formationButton.SetEnabled(wingmen.Count > 0 && formation is ShapedFormation<AircraftFormationMember>);

            // Every chosen wingman may have died while a target was being picked.
            if (pendingDefinition != null && selectedCount == 0)
            {
                ShowCommandStep();
            }
        }

        private int CountSelected()
        {
            return wingmen.Count - deselected.Count;
        }

        private void CreateCommandButtons()
        {
            commandList.Clear();
            commandButtons.Clear();

            foreach (ICommandDefinition definition in commandPalette.Definitions)
            {
                ICommandDefinition captured = definition;
                Button button = new Button(() => ChooseCommand(captured)) { text = definition.Name };
                button.AddToClassList(COMMAND_CLASS);
                commandList.Add(button);
                commandButtons.Add(button);
            }

            formationButton = new Button(OpenFormationStep) { text = "Formation" };
            formationButton.AddToClassList(COMMAND_CLASS);
            commandList.Add(formationButton);
        }

        private void CreateShapeButtons()
        {
            shapeList.Clear();
            shapeButtons.Clear();

            foreach (FormationShape shape in System.Enum.GetValues(typeof(FormationShape)))
            {
                FormationShape captured = shape;
                Button button = new Button(() => ChooseShape(captured)) { text = ShapedFormation<AircraftFormationMember>.GetDisplayName(shape) };
                button.AddToClassList(COMMAND_CLASS);
                shapeList.Add(button);
                shapeButtons.Add(shape, button);
            }
        }

        private void OpenFormationStep()
        {
            if (!(formation is ShapedFormation<AircraftFormationMember> shaped))
            {
                return;
            }

            pendingDefinition = null;
            commandStep.AddToClassList(STEP_HIDDEN_CLASS);
            targetStep.AddToClassList(STEP_HIDDEN_CLASS);
            formationStep.RemoveFromClassList(STEP_HIDDEN_CLASS);

            ChooseShape(shaped.Shape);
            spacingSlider.value = shaped.spacing;
            UpdateSpacingLabel(spacingSlider.value);
        }

        private void ChooseShape(FormationShape shape)
        {
            chosenShape = shape;
            foreach (KeyValuePair<FormationShape, Button> pair in shapeButtons)
            {
                pair.Value.EnableInClassList(SELECTED_ITEM_CLASS, pair.Key == shape);
            }
        }

        private void OnSpacingChanged(ChangeEvent<float> evt)
        {
            // Whole metres keep the value readable and the slider from producing long decimals.
            float rounded = Mathf.Round(evt.newValue);
            if (!Mathf.Approximately(rounded, evt.newValue))
            {
                spacingSlider.SetValueWithoutNotify(rounded);
            }
            UpdateSpacingLabel(rounded);
        }

        private void UpdateSpacingLabel(float spacing)
        {
            spacingLabel.text = $"{spacing:0} m";
        }

        private void OnClick_ApplyFormation()
        {
            if (formation is ShapedFormation<AircraftFormationMember> shaped)
            {
                shaped.SetShape(chosenShape);
                shaped.spacing = Mathf.Round(spacingSlider.value);
                statusLabel.text = $"Formation: {ShapedFormation<AircraftFormationMember>.GetDisplayName(chosenShape)}, {shaped.spacing:0} m";
            }
            ShowCommandStep();
        }

        private void ChooseCommand(ICommandDefinition definition)
        {
            if (!definition.RequiresTarget)
            {
                Dispatch(definition, null);
                return;
            }

            pendingDefinition = definition;
            targetLabel.text = $"{definition.Name}: pick a target";
            commandStep.AddToClassList(STEP_HIDDEN_CLASS);
            targetStep.RemoveFromClassList(STEP_HIDDEN_CLASS);
            RebuildTargetList();
        }

        private void RebuildTargetList()
        {
            targetList.Clear();

            Vector3 origin = shownPlayerAircraft != null ? shownPlayerAircraft.Transform.position : Vector3.zero;
            List<(ICommandTarget target, float distance)> targets = new List<(ICommandTarget, float)>();
            foreach (ICommandTarget target in commandTargetManager.Targets)
            {
                float distance = target is AircraftFacade aircraft ? Vector3.Distance(origin, aircraft.Transform.position) : float.MaxValue;
                targets.Add((target, distance));
            }
            targets.Sort((a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < targets.Count; i++)
            {
                ICommandTarget target = targets[i].target;
                float distance = targets[i].distance;
                string range = distance < float.MaxValue ? $"  {distance / 1000f:0.0} km" : string.Empty;
                Button button = new Button(() => Dispatch(pendingDefinition, target)) { text = $"Bandit {i + 1}{range}" };
                button.AddToClassList(ITEM_CLASS);
                targetList.Add(button);
            }

            if (targets.Count == 0)
            {
                targetList.Add(CreateEmptyLabel("No targets"));
            }
        }

        private void Dispatch(ICommandDefinition definition, ICommandTarget target)
        {
            ICommand command = definition.CreateCommand(target);
            int count = 0;
            foreach (AircraftFacade aircraft in wingmen)
            {
                if (!deselected.Contains(aircraft))
                {
                    aircraft.GiveCommand(command);
                    count++;
                }
            }

            statusLabel.text = $"{definition.Name}: {count} aircraft";
            ShowCommandStep();
        }

        private void ShowCommandStep()
        {
            pendingDefinition = null;
            commandStep.RemoveFromClassList(STEP_HIDDEN_CLASS);
            targetStep.AddToClassList(STEP_HIDDEN_CLASS);
            formationStep.AddToClassList(STEP_HIDDEN_CLASS);
            targetList.Clear();
        }

        private static Label CreateEmptyLabel(string text)
        {
            Label label = new Label(text);
            label.AddToClassList(EMPTY_CLASS);
            return label;
        }

        private void OnClick_All()
        {
            if (CountSelected() < wingmen.Count)
            {
                deselected.Clear();
            }
            else
            {
                deselected.UnionWith(wingmen);
            }
            RefreshSelection();
        }

        private void OnClick_Cancel()
        {
            ShowCommandStep();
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
            if (!open)
            {
                ShowCommandStep();
            }
        }
    }
}
