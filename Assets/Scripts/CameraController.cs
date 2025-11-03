using UnityEngine;
using UnityEngine.EventSystems;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    
    [Header("Distance")]
    public float distance = 40f;
    public float minDistance = 5f;
    public float maxDistance = 200f;
    public float zoomSpeed = 15f;
    public float zoomSmoothTime = 0.1f;
    
    [Header("Orbit")]
    public float orbitSpeed = 120f;
    public float orbitSmoothTime = 0.05f;
    
    [Header("Pan")]
    public float panSpeed = 0.8f;
    public float panSmoothTime = 0.1f;
    
    [Header("Damping")]
    public float rotationDamping = 0.92f;
    public float panDamping = 0.88f;
    
    // Internal state
    private float yaw = 0f;
    private float pitch = 20f;
    
    // Smooth damping velocities
    private float targetDistance;
    private float distanceVelocity;
    
    private Vector2 angularVelocity;
    private Vector3 panVelocity;
    
    // Input state
    private Vector2 lastMousePos;
    private bool wasOrbiting;
    private bool wasPanning;

    void Start()
    {
        if (target == null)
        {
            var go = new GameObject("CameraTarget");
            go.transform.position = Vector3.zero;
            target = go.transform;
        }

        targetDistance = distance;
        UpdateCameraTransform();
    }

    void Update()
    {
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        
        HandleZoom(pointerOverUI);
        
        if (!pointerOverUI)
        {
            HandleOrbit();
            HandlePan();
        }
        else
        {
            // Reset input state when over UI
            wasOrbiting = false;
            wasPanning = false;
        }
        
        ApplyDamping();
        UpdateCameraTransform();
    }

    void HandleZoom(bool overUI)
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            targetDistance -= scroll * zoomSpeed * (targetDistance * 0.1f);
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }

        if (float.IsNaN(targetDistance))
            targetDistance = distance;

        distance = Mathf.SmoothDamp(distance, targetDistance, ref distanceVelocity, zoomSmoothTime);
    }


    void HandleOrbit()
    {
        // Left mouse OR middle mouse for orbit
        bool isOrbiting = Input.GetMouseButton(0) || Input.GetMouseButton(2);
        
        if (isOrbiting)
        {
            Vector2 mousePos = Input.mousePosition;
            
            if (wasOrbiting)
            {
                Vector2 mouseDelta = mousePos - lastMousePos;
                
                // Convert to angular velocity (with screen-space scaling)
                float sensitivity = orbitSpeed * 0.1f;
                angularVelocity.x += mouseDelta.x * sensitivity * Time.deltaTime / Time.smoothDeltaTime;
                angularVelocity.y -= mouseDelta.y * sensitivity * Time.deltaTime / Time.smoothDeltaTime;
            }
            
            lastMousePos = mousePos;
            wasOrbiting = true;
        }
        else
        {
            wasOrbiting = false;
        }
    }

    void HandlePan()
    {
        // Right mouse button for pan
        bool isPanning = Input.GetMouseButton(1);
        
        if (isPanning)
        {
            Vector2 mousePos = Input.mousePosition;
            
            if (wasPanning)
            {
                Vector2 mouseDelta = mousePos - lastMousePos;
                
                // Screen-space to world-space panning
                Vector3 right = transform.right;
                Vector3 up = transform.up;
                
                // Scale pan speed by distance (pan faster when zoomed out)
                float adaptivePanSpeed = panSpeed * (distance / 40f);
                
                Vector3 panDelta = (-right * mouseDelta.x + -up * mouseDelta.y) * adaptivePanSpeed * 0.01f;
                panVelocity += panDelta / Time.smoothDeltaTime;
            }
            
            lastMousePos = mousePos;
            wasPanning = true;
        }
        else
        {
            wasPanning = false;
        }
    }

    void ApplyDamping()
    {
        // Apply angular velocity to rotation
        yaw += angularVelocity.x * Time.deltaTime;
        pitch += angularVelocity.y * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, -89f, 89f);
        
        // Damp angular velocity
        angularVelocity *= rotationDamping;
        
        // Apply pan velocity to target
        target.position += panVelocity * Time.deltaTime;
        
        // Damp pan velocity
        panVelocity *= panDamping;
        
        // Stop very small movements
        if (angularVelocity.sqrMagnitude < 0.01f)
            angularVelocity = Vector2.zero;
        
        if (panVelocity.sqrMagnitude < 0.0001f)
            panVelocity = Vector3.zero;
    }

    void UpdateCameraTransform()
    {
        if (target == null)
            return;

        // Prevent invalid distances
        if (float.IsNaN(distance) || float.IsInfinity(distance) || distance < 0.01f)
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

        // Ensure target position is valid
        Vector3 safeTarget = target.position;
        if (float.IsNaN(safeTarget.x) || float.IsNaN(safeTarget.y) || float.IsNaN(safeTarget.z))
            safeTarget = Vector3.zero;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);

        Vector3 pos = safeTarget + rot * new Vector3(0, 0, -distance);

        // Ensure result is valid
        if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z))
            return;

        transform.rotation = rot;
        transform.position = pos;
    }


    // Public methods for programmatic control
    public void SetDistance(float newDistance)
    {
        targetDistance = Mathf.Clamp(newDistance, minDistance, maxDistance);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void FocusOn(Vector3 position, float? customDistance = null)
    {
        target.position = position;
        if (customDistance.HasValue)
        {
            targetDistance = Mathf.Clamp(customDistance.Value, minDistance, maxDistance);
        }
    }

    public void ResetView()
    {
        yaw = 0f;
        pitch = 20f;
        targetDistance = 40f;
        angularVelocity = Vector2.zero;
        panVelocity = Vector3.zero;
    }
}