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
    public float windStrength = 0.06f;
    public float waveSpeed = 12f;
    public float waveAmplitude = 0.02f;
    public float smoothness = 8f;
    public int updateInterval = 2;

    [Header("Ocean Wave Breaker (打破海浪效应)")]
    [Tooltip("让不同顶点的风力大小产生差异，制造一绺一绺的感觉")]
    public float clumpVariation = 0.5f;
    [Tooltip("头发根部的固定程度。0=根部也乱动，1=根部完全不动")]
    [Range(0f, 1f)]
    public float rootStiffness = 0.8f;

    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] currentVertices;
    private float[] vertexNoise; // 每个顶点专属的随机值
    private float[] vertexHeight; // 每个顶点在模型本地空间的高度（假设Y轴向上）
    private int frameCounter;

    void Start()
    {
        var meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        if (!mesh.isReadable)
        {
            UnityEngine.Debug.LogError($"头发 Mesh 不可读！请在导入设置勾选 Read/Write Enabled。", this);
            enabled = false;
            return;
        }

        baseVertices = mesh.vertices;
        currentVertices = new Vector3[baseVertices.Length];
        vertexNoise = new float[baseVertices.Length];
        vertexHeight = new float[baseVertices.Length];
        System.Array.Copy(baseVertices, currentVertices, baseVertices.Length);

        // 预计算每个顶点的随机噪声和高度
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            // 使用 Perlin 噪声产生平滑的随机值，让相邻的顶点稍微有些差异
            // 乘以10是为了让噪声频率变高，产生“一绺一绺”的效果
            vertexNoise[i] = Mathf.PerlinNoise(baseVertices[i].x * 15f, baseVertices[i].z * 15f);

            if (baseVertices[i].y < minY) minY = baseVertices[i].y;
            if (baseVertices[i].y > maxY) maxY = baseVertices[i].y;
        }

        // 归一化高度 (0 = 发根, 1 = 发梢)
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

            // 【核心修改1】计算每个顶点的固定权重：
            // 1. 用 vertexNoise 让不同的“发绺”风力不同，打破海浪
            // 2. 用 vertexHeight 让根部固定（高度0），发梢自由（高度1）
            float clumpWeight = Mathf.Lerp(1f - clumpVariation, 1f + clumpVariation, vertexNoise[i]);
            float heightWeight = Mathf.Lerp(1f - rootStiffness, 1f, vertexHeight[i]);
            float totalVertexWeight = clumpWeight * heightWeight;

            Vector3 totalWindOffset = Vector3.zero;

            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;

                Vector3 nozzleWorldPos = dryer.CurrentNozzle.position;
                float dist = Vector3.Distance(vertexWorldPos, nozzleWorldPos);

                if (dist <= influenceRadius)
                {
                    float strength = 1f - (dist / influenceRadius);

                    Vector3 windDirWorld;
                    if (dryer.IsHot)
                        windDirWorld = (vertexWorldPos - nozzleWorldPos).normalized; // 吹开
                    else
                        windDirWorld = (nozzleWorldPos - vertexWorldPos).normalized; // 吸过去

                    Vector3 windDirLocal = transform.InverseTransformDirection(windDirWorld);

                    // 基础风力位移
                    Vector3 windOffset = windDirLocal * (windStrength * strength);

                    // 【核心修改2】波形加入 vertexNoise，让不同的发绺以不同频率摆动
                    float phaseOffset = vertexNoise[i] * Mathf.PI * 2f;
                    Vector3 waveOffset = new Vector3(
                        Mathf.Sin(time + phaseOffset) * waveAmplitude,
                        Mathf.Cos(time * 0.8f + phaseOffset) * waveAmplitude,
                        Mathf.Sin(time * 0.5f + phaseOffset) * waveAmplitude
                    ) * strength;

                    // 把风力、波浪、顶点独立权重乘在一起
                    totalWindOffset += (windOffset + waveOffset) * totalVertexWeight;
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