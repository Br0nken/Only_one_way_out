using UnityEngine;

public class MinimapCamera : MonoBehaviour
{
    public Transform player;
    public float height = 50f;
    public float normalSize = 30f;
    public float bigMapSize = 80f;

    private Camera cam;
    private bool isBigMap = false;
    private float targetSize;

    [SerializeField] GameObject bigMapPanel;
    [SerializeField] GameObject minimapCorner;

    void Start()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = normalSize;
        targetSize = normalSize;
    }

    void Update()
    {
        if (Time.timeScale == 0)
        {
            // На паузе большую карту не открываем
            if (isBigMap)
            {
                isBigMap = false;
                targetSize = normalSize;
                bigMapPanel.SetActive(false);
                minimapCorner.SetActive(true);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.M) && !isBigMap)
        {
            isBigMap = true;
            targetSize = bigMapSize;
            bigMapPanel.SetActive(true);
            minimapCorner.SetActive(false);
        }

        if (Input.GetKeyUp(KeyCode.M) && isBigMap)
        {
            isBigMap = false;
            targetSize = normalSize;
            bigMapPanel.SetActive(false);
            minimapCorner.SetActive(true);
        }

        cam.orthographicSize = targetSize;
    }

    void LateUpdate()
    {
        if (player != null)
        {
            Vector3 pos = player.position;
            pos.z = -height;
            transform.position = pos;
        }
    }

    public bool IsBigMapOpen => isBigMap;
}