// RuntimeUIBuilder.cs (TRULY Fixed UI blur issues)
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

[RequireComponent(typeof(RectTransform))]
public class RuntimeUIBuilder : MonoBehaviour
{
    [Header("Defaults (used if components not found)")]
    public float defaultMass = 10f;
    public float defaultVelocityScale = 2f;
    public float defaultGlobalG = 0.5f;

    // layout settings
    public Vector2 panelAnchorMin = new Vector2(0f, 1f);
    public Vector2 panelAnchorMax = new Vector2(0f, 1f);
    public Vector2 panelPivot = new Vector2(0f, 1f);
    public Vector2 panelSize = new Vector2(380f, 700f);
    public Vector2 panelOffset = new Vector2(10f, -10f);

    private GameObject canvasGO;
    private PlanetSpawner spawner;
    private PlanetGravitySystem gravitySystem;
    private SelectionManager selectionManager;
    private OrbitVisualizationManager orbitManager;

    // UI references for selected planet controls
    private Slider selMassSlider;
    private Slider selTrailSlider;
    private Slider selVelocitySlider;
    private TextMeshProUGUI selTitleText;

    void Start()
    {
        // ensure EventSystem exists
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        }

        // find or create systems
        spawner = FindObjectOfType<PlanetSpawner>();
        gravitySystem = FindObjectOfType<PlanetGravitySystem>();

        selectionManager = FindObjectOfType<SelectionManager>();
        if (selectionManager == null)
        {
            var go = new GameObject("SelectionManager");
            selectionManager = go.AddComponent<SelectionManager>();
        }
        
        orbitManager = FindObjectOfType<OrbitVisualizationManager>();
        if (orbitManager == null)
        {
            var go = new GameObject("OrbitVisualizationManager");
            orbitManager = go.AddComponent<OrbitVisualizationManager>();
        }

        CreateCanvasAndUI();
        // listen to selection changes
        selectionManager.OnSelectionChanged += OnSelectionChanged;
        // initialize selected UI as disabled
        UpdateSelectedUI(null);
    }

    void CreateCanvasAndUI()
    {
        canvasGO = new GameObject("RuntimeUI_Canvas");
        canvasGO.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        
        // MAJOR FIX: Use ConstantPixelSize for sharp UI
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f; // Sharp 1:1 pixel mapping
        
        canvasGO.AddComponent<GraphicRaycaster>();

        // Main panel with background
        GameObject panel = CreateUIObject("ControlPanel", canvasGO.transform);
        panel.transform.localScale = new Vector3(1.5f, 1.5f, 1);
        var panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.45f);

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = panelAnchorMin;
        pRect.anchorMax = panelAnchorMax;
        pRect.pivot = panelPivot;
        pRect.sizeDelta = panelSize;
        pRect.anchoredPosition = panelOffset;

        // Add ScrollRect
        var scrollRect = panel.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 20f;

        // Viewport (masks content)
        GameObject viewport = CreateUIObject("Viewport", panel.transform);
        var vpRect = viewport.GetComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = new Vector2(5, 5);
        vpRect.offsetMax = new Vector2(-5, -5);
        viewport.AddComponent<RectMask2D>();

        // Content container (scrollable)
        GameObject content = CreateUIObject("Content", viewport.transform);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0, 800f);

        scrollRect.viewport = vpRect;
        scrollRect.content = contentRect;

        float y = -12f;
        float xMargin = 12f;
        float labelW = 100f;
        float controlW = panelSize.x - labelW - 3 * xMargin - 10f;

        CreateLabel(content.transform, "Universe Controls", new Vector2(xMargin, y), 18, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        y -= 26f;

        var massSlider = CreateLabeledSlider(content.transform, "Place Mass", xMargin, ref y, labelW, controlW, 0.1f, 200f, defaultMass);
        if (spawner != null) massSlider.onValueChanged.AddListener(spawner.SetMass);

        var velSlider = CreateLabeledSlider(content.transform, "Velocity", xMargin, ref y, labelW, controlW, 0f, 10f, defaultVelocityScale);
        if (spawner != null) velSlider.onValueChanged.AddListener(spawner.SetVelocityScale);

        float gInit = (gravitySystem != null) ? gravitySystem.GetG() : defaultGlobalG;
        var gSlider = CreateLabeledSlider(content.transform, "Gravity", xMargin, ref y, labelW, controlW, 0f, 10f, gInit);
        if (gravitySystem != null) gSlider.onValueChanged.AddListener(gravitySystem.SetG);
        if (spawner != null) gSlider.onValueChanged.AddListener(spawner.SetGlobalG);

        y -= 6f;
        
        CreateLabel(content.transform, "Orbit Visualization", new Vector2(xMargin, y), 16, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        y -= 24f;
        
        float toggleW = (panelSize.x - 3 * xMargin - 10f) / 2f;
        var showOrbitsToggle = CreateToggle(content.transform, "Show Orbits", new Vector2(xMargin, y), new Vector2(toggleW, 22f), true);
        if (orbitManager != null) showOrbitsToggle.onValueChanged.AddListener(orbitManager.ToggleAllOrbits);
        
        var selectedOnlyToggle = CreateToggle(content.transform, "Selected Only", new Vector2(xMargin + toggleW + xMargin, y), new Vector2(toggleW, 22f), false);
        if (orbitManager != null) selectedOnlyToggle.onValueChanged.AddListener(orbitManager.ToggleSelectedOnly);
        
        y -= 28f;
        
        var orbitOpacity = CreateLabeledSlider(content.transform, "Opacity", xMargin, ref y, labelW, controlW, 0f, 1f, 0.4f);
        if (orbitManager != null) orbitOpacity.onValueChanged.AddListener(orbitManager.SetOrbitOpacity);
        
        y -= 6f;
        
        float btnW = (panelSize.x - 3 * xMargin - 10f) / 2f;
        var pauseBtn = CreateButton(content.transform, "Pause/Resume", new Vector2(xMargin, y), new Vector2(btnW, 26f));
        pauseBtn.onClick.AddListener(() => SimulationManager.TogglePause());

        var clearBtn = CreateButton(content.transform, "Clear All", new Vector2(xMargin + btnW + xMargin, y), new Vector2(btnW, 26f));
        if (spawner != null) clearBtn.onClick.AddListener(() => spawner.ClearAllPlanets());

        y -= 34f;
        CreateLabel(content.transform, "Selected Planet", new Vector2(xMargin, y), 16, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        y -= 22f;

        selTitleText = CreateLabel(content.transform, "None", new Vector2(xMargin, y), 13, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        y -= 20f;

        selMassSlider = CreateLabeledSlider(content.transform, "Mass", xMargin, ref y, labelW, controlW, 0.01f, 500f, 10f);
        selMassSlider.onValueChanged.AddListener((v) => {
            if (selectionManager != null) selectionManager.SetSelectedMass(v);
        });

        selTrailSlider = CreateLabeledSlider(content.transform, "Trail", xMargin, ref y, labelW, controlW, 0f, 60f, 10f);
        selTrailSlider.onValueChanged.AddListener((v) => {
            if (selectionManager != null) selectionManager.SetSelectedTrailTime(v);
        });

        selVelocitySlider = CreateLabeledSlider(content.transform, "Speed", xMargin, ref y, labelW, controlW, 0f, 200f, 0f);
        selVelocitySlider.onValueChanged.AddListener((v) => {
            if (selectionManager != null) selectionManager.SetSelectedVelocityMagnitude(v);
        });

        y -= 6f;
        CreateLabel(content.transform, "Click planet to select, Esc to deselect", new Vector2(xMargin, y), 11, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
        
        y -= 24f;
        CreateLabel(content.transform, "Simulation Speed", new Vector2(xMargin, y), 16, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        y -= 24f;

        float btnW2 = (panelSize.x - 4 * xMargin - 10f) / 3f;
        var slowBtn = CreateButton(content.transform, "Slower", new Vector2(xMargin, y), new Vector2(btnW2, 26f));
        var resetBtn = CreateButton(content.transform, "Reset", new Vector2(xMargin + btnW2 + xMargin, y), new Vector2(btnW2, 26f));
        var fastBtn = CreateButton(content.transform, "Faster", new Vector2(xMargin + (btnW2 + xMargin) * 2, y), new Vector2(btnW2, 26f));

        y -= 32f;
        var timeLabel = CreateLabel(content.transform, "Time ×1.0", new Vector2(xMargin, y), 13, TextAlignmentOptions.MidlineLeft);

        var timeCtrl = FindObjectOfType<SimulationTimeController>();
        if (timeCtrl == null)
        {
            var go = new GameObject("SimulationTimeController");
            timeCtrl = go.AddComponent<SimulationTimeController>();
        }
        timeCtrl.RegisterButtons(slowBtn, fastBtn, resetBtn, timeLabel);

        contentRect.sizeDelta = new Vector2(0, Mathf.Abs(y) + 20f);
    }

    void OnSelectionChanged(Planet p)
    {
        UpdateSelectedUI(p);
    }

    void UpdateSelectedUI(Planet p)
    {
        if (p == null)
        {
            selTitleText.text = "None";
            selMassSlider.interactable = false;
            selTrailSlider.interactable = false;
            selVelocitySlider.interactable = false;

            selMassSlider.value = 10f;
            selTrailSlider.value = 10f;
            selVelocitySlider.value = 0f;
        }
        else
        {
            selTitleText.text = $"ID: {p.gameObject.GetInstanceID()}";
            selMassSlider.interactable = true;
            selTrailSlider.interactable = true;
            selVelocitySlider.interactable = true;

            selMassSlider.SetValueWithoutNotify(p.mass);
            selTrailSlider.SetValueWithoutNotify(p.trailTime);
            selVelocitySlider.SetValueWithoutNotify(p.GetVelocity().magnitude);
        }
    }

    public void RegisterTimeLabel(TextMeshProUGUI label)
    {
        var timeCtrl = FindObjectOfType<SimulationTimeController>();
        if (timeCtrl != null)
        {
            timeCtrl.SetLabel(label);
        }
    }

    GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.localScale = Vector3.one;
        rt.localPosition = Vector3.zero;
        rt.anchoredPosition = Vector2.zero;
        return go;
    }

    TextMeshProUGUI CreateLabel(Transform parent, string text, Vector2 anchoredPos, int fontSize = 14, TextAlignmentOptions anchor = TextAlignmentOptions.MidlineLeft, FontStyles style = FontStyles.Normal)
    {
        GameObject go = CreateUIObject("Label_" + text, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(320f, 20f);

        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.fontSize = fontSize;
        txt.alignment = anchor;
        txt.fontStyle = style;
        txt.color = Color.white;
        txt.enableAutoSizing = false;
        txt.isOrthographic = true;
        
        return txt;
    }

    Slider CreateLabeledSlider(Transform parent, string label, float xMargin, ref float yCursor, float labelWidth, float controlWidth, float min, float max, float initial)
    {
        var lbl = CreateUIObject(label + "Label", parent);
        var lblRT = lbl.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 1f);
        lblRT.anchorMax = new Vector2(0f, 1f);
        lblRT.pivot = new Vector2(0f, 1f);
        lblRT.anchoredPosition = new Vector2(xMargin, yCursor);
        lblRT.sizeDelta = new Vector2(labelWidth, 20f);
        var lblText = lbl.AddComponent<TextMeshProUGUI>();
        lblText.text = label;
        lblText.fontSize = 12;
        lblText.alignment = TextAlignmentOptions.MidlineLeft;
        lblText.color = Color.white;
        lblText.isOrthographic = true;

        var val = CreateUIObject(label + "Value", parent);
        var valRT = val.GetComponent<RectTransform>();
        valRT.anchorMin = new Vector2(0f, 1f);
        valRT.anchorMax = new Vector2(0f, 1f);
        valRT.pivot = new Vector2(0f, 1f);
        valRT.anchoredPosition = new Vector2(xMargin + labelWidth + controlWidth + 4f, yCursor);
        valRT.sizeDelta = new Vector2(50f, 20f);
        var valText = val.AddComponent<TextMeshProUGUI>();
        valText.name = label + "Value";
        valText.text = initial.ToString("0.0");
        valText.fontSize = 11;
        valText.alignment = TextAlignmentOptions.MidlineLeft;
        valText.color = new Color(0.8f, 0.8f, 0.8f);
        valText.isOrthographic = true;

        var cont = CreateUIObject(label + "Container", parent);
        var contRT = cont.GetComponent<RectTransform>();
        contRT.anchorMin = new Vector2(0f, 1f);
        contRT.anchorMax = new Vector2(0f, 1f);
        contRT.pivot = new Vector2(0f, 1f);
        contRT.anchoredPosition = new Vector2(xMargin + labelWidth + 4f, yCursor - 2f);
        contRT.sizeDelta = new Vector2(controlWidth, 18f);
        var bg = cont.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.06f);

        GameObject sGO = new GameObject(label + "Slider");
        sGO.transform.SetParent(cont.transform, false);
        var sRT = sGO.AddComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0f, 0f);
        sRT.anchorMax = new Vector2(1f, 1f);
        sRT.offsetMin = Vector2.zero;
        sRT.offsetMax = Vector2.zero;

        var slider = sGO.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = initial;

        GameObject fillArea = CreateUIObject("FillArea", sGO.transform);
        var faRT = fillArea.GetComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0f, 0.25f);
        faRT.anchorMax = new Vector2(1f, 0.75f);
        faRT.sizeDelta = Vector2.zero;

        GameObject fill = CreateUIObject("Fill", fillArea.transform);
        var fillRT = fill.GetComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0f, 0f);
        fillRT.anchorMax = new Vector2(1f, 1f);
        fillRT.sizeDelta = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.2f, 0.8f, 1f, 1f);

        slider.fillRect = fillRT;

        GameObject handle = CreateUIObject("Handle", sGO.transform);
        var hRT = handle.GetComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(14f, 18f);
        var handleImg = handle.AddComponent<Image>();
        handleImg.color = new Color(1f, 1f, 1f, 0.9f);

        slider.targetGraphic = handleImg;
        slider.handleRect = hRT;

        slider.onValueChanged.AddListener((v) => { valText.text = v.ToString("0.0"); });

        yCursor -= 30f;
        return slider;
    }

    Button CreateButton(Transform parent, string text, Vector2 anchoredPos, Vector2 size)
    {
        var btnGO = CreateUIObject("Btn_" + text, parent);
        var rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = btnGO.AddComponent<Image>();
        img.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = img;

        var txtGO = CreateUIObject("Text", btnGO.transform);
        var txtRT = txtGO.GetComponent<RectTransform>();
        txtRT.anchorMin = new Vector2(0f, 0f);
        txtRT.anchorMax = new Vector2(1f, 1f);
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;

        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.fontSize = 12;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.isOrthographic = true;

        return btn;
    }
    
    Toggle CreateToggle(Transform parent, string label, Vector2 anchoredPos, Vector2 size, bool isOn)
    {
        var toggleGO = CreateUIObject("Toggle_" + label, parent);
        var rt = toggleGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        
        var toggle = toggleGO.AddComponent<Toggle>();
        toggle.isOn = isOn;
        
        var bgGO = CreateUIObject("Background", toggleGO.transform);
        var bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.5f);
        bgRT.anchorMax = new Vector2(0f, 0.5f);
        bgRT.pivot = new Vector2(0f, 0.5f);
        bgRT.anchoredPosition = new Vector2(5f, 0f);
        bgRT.sizeDelta = new Vector2(18f, 18f);
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        
        var checkGO = CreateUIObject("Checkmark", bgGO.transform);
        var checkRT = checkGO.GetComponent<RectTransform>();
        checkRT.anchorMin = Vector2.zero;
        checkRT.anchorMax = Vector2.one;
        checkRT.offsetMin = new Vector2(3, 3);
        checkRT.offsetMax = new Vector2(-3, -3);
        var checkImg = checkGO.AddComponent<Image>();
        checkImg.color = new Color(0.3f, 0.8f, 1f, 1f);
        
        toggle.graphic = checkImg;
        toggle.targetGraphic = bgImg;
        
        var lblGO = CreateUIObject("Label", toggleGO.transform);
        var lblRT = lblGO.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 0f);
        lblRT.anchorMax = new Vector2(1f, 1f);
        lblRT.pivot = new Vector2(0f, 0.5f);
        lblRT.anchoredPosition = new Vector2(28f, 0f);
        lblRT.sizeDelta = new Vector2(-28f, 0f);
        var lblText = lblGO.AddComponent<TextMeshProUGUI>();
        lblText.text = label;
        lblText.fontSize = 12;
        lblText.alignment = TextAlignmentOptions.MidlineLeft;
        lblText.color = Color.white;
        lblText.isOrthographic = true;
        
        return toggle;
    }
}