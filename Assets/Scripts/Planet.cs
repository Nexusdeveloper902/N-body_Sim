using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(TrailRenderer))]
public class Planet : MonoBehaviour
{
    public static List<Planet> AllPlanets { get; private set; } = new List<Planet>();

    [Header("Physics")]
    public float mass = 10f;
    public float gravityConstant = 0.1f;

    [Header("Visuals")]
    public Color baseColor = Color.white;
    public bool isSun = false;
    public float trailTime = 10f;

    Rigidbody rb;
    MeshRenderer meshRenderer;
    TrailRenderer trail;

    // Highlight child reference
    GameObject highlightGO;

    void OnEnable() => AllPlanets.Add(this);
    void OnDisable() => AllPlanets.Remove(this);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.mass = mass;

        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            var mf = gameObject.AddComponent<MeshFilter>();
            gameObject.AddComponent<MeshRenderer>();
            meshRenderer = GetComponent<MeshRenderer>();
        }

        trail = GetComponent<TrailRenderer>();
        if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();

        SetupVisuals();
        SetupTrail();
    }

    void Start()
    {
        float s = Mathf.Max(0.1f, Mathf.Pow(mass, 1f / 3f));
        transform.localScale = Vector3.one * s;
        rb.mass = mass;
    }

    void SetupVisuals()
    {
        if (meshRenderer)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = baseColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * (isSun ? 2f : 0.4f));
            mat.SetFloat("_Glossiness", 0.2f);
            meshRenderer.material = mat;
        }

        if (isSun)
        {
            var lightObj = new GameObject("SunLight");
            lightObj.transform.SetParent(transform);
            lightObj.transform.localPosition = Vector3.zero;
            var l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 10f * transform.localScale.x;
            l.intensity = 1.5f;
            l.color = baseColor;
        }
    }

    void SetupTrail()
    {
        trail.time = trailTime;
        trail.startWidth = Mathf.Max(0.02f, transform.localScale.x * 0.5f);
        trail.endWidth = 0f;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = baseColor;
        trail.endColor = baseColor * 0.08f;
    }

    void FixedUpdate()
    {
        // Gravity is applied by PlanetGravitySystem.
    }

    // Public helpers used elsewhere
    public Vector3 GetPosition() => transform.position;
    public Vector3 GetVelocity() => rb != null ? rb.velocity : Vector3.zero;

    public void Initialize(float massValue, Vector3 initialVelocity, Color color, bool sun = false)
    {
        mass = massValue;
        rb.mass = mass;
        if (rb != null) rb.velocity = initialVelocity;
        baseColor = color;
        isSun = sun;
        SetupVisuals();
        float s = Mathf.Max(0.1f, Mathf.Pow(mass, 1f / 3f));
        transform.localScale = Vector3.one * s;
        SetupTrail();
    }

    // Runtime setters for selection UI
    public void SetMass(float newMass)
    {
        mass = Mathf.Max(0.0001f, newMass);
        if (rb != null) rb.mass = mass;
        float s = Mathf.Max(0.1f, Mathf.Pow(mass, 1f / 3f));
        transform.localScale = Vector3.one * s;
        // adjust trail width proportionally
        if (trail != null) trail.startWidth = Mathf.Max(0.02f, transform.localScale.x * 0.5f);
    }

    public void SetTrailTime(float t)
    {
        trailTime = Mathf.Max(0f, t);
        if (trail != null) trail.time = trailTime;
    }

    public void SetVelocityMagnitude(float mag)
    {
        if (rb == null) return;
        Vector3 dir = rb.velocity.normalized;
        if (dir == Vector3.zero) dir = transform.right; // fallback direction
        rb.velocity = dir * mag;
    }

    public void SetVelocity(Vector3 v)
    {
        if (rb == null) return;
        rb.velocity = v;
    }

    // Selection highlight management
    public void Highlight(bool on)
    {
        if (on)
        {
            EnsureHighlightExists();
            highlightGO.SetActive(true);
        }
        else
        {
            if (highlightGO != null) highlightGO.SetActive(false);
        }
    }

    void EnsureHighlightExists()
    {
        if (highlightGO != null) return;

        // Create a slightly larger transparent sphere to indicate selection
        highlightGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        highlightGO.name = "_SelectionHighlight";
        highlightGO.transform.SetParent(transform, false);
        highlightGO.transform.localPosition = Vector3.zero;
        highlightGO.transform.localRotation = Quaternion.identity;
        highlightGO.transform.localScale = Vector3.one * 1.15f;

        // Remove collider (we don't want it to interfere with raycasts)
        var col = highlightGO.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var mr = highlightGO.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            Color c = baseColor;
            c.a = 0.18f;
            mat.color = c;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * 0.9f);
            mat.SetFloat("_Mode", 3); // Transparent mode
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mr.material = mat;
        }

        highlightGO.SetActive(false);
    }
}
