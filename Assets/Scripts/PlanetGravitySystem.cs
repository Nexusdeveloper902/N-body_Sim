using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class PlanetGravitySystem : MonoBehaviour
{
    [Tooltip("Global gravitational constant (tune to get pretty orbits).")]
    public float G = 0.5f;

    [Tooltip("Minimum distance used for force calculations to avoid extreme forces.")]
    public float minDistance = 0.5f;

    void FixedUpdate()
    {
        if (SimulationManager.IsPaused) return;

        var planets = Planet.AllPlanets;
        int n = planets.Count;
        
        // IMPORTANT: Calculate ALL forces first, THEN apply them
        // This ensures simultaneous force application (symplectic integration)
        Vector3[] forces = new Vector3[n];
        
        for (int i = 0; i < n; i++)
        {
            Planet pi = planets[i];
            Rigidbody rbi = pi.GetComponent<Rigidbody>();
            if (rbi == null || rbi.isKinematic) continue;

            Vector3 netForce = Vector3.zero;

            for (int j = 0; j < n; j++)
            {
                if (i == j) continue;
                
                Planet pj = planets[j];
                Rigidbody rbj = pj.GetComponent<Rigidbody>();
                if (rbj == null) continue;

                Vector3 dir = rbj.position - rbi.position;
                float dist = dir.magnitude;
                if (dist < minDistance) dist = minDistance;

                // F = G * m1 * m2 / r^2
                float forceMag = G * ((rbi.mass * rbj.mass) / (dist * dist));
                netForce += dir.normalized * forceMag;
            }
            
            forces[i] = netForce;
        }
        
        // Now apply all forces simultaneously
        for (int i = 0; i < n; i++)
        {
            Rigidbody rbi = planets[i].GetComponent<Rigidbody>();
            if (rbi == null || rbi.isKinematic) continue;
            
            rbi.AddForce(forces[i]);
        }
    }

    // Helper to change gravity at runtime (useful for UI sliders)
    public void SetG(float newG)
    {
        G = Mathf.Max(0f, newG);
    }

    public float GetG() => G;
}