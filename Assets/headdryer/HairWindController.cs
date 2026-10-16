using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class HairWindController : MonoBehaviour
{
    [Header("Wind Sources")]
    public List<HairdryerController> dryers = new List<HairdryerController>();

    [Header("Wind Settings")]
    public float influenceRadius = 0.4f;
    public float windStrength = 0.15f;    // wind strngth
    public float waveSpeed = 12f;
    public float waveAmplitude = 0.008f;  // move wave
    public float smoothness = 8f;
    public int updateInterval = 2;

    [Header("Ocean Wave Breaker")]
    public float clumpVariation = 0.3f;
    [Range(0f, 1f)]
    public float rootStiffness = 0.9f;   // strenghth

    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] currentVertices;
    private float[] vertexNoise;
    private float[] vertexHeight;
    private int frameCounter;

    void Start()
    {
        var meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        if (!mesh.isReadable)
        {
            UnityEngine.Debug.LogError($"hair Mesh unreadable！", this);
            enabled = false;
            return;
        }

        baseVertices = mesh.vertices;
        currentVertices = new Vector3[baseVertices.Length];
        vertexNoise = new float[baseVertices.Length];
        vertexHeight = new float[baseVertices.Length];
        System.Array.Copy(baseVertices, currentVertices, baseVertices.Length);

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            vertexNoise[i] = Mathf.PerlinNoise(baseVertices[i].x * 15f, baseVertices[i].z * 15f);
            if (baseVertices[i].y < minY) minY = baseVertices[i].y;
            if (baseVertices[i].y > maxY) maxY = baseVertices[i].y;
        }

        float heightRange = Mathf.Max(maxY - minY, 0.001f);
        for (int i = 0; i < baseVertices.Length; i++)
        {
            vertexHeight[i] = (baseVertices[i].y - minY) / heightRange;
        }
    }

    void Update()
    {
        if (dryers.Count == 0 || mesh == null) return;

        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        bool changed = false;
        float time = Time.time * waveSpeed;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 vertexWorldPos = transform.TransformPoint(baseVertices[i]);

            // smooth
            float heightWeight = Mathf.Lerp(1f - rootStiffness, 1f, vertexHeight[i]);

            Vector3 totalWindOffset = Vector3.zero;

            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;
                if (!dryer.IsWorking) continue; // if headdryer no work skip it
                Vector3 nozzleWorldPos = dryer.CurrentNozzle.position;
                float dist = Vector3.Distance(vertexWorldPos, nozzleWorldPos);

                if (dist <= influenceRadius)
                {
                    // closer stronger
                    float strength = 1f - (dist / influenceRadius);
                    strength = strength * strength; 

                    Vector3 windDirWorld;
                    if (dryer.IsHot)
                    {
                        // hot wind
                        windDirWorld = (vertexWorldPos - nozzleWorldPos).normalized;
                    }
                    else
                    {
                        // cold wind
                        windDirWorld = (nozzleWorldPos - vertexWorldPos).normalized;
                    }

                    Vector3 windDirLocal = transform.InverseTransformDirection(windDirWorld);

                    
                    
                    float clumpFactor = Mathf.Lerp(0.8f, 1.2f, vertexNoise[i]);
                    Vector3 windOffset = windDirLocal * (windStrength * strength * clumpFactor);

                    
                    float phaseOffset = vertexNoise[i] * Mathf.PI * 2f;
                    Vector3 waveOffset = new Vector3(
                        Mathf.Sin(time + phaseOffset) * waveAmplitude,
                        Mathf.Cos(time * 0.8f + phaseOffset) * waveAmplitude,
                        Mathf.Sin(time * 0.5f + phaseOffset) * waveAmplitude
                    ) * strength;

                    totalWindOffset += (windOffset + waveOffset) * heightWeight;
                }
            }

            Vector3 targetPos = baseVertices[i] + totalWindOffset;
            currentVertices[i] = Vector3.Lerp(currentVertices[i], targetPos, Time.deltaTime * smoothness * updateInterval);

            if (!changed && Vector3.Distance(currentVertices[i], baseVertices[i]) > 0.001f)
                changed = true;
        }

        if (changed)
        {
            mesh.vertices = currentVertices;
            mesh.RecalculateNormals();
        }
    }
}