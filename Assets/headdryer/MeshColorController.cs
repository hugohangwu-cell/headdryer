using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshColorController : MonoBehaviour
{
    [Header("Heat Source")]
    public Transform heatSource;          // take Nozzle
    public bool isHotMode = false;        // control by DryerController 

    [Header("Effect Settings")]
    public float baseRadius = 0.5f;       // basic radius
    public float maxSpeedMultiplier = 3f; // closest speed
    public float minSpeedMultiplier = 0.5f; // farest speed
    public int updateInterval = 2;        // update per

    [Header("Colors")]
    public Color32 hotColor = new Color32(255, 50, 0, 255);    // hot wind 
    public Color32 coldColor = new Color32(50, 150, 255, 255); // cold wind
    public Color32 middleColor = new Color32(255, 255, 255, 255); // white

    private Mesh mesh;
    private Vector3[] vertices;
    private Color32[] colors;
    private float[] temperatures; // memorise all temperature
    private int frameCounter;

    void Start()
    {
        var meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        // check mesh is readable or not
        if (!mesh.isReadable)
        {
            enabled = false;
            return;
        }

        vertices = mesh.vertices;
        int vertexCount = vertices.Length;

        colors = new Color32[vertexCount];
        temperatures = new float[vertexCount];

        // initial state:all white
        for (int i = 0; i < vertexCount; i++)
        {
            temperatures[i] = 0f;
            colors[i] = middleColor;
        }

        mesh.colors32 = colors;
    }

    void Update()
    {
        if (heatSource == null || mesh == null) return;

        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        Vector3 heatPosLocal = transform.InverseTransformPoint(heatSource.position);
        bool changed = false;

        // hot +1 cold -1
        float modeDirection = isHotMode ? 1f : -1f;

        for (int i = 0; i < vertices.Length; i++)
        {
            float dist = Vector3.Distance(vertices[i], heatPosLocal);

            // closer smaller faster
            float t = Mathf.Clamp01(dist / baseRadius);
            float influenceRadius = baseRadius * Mathf.Lerp(0.3f, 1f, t);
            float speedMultiplier = Mathf.Lerp(maxSpeedMultiplier, minSpeedMultiplier, t);

            // in influence raduis it will change
            if (dist <= influenceRadius)
            {
                float intensity = 1f - (dist / influenceRadius);

                // change by the mode
                float deltaTemp = intensity * speedMultiplier * Time.deltaTime * updateInterval * modeDirection;

                // temperature enter 1 -1
                temperatures[i] = Mathf.Clamp(temperatures[i] + deltaTemp, -1f, 1f);
            }

            // coloe final
            float currentTemp = temperatures[i];
            Color32 targetColor;

            if (currentTemp >= 0f)
            {
                // temperature 1 → 0，color red → white
                targetColor = Color32.Lerp(middleColor, hotColor, currentTemp);
            }
            else
            {
                // temperature 0 → -1，color white → blue
                targetColor = Color32.Lerp(middleColor, coldColor, -currentTemp);
            }

            // if change update
            if (!ColorsEqual(colors[i], targetColor))
            {
                colors[i] = targetColor;
                changed = true;
            }
        }

        if (changed)
        {
            mesh.colors32 = colors;
        }
    }

    bool ColorsEqual(Color32 a, Color32 b)
    {
        return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
    }

    public void SetHotMode(bool hot)
    {
        isHotMode = hot;
    }
}