using UnityEngine;
using UnityEngine.UI;

public class UIAutoHookup : MonoBehaviour
{
    public Slider massSlider;
    public Slider velocitySlider;
    public Slider gravitySlider;
    public Button pauseButton;
    public Button clearButton;

    PlanetSpawner spawner;
    SimulationManager sim;

    void Start()
    {
        spawner = FindObjectOfType<PlanetSpawner>();
        sim = FindObjectOfType<SimulationManager>();

        if (massSlider && spawner) massSlider.onValueChanged.AddListener(spawner.SetMass);
        if (velocitySlider && spawner) velocitySlider.onValueChanged.AddListener(spawner.SetVelocityScale);
        if (gravitySlider)
        {
            var gs = FindObjectOfType<PlanetGravitySystem>();
            if (gs)
            {
                gravitySlider.minValue = 0f;
                gravitySlider.maxValue = 10f;
                gravitySlider.value = gs.GetG();
                gravitySlider.onValueChanged.AddListener((v) =>
                {
                    if (spawner) spawner.SetGlobalG(v);
                });
            }
        }
        if (pauseButton)
        {
            pauseButton.onClick.AddListener(() => SimulationManager.TogglePause());
        }
        if (clearButton && spawner)
        {
            clearButton.onClick.AddListener(() => spawner.ClearAllPlanets());
        }
    }
}