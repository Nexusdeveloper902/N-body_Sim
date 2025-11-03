using UnityEngine;
using System.Collections.Generic;

public class OrbitVisualizationManager : MonoBehaviour
{
    [Header("Global Settings")]
    public bool showAllOrbits = true;
    public bool showSelectedOrbitOnly = false;
    
    [Header("Visual Style")]
    public Color defaultOrbitColor = new Color(0.5f, 0.8f, 1f, 0.4f);
    public Color selectedOrbitColor = new Color(1f, 0.8f, 0.2f, 0.8f);
    public float orbitLineWidth = 0.05f;
    
    private SelectionManager selectionManager;
    private Dictionary<Planet, OrbitVisualizer> orbitVisualizers = new Dictionary<Planet, OrbitVisualizer>();
    
    void Start()
    {
        selectionManager = FindObjectOfType<SelectionManager>();
        if (selectionManager != null)
        {
            selectionManager.OnSelectionChanged += OnSelectionChanged;
        }
        
        // Setup existing planets after a brief delay to ensure all systems are initialized
        Invoke(nameof(RefreshAllVisualizers), 0.5f);
    }
    
    void Update()
    {
        // Check for new planets that don't have visualizers yet
        foreach (var planet in Planet.AllPlanets)
        {
            if (!orbitVisualizers.ContainsKey(planet) && planet != null)
            {
                AddVisualizerToPlanet(planet);
            }
        }
        
        // Remove visualizers for destroyed planets
        var toRemove = new List<Planet>();
        foreach (var kvp in orbitVisualizers)
        {
            if (kvp.Key == null || !Planet.AllPlanets.Contains(kvp.Key))
            {
                toRemove.Add(kvp.Key);
            }
        }
        
        foreach (var planet in toRemove)
        {
            orbitVisualizers.Remove(planet);
        }
    }
    
    void OnSelectionChanged(Planet selected)
    {
        UpdateAllVisualizers();
    }
    
    void AddVisualizerToPlanet(Planet planet)
    {
        if (planet == null || planet.isSun) return;
        
        // Add LineRenderer if it doesn't exist
        var lr = planet.GetComponent<LineRenderer>();
        if (lr == null)
        {
            lr = planet.gameObject.AddComponent<LineRenderer>();
        }
        
        // Add OrbitVisualizer if it doesn't exist
        var visualizer = planet.GetComponent<OrbitVisualizer>();
        if (visualizer == null)
        {
            visualizer = planet.gameObject.AddComponent<OrbitVisualizer>();
        }
        
        orbitVisualizers[planet] = visualizer;
        
        // Apply settings
        bool isSelected = (selectionManager != null && selectionManager.selectedPlanet == planet);
        Color color = isSelected ? selectedOrbitColor : defaultOrbitColor;
        
        visualizer.SetOrbitColor(color);
        visualizer.SetLineWidth(orbitLineWidth);
        visualizer.SetShowOrbit(ShouldShowOrbit(planet));
    }
    
    bool ShouldShowOrbit(Planet planet)
    {
        if (!showAllOrbits) return false;
        
        if (showSelectedOrbitOnly)
        {
            return selectionManager != null && selectionManager.selectedPlanet == planet;
        }
        
        return true;
    }
    
    void UpdateAllVisualizers()
    {
        foreach (var kvp in orbitVisualizers)
        {
            Planet planet = kvp.Key;
            OrbitVisualizer visualizer = kvp.Value;
            
            if (planet == null || visualizer == null) continue;
            
            bool isSelected = (selectionManager != null && selectionManager.selectedPlanet == planet);
            Color color = isSelected ? selectedOrbitColor : defaultOrbitColor;
            
            visualizer.SetOrbitColor(color);
            visualizer.SetLineWidth(orbitLineWidth * (isSelected ? 1.5f : 1f));
            visualizer.SetShowOrbit(ShouldShowOrbit(planet));
        }
    }
    
    public void RefreshAllVisualizers()
    {
        // Clear existing
        orbitVisualizers.Clear();
        
        // Add visualizers to all planets
        foreach (var planet in Planet.AllPlanets)
        {
            AddVisualizerToPlanet(planet);
        }
        
        UpdateAllVisualizers();
    }
    
    // === Public UI Controls ===
    
    public void ToggleAllOrbits(bool show)
    {
        showAllOrbits = show;
        UpdateAllVisualizers();
    }
    
    public void ToggleSelectedOnly(bool selectedOnly)
    {
        showSelectedOrbitOnly = selectedOnly;
        UpdateAllVisualizers();
    }
    
    public void SetOrbitOpacity(float alpha)
    {
        Color c = defaultOrbitColor;
        c.a = alpha;
        defaultOrbitColor = c;
        
        c = selectedOrbitColor;
        c.a = Mathf.Clamp01(alpha * 2f); // Selected is brighter
        selectedOrbitColor = c;
        
        UpdateAllVisualizers();
    }
    
    public void SetOrbitWidth(float width)
    {
        orbitLineWidth = width;
        UpdateAllVisualizers();
    }
    
    public void ForceUpdateAll()
    {
        foreach (var visualizer in orbitVisualizers.Values)
        {
            if (visualizer != null)
            {
                visualizer.ForceUpdate();
            }
        }
    }
}