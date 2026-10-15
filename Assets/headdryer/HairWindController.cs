using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class HairWindController : MonoBehaviour
{
    [Header("Wind Sources")]
    // 把场景里的 LeftHairdryer 和 RightHairdryer 都拖进来
    public List<HairdryerController> dryers = new List<HairdryerController>();

    [Header("Wind Settings")]
    public float influenceRadius = 0.4f;  // 风力影响半径（米）
    public float windStrength = 0.06f;    // 最大风力位移强度（米）
    public float waveSpeed = 12f;         // 头发摆动的频率
    public float waveAmplitude = 0.02f;   // 波浪幅度
    public float smoothness = 8f;         // 回弹的平滑度
    public int updateInterval = 2;        // 每 N 帧更新一次，节省性能

    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] currentVertices;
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
        System.Array.Copy(baseVertices, currentVertices, baseVertices.Length);
    }

    void Update()
    {
        if (dryers.Count == 0 || mesh == null) return;

        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        bool changed = false;
        float time = Time.time * waveSpeed;

        // 遍历所有头发顶点
        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 vertexLocalPos = baseVertices[i];
            Vector3 vertexWorldPos = transform.TransformPoint(vertexLocalPos);

            Vector3 totalWindOffset = Vector3.zero;

            // 遍历所有吹风机，累加风力影响
            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;

                Vector3 nozzleWorldPos = dryer.CurrentNozzle.position;
                float dist = Vector3.Distance(vertexWorldPos, nozzleWorldPos);

                if (dist <= influenceRadius)
                {
                    // 距离越近，强度越大
                    float strength = 1f - (dist / influenceRadius);

                    // 计算风向（世界空间）
                    Vector3 windDirWorld;
                    if (dryer.IsHot)
                    {
                        // 热风：从风口吹向头发（排斥，向外推）
                        windDirWorld = (vertexWorldPos - nozzleWorldPos).normalized;
                    }
                    else
                    {
                        // 冷风（进风口）：从头发吸向风口（吸引，向内拉）
                        windDirWorld = (nozzleWorldPos - vertexWorldPos).normalized;
                    }

                    // 转回头发本地空间
                    Vector3 windDirLocal = transform.InverseTransformDirection(windDirWorld);

                    // 基础风力位移
                    Vector3 windOffset = windDirLocal * (windStrength * strength);

                    // 加上正弦波晃动，让头发更生动（每根顶点不同相位）
                    Vector3 waveOffset = new Vector3(
                        Mathf.Sin(time + i) * waveAmplitude,
                        Mathf.Cos(time * 0.8f + i) * waveAmplitude,
                        Mathf.Sin(time * 0.5f + i) * waveAmplitude
                    ) * strength;

                    totalWindOffset += windOffset + waveOffset;
                }
            }

            // 目标位置 = 原始位置 + 风力偏移
            Vector3 targetPos = baseVertices[i] + totalWindOffset;

            // 平滑过渡（避免生硬拉扯）
            currentVertices[i] = Vector3.Lerp(currentVertices[i], targetPos, Time.deltaTime * smoothness * updateInterval);

            if (!changed && Vector3.Distance(currentVertices[i], baseVertices[i]) > 0.001f)
                changed = true;
        }

        if (changed)
        {
            mesh.vertices = currentVertices;
            mesh.RecalculateNormals(); // 更新光照
        }
    }
}