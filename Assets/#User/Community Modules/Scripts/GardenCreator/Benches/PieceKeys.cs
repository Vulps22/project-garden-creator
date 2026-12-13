using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>
    /// The arrow keys on the selected piece: Left/Right X, Up/Down Y, Shift+Up/Down Z, in the panel's mode. A tap is one
    /// small step; held, it keeps going and speeds up. Walking stops only while an arrow is held and the table is in view.
    /// </summary>
    public class PieceKeys : MonoBehaviour
    {
        private const float HoldDelay = 0.3f;
        private const float MinimumScale = 0.05f;

        [SerializeField] private TableView _view;
        [SerializeField] private PieceGizmo _gizmo;

        private BenchPiece _piece;
        private GizmoMode _mode;
        private float _held;
        private bool _editing;
        private bool _frozen;

        /// <summary>Starts reading the keys for a piece.</summary>
        public void Bind(BenchPiece piece, GizmoMode mode)
        {
            Release();
            _piece = piece;
            _mode = mode;
            enabled = true;
        }

        /// <summary>Changes what the keys do, ending a held edit.</summary>
        public void SetMode(GizmoMode mode)
        {
            Stop();
            _mode = mode;
        }

        /// <summary>Stops reading the keys and gives walking back.</summary>
        public void Release()
        {
            Stop();
            _piece = null;
            enabled = false;
        }

        private void Awake() => enabled = false;

        private void OnValidate()
        {
            if (_gizmo == null) _gizmo = GetComponent<PieceGizmo>();
        }

        private void OnDisable() => Stop();

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null || _piece == null || _mode == GizmoMode.Freeform) return;
            if (keys.backspaceKey.wasPressedThisFrame)
            {
                Delete();
                return;
            }
            float horizontal = Axis(keys.rightArrowKey, keys.leftArrowKey);
            float vertical = Axis(keys.upArrowKey, keys.downArrowKey);
            bool held = horizontal != 0f || vertical != 0f;
            Freeze(held && _view.Visible);
            if (!held)
            {
                Stop();
                return;
            }

            bool shift = keys.shiftKey.isPressed;
            Vector3 direction = new Vector3(horizontal, shift ? 0f : vertical, shift ? vertical : 0f);
            if (_mode == GizmoMode.Scale && keys.ctrlKey.isPressed)
            {
                float even = Mathf.Clamp(horizontal + vertical, -1f, 1f);
                if (even == 0f) return;
                direction = Vector3.one * even;
            }
            if (!_editing)
            {
                _editing = true;
                _piece.BeginEdit();
            }

            float amount;
            if (keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
            {
                _held = 0f;
                amount = Tap();
            }
            else
            {
                _held += Time.deltaTime;
                if (_held < HoldDelay) return;
                amount = Rate(_held - HoldDelay) * Time.deltaTime;
            }
            Apply(direction, amount);
        }

        private void Delete()
        {
            BenchPiece piece = _piece;
            Stop();
            _gizmo.Deselect();
            piece.Remove();
        }

        private static float Axis(KeyControl positive, KeyControl negative) => (positive.isPressed ? 1f : 0f) - (negative.isPressed ? 1f : 0f);

        private float Tap() => _mode switch
        {
            GizmoMode.Move or GizmoMode.Magnetise => 0.1f,
            GizmoMode.Rotate => 1f,
            _ => Mathf.Log(1.01f),
        };

        private float Rate(float heldFor)
        {
            float doubling = Mathf.Pow(2f, heldFor);
            return _mode switch
            {
                GizmoMode.Move or GizmoMode.Magnetise => Mathf.Min(1f * doubling, 40f),
                GizmoMode.Rotate => Mathf.Min(10f * doubling, 180f),
                _ => Mathf.Min(Mathf.Log(1.1f) * doubling, Mathf.Log(3f)),
            };
        }

        private void Apply(Vector3 direction, float amount)
        {
            Transform piece = _piece.transform;
            Transform island = _piece.Bench.Zone.Model;
            switch (_mode)
            {
                case GizmoMode.Move:
                case GizmoMode.Magnetise:
                    piece.position += island.TransformVector(direction * amount);
                    break;
                case GizmoMode.Rotate:
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if (direction[axis] == 0f) continue;
                        Vector3 around = island.TransformDirection(axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
                        piece.rotation = Quaternion.AngleAxis(direction[axis] * amount, around) * piece.rotation;
                    }
                    break;
                case GizmoMode.Scale:
                    Vector3 scale = piece.localScale;
                    float minimum = MinimumScale * _piece.Bench.Zone.ModelScale;
                    for (int axis = 0; axis < 3; axis++) scale[axis] = Mathf.Max(minimum, scale[axis] * Mathf.Exp(direction[axis] * amount));
                    piece.localScale = scale;
                    break;
            }
        }

        private void Stop()
        {
            Freeze(false);
            if (!_editing) return;
            _editing = false;
            if (_piece != null) _piece.EndEdit();
        }

        private void Freeze(bool frozen)
        {
            if (frozen == _frozen) return;
            _frozen = frozen;
            ISomniumPlayer player = SomniumBridge.PlayersContainer?.LocalPlayer;
            if (player == null) return;
            if (frozen) player.Features.Motion.SetMovementSpeed(0f, 0f, 0f);
            else player.Features.Motion.SetMovementSpeed(1f, 1f, 1f);
        }
    }
}
