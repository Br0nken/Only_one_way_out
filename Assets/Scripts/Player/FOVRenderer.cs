using UnityEngine;
using UnityEngine.UI;

public class FOVSystem : MonoBehaviour
{
    [Header("Main Settings")]
    public float viewRadius = 5f;
    public int rayCount = 360;
    public LayerMask obstacleMask;
    public Vector2Int textureSize = new Vector2Int(512, 512);
    public int playerID = 0; // Уникальный ID игрока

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
    private MeshFilter _meshFilter;
    private MeshRenderer _meshRenderer;
    private int _fovLayer;

    void Awake()
    {
        // Проверка и инициализация компонентов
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

        // Создаем или получаем слой для этого игрока
        _fovLayer = CreateOrGetLayer($"FOV_Player{playerID}");

        // Назначаем слой мешу
        fovMeshObject.layer = _fovLayer;

        // Настраиваем камеру FOV на видимость только этого слоя
        if (fovMaskCamera != null)
        {
            fovMaskCamera.cullingMask = 1 << _fovLayer;
        }
    }

    void Start()
    {
        CreateRenderTextures();
        SetupCameras();
        SetupCanvas();
    }

    int CreateOrGetLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);

        return layer;
    }

    void CreateRenderTextures()
    {
        ReleaseTextures();

        _fovMaskTexture = new RenderTexture(textureSize.x, textureSize.y, 0, RenderTextureFormat.R8)
        {
            filterMode = FilterMode.Point,
            name = $"FOVMask_Player{playerID}"
        };

        _noLightTexture = new RenderTexture(textureSize.x, textureSize.y, 0, RenderTextureFormat.ARGB32)
        {
            filterMode = FilterMode.Bilinear,
            name = $"NoLight_Player{playerID}"
        };

        _lightTexture = new RenderTexture(textureSize.x, textureSize.y, 0, RenderTextureFormat.ARGB32)
        {
            filterMode = FilterMode.Bilinear,
            name = $"Light_Player{playerID}"
        };

        ClearRenderTexture(_fovMaskTexture);
        ClearRenderTexture(_noLightTexture);
        ClearRenderTexture(_lightTexture);
    }

    private void ClearRenderTexture(RenderTexture rt)
    {
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = null;
    }

    void SetupCameras()
    {
        if (fovMaskCamera != null)
        {
            fovMaskCamera.targetTexture = _fovMaskTexture;
            fovMaskCamera.cullingMask = 1 << _fovLayer; // Только наш слой
        }

        if (noLightCamera != null)
        {
            noLightCamera.targetTexture = _noLightTexture;
            noLightCamera.cullingMask &= ~(1 << _fovLayer); // Исключаем наш слой
        }

        if (lightCamera != null)
        {
            lightCamera.targetTexture = _lightTexture;
            lightCamera.cullingMask &= ~(1 << _fovLayer); // Исключаем наш слой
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

            Material maskMaterial = new Material(Shader.Find("Custom/FOVCutout"));
            maskMaterial.SetTexture("_MainTex", _noLightTexture);
            maskMaterial.SetTexture("_FOVTex", _fovMaskTexture);
            noLightImage.material = maskMaterial;
        }
    }

    void LateUpdate()
    {
        GenerateFOVMesh();
    }

    void GenerateFOVMesh()
    {
        if (_meshFilter == null) return;

        Mesh mesh = _meshFilter.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            _meshFilter.sharedMesh = mesh;
        }

        Vector3[] vertices = new Vector3[rayCount + 2];
        int[] triangles = new int[rayCount * 3];
        vertices[0] = Vector3.zero;

        for (int i = 0; i <= rayCount; i++)
        {
            float angle = i * 360f / rayCount;
            Vector3 dir = Quaternion.Euler(0, 0, angle) * Vector3.up;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, viewRadius, obstacleMask);

            vertices[i + 1] = hit.collider != null
                ? transform.InverseTransformPoint(hit.point)
                : dir * viewRadius;

            if (i < rayCount)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
    }

    void ReleaseTextures()
    {
        if (_fovMaskTexture != null) _fovMaskTexture.Release();
        if (_noLightTexture != null) _noLightTexture.Release();
        if (_lightTexture != null) _lightTexture.Release();
    }

    void OnDestroy()
    {
        ReleaseTextures();

        if (RenderTexture.active != null)
            RenderTexture.active = null;
    }

    public void UpdateTextureSizes(Vector2Int newSize)
    {
        textureSize = newSize;
        CreateRenderTextures();
        SetupCameras();
        SetupCanvas();
    }
}