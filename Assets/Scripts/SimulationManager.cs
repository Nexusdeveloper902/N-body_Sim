using UnityEngine;

public class SimulationManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; } = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TogglePause();
        }
    }

    public static void TogglePause()
    {
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;
    }

    // Public helpers for UI
    public void Pause() => TogglePause();
    public void Resume() { if (IsPaused) TogglePause(); }
    public void SetPaused(bool paused)
    {
        if (IsPaused != paused) TogglePause();
    }
}