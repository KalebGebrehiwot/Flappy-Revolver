using System;
using UnityEngine.InputSystem;

namespace FlappyRevolver.Controls
{
    /// <summary>
    /// Gameplay Input System actions, defined in code so no asset has to be assigned in the Inspector.
    /// Each owner creates its own instance, enables it in <c>OnEnable</c>, disables it in <c>OnDisable</c>
    /// and disposes it in <c>OnDestroy</c>. Poll the actions in <c>Update</c> (<c>WasPressedThisFrame</c>):
    /// <c>EventSystem.IsPointerOverGameObject()</c> is only reliable outside input callbacks.
    /// </summary>
    public sealed class GameplayControls : IDisposable
    {
        private readonly InputActionMap _map;

        /// <summary>Screen tap (primary touch, or mouse click in the Editor). Check for UI under the pointer before acting on it.</summary>
        public InputAction Tap { get; }

        /// <summary>Keyboard shoot / start key (Space). Never over UI, so no pointer check.</summary>
        public InputAction ShootKey { get; }

        /// <summary>Development cheat that refills the back-up ammo (R), read while held. Only read when <c>Debug.isDebugBuild</c> is true.</summary>
        public InputAction RefillAmmo { get; }

        public GameplayControls()
        {
            _map = new InputActionMap("Gameplay");

            Tap = _map.AddAction("Tap", InputActionType.Button);
            Tap.AddBinding("<Pointer>/press");

            ShootKey = _map.AddAction("ShootKey", InputActionType.Button);
            ShootKey.AddBinding("<Keyboard>/space");

            RefillAmmo = _map.AddAction("RefillAmmo", InputActionType.Button);
            RefillAmmo.AddBinding("<Keyboard>/r");
        }

        public void Enable() => _map.Enable();

        public void Disable() => _map.Disable();

        public void Dispose() => _map.Dispose();
    }
}
