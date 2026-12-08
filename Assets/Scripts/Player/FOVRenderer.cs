using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Transform))]
public class FOVSystem : MonoBehaviour
{
    [Header("Main Settings")]
    [Min(0.1f)] public float viewRadius = 5f;
    [Range(16, 720)] public int rayCount = 120;
    public LayerMask obstacleMask;
    public Vector2Int textureSize = new Vector2Int(512, 512);
    [Tooltip("Минимальный сдвиг или поворот в градусах для пересчета сетки")]
    public float positionEpsilon = 0.001f;
    public float rotationEpsilon = 0.05f;
    public int playerID = 0;

    [Header("Camera References")]
    public Camera fovMaskCamera;
    public Camera noLightCamera;
    public Camera lightCamera;

    [Header("UI References")]
    public RawImage lightImage;
    public RawImage noLightImage;

    [Header("FOV Mesh")]
    public GameObject fovMeshObject;

    private RenderTexture _fovMaskTexture;
    private RenderTexture _noLightTexture;
    private RenderTexture _lightTexture;
    private Material _maskMaterial;

    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private Mesh _mesh;

    private Vector3[] _vertices;
    private int[] _triangles;
    private Vector3[] _rayDirs;

    private int _fovLayer = -1;
    private int _cachedRayCount = -1;
    private float _cachedRadius = -1f;
    private int _cachedMaskValue;
    private Vector3 _lastPosition;
    private Quaternion _lastRotation;
    private bool _isDirty = true;

    private int _noLightBaseMask;
    private bool _hasNoLightBaseMask;
    private int _lightBaseMask;
    private bool _hasLightBaseMask;

    void Awake()
    {
        if (fovMeshObject == null)
        {
            Debug.LogError("FOV Mesh Object not assigned!", this);
            enabled = false;
            return;
        }

        _meshFilter = fovMeshObject.GetComponent<MeshFilter>();
        _meshRenderer = fovMeshObject.GetComponent<MeshRenderer>();

        if (_meshFilter == null || _meshRenderer == null)
        {
            Debug.LogError("FOV Mesh Object missing required components!", this);
            enabled = false;
            return;
        }

        _fovLayer = LayerMask.NameToLayer($"FOV_Player{playerID}");
        if (_fovLayer < 0)
        {
            Debug.LogWarning($"Layer 'FOV_Player{playerID}' not found. Using current mesh object layer {fovMeshObject.layer}.", this);
            _fovLayer = fovMeshObject.layer;
        }
        else
        {
            fovMeshObject.layer = _fovLayer;
        }

        CacheBaseCameraMasks();
        EnsureMeshInitialized();
        RebuildRayCacheIfNeeded();
    }

    void Start()
    {
        CreateRenderTextures();
        SetupCameras();
        SetupCanvas();
        _isDirty = true;
        GenerateFOVMesh(force: true);
    }

    void LateUpdate()
    {
        GenerateFOVMesh(force: false);
    }

    private void CacheBaseCameraMasks()
    {
        int fovBit = 1 << _fovLayer;

        if (noLightCamera != null && !_hasNoLightBaseMask)
        {
            _noLightBaseMask = noLightCamera.cullingMask & ~fovBit;
            _hasNoLightBaseMask = true;
        }

        if (lightCamera != null && !_hasLightBaseMask)
        {
            _lightBaseMask = lightCamera.cullingMask & ~fovBit;
            _hasLightBaseMask = true;
        }
    }

    private void EnsureMeshInitialized()
    {
        if (_mesh == null)
        {
            _mesh = new Mesh { name = $"FOVMesh_Player{playerID}" };
            _mesh.MarkDynamic();
        }
        _meshFilter.sharedMesh = _mesh;
    }

    private void RebuildRayCacheIfNeeded()
    {
        int clampedRays = Mathf.Max(8, rayCount);
        if (clampedRays == _cachedRayCount && _vertices != null && _triangles != null && _rayDirs != null)
            return;

        _cachedRayCount = clampedRays;
        _vertices = new Vector3[clampedRays + 2];
        _triangles = new int[clampedRays * 3];
        _rayDirs = new Vector3[clampedRays + 1];

        float step = 360f / clampedRays;
        for (int i = 0; i <= clampedRays; i++)
        {
            float angle = i * step;
            _rayDirs[i] = Quaternion.Euler(0f, 0f, angle) * Vector3.up;

            if (i < clampedRays)
            {
                int triIndex = i * 3;
                _triangles[triIndex] = 0;
                _triangles[triIndex + 1] = i + 1;
                _triangles[triIndex + 2] = i + 2;
            }
        }

        _isDirty = true;
    }

    private bool HasTransformOrSettingsChanged()
    {
        if (_isDirty) return true;
        if (rayCount != _cachedRayCount) return true;
        if (!Mathf.Approximately(viewRadius, _cachedRadius)) return true;
        if (obstacleMask.value != _cachedMaskValue) return true;

        float posSqr = (transform.position - _lastPosition).sqrMagnitude;
        if (posSqr > positionEpsilon * positionEpsilon) return true;

        if (Quaternion.Angle(transform.rotation, _lastRotation) > rotationEpsilon) return true;

        return false;
    }

    public void MarkDirty()
    {
        _isDirty = true;
    }

    public void GenerateFOVMesh(bool force = false)
    {
        if (_meshFilter == null) return;

        EnsureMeshInitialized();
        RebuildRayCacheIfNeeded();

        if (!force && !HasTransformOrSettingsChanged())
            return;

        _cachedRadius = Mathf.Max(0.01f, viewRadius);
        _cachedMaskValue = obstacleMask.value;
        _lastPosition = transform.position;
        _lastRotation = transform.rotation;
        _isDirty = false;

        int rays = _cachedRayCount;
        Vector3 worldOrigin = transform.position;
        Transform meshTransform = fovMeshObject.transform;

        _vertices[0] = meshTransform.InverseTransformPoint(worldOrigin);

        for (int i = 0; i <= rays; i++)
        {
            Vector3 dir = _rayDirs[i];
            RaycastHit2D hit = Physics2D.Raycast(worldOrigin, dir, _cachedRadius, obstacleMask);

            Vector3 worldPoint = hit.collider != null
                ? (Vector3)hit.point
                : worldOrigin + dir * _cachedRadius;

            _vertices[i + 1] = meshTransform.InverseTransformPoint(worldPoint);
        }

        _mesh.Clear();
        _mesh.vertices = _vertices;
        _mesh.triangles = _triangles;
        _mesh.RecalculateBounds();
    }

    void CreateRenderTextures()
    {
        ReleaseTextures();

        int w = Mathf.Max(16, textureSize.x);
        int h = Mathf.Max(16, textureSize.y);
        textureSize = new Vector2Int(w, h);

        _fovMaskTexture = new RenderTexture(w, h, 0, RenderTextureFormat.R8)
        {
            filterMode = FilterMode.Point,
            name = $"FOVMask_Player{playerID}"
        };
        _fovMaskTexture.Create();

        _noLightTexture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
        {
            filterMode = FilterMode.Bilinear,
            name = $"NoLight_Player{playerID}"
        };
        _noLightTexture.Create();

        _lightTexture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
        {
            filterMode = FilterMode.Bilinear,
            name = $"Light_Player{playerID}"
        };
        _lightTexture.Create();

        ClearRenderTexture(_fovMaskTexture);
        ClearRenderTexture(_noLightTexture);
        ClearRenderTexture(_lightTexture);
    }

    private void ClearRenderTexture(RenderTexture rt)
    {
        if (rt == null) return;
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = prev;
    }

    void SetupCameras()
    {
        CacheBaseCameraMasks();
        int fovBit = 1 << _fovLayer;

        if (fovMaskCamera != null)
        {
            fovMaskCamera.targetTexture = _fovMaskTexture;
            fovMaskCamera.cullingMask = fovBit;
        }

        if (noLightCamera != null)
        {
            noLightCamera.targetTexture = _noLightTexture;
            noLightCamera.cullingMask = _noLightBaseMask;
        }

        if (lightCamera != null)
        {
            lightCamera.targetTexture = _lightTexture;
            lightCamera.cullingMask = _lightBaseMask;
        }
    }

    void SetupCanvas()
    {
        if (lightImage != null)
        {
            lightImage.texture = _lightTexture;
        }

        if (noLightImage != null)
        {
            noLightImage.texture = _noLightTexture;

            if (_maskMaterial == null)
            {
                Shader shader = Shader.Find("Custom/FOVCutout");
                if (shader != null)
                {
                    _maskMaterial = new Material(shader) { name = $"FOVCutout_Player{playerID}" };
                }
                else
                {
                    Debug.LogWarning("Shader 'Custom/FOVCutout' not found!", this);
                }
            }

            if (_maskMaterial != null)
            {
                _maskMaterial.SetTexture("_MainTex", _noLightTexture);
                _maskMaterial.SetTexture("_FOVTex", _fovMaskTexture);
                noLightImage.material = _maskMaterial;
            }
        }
    }

    private void ReleaseTextures()
    {
        if (_fovMaskTexture != null)
        {
            _fovMaskTexture.Release();
            Destroy(_fovMaskTexture);
            _fovMaskTexture = null;
        }

        if (_noLightTexture != null)
        {
            _noLightTexture.Release();
            Destroy(_noLightTexture);
            _noLightTexture = null;
        }

        if (_lightTexture != null)
        {
            _lightTexture.Release();
            Destroy(_lightTexture);
            _lightTexture = null;
        }
    }

    void OnDestroy()
    {
        ReleaseTextures();

        if (_maskMaterial != null)
        {
            Destroy(_maskMaterial);
            _maskMaterial = null;
        }

        if (_mesh != null)
        {
            Destroy(_mesh);
            _mesh = null;
        }
    }

    public void UpdateTextureSizes(Vector2Int newSize)
    {
        int w = Mathf.Max(16, newSize.x);
        int h = Mathf.Max(16, newSize.y);

        if (_fovMaskTexture != null && textureSize.x == w && textureSize.y == h)
            return;

        textureSize = new Vector2Int(w, h);
        CreateRenderTextures();
        SetupCameras();
        SetupCanvas();
    }

    public void SetTextureScale(float scale, Vector2Int minSize, Vector2Int maxSize)
    {
        float clampedScale = Mathf.Clamp(scale, 0.1f, 2f);
        int w = Mathf.Clamp(Mathf.RoundToInt(Screen.width * clampedScale), minSize.x, maxSize.x);
        int h = Mathf.Clamp(Mathf.RoundToInt(Screen.height * clampedScale), minSize.y, maxSize.y);
        UpdateTextureSizes(new Vector2Int(w, h));
    }
}