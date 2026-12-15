using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FormationSystem;
using Zenject;
using AircraftController.AircraftAI;
using AircraftController;
using Common;
using CommandSystem;
using SelectableEntitySystem;

namespace Game
{
    public class FormationCreator : MonoBehaviour
    {
        public enum Formation
        {
            Trail,
            Echelon,
            ArrowHead,
            BattleSpread
        }

        [SerializeField]
        private Team team;
        [SerializeField]
        private Formation formationType;


        [SerializeField]
        private int count;
        [SerializeField]
        private float spacing;
        [SerializeField]
        private float altitudeSpacing;
        [SerializeField]
        private Transform[] wayPoints;

        [SerializeField]
        private bool isInAir;
        [SerializeField]
        private float startAltitude;
        [SerializeField]
        private float startSpeed;
        [SerializeField]
        private Runway runway;

        [Space]
        [SerializeField]
        private bool spawnOnStart = true;
        [Tooltip("Blue team only: the player takes control of this formation as soon as it has spawned.")]
        [SerializeField]
        private bool selectOnStart;


        public event System.Action<int> WaypointReached;
        public event System.Action Destroyed;

        public bool IsDestroyed { get; private set; }
        public int WaypointCount => wayPoints == null ? 0 : wayPoints.Length;
        public Transform GetWaypoint(int index) => wayPoints[index];
        public bool UsesWaypoint(Transform waypoint) => wayPoints != null && System.Array.IndexOf(wayPoints, waypoint) >= 0;

        private bool isSpawning;
        private int aliveAircraftCount;
        private bool hasSpawnedOnce = false; // One formation can only spawn once, so this prevents multiple spawns if the creator is re-enabled.


        private Formation<AircraftFormationMember> currentFormation;
        private AircraftFacade.Pool aircraftPool;
        private ControllableAircraftManager controllableAircraftManager;
        private FormationCommandSystem formationCommandSystem;
        private CommandManager commandManager;
        private CommandTargetManager commandTargetManager;
        private SelectableEntityManager selectableEntityManager;

        [Inject]
        private void Init(TeamAircraftFactoryProvider factoryProvider, ControllableAircraftManager controllableAircraftManager, FormationCommandSystem formationCommandSystem,
            CommandManager commandManager, CommandTargetManager commandTargetManager, SelectableEntityManager selectableEntityManager)
        {
            this.selectableEntityManager = selectableEntityManager;
            this.aircraftPool = factoryProvider.GetPool(team);
            this.controllableAircraftManager = controllableAircraftManager;
            this.formationCommandSystem = formationCommandSystem;
            this.commandManager = commandManager;
            this.commandTargetManager = commandTargetManager;
        }

        private void RegisterAircraftForCommandSystem(AircraftFacade aircraft)
        {
            if (aircraft.Team == Team.Blue)
            {
                commandManager.AddCommandable(aircraft);
            }
            else
            {
                commandTargetManager.AddTarget(aircraft);
            }
        }

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnFormation();
            }
        }

        public void SpawnFormation()
        {
            StartCoroutine(CrtnSpawnFormation());
        }

        private IEnumerator CrtnSpawnFormation()
        {
            if(hasSpawnedOnce)
            {
                Debug.LogWarning("FormationCreator: Formation has already been spawned once. Cannot spawn again.");
                yield break;
            }

            isSpawning = true;
            hasSpawnedOnce = true;
            currentFormation = CreateFormation();
            if (isInAir)
            {
                for (int i = 0; i < count; i++)
                {
                    AircraftFacade newAircraft = aircraftPool.Spawn(GetInAirSpawnPosition(currentFormation, i), transform.rotation, isInAir, startSpeed);
                    newAircraft.transform.SetParent(transform);
                    yield return null;
                    currentFormation.AddMember(newAircraft.FormationMember.Self);
                    newAircraft.FormationMember.Formation = currentFormation;
                    if(newAircraft.Team == Team.Blue)
                    {
                        controllableAircraftManager.AddControllableAircraft(newAircraft.Aircraft, newAircraft.CombatController, null, null, null);
                    }
                    RegisterAircraftForCommandSystem(newAircraft);
                    formationCommandSystem.Register(newAircraft.AIController);
                    newAircraft.AIController.SetWaypoints(GetWaypointPositions());
                    TrackAircraft(newAircraft);
                    if (i == 0)
                    {
                        RegisterControllableFormation();
                    }
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    while (runway.IsInUse)
                    {
                        yield return null;
                    }

                    AircraftFacade newAircraft = aircraftPool.Spawn(runway.TouchDownPoint.position, runway.TouchDownPoint.rotation, isInAir, startSpeed);
                    newAircraft.Aircraft.HomeRunway = runway;
                    newAircraft.Aircraft.RunwayInUse = runway;
                    runway.IsInUse = true;
                    newAircraft.transform.SetParent(transform);

                    yield return null;
                    currentFormation.AddMember(newAircraft.FormationMember.Self);
                    newAircraft.FormationMember.Formation = currentFormation;
                    if(newAircraft.Team == Team.Blue)
                    {
                        controllableAircraftManager.AddControllableAircraft(newAircraft.Aircraft, newAircraft.CombatController, null, null, null);
                    }
                    RegisterAircraftForCommandSystem(newAircraft);
                    formationCommandSystem.Register(newAircraft.AIController);
                    newAircraft.AIController.SetWaypoints(GetWaypointPositions());
                    TrackAircraft(newAircraft);
                    if (i == 0)
                    {
                        RegisterControllableFormation();
                    }
                }
            }

            isSpawning = false;
            TryRaiseDestroyed();
            yield return null;
        }

        // Done once the leader exists, so the formation can be selected while the rest are still taking off.
        // Only blue aircraft are registered as controllable, so a red formation has no leader the player could take over.
        private void RegisterControllableFormation()
        {
            if (team != Team.Blue)
                return;

            SelectableEntity entity = controllableAircraftManager.AddControllableFormation(currentFormation, name);
            if (selectOnStart)
            {
                selectableEntityManager.SelectEntity(entity);
            }
        }

        private Formation<AircraftFormationMember> CreateFormation()
        {
            Formation<AircraftFormationMember> formation;
            switch (formationType)
            {
                case Formation.Trail:
                    formation = new Trail<AircraftFormationMember>();
                    break;
                case Formation.Echelon:
                    formation = new Echelon<AircraftFormationMember>();
                    break;
                case Formation.ArrowHead:
                    formation = new ArrowHead<AircraftFormationMember>();
                    break;
                case Formation.BattleSpread:
                    formation = new BattleSpread<AircraftFormationMember>();
                    break;
                default:
                    throw new System.ArgumentException("Invalid formation type");
            }

            formation.spacing = spacing;
            formation.altitudeSpacing = altitudeSpacing;
            return formation;
        }

        // Formation offsets are in the leader's local space, so they turn with the creator.
        private Vector3 GetInAirSpawnPosition(Formation<AircraftFormationMember> formation, int memberIndex)
        {
            return transform.position + transform.rotation * formation.GetMemberPositionSpaced(memberIndex);
        }

        private void TrackAircraft(AircraftFacade aircraft)
        {
            aliveAircraftCount++;
            aircraft.Died += OnAircraftDied;
            aircraft.AIController.stateFollowWaypoints.WaypointReached += OnAircraftReachedWaypoint;
        }

        // Only aircraft following waypoints (the leader, or one that broke away) update that state,
        // so wingmen holding formation do not raise this.
        private void OnAircraftReachedWaypoint(int waypointIndex)
        {
            WaypointReached?.Invoke(waypointIndex);
        }

        private void OnAircraftDied(AircraftFacade aircraft)
        {
            // The aircraft goes back to a shared pool, so drop the subscriptions before another formation reuses it.
            aircraft.Died -= OnAircraftDied;
            aircraft.AIController.stateFollowWaypoints.WaypointReached -= OnAircraftReachedWaypoint;
            aliveAircraftCount--;
            TryRaiseDestroyed();
        }

        private void TryRaiseDestroyed()
        {
            if (isSpawning || aliveAircraftCount > 0 || IsDestroyed)
                return;

            IsDestroyed = true;
            Destroyed?.Invoke();
        }

        private Vector3[] GetWaypointPositions()
        {
            Vector3[] wps = new Vector3[wayPoints.Length];
            for (int i = 0; i < wayPoints.Length; i++)
            {
                wps[i] = wayPoints[i].position;
            }
            return wps;
        }

#if UNITY_EDITOR
        private static readonly Color PathColor = new Color(1f, 0.85f, 0.2f, 0.35f);
        private static readonly Color SelectedPathColor = new Color(1f, 0.85f, 0.2f, 1f);
        private const float SelectedPathWidth = 4f;

        private static readonly Color BlueTeamIconColor = new Color(0.3f, 0.6f, 1f);
        private static readonly Color RedTeamIconColor = new Color(1f, 0.3f, 0.25f);
        // On-screen size, independent of the texture's resolution and of camera distance.
        private const float IconPixelSize = 40f;
        // HandleUtility.GetHandleSize is the world size of about 80 on-screen pixels.
        private const float HandleSizePixels = 80f;

        // Distance from a member marker's centre to its tip, on screen.
        private const float MemberMarkerPixelSize = 14f;

        private static Texture2D icon;

        // The icon is drawn tinted by OnDrawGizmos, so Unity's own untinted copy of the script icon is hidden in the Scene view.
        [UnityEditor.InitializeOnLoadMethod]
        private static void HideBuiltInSceneIcon()
        {
            UnityEditor.GizmoUtility.SetIconEnabled(typeof(FormationCreator), false);
        }

        private void OnDrawGizmos()
        {
            DrawWaypointPath(PathColor, 1f);
            DrawSpawnPreview();
            DrawTeamIcon();
        }

        // Runway spawns take off one at a time and form up later, so only in-air spawns have positions to preview.
        private void DrawSpawnPreview()
        {
            Camera camera = Camera.current;
            if (!isInAir || camera == null)
                return;

            // Triangles lie flat to the camera and point along the formation's heading as seen on screen.
            Vector3 viewDirection = camera.transform.forward;
            Vector3 heading = Vector3.ProjectOnPlane(transform.forward, viewDirection);
            if (heading.sqrMagnitude < 0.0001f)
                heading = camera.transform.up;
            heading.Normalize();
            Vector3 side = Vector3.Cross(viewDirection, heading);

            Formation<AircraftFormationMember> formation = CreateFormation();
            UnityEditor.Handles.color = team == Team.Blue ? BlueTeamIconColor : RedTeamIconColor;
            for (int i = 0; i < count; i++)
            {
                Vector3 position = GetInAirSpawnPosition(formation, i);
                float size = UnityEditor.HandleUtility.GetHandleSize(position) * MemberMarkerPixelSize / HandleSizePixels;
                Vector3 tip = position + heading * size;
                Vector3 back = position - heading * size * 0.6f;
                UnityEditor.Handles.DrawAAConvexPolygon(tip, back + side * size * 0.7f, back - side * size * 0.7f);
            }
        }

        // Uses the icon assigned to this script, so every FormationCreator, new ones included, shows it.
        private void DrawTeamIcon()
        {
            if(isInAir == true)
                return;
            if (icon == null)
                icon = UnityEditor.EditorGUIUtility.GetIconForObject(UnityEditor.MonoScript.FromMonoBehaviour(this));
            if (icon == null)
                return;

            Vector3 center = transform.position;

            // Invisible, but makes the icon clickable to select the formation.
            Gizmos.color = Color.clear;
            Gizmos.DrawSphere(center, UnityEditor.HandleUtility.GetHandleSize(center) * IconPixelSize * 0.5f / HandleSizePixels);

            Camera camera = Camera.current;
            if (Event.current == null || Event.current.type != EventType.Repaint || camera == null)
                return;
            if (camera.WorldToViewportPoint(center).z <= 0f)
                return;

            Vector2 guiPoint = UnityEditor.HandleUtility.WorldToGUIPoint(center);
            Rect rect = new Rect(guiPoint.x - IconPixelSize * 0.5f, guiPoint.y - IconPixelSize * 0.5f, IconPixelSize, IconPixelSize);

            UnityEditor.Handles.BeginGUI();
            Color previousColor = GUI.color;
            GUI.color = team == Team.Blue ? BlueTeamIconColor : RedTeamIconColor;
            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
            GUI.color = previousColor;
            UnityEditor.Handles.EndGUI();
        }

        private void OnDrawGizmosSelected()
        {
            DrawWaypointPath(SelectedPathColor, SelectedPathWidth);
        }

        // Draws the looped route the formation flies: the AI wraps from the last waypoint back to the first.
        private void DrawWaypointPath(Color color, float width)
        {
            if (wayPoints == null)
                return;

            List<Vector3> points = new List<Vector3>(wayPoints.Length + 1);
            foreach (Transform waypoint in wayPoints)
            {
                if (waypoint != null)
                    points.Add(waypoint.position);
            }
            if (points.Count == 0)
                return;
            if (points.Count > 2)
                points.Add(points[0]);

            UnityEditor.Handles.color = color;
            UnityEditor.Handles.DrawAAPolyLine(width, points.ToArray());

            GUIStyle labelStyle = new GUIStyle(UnityEditor.EditorStyles.boldLabel);
            labelStyle.normal.textColor = color;
            labelStyle.alignment = TextAnchor.LowerCenter;
            // Numbered by slot in the Way Points list, so empty slots keep the numbers matching the Inspector.
            // The "#" is needed: drawn from a gizmo, single-character labels ("2", "3") all render as
            // the first one drawn (seen in Unity 6000.5). Two or more characters render correctly.
            for (int i = 0; i < wayPoints.Length; i++)
            {
                if (wayPoints[i] == null)
                    continue;

                // Lifted by a constant on-screen distance, so the label clears the clickable waypoint dot.
                Vector3 position = wayPoints[i].position;
                Vector3 labelPosition = position + Vector3.up * UnityEditor.HandleUtility.GetHandleSize(position) * 0.12f;
                UnityEditor.Handles.Label(labelPosition, "#" + i, labelStyle);
            }
        }
#endif
    }
}
