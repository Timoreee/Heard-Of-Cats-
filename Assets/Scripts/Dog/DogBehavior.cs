using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

[ExecuteAlways]
public class DogBehavior : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _eyes;
    [SerializeField] private MeshFilter _coneMeshFilter;

    [Header("Vision")]
    [SerializeField, Min(0.1f)] private float _viewDistance = 8f;
    [SerializeField, Range(1f, 360f)] private float _viewAngle = 60f;
    [SerializeField, Min(0f)] private float _maxHeightDifference = 2f;
    [SerializeField] private float _playerTargetHeight = 0.3f;
    [SerializeField] private LayerMask _obstacleLayer;

    [Header("Bark")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _barkSound;
    [SerializeField, Min(0f)] private float _barkCooldown = 1f;

    [Header("Cone Visual (artist settings)")]
    [Tooltip("More segments = smoother curved edge.")]
    [SerializeField, Range(3, 120)] private int _coneSegments = 30;
    [SerializeField] private bool _coneStopsAtWalls = true;
    [SerializeField] private bool _tintCone = true;
    [SerializeField] private Color _idleColor = new Color(1f, 0.9f, 0.3f, 0.25f);
    [SerializeField] private Color _alertColor = new Color(1f, 0.2f, 0.2f, 0.4f);

    [Header("Scene View Helper (editor only, the player never sees this)")]
    [SerializeField] private bool _alwaysShowGizmo = true;
    public bool CanSeePlayer { get; private set; }

    private Mesh _mesh;
    private MeshRenderer _coneRenderer;
    private MaterialPropertyBlock _propertyBlock;
    private Vector3[] _vertices;
    private Vector2[] _uvs;
    private int[] _triangles;
    private float _nextBarkTime;

    private Vector3 EyePosition => _eyes != null ? _eyes.position : transform.position;

    private Vector3 FlatForward
    {
        get
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
        }
    }

    private void OnEnable()
    {
        if (_audioSource == null) _audioSource = GetComponent<AudioSource>();

        if (_coneMeshFilter == null) return;

        _coneRenderer = _coneMeshFilter.GetComponent<MeshRenderer>();
        if (_coneRenderer != null)
        {
            _coneRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _coneRenderer.receiveShadows = false;
        }
    }

    private void OnDisable()
    {

        if (_mesh == null) return;
        if (Application.isPlaying) Destroy(_mesh);
        else DestroyImmediate(_mesh);
        _mesh = null;
    }

    private void Start()
    {
        if (!Application.isPlaying || _player != null) return;

        PlayerMovement cat = FindAnyObjectByType<PlayerMovement>();
        if (cat != null) _player = cat.transform;
        else Debug.LogWarning($"{name} couldn't find the cat. Drag it into the Player slot.", this);
    }

    private void Update()
    {
        if (Application.isPlaying) UpdateDetection();
    }

    private void LateUpdate()
    {
        BuildConeMesh();
        ApplyConeColor();
    }


    private void UpdateDetection()
    {
        if (_player == null) return;

        bool seesPlayerNow = CheckCanSeePlayer();

        if (seesPlayerNow && !CanSeePlayer && Time.time >= _nextBarkTime) Bark();

        CanSeePlayer = seesPlayerNow;
    }

   private void Bark()
    {
        _nextBarkTime = Time.time + _barkCooldown;
        Debug.Log($"{name}: Bark!", this);

        if (_audioSource == null || _barkSound == null) return;
        if (_audioSource.isPlaying) return;

        _audioSource.clip = _barkSound;
        _audioSource.Play();
    }

    private bool CheckCanSeePlayer()
    {
        Vector3 target = _player.position + Vector3.up * _playerTargetHeight;
        Vector3 toPlayer = target - EyePosition;

        if (_maxHeightDifference > 0f && Mathf.Abs(_player.position.y - transform.position.y) > _maxHeightDifference)
            return false;

        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        if (flatToPlayer.magnitude > _viewDistance) return false;

        if (Vector3.Angle(FlatForward, flatToPlayer) > _viewAngle * 0.5f) return false;

        float distance = toPlayer.magnitude;
        if (distance > 0.001f && Physics.Raycast(EyePosition, toPlayer / distance, distance,
                _obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    private void BuildConeMesh()
    {
        if (_coneMeshFilter == null) return;

        if (_mesh == null)
        {
            _mesh = new Mesh { name = "Dog Vision Cone", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
        }
        if (_coneMeshFilter.sharedMesh != _mesh) _coneMeshFilter.sharedMesh = _mesh;

        int vertexCount = _coneSegments + 2;
        if (_vertices == null || _vertices.Length != vertexCount)
        {
            _vertices = new Vector3[vertexCount];
            _uvs = new Vector2[vertexCount];
            _triangles = new int[_coneSegments * 3];

            for (int i = 0; i < _coneSegments; i++)
            {
                _triangles[i * 3] = 0;
                _triangles[i * 3 + 1] = i + 1;
                _triangles[i * 3 + 2] = i + 2;
            }
        }

        Transform cone = _coneMeshFilter.transform;
        Vector3 forward = FlatForward;
        float halfAngle = _viewAngle * 0.5f;

        _vertices[0] = Vector3.zero;
        _uvs[0] = new Vector2(0.5f, 0f);

        for (int i = 0; i <= _coneSegments; i++)
        {
            float t = (float)i / _coneSegments;
            float angle = Mathf.Lerp(-halfAngle, halfAngle, t);
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;

            float distance = _viewDistance;
            if (_coneStopsAtWalls && Physics.Raycast(cone.position, direction, out RaycastHit hit,
                    _viewDistance, _obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                distance = hit.distance;
            }

            _vertices[i + 1] = cone.InverseTransformPoint(cone.position + direction * distance);

            _uvs[i + 1] = new Vector2(t, distance / _viewDistance);
        }

        _mesh.Clear();
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.triangles = _triangles;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void ApplyConeColor()
    {
        if (_coneRenderer == null) return;

        if (!_tintCone)
        {
            _coneRenderer.SetPropertyBlock(null);
            return;
        }

        _propertyBlock ??= new MaterialPropertyBlock();
        Color color = CanSeePlayer ? _alertColor : _idleColor;
        _propertyBlock.SetColor(BaseColorId, color);
        _propertyBlock.SetColor(ColorId, color);
        _coneRenderer.SetPropertyBlock(_propertyBlock);
    }
    private void OnDrawGizmos()
    {
        if (_alwaysShowGizmo) DrawVisionGizmo();
    }

    private void OnDrawGizmosSelected()
    {
        if (!_alwaysShowGizmo) DrawVisionGizmo();
    }

    private void DrawVisionGizmo()
    {
        Vector3 eye = EyePosition;
        Vector3 forward = FlatForward;
        float halfAngle = _viewAngle * 0.5f;
        Vector3 leftEdge = Quaternion.AngleAxis(-halfAngle, Vector3.up) * forward;
        Vector3 rightEdge = Quaternion.AngleAxis(halfAngle, Vector3.up) * forward;

        bool alert = Application.isPlaying && CanSeePlayer;
        Color main = alert ? Color.red : Color.yellow;

        Handles.color = new Color(main.r, main.g, main.b, 0.15f);
        Handles.DrawSolidArc(eye, Vector3.up, leftEdge, _viewAngle, _viewDistance);

        Handles.color = main;
        Handles.DrawWireArc(eye, Vector3.up, leftEdge, _viewAngle, _viewDistance, 3f);
        if (_viewAngle < 360f)
        {
            Handles.DrawLine(eye, eye + leftEdge * _viewDistance, 3f);
            Handles.DrawLine(eye, eye + rightEdge * _viewDistance, 3f);
        }
        if (_maxHeightDifference > 0f)
        {
            Handles.color = new Color(main.r, main.g, main.b, 0.4f);
            Vector3 floorCenter = new Vector3(eye.x, transform.position.y, eye.z);
            Vector3 top = floorCenter + Vector3.up * _maxHeightDifference;
            Vector3 bottom = floorCenter - Vector3.up * _maxHeightDifference;

            Handles.DrawWireArc(top, Vector3.up, leftEdge, _viewAngle, _viewDistance);
            Handles.DrawWireArc(bottom, Vector3.up, leftEdge, _viewAngle, _viewDistance);
            Handles.DrawDottedLine(top + forward * _viewDistance, bottom + forward * _viewDistance, 4f);
        }

        Gizmos.color = main;
        Gizmos.DrawWireSphere(eye, 0.15f);
        Handles.Label(eye + Vector3.up * 0.6f, alert ? $"{name}: SEES CAT" : $"{name}: vision");

        if (Application.isPlaying && _player != null)
        {
            Vector3 target = _player.position + Vector3.up * _playerTargetHeight;
            Gizmos.color = alert ? Color.red : Color.green;
            Gizmos.DrawLine(eye, target);
            Gizmos.DrawSphere(target, 0.08f);
        }
    }
}
