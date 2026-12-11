using AircraftController;
using Common;
using Locomotion;
using NomiUIExtensions;
using ScreenInputControls;
using UnityEngine;
using UnityEngine.UI;
using WeaponSystem;
using Zenject;

namespace Game
{
    public class UIControls : MonoBehaviour, ITargetTransformReceiver
    {
        [Space]
        [Header("UI Components")]
        [Inject]
        private ThumbDriftInput thumbDriftInput;
        [SerializeField]
        private SpeedView speedView;
        [SerializeField]
        private SurroundingContextMenu aircraftControlsMenu;
        [SerializeField]
        private FireHoldableButton fireHoldableButton;
        [SerializeField]
        private Button btnMissile;
        [SerializeField]
        private PilotStaminaView pilotStaminaView;

        [Inject]
        private IPlayerWeaponInput weaponInput;

        private PilotStamina playerPilot;


        private GuidedProjectileLauncherMonobehaviour guidedProjectileLauncher;

        private ProjectileGunMonobehaviour gun;

        public Transform Target { set => SetPlayer(value); }

        private void OnEnable()
        {
            thumbDriftInput.OnHoldStart += OnThumbDriftHoldStart;
            fireHoldableButton.onHold.AddListener(OnHold_FireGunButton);
            thumbDriftInput.OnHoldEnd += OnThumbDriftHoldEnd;
            btnMissile.onClick.AddListener(OnClick_FireMissileButton);
        }

        private void OnDisable()
        {
            thumbDriftInput.OnHoldStart -= OnThumbDriftHoldStart;
            fireHoldableButton.onHold.RemoveListener(OnHold_FireGunButton);
            thumbDriftInput.OnHoldEnd -= OnThumbDriftHoldEnd;
            btnMissile.onClick.RemoveListener(OnClick_FireMissileButton);
        }

        private void Update()
        {
            if (gun != null && weaponInput.IsFireCannonHeld)
            {
                OnHold_FireGunButton();
            }
            if (guidedProjectileLauncher != null && weaponInput.WasFireMissilePressed)
            {
                OnClick_FireMissileButton();
            }
        }

        private void SetPlayer(Transform playerTransform)
        {
            thumbDriftInput.Target = playerTransform;
            speedView.SpeedTarget = playerTransform.GetComponent<ISpeedProvider>();

            MeshRenderer playerMeshRenderer = playerTransform.GetComponentInChildren<MeshRenderer>();
            aircraftControlsMenu.SetMeshRenderer(playerMeshRenderer);

            this.guidedProjectileLauncher = playerTransform.GetComponentInChildren<GuidedProjectileLauncherMonobehaviour>();
            this.gun = playerTransform.GetComponentInChildren<ProjectileGunMonobehaviour>();

            AircraftFacade facade = playerTransform.GetComponent<AircraftFacade>();
            playerPilot = facade != null ? facade.Aircraft.Pilot : null;
            if (pilotStaminaView != null)
            {
                pilotStaminaView.Pilot = playerPilot;
            }
        }

        private bool IsPilotBlackedOut => playerPilot != null && playerPilot.IsBlackedOut;

        private void OnThumbDriftHoldStart()
        {
            aircraftControlsMenu.Hide();
        }

        private void OnThumbDriftHoldEnd()
        {
            aircraftControlsMenu.ShowUp();
        }

        private void OnClick_FireMissileButton()
        {
            if (IsPilotBlackedOut)
            {
                return;
            }
            guidedProjectileLauncher.Fire();
        }

        private void OnHold_FireGunButton()
        {
            if (IsPilotBlackedOut)
            {
                return;
            }
            gun.Fire();
        }
    
    }

}
