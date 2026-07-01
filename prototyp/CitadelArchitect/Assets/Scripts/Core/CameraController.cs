using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Camera Movement")]
    [SerializeField] private float edgeScrollSpeed = 15f;
    [SerializeField] private float keyboardScrollSpeed = 20f;
    [SerializeField] private float edgeThreshold = 20f; // piksele od krawędzi ekranu

    [Header("Camera Bounds")]
    [SerializeField] private float minX = 0f;
    [SerializeField] private float maxX = 50f;
    [SerializeField] private float minY = 0f;
    [SerializeField] private float maxY = 50f;

    [Header("Zoom (opcjonalne)")]
    [SerializeField] private bool enableZoom = true;
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 20f;

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
            cam = Camera.main;
    }

    void Update()
    {
        HandleEdgeScrolling();
        HandleKeyboardScrolling();

        if (enableZoom)
            HandleZoom();
    }

    void HandleEdgeScrolling()
    {
        Vector3 movement = Vector3.zero;
        Vector3 mousePos = Input.mousePosition;

        // Lewa krawędź
        if (mousePos.x < edgeThreshold)
            movement.x = -edgeScrollSpeed * Time.deltaTime;

        // Prawa krawędź
        if (mousePos.x > Screen.width - edgeThreshold)
            movement.x = edgeScrollSpeed * Time.deltaTime;

        // Dolna krawędź
        if (mousePos.y < edgeThreshold)
            movement.y = -edgeScrollSpeed * Time.deltaTime;

        // Górna krawędź
        if (mousePos.y > Screen.height - edgeThreshold)
            movement.y = edgeScrollSpeed * Time.deltaTime;

        if (movement != Vector3.zero)
            MoveCamera(movement);
    }

    void HandleKeyboardScrolling()
    {
        Vector3 movement = Vector3.zero;

        // WASD
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            movement.y = keyboardScrollSpeed * Time.deltaTime;

        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            movement.y = -keyboardScrollSpeed * Time.deltaTime;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            movement.x = -keyboardScrollSpeed * Time.deltaTime;

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            movement.x = keyboardScrollSpeed * Time.deltaTime;

        if (movement != Vector3.zero)
            MoveCamera(movement);
    }

    void MoveCamera(Vector3 movement)
    {
        Vector3 newPos = transform.position + movement;

        // Ogranicz do boundów mapy
        newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
        newPos.y = Mathf.Clamp(newPos.y, minY, maxY);

        transform.position = newPos;
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll != 0f && cam != null && cam.orthographic)
        {
            cam.orthographicSize -= scroll * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
    }

    // Wywołaj to z GridManager po utworzeniu siatki
    public void SetBounds(float width, float height)
    {
        minX = 0f;
        maxX = width;
        minY = 0f;
        maxY = height;
    }
}
