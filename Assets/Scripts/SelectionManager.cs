using UnityEngine;
using System;

public class SelectionManager : MonoBehaviour
{
    public Planet selectedPlanet { get; private set; }

    // event when selection changes (null if deselected)
    public event Action<Planet> OnSelectionChanged;

    PlanetSpawner spawner;

    void Start()
    {
        spawner = FindObjectOfType<PlanetSpawner>();
    }

    void Update()
    {
        // Ignore clicks over UI
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        // Don't select if we're in placement mode
        if (spawner != null && spawner.IsPlacing) return;

        if (Input.GetMouseButtonDown(0))
        {
            TrySelectAtMouse();
        }

        // Deselect with Escape
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetSelectedPlanet(null);
        }
    }

    void TrySelectAtMouse()
    {
        Camera cam = Camera.main;
        Ray r = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(r, out RaycastHit hit, 1000f))
        {
            Planet p = hit.collider.GetComponentInParent<Planet>();
            if (p != null)
            {
                SetSelectedPlanet(p);
                return;
            }
        }

        // if clicked empty world, deselect
        SetSelectedPlanet(null);
    }

    public void SetSelectedPlanet(Planet p)
    {
        if (selectedPlanet == p) return;

        if (selectedPlanet != null) selectedPlanet.Highlight(false);

        selectedPlanet = p;

        if (selectedPlanet != null) selectedPlanet.Highlight(true);

        OnSelectionChanged?.Invoke(selectedPlanet);
    }

    // helper to modify the selected planet (used by UI)
    public void SetSelectedMass(float v)
    {
        if (selectedPlanet != null) selectedPlanet.SetMass(v);
    }

    public void SetSelectedTrailTime(float t)
    {
        if (selectedPlanet != null) selectedPlanet.SetTrailTime(t);
    }

    public void SetSelectedVelocityMagnitude(float mag)
    {
        if (selectedPlanet != null) selectedPlanet.SetVelocityMagnitude(mag);
    }

    // set arbitrary velocity vector
    public void SetSelectedVelocityVector(Vector3 v)
    {
        if (selectedPlanet != null) selectedPlanet.SetVelocity(v);
    }
}
