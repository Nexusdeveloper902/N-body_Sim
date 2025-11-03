using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationTimeController : MonoBehaviour
{
    [Header("Time Settings")]
    [SerializeField] private float minTimeScale = 0.1f;
    [SerializeField] private float maxTimeScale = 10f;
    [SerializeField] private float step = 0.5f;

    private TextMeshProUGUI label;
    private Button slowerBtn;
    private Button fasterBtn;
    private Button resetBtn;

    void Start()
    {
        // UI is created by RuntimeUIBuilder
    }

    public void RegisterButtons(Button slower, Button faster, Button reset, TextMeshProUGUI labelText)
    {
        slowerBtn = slower;
        fasterBtn = faster;
        resetBtn = reset;
        label = labelText;

        slowerBtn.onClick.AddListener(Slower);
        fasterBtn.onClick.AddListener(Faster);
        resetBtn.onClick.AddListener(ResetSpeed);

        UpdateLabel();
    }

    public void SetLabel(TextMeshProUGUI newLabel)
    {
        label = newLabel;
        UpdateLabel();
    }

    void Slower()
    {
        Time.timeScale = Mathf.Max(minTimeScale, Time.timeScale - step);
        UpdateLabel();
    }

    void Faster()
    {
        Time.timeScale = Mathf.Min(maxTimeScale, Time.timeScale + step);
        UpdateLabel();
    }

    void ResetSpeed()
    {
        Time.timeScale = 1f;
        UpdateLabel();
    }

    void UpdateLabel()
    {
        if (label != null)
            label.text = $"Time ×{Time.timeScale:0.0}";
    }
}