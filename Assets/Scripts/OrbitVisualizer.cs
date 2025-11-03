using UnityEngine;

public class OrbitVisualizer : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool showOrbit = true;
    [SerializeField] private Color orbitColor = new Color(0.5f, 0.8f, 1f, 0.4f);
    [SerializeField] private float lineWidth = 0.05f;
    
    [Header("Adaptive Prediction")]
    [Tooltip("Base prediction time - will be reduced automatically for 3+ body systems")]
    [SerializeField] private float predictionTimeBase = 50f; // Time in seconds to predict ahead
    
    private LineRenderer lineRenderer;
    private Planet planet;
    private PlanetGravitySystem gravitySystem;
    private OrbitPredictor predictor;
    
    private float updateTimer = 0f;
    private float updateInterval = 0.3f; // Update frequently for chaotic systems
    
    private int lastBodyCount = 0;
    private bool isChaoticSystem = false;
    
    void Awake()
    {
        planet = GetComponent<Planet>();
        lineRenderer = GetComponent<LineRenderer>();
        
        SetupLineRenderer();
    }
    
    void Start()
    {
        gravitySystem = FindObjectOfType<PlanetGravitySystem>();
        predictor = FindObjectOfType<OrbitPredictor>();
        
        if (predictor == null)
        {
            GameObject go = new GameObject("OrbitPredictor_ForVisualizer");
            predictor = go.AddComponent<OrbitPredictor>();
        }
        
        UpdatePredictionSettings();
        
        // Wait a bit before first update to let physics stabilize
        Invoke(nameof(UpdateOrbitPath), 0.5f);
    }
    
    void SetupLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = false;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 0;
        
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        lineRenderer.material = mat;
        
        lineRenderer.startColor = orbitColor;
        lineRenderer.endColor = orbitColor;
        lineRenderer.numCapVertices = 3;
        lineRenderer.numCornerVertices = 3;
    }
    
    void UpdatePredictionSettings()
    {
        int bodyCount = Planet.AllPlanets.Count;
        
        // Detect if this is a chaotic system (3+ non-kinematic bodies)
        int nonKinematicCount = 0;
        foreach (var p in Planet.AllPlanets)
        {
            var rb = p.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
                nonKinematicCount++;
        }
        
        isChaoticSystem = (nonKinematicCount >= 3);
        
        if (predictor != null)
        {
            if (isChaoticSystem)
            {
                // For 3+ body systems: SHORT predictions, updated FREQUENTLY
                // Show only near-term trajectory since long-term is unpredictable
                float predictionTime = predictionTimeBase * 0.3f; // 30% of base time
                predictor.simulationSteps = Mathf.RoundToInt(predictionTime / Time.fixedDeltaTime);
                predictor.sampleCount = 150; // Fewer samples for shorter path
                updateInterval = 0.2f; // Update very frequently
                
                // Make the line fade out to indicate uncertainty
                Color fadeColor = orbitColor;
                fadeColor.a *= 0.5f;
                lineRenderer.endColor = fadeColor;
            }
            else
            {
                // For 2-body systems: LONG predictions (stable Kepler orbits)
                float predictionTime = predictionTimeBase * 2f; // 200% of base time
                predictor.simulationSteps = Mathf.RoundToInt(predictionTime / Time.fixedDeltaTime);
                predictor.sampleCount = 500; // More samples for complete orbit
                updateInterval = 1.0f; // Update less frequently (stable)
                
                lineRenderer.endColor = orbitColor; // No fade
            }
            
            // Clamp to reasonable values
            predictor.simulationSteps = Mathf.Clamp(predictor.simulationSteps, 100, 10000);
            predictor.sampleCount = Mathf.Clamp(predictor.sampleCount, 50, 1000);
        }
        
        lastBodyCount = bodyCount;
    }
    
    void Update()
    {
        if (!showOrbit)
        {
            if (lineRenderer.positionCount > 0)
                lineRenderer.positionCount = 0;
            return;
        }
        
        // Check if body count changed (need to update prediction settings)
        if (Planet.AllPlanets.Count != lastBodyCount)
        {
            UpdatePredictionSettings();
        }
        
        // Don't update during pause or extreme timescale
        if (SimulationManager.IsPaused || Time.timeScale > 3f)
            return;
        
        updateTimer += Time.deltaTime;
        
        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;
            UpdateOrbitPath();
        }
    }
    
    void UpdateOrbitPath()
    {
        if (planet == null || predictor == null || planet.isSun)
        {
            lineRenderer.positionCount = 0;
            return;
        }
        
        // Don't show orbit for planets moving way too fast (escaping)
        Vector3 currentVel = planet.GetVelocity();
        if (currentVel.magnitude > 150f)
        {
            lineRenderer.positionCount = 0;
            return;
        }
        
        Vector3 currentPos = planet.GetPosition();
        float mass = planet.mass;
        
        // Predict the orbit
        Vector3[] path = predictor.PredictPath(currentPos, currentVel, mass);
        
        if (path == null || path.Length < 2)
        {
            lineRenderer.positionCount = 0;
            return;
        }
        
        // Filter out invalid points
        Vector3 lastValid = path[0];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 p = path[i];
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
            {
                path[i] = lastValid;
            }
            else
            {
                lastValid = path[i];
            }
        }
        
        // For 2-body systems, try to detect closed orbits
        // For 3+ body systems, never loop (chaotic, non-repeating)
        bool shouldLoop = false;
        
        if (!isChaoticSystem && path.Length > 100)
        {
            float loopThreshold = 0.5f;
            
            for (int i = path.Length / 4; i < path.Length; i++)
            {
                float distToStart = Vector3.Distance(path[i], path[0]);
                if (distToStart < loopThreshold)
                {
                    // Found a closed orbit
                    Vector3[] closedPath = new Vector3[i + 1];
                    System.Array.Copy(path, closedPath, i + 1);
                    path = closedPath;
                    shouldLoop = true;
                    break;
                }
            }
        }
        
        lineRenderer.positionCount = path.Length;
        lineRenderer.SetPositions(path);
        lineRenderer.loop = shouldLoop;
    }
    
    public void SetShowOrbit(bool show)
    {
        showOrbit = show;
        if (!show) 
        {
            lineRenderer.positionCount = 0;
        }
    }
    
    public void SetOrbitColor(Color color)
    {
        orbitColor = color;
        lineRenderer.startColor = color;
        
        // Maintain fade effect for chaotic systems
        if (isChaoticSystem)
        {
            Color fadeColor = color;
            fadeColor.a *= 0.5f;
            lineRenderer.endColor = fadeColor;
        }
        else
        {
            lineRenderer.endColor = color;
        }
    }
    
    public void SetLineWidth(float width)
    {
        lineWidth = width;
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width;
    }
    
    public void SetUpdateInterval(float interval)
    {
        updateInterval = Mathf.Max(0.1f, interval);
    }
    
    public void ForceUpdate()
    {
        UpdatePredictionSettings();
        UpdateOrbitPath();
    }
}