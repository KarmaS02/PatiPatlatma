using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PatiPatlatma.Entities.Players
{
    /// <summary>
    /// Input System eylemlerini oyun diline çevirir. Player, klavye/gamepad ayrıntısını bilmez;
    /// yalnızca <see cref="MoveInput"/> ve olayları kullanır (SRP).
    /// </summary>
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string actionMap = "Gameplay";

        private InputAction _move;
        private InputAction _placeBomb;
        private InputAction _cycleBomb;
        private InputAction _pause;

        public Vector2 MoveInput => _move?.ReadValue<Vector2>() ?? Vector2.zero;

        public event Action PlaceBombPressed;
        public event Action CycleBombPressed;
        public event Action PausePressed;

        public void SetActions(InputActionAsset asset) => actions = asset;

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError("PlayerInputHandler: InputActionAsset atanmadı.", this);
                return;
            }

            var map = actions.FindActionMap(actionMap, throwIfNotFound: true);
            _move = map.FindAction("Move", true);
            _placeBomb = map.FindAction("PlaceBomb", true);
            _cycleBomb = map.FindAction("CycleBomb", true);
            _pause = map.FindAction("Pause", true);
        }

        private void OnEnable()
        {
            if (_move == null) return;
            _placeBomb.performed += OnPlaceBomb;
            _cycleBomb.performed += OnCycleBomb;
            _pause.performed += OnPause;
            _move.actionMap.Enable();
        }

        private void OnDisable()
        {
            if (_move == null) return;
            _placeBomb.performed -= OnPlaceBomb;
            _cycleBomb.performed -= OnCycleBomb;
            _pause.performed -= OnPause;
            _move.actionMap.Disable();
        }

        private void OnPlaceBomb(InputAction.CallbackContext _) => PlaceBombPressed?.Invoke();
        private void OnCycleBomb(InputAction.CallbackContext _) => CycleBombPressed?.Invoke();
        private void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
    }
}
