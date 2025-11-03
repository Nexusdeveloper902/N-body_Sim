using UnityEngine;
using System.Collections.Generic;

public class OrbitPredictor : MonoBehaviour
{
    [Tooltip("Gravitational constant used for prediction. If left <= 0 it will copy from PlanetGravitySystem.")]
    public float G = -1f;

    [Tooltip("Minimum distance clamp for prediction to avoid NaN/huge forces.")]
    public float minDistance = 0.5f;

    [Tooltip("How many steps to simulate ahead - INCREASED for full orbits.")]
    public int simulationSteps = 5000;

    [Tooltip("Sample points to return for the path (line renderer) - INCREASED for smoother orbits.")]
    public int sampleCount = 500;

    PlanetGravitySystem gravitySystem;

    void Start()
    {
        gravitySystem = FindObjectOfType<PlanetGravitySystem>();
        if (gravitySystem == null)
        {
            Debug.LogWarning("OrbitPredictor: No PlanetGravitySystem found. Predictions may be inconsistent.");
        }
    }

    float EffectiveG()
    {
        if (G > 0f) return G;
        if (gravitySystem != null) return gravitySystem.GetG();
        return 0.1f;
    }

    public Vector3[] PredictPath(Vector3 startPos, Vector3 startVel, float startMass)
    {
        // Use the ACTUAL fixedDeltaTime from Unity physics
        float dt = Time.fixedDeltaTime;
        
        // Get the G value that's actually being used
        float useG = (G > 0f) ? G : (gravitySystem != null ? gravitySystem.GetG() : 0.5f);

        var existing = Planet.AllPlanets;
        int nExisting = existing.Count;
        
        // CRITICAL: We're predicting THIS body's path, not adding a new one
        // We need to simulate ALL existing bodies together
        int N = nExisting;

        // Find which index corresponds to the body we're predicting
        // (the one at startPos with startMass)
        int predictedIndex = -1;
        for (int i = 0; i < nExisting; i++)
        {
            if (Vector3.Distance(existing[i].transform.position, startPos) < 0.01f)
            {
                predictedIndex = i;
                break;
            }
        }
        
        // If we couldn't find it, this is a NEW body being placed (preview mode)
        bool isNewBody = (predictedIndex == -1);
        if (isNewBody)
        {
            N = nExisting + 1;
            predictedIndex = N - 1;
        }

        // Allocate state arrays
        Vector3[] pos = new Vector3[N];
        Vector3[] vel = new Vector3[N];
        float[] mass = new float[N];
        bool[] isKinematic = new bool[N];

        // Copy EXACT current state from all existing planets
        for (int i = 0; i < nExisting; i++)
        {
            Planet p = existing[i];
            pos[i] = p.transform.position;
            
            Rigidbody rb = p.GetComponent<Rigidbody>();
            vel[i] = rb != null ? rb.velocity : Vector3.zero;
            mass[i] = p.mass;
            isKinematic[i] = (rb != null && rb.isKinematic);
        }

        // If this is a new body (preview), add it
        if (isNewBody)
        {
            pos[predictedIndex] = startPos;
            vel[predictedIndex] = startVel;
            mass[predictedIndex] = startMass;
            isKinematic[predictedIndex] = false;
        }
        else
        {
            // Update the existing body's state with the provided values
            // (in case we're predicting with modified velocity/mass)
            pos[predictedIndex] = startPos;
            vel[predictedIndex] = startVel;
            mass[predictedIndex] = startMass;
        }

        // Prepare samples
        Vector3[] samples = new Vector3[sampleCount];
        int stepPerSample = Mathf.Max(1, simulationSteps / sampleCount);
        int sampleIndex = 0;
        int stepCounter = 0;

        samples[0] = pos[predictedIndex];
        sampleIndex = 1;

        // Integration loop - MUST match PlanetGravitySystem.FixedUpdate EXACTLY
        for (int step = 0; step < simulationSteps; step++)
        {
            // Step 1: Calculate net force on each body
            Vector3[] netForces = new Vector3[N];
            
            for (int i = 0; i < N; i++)
            {
                if (isKinematic[i]) continue; // Skip kinematic bodies
                
                Vector3 force = Vector3.zero;
                
                for (int j = 0; j < N; j++)
                {
                    if (i == j) continue;
                    
                    Vector3 direction = pos[j] - pos[i];
                    float distance = direction.magnitude;
                    
                    if (distance < minDistance) distance = minDistance;
                    
                    // F = G * m1 * m2 / r^2
                    float forceMagnitude = useG * (mass[i] * mass[j]) / (distance * distance);
                    force += direction.normalized * forceMagnitude;
                }
                
                netForces[i] = force;
            }
            
            // Step 2: Apply forces to ALL bodies (n-body simulation)
            for (int i = 0; i < N; i++)
            {
                if (isKinematic[i]) continue;
                
                // Unity's integration: velocity += (force/mass) * dt, position += velocity * dt
                Vector3 acceleration = netForces[i] / mass[i];
                vel[i] += acceleration * dt;
                pos[i] += vel[i] * dt;
            }

            // Sample the predicted body's position
            stepCounter++;
            if (stepCounter >= stepPerSample && sampleIndex < sampleCount)
            {
                samples[sampleIndex++] = pos[predictedIndex];
                stepCounter = 0;
            }
        }

        // Fill remaining samples
        for (int i = sampleIndex; i < sampleCount; i++)
            samples[i] = pos[predictedIndex];

        // Sanitize NaN/Inf
        Vector3 fallback = startPos;
        for (int i = 0; i < samples.Length; i++)
        {
            Vector3 s = samples[i];
            if (float.IsNaN(s.x) || float.IsNaN(s.y) || float.IsNaN(s.z) ||
                float.IsInfinity(s.x) || float.IsInfinity(s.y) || float.IsInfinity(s.z))
            {
                samples[i] = fallback;
            }
            else
            {
                fallback = samples[i];
            }
        }
        
        return samples;
    }
}