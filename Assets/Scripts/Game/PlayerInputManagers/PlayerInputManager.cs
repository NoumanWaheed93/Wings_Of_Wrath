using System.Collections;
using System.Collections.Generic;
using AircraftController;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    public class PlayerInputManager : IAircraftPlayerInputManager, IPlayerWeaponInput
    {
        private InputAction steerAction;
        private InputAction afterBurnerAction;
        private InputAction fireCannonAction;
        private InputAction fireMissileAction;

        public float SteerDirection => steerAction.ReadValue<float>();

        public bool IsAfterBurnerOn => afterBurnerAction.IsPressed();

        public bool IsFireCannonHeld => fireCannonAction.IsPressed();

        public bool WasFireMissilePressed => fireMissileAction.WasPressedThisFrame();

        public PlayerInputManager(InputAction steerAction, InputAction afterBurnerAction, InputAction fireCannonAction, InputAction fireMissileAction)
        {
            this.steerAction = steerAction;
            this.afterBurnerAction = afterBurnerAction;
            this.fireCannonAction = fireCannonAction;
            this.fireMissileAction = fireMissileAction;
            steerAction.Enable();
            afterBurnerAction.Enable();
            fireCannonAction.Enable();
            fireMissileAction.Enable();
        }
    
    }
}
