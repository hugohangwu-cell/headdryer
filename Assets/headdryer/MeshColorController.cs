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
    public float maxSpeedMultiplier = 5f; // 混合速度
    public float minSpeedMultiplier = 1f;
    public int updateInterval = 1;        // 建议改为1，因为颜色混合需要更顺滑

    private Mesh mesh;
    private Vector3[] vertices;
    private Color32[] colors;
    private int frameCounter;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        if (!mesh.isReadable) { UnityEngine.Debug.LogError("Mesh不可读！", this); enabled = false; return; }

        vertices = mesh.vertices;
        int vertexCount = vertices.Length;

        // 初始颜色：全白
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

            // 每一帧开始，我们找出所有吹向该顶点的风，并计算它们混合后的目标颜色和强度
            float totalInfluence = 0f;
            Color mixedColor = new Color(0, 0, 0, 0); // 用于累积颜色

            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;

                float dist = Vector3.Distance(vertexWorldPos, dryer.CurrentNozzle.position);
                float t = Mathf.Clamp01(dist / baseRadius);
                float influenceRadius = baseRadius * Mathf.Lerp(0.3f, 1f, t);
                float speedMultiplier = Mathf.Lerp(maxSpeedMultiplier, minSpeedMultiplier, t);

                if (dist <= influenceRadius)
                {
                    float intensity = 1f - (dist / influenceRadius);
                    intensity = intensity * intensity; // 越近越强

                    // 选择当前吹风机的颜色
                    Color targetColor = dryer.IsHot ? dryer.hotColor : dryer.coldColor;

                    // 叠加颜色（简单加权平均）
                    mixedColor += targetColor * intensity;
                    totalInfluence += intensity;
                }
            }

            // 如果有风影响到了这个顶点
            if (totalInfluence > 0.001f)
            {
                // 归一化混合颜色
                mixedColor /= totalInfluence;
                // 根据总风力决定混合速度
                float blendFactor = Mathf.Clamp01(totalInfluence * Time.deltaTime * maxSpeedMultiplier);

                // 当前颜色向混合颜色插值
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