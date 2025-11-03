using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class PlanetSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Planet planetPrefab;
    [SerializeField] private Camera cam;
    [SerializeField] private OrbitPredictor predictor;
    [SerializeField] private LineRenderer previewLine;
    [SerializeField] private PlanetGravitySystem gravitySystem;

    [Header("Spawn defaults")]
    [SerializeField] private float baseMass = 10f;
    [SerializeField] private float velocityScale = 2f;

    [Header("Orbital assist")]
    [SerializeField] private bool autoOrbit = true;
    [Tooltip("0 = pure drag velocity, 1 = pure orbital velocity, 0.5 = blend both")]
    [SerializeField] private float orbitAssistAmount = 0.7f;

    [Header("Preview visuals")]
    [SerializeField] private Color previewColor = Color.cyan;
    [SerializeField] private float arrowHeadSize = 0.6f;

    Vector3 startPos;
    bool isPlacing = false;
    public bool IsPlacing => isPlacing;

    private Planet selectedPlanet;

    void Reset() { cam = Camera.main; }

    void Start()
    {
        if (cam == null) cam = Camera.main;
        if (predictor == null) predictor = FindObjectOfType<OrbitPredictor>();
        if (gravitySystem == null) gravitySystem = FindObjectOfType<PlanetGravitySystem>();

        if (previewLine == null)
        {
            GameObject go = new GameObject("PlacementPreviewLine");
            previewLine = go.AddComponent<LineRenderer>();
            previewLine.useWorldSpace = true;
            previewLine.loop = false;
            previewLine.startWidth = 0.08f;
            previewLine.endWidth = 0.02f;
            previewLine.positionCount = 0;

            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            previewLine.material = mat;

            previewLine.startColor = previewColor;
            previewLine.endColor = new Color(previewColor.r, previewColor.g, previewColor.b, 0f);
            previewLine.numCapVertices = 6;
            previewLine.numCornerVertices = 6;
        }

        SpawnSun();
    }

    void Update()
    {
        bool pointerOverUI = (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
        if (pointerOverUI) return;

        HandleSelection();

        // --- placement ---
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 10000f))
            {
                if (hit.collider.GetComponentInParent<Planet>() != null)
                    return;
            }

            isPlacing = true;
            startPos = GetMouseWorldPos();
        }
        else if (isPlacing && Input.GetMouseButton(0))
        {
            Vector3 current = GetMouseWorldPos();
            Vector3 dragVel = (startPos - current) * velocityScale;
            Vector3 finalVel = CalculateFinalVelocity(startPos, dragVel, baseMass);
            
            if (predictor != null)
            {
                Vector3[] path = predictor.PredictPath(startPos, finalVel, baseMass);
                ShowPreview(path);
            }
            else
            {
                ShowArrow(startPos, current);
            }
        }
        else if (isPlacing && Input.GetMouseButtonUp(0))
        {
            Vector3 end = GetMouseWorldPos();
            Vector3 dragVel = (startPos - end) * velocityScale;
            Vector3 finalVel = CalculateFinalVelocity(startPos, dragVel, baseMass);

            SpawnPlanet(startPos, finalVel, baseMass);
            ClearPreview();
            isPlacing = false;
        }
    }

    Vector3 CalculateFinalVelocity(Vector3 position, Vector3 dragVelocity, float mass)
    {
        if (!autoOrbit || gravitySystem == null)
            return dragVelocity;

        // Find closest massive body
        Planet closest = null;
        float closestDist = float.MaxValue;

        foreach (var p in Planet.AllPlanets)
        {
            if (p.mass <= 0f) continue;
            float dist = Vector3.Distance(position, p.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = p;
            }
        }

        if (closest == null) return dragVelocity;

        // Calculate orbital velocity components
        Vector3 toCenter = closest.transform.position - position;
        float distToCenter = toCenter.magnitude;
        if (distToCenter < 0.1f) return dragVelocity;

        float G = gravitySystem.GetG();
        
        // Circular orbit speed: v = sqrt(G * M / r)
        float orbitalSpeed = Mathf.Sqrt(G * closest.mass / distToCenter);
        
        // Tangent direction (perpendicular to radial direction)
        Vector3 radialDir = toCenter.normalized;
        Vector3 tangentDir = Vector3.Cross(radialDir, Vector3.forward).normalized;
        
        // If we're in 3D and forward doesn't give good perpendicular, try up
        if (tangentDir.sqrMagnitude < 0.01f)
            tangentDir = Vector3.Cross(radialDir, Vector3.up).normalized;
        
        // Determine tangent direction based on drag direction
        // If user dragged, use the tangential component of their drag
        if (dragVelocity.sqrMagnitude > 0.01f)
        {
            // Project drag velocity onto the tangent plane
            Vector3 dragTangent = dragVelocity - Vector3.Dot(dragVelocity, radialDir) * radialDir;
            if (dragTangent.sqrMagnitude > 0.01f)
            {
                tangentDir = dragTangent.normalized;
            }
        }
        
        Vector3 orbitalVelocity = tangentDir * orbitalSpeed;
        
        // Also add the closest planet's velocity (for orbiting moving bodies)
        Vector3 parentVelocity = closest.GetVelocity();
        orbitalVelocity += parentVelocity;
        
        // Blend between pure drag and pure orbital based on orbitAssistAmount
        Vector3 finalVelocity = Vector3.Lerp(dragVelocity, orbitalVelocity, orbitAssistAmount);
        
        return finalVelocity;
    }

    void HandleSelection()
    {
        if (Input.GetMouseButtonDown(1))
        {
            Vector3 mouseWorld = GetMouseWorldPos();
            Planet closest = null;
            float minDist = 0.8f;

            foreach (var p in Planet.AllPlanets)
            {
                float dist = Vector3.Distance(mouseWorld, p.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = p;
                }
            }

            if (closest != null)
            {
                selectedPlanet = closest;
                Debug.Log($"Selected planet: {closest.name}");
            }
        }
    }

    Vector3 GetMouseWorldPos()
    {
        Vector3 m = Input.mousePosition;
        if (cam == null) cam = Camera.main;
        if (cam == null) return Vector3.zero;

        if (cam.orthographic)
        {
            return cam.ScreenToWorldPoint(new Vector3(m.x, m.y, cam.nearClipPlane + 5f));
        }
        else
        {
            m.z = 30f;
            return cam.ScreenToWorldPoint(m);
        }
    }

    void ShowPreview(Vector3[] path)
    {
        if (previewLine == null) return;
        if (path == null || path.Length == 0)
        {
            ClearPreview();
            return;
        }

        Vector3 lastValid = path[0];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 p = path[i];
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                path[i] = lastValid;
            else
            {
                if ((path[i] - lastValid).sqrMagnitude < 1e-8f)
                    path[i] = lastValid + Vector3.up * 1e-4f;
                lastValid = path[i];
            }
        }

        previewLine.positionCount = path.Length;
        previewLine.SetPositions(path);
        if (path.Length >= 2)
        {
            int last = path.Length - 1;
            Vector3 dir = (path[last] - path[last - 1]).normalized;
            DrawArrowHead(path[last], dir);
        }
    }

    void ShowArrow(Vector3 origin, Vector3 current)
    {
        if (previewLine == null) return;
        previewLine.positionCount = 2;
        previewLine.SetPosition(0, origin);
        previewLine.SetPosition(1, current);
    }

    void DrawArrowHead(Vector3 tip, Vector3 dir)
    {
        Vector3 right = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 150, 0) * Vector3.forward;
        Vector3 left = Quaternion.LookRotation(dir) * Quaternion.Euler(0, -150, 0) * Vector3.forward;

        int baseCount = previewLine.positionCount;
        var pts = new Vector3[baseCount + 3];
        previewLine.GetPositions(pts);
        pts[baseCount - 1] = tip;
        pts[baseCount] = tip + right * arrowHeadSize;
        pts[baseCount + 1] = tip + left * arrowHeadSize;
        previewLine.positionCount = pts.Length;
        previewLine.SetPositions(pts);
    }

    void ClearPreview()
    {
        if (previewLine == null) return;
        previewLine.positionCount = 0;
    }

    void SpawnPlanet(Vector3 pos, Vector3 initialVelocity, float mass)
    {
        Planet p = Instantiate(planetPrefab, pos, Quaternion.identity);
        Color color = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        p.Initialize(mass, initialVelocity, color, false);

        var rb = p.GetComponent<Rigidbody>();
        if (rb)
        {
            rb.velocity = initialVelocity;

            if (SimulationManager.IsPaused)
            {
                rb.position += rb.velocity * Time.fixedDeltaTime;
            }
        }

        var tr = p.GetComponent<TrailRenderer>();
        if (tr) tr.time = Mathf.Lerp(4f, 30f, Mathf.InverseLerp(1f, 200f, mass));
    }

    void SpawnSun()
    {
        if (Planet.AllPlanets.Count > 0) return;
        Planet sun = Instantiate(planetPrefab, Vector3.zero, Quaternion.identity);
        float sunMass = 200f;
        sun.Initialize(sunMass, Vector3.zero, Color.yellow, true);
        sun.transform.localScale = Vector3.one * 3f;

        var rb = sun.GetComponent<Rigidbody>();
        if (rb)
        {
            rb.mass = sunMass;
            rb.isKinematic = true;
        }
    }

    // === UI hooks ===
    public void SetMass(float value) => baseMass = Mathf.Max(0.01f, value);
    public void SetVelocityScale(float value) => velocityScale = Mathf.Max(0f, value);
    public void SetOrbitAssist(float value) => orbitAssistAmount = Mathf.Clamp01(value);
    public void SetGlobalG(float g)
    {
        if (gravitySystem != null) gravitySystem.SetG(g);
    }
    public void ClearAllPlanets()
    {
        foreach (var p in new List<Planet>(Planet.AllPlanets))
        {
            if (p != null) Destroy(p.gameObject);
        }
        Planet.AllPlanets.Clear();
        SpawnSun();
    }
}