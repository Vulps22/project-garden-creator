using SomniumSpace.Bridge;
using SomniumSpace.Bridge.Player;
using UnityEngine;
using Vulps22.Test.GardenCreator.Islands;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>What the toolbox's mode does: hands only (Freeform), move along the island's axes, turn about them, scale along the piece's own, or move a socket and snap it onto the rock below (Magnetise).</summary>
    public enum GizmoMode
    {
        Move,
        Rotate,
        Scale,
        Freeform,
        Magnetise,
    }

    /// <summary>
    /// The selected piece's tools for this player only: Unity-style handles on it, and the toolbox, a floating panel that
    /// circles the table to stay in front of the player while something is selected.
    /// </summary>
    public class PieceGizmo : MonoBehaviour
    {
        private const float MinimumScale = 0.05f;

        [SerializeField] private Transform _model;
        [SerializeField] private GameObject _move;
        [SerializeField] private GameObject _rotate;
        [SerializeField] private GameObject _scale;
        [SerializeField] private GameObject _panel;
        [SerializeField] private PanelButton _moveButton;
        [SerializeField] private PanelButton _rotateButton;
        [SerializeField] private PanelButton _scaleButton;
        [SerializeField] private PanelButton _doneButton;
        [SerializeField] private PanelButton _freeformButton;
        [SerializeField] private PanelButton _magnetiseButton;
        [SerializeField] private PanelButton _cloneButton;
        [SerializeField] private Bench _bench;
        [Tooltip("The magnetise laser: a thin box stretched from the socket's underside to the rock below.")]
        [SerializeField] private Transform _laser;
        [Tooltip("How far the toolbox floats from the table's centre, in metres.")]
        [SerializeField] private float _railRadius = 1.05f;
        [Tooltip("The toolbox's height above the bench's floor, in metres.")]
        [SerializeField] private float _railHeight = 0.95f;
        [Tooltip("How far the toolbox leans back, in degrees.")]
        [SerializeField] private float _railTilt = 35f;
        [SerializeField] private float _laserReach = 1.5f;
        [Tooltip("How far to the player's left the toolbox sits when they stand on its circle, in metres.")]
        [SerializeField] private float _armReach = 0.5f;
        [Tooltip("How far from the circle the player must be before the toolbox stops sliding to their side, in metres.")]
        [SerializeField] private float _sideFalloff = 2f;
        [SerializeField] private float _handleLength = 0.18f;
        [SerializeField] private PieceKeys _keys;

        private BenchPiece _piece;
        private GizmoMode _mode;
        private bool _dragging;
        private int _axisIndex;
        private Vector3 _axis;
        private Vector3 _pivot;
        private Vector3 _from;
        private Vector3 _startScale;
        private Quaternion _startRotation;
        private float _startParam;
        private bool _hasMagnet;
        private RaycastHit _magnet;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        private static bool IsVr
        {
            get
            {
                ISomniumPlayer player = SomniumBridge.PlayersContainer?.LocalPlayer;
                return player != null && player.References.Body.LeftHand != null;
            }
        }

        /// <summary>Puts the handles and the panel on a piece.</summary>
        public void Select(BenchPiece piece)
        {
            if (_piece == piece) return;
            Deselect();
            _piece = piece;
            _piece.Moved += Follow;
            _piece.Released += OnReleased;
            _piece.Click.SetClickable(false);
            _panel.SetActive(true);
            _freeformButton.gameObject.SetActive(IsVr);
            GizmoMode mode = IsVr ? GizmoMode.Freeform : GizmoMode.Move;
            _keys.Bind(piece, mode);
            SetMode(mode);
            enabled = true;
        }

        /// <summary>Takes the handles and the panel away, ending a drag.</summary>
        public void Deselect()
        {
            BenchPiece piece = _piece;
            if (piece == null) return;
            _piece = null;
            _keys.Release();
            BenchRing.Current.Hud.Hide();
            piece.Moved -= Follow;
            piece.Released -= OnReleased;
            piece.Click.SetClickable(true);
            piece.ShowGrabLine(false);
            _laser.gameObject.SetActive(false);
            enabled = false;
            _move.SetActive(false);
            _rotate.SetActive(false);
            _scale.SetActive(false);
            _panel.SetActive(false);
            if (!_dragging) return;
            _dragging = false;
            piece.EndEdit();
        }

        /// <summary>Deselects a piece that is going away.</summary>
        public void Forget(BenchPiece piece)
        {
            if (_piece == piece) Deselect();
        }

        /// <summary>Starts dragging an axis along a ray; false when nothing is selected or the ray misses.</summary>
        public bool Begin(int axis, Ray ray)
        {
            if (_piece == null || _dragging) return false;
            Transform piece = _piece.transform;
            _axisIndex = axis;
            _axis = transform.rotation * (axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
            _pivot = piece.position;
            _startRotation = piece.rotation;
            _startScale = piece.localScale;
            if (_mode == GizmoMode.Rotate)
            {
                if (!PlaneHit(ray, out _from)) return false;
            }
            else _startParam = AxisParam(ray);
            _dragging = true;
            _piece.BeginEdit();
            return true;
        }

        /// <summary>Moves, turns or scales the piece to follow the ray.</summary>
        public void Drag(Ray ray)
        {
            if (!_dragging) return;
            Transform piece = _piece.transform;
            switch (_mode)
            {
                case GizmoMode.Move:
                case GizmoMode.Magnetise:
                    piece.position = _pivot + _axis * (AxisParam(ray) - _startParam);
                    break;
                case GizmoMode.Rotate:
                    if (PlaneHit(ray, out Vector3 to)) piece.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(_from, to, _axis), _axis) * _startRotation;
                    break;
                case GizmoMode.Scale:
                    Vector3 scale = _startScale;
                    scale[_axisIndex] *= Mathf.Max(MinimumScale, 1f + (AxisParam(ray) - _startParam) / _handleLength);
                    piece.localScale = scale;
                    break;
            }
        }

        /// <summary>Ends a drag: the piece shares its final pose, or leaves the island when outside the box.</summary>
        public void End()
        {
            if (!_dragging || _piece == null) return;
            _dragging = false;
            _piece.EndEdit();
        }

        private void Awake()
        {
            _moveButton.Pressed += () => SetMode(GizmoMode.Move);
            _rotateButton.Pressed += () => SetMode(GizmoMode.Rotate);
            _scaleButton.Pressed += () => SetMode(GizmoMode.Scale);
            _doneButton.Pressed += Deselect;
            _freeformButton.Pressed += () => SetMode(GizmoMode.Freeform);
            _magnetiseButton.Pressed += () => SetMode(GizmoMode.Magnetise);
            _cloneButton.Pressed += () => { if (_piece != null) _bench.Clone(_piece); };
            _laser.gameObject.SetActive(false);
            enabled = false;
            _move.SetActive(false);
            _rotate.SetActive(false);
            _scale.SetActive(false);
            _panel.SetActive(false);
        }

        private void SetMode(GizmoMode mode)
        {
            if (_piece == null) return;
            End();
            bool scalable = _piece.Index != PieceCatalog.SocketIndex;
            if (mode == GizmoMode.Scale && !scalable) mode = GizmoMode.Move;
            if (mode == GizmoMode.Magnetise && scalable) mode = GizmoMode.Move;
            if (mode == GizmoMode.Freeform && !IsVr) mode = GizmoMode.Move;
            _mode = mode;
            _move.SetActive(_mode == GizmoMode.Move || _mode == GizmoMode.Magnetise);
            _rotate.SetActive(_mode == GizmoMode.Rotate);
            _scale.SetActive(_mode == GizmoMode.Scale);
            _moveButton.SetLit(_mode == GizmoMode.Move);
            _rotateButton.SetLit(_mode == GizmoMode.Rotate);
            _scaleButton.SetLit(_mode == GizmoMode.Scale);
            _freeformButton.SetLit(_mode == GizmoMode.Freeform);
            _magnetiseButton.SetLit(_mode == GizmoMode.Magnetise);
            _scaleButton.gameObject.SetActive(scalable);
            _magnetiseButton.gameObject.SetActive(!scalable);
            _piece.ShowGrabLine(_mode == GizmoMode.Freeform && !scalable);
            _laser.gameObject.SetActive(false);
            _hasMagnet = false;
            _keys.SetMode(_mode);
            BenchRing.Current.Hud.Show(_mode, scalable);
            Follow();
        }

        private void LateUpdate()
        {
            if (_piece == null) return;
            FollowPlayer();
            if (_mode == GizmoMode.Magnetise) Aim();
        }

        /// <summary>
        /// Keeps the toolbox on its circle round the table at the point nearest the player, slid along the circle to their
        /// left: not at all from _sideFalloff outside the circle, up to arm's reach when they stand on it. Faces them.
        /// </summary>
        private void FollowPlayer()
        {
            Transform head = SomniumBridge.PlayersContainer?.LocalPlayer?.References.Body.Head;
            if (head == null) return;
            Transform table = _bench.transform;
            Vector3 local = table.InverseTransformPoint(head.position);
            local.y = 0f;
            float distance = local.magnitude;
            if (distance < 1e-3f) return;
            float angle = Mathf.Atan2(local.x, local.z);

            Vector3 left = table.InverseTransformDirection(-head.right);
            Vector3 tangent = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
            float side = Vector3.Dot(left, tangent) >= 0f ? 1f : -1f;
            float nearness = 1f - Mathf.Clamp01(Mathf.Abs(distance - _railRadius) / _sideFalloff);
            angle += side * nearness * _armReach / _railRadius;

            Vector3 onCircle = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * _railRadius;
            Vector3 position = table.TransformPoint(onCircle + Vector3.up * _railHeight);
            Vector3 toHead = head.position - position;
            toHead.y = 0f;
            if (toHead.sqrMagnitude < 1e-4f) toHead = table.TransformDirection(onCircle);
            Quaternion facing = Quaternion.LookRotation(-toHead.normalized, Vector3.up) * Quaternion.Euler(_railTilt, 0f, 0f);
            _panel.transform.SetPositionAndRotation(position, facing);
        }

        /// <summary>While a socket is held or moved in Magnetise, the laser from its underside to the rock below it.</summary>
        private void Aim()
        {
            if (!_piece.IsBeingEdited)
            {
                _laser.gameObject.SetActive(false);
                return;
            }
            Transform socket = _piece.transform;
            Vector3 down = -socket.up;
            Vector3 origin = socket.TransformPoint(Vector3.up * _piece.Bottom);
            _hasMagnet = false;
            float nearest = _laserReach;
            int count = Physics.RaycastNonAlloc(origin, down, _hits, _laserReach, 1 << 6, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider.transform.IsChildOf(socket) || _hits[i].distance >= nearest) continue;
                nearest = _hits[i].distance;
                _magnet = _hits[i];
                _hasMagnet = true;
            }
            _laser.gameObject.SetActive(true);
            _laser.SetPositionAndRotation(origin + down * (nearest * 0.5f), Quaternion.LookRotation(down));
            _laser.localScale = new Vector3(0.003f, 0.003f, nearest);
        }

        /// <summary>Let go in Magnetise over a rock: the socket sits on it, tilted to its surface.</summary>
        private void OnReleased()
        {
            _laser.gameObject.SetActive(false);
            if (_mode != GizmoMode.Magnetise || !_hasMagnet) return;
            _hasMagnet = false;
            Transform socket = _piece.transform;
            Quaternion rotation = Quaternion.FromToRotation(socket.up, _magnet.normal) * socket.rotation;
            Vector3 position = _magnet.point - _magnet.normal * (_piece.Bottom * socket.lossyScale.y);
            socket.SetPositionAndRotation(position, rotation);
            _piece.TakeControl();
            _piece.Follow();
        }

        private void Follow()
        {
            Transform piece = _piece.transform;
            transform.SetPositionAndRotation(piece.position, _mode == GizmoMode.Scale ? piece.rotation : _model.rotation);
        }

        private float AxisParam(Ray ray)
        {
            Vector3 w = _pivot - ray.origin;
            float b = Vector3.Dot(_axis, ray.direction);
            float denominator = 1f - b * b;
            if (denominator < 1e-6f) return _startParam;
            return (b * Vector3.Dot(ray.direction, w) - Vector3.Dot(_axis, w)) / denominator;
        }

        private bool PlaneHit(Ray ray, out Vector3 fromPivot)
        {
            fromPivot = default;
            if (!new Plane(_axis, _pivot).Raycast(ray, out float distance)) return false;
            fromPivot = ray.GetPoint(distance) - _pivot;
            return fromPivot.sqrMagnitude > 1e-8f;
        }
    }
}
