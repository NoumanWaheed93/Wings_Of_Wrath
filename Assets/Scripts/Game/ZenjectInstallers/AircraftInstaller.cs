using AircraftController;
using AircraftController.AircraftAI;
using AircraftController.CombatAI;
using Common;
using HealthSystem;
using Locomotion;
using TargetingSystem;
using UnityEngine;
using Zenject;

namespace ZenjectInstallers
{
    public class AircraftInstaller : MonoInstaller
    {
        [SerializeField]
        private AircraftMovementData movementData;
        [SerializeField]
        private new Rigidbody rigidbody;
        [SerializeField]
        private Transform aircraftTransform;
        [SerializeField]
        private Team team;
        [SerializeField]
        private CombatAISettings combatAISettings = new CombatAISettings();
        [SerializeField]
        private PilotSettings pilotSettings = new PilotSettings();


        public override void InstallBindings()
        {
            Container.Bind<Team>().FromInstance(team).AsSingle();

            InstallHealth();
            InstallRadar();
            InstallFormationMember();
            InstallAircraft();
            InstallAircraftAI();
            InstallCombatAI();
        }

        private void InstallAircraftAI()
        {
            Container.BindInterfacesAndSelfTo<AircraftAIController>().AsSingle().WithArguments(aircraftTransform).NonLazy();
        }

        /// <summary>
        /// The combat AI wraps the formation AI and decides which of the two flies the aircraft.
        /// Bound as itself only, so <see cref="IAircraftController"/> still resolves to the formation AI.
        /// </summary>
        private void InstallCombatAI()
        {
            Container.Bind<AircraftCombatController>().FromMethod(context => CreateCombatController(context.Container)).AsSingle().NonLazy();
        }

        private AircraftCombatController CreateCombatController(DiContainer container)
        {
            ICombatWeapon[] weapons = aircraftTransform.GetComponentsInChildren<ICombatWeapon>(true);
            if (weapons.Length == 0)
            {
                Debug.LogWarning($"[AircraftInstaller] No ICombatWeapon found under {aircraftTransform.name}; the combat AI will chase but never fire.", this);
            }

            return new AircraftCombatController(
                container.Resolve<IAircraft>(),
                container.Resolve<AircraftAIController>(),
                team,
                new TargetTrackerCombatSensor(container.Resolve<TargetTracker>()),
                weapons,
                combatAISettings);
        }

        private void InstallAircraft()
        {
            Container.BindInterfacesAndSelfTo<Aircraft>().AsSingle()
                .WithArguments(movementData, aircraftTransform, rigidbody, pilotSettings);
        }

        private void InstallHealth()
        {
            Health health = new Health(100, 100);
            Container.Bind<Health>().FromInstance(health).AsSingle();
        }

        private void InstallRadar()
        {
            Container.Bind<TargetTracker>().AsSingle();
        }

        private void InstallFormationMember()
        {
            Container.BindInterfacesAndSelfTo<AircraftFormationMember>().AsSingle();
        }

    }

}
