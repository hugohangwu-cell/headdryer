using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshColorController : MonoBehaviour
{
    [Header("Wind Sources")]
    public List<HairdryerController> dryers = new List<HairdryerController>();

    [Header("Effect Settings")]
    public float baseRadius = 0.3f;
    public float maxSpeedMultiplier = 5f; // mix speed
    public float minSpeedMultiplier = 1f;
    public int updateInterval = 1;        

    private Mesh mesh;
    private Vector3[] vertices;
    private Color32[] colors;
    private int frameCounter;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        if (!mesh.isReadable) { UnityEngine.Debug.LogError("Mesh is not readable！", this); enabled = false; return; }

        vertices = mesh.vertices;
        int vertexCount = vertices.Length;

        // color initial white
        colors = new Color32[vertexCount];
        for (int i = 0; i < vertexCount; i++) colors[i] = new Color32(255, 255, 255, 255);
        mesh.colors32 = colors;
    }

    void Update()
    {
        if (dryers.Count == 0 || mesh == null) return;
        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        bool changed = false;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertexWorldPos = transform.TransformPoint(vertices[i]);

            // At the beginning of each frame, we identify all winds blowing toward the vertex and calculate the resulting blended target color and intensity.
            float totalInfluence = 0f;
            Color mixedColor = new Color(0, 0, 0, 0); // Used for accumulating color

            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;
                if (!dryer.IsWorking) continue; // if head dryer no work skip


                float dist = Vector3.Distance(vertexWorldPos, dryer.CurrentNozzle.position);
                float t = Mathf.Clamp01(dist / baseRadius);
                float influenceRadius = baseRadius * Mathf.Lerp(0.3f, 1f, t);
                float speedMultiplier = Mathf.Lerp(maxSpeedMultiplier, minSpeedMultiplier, t);

                if (dist <= influenceRadius)
                {
                    float intensity = 1f - (dist / influenceRadius);
                    intensity = intensity * intensity; // closer stronger

                    // choose color
                    Color targetColor = dryer.IsHot ? dryer.hotColor : dryer.coldColor;

                    // mixed color
                    mixedColor += targetColor * intensity;
                    totalInfluence += intensity;
                }
            }

            // if wind influence this point
            if (totalInfluence > 0.001f)
            {
                // mixed color
                mixedColor /= totalInfluence;
                // mixed speed
                float blendFactor = Mathf.Clamp01(totalInfluence * Time.deltaTime * maxSpeedMultiplier);

                // mixed color
                colors[i] = Color32.Lerp(colors[i], mixedColor, blendFactor);
                changed = true;
            }
        }

        if (changed)
        {
            mesh.colors32 = colors;
        }
    }
}