using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshColorController : MonoBehaviour
{
    [Header("Wind Sources")]
    // 把场景里的 LeftHairdryer 和 RightHairdryer 都拖进来
    public List<HairdryerController> dryers = new List<HairdryerController>();

    [Header("Effect Settings")]
    public float baseRadius = 0.3f;       // 基础影响半径（米），建议调小一点
    public float maxSpeedMultiplier = 3f; // 最近处的速度倍率
    public float minSpeedMultiplier = 0.5f; // 最远处的速度倍率
    public int updateInterval = 2;        // 每 N 帧更新一次

    [Header("Colors")]
    public Color32 hotColor = new Color32(255, 50, 0, 255);    // 红
    public Color32 coldColor = new Color32(50, 150, 255, 255); // 蓝
    public Color32 middleColor = new Color32(255, 255, 255, 255); // 白

    private Mesh mesh;
    private Vector3[] vertices;
    private Color32[] colors;
    private float[] temperatures;
    private int frameCounter;

    void Start()
    {
        var meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        if (!mesh.isReadable)
        {
            UnityEngine.Debug.LogError($"Mesh on {gameObject.name} is not readable. 请在模型导入设置中勾选 Read/Write Enabled。", this);
            enabled = false;
            return;
        }

        vertices = mesh.vertices;
        int vertexCount = vertices.Length;

        colors = new Color32[vertexCount];
        temperatures = new float[vertexCount];

        // 初始状态：温度全为 0，颜色全为白色
        for (int i = 0; i < vertexCount; i++)
        {
            temperatures[i] = 0f;
            colors[i] = middleColor;
        }

        mesh.colors32 = colors;
    }

    void Update()
    {
        if (dryers.Count == 0 || mesh == null) return;

        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        bool changed = false;

        // 1. 遍历所有顶点
        for (int i = 0; i < vertices.Length; i++)
        {
            float totalDeltaTemp = 0f;
            Vector3 vertexWorldPos = transform.TransformPoint(vertices[i]);

            // 2. 计算来自所有吹风机的影响
            foreach (var dryer in dryers)
            {
                if (dryer == null || dryer.CurrentNozzle == null) continue;

                // 计算顶点到“当前风口”（热风口或进风口）的距离
                float dist = Vector3.Distance(vertexWorldPos, dryer.CurrentNozzle.position);

                float t = Mathf.Clamp01(dist / baseRadius);
                float influenceRadius = baseRadius * Mathf.Lerp(0.3f, 1f, t);
                float speedMultiplier = Mathf.Lerp(maxSpeedMultiplier, minSpeedMultiplier, t);

                if (dist <= influenceRadius)
                {
                    float intensity = 1f - (dist / influenceRadius);

                    // 热风增加温度，冷风减少温度
                    float direction = dryer.IsHot ? 1f : -1f;
                    totalDeltaTemp += intensity * speedMultiplier * direction;
                }
            }

            // 3. 应用温度变化
            if (Mathf.Abs(totalDeltaTemp) > 0.001f)
            {
                temperatures[i] = Mathf.Clamp(temperatures[i] + totalDeltaTemp * Time.deltaTime * updateInterval, -1f, 1f);
            }

            // 4. 根据温度计算颜色
            float currentTemp = temperatures[i];
            Color32 targetColor;

            if (currentTemp >= 0f)
                targetColor = Color32.Lerp(middleColor, hotColor, currentTemp);
            else
                targetColor = Color32.Lerp(middleColor, coldColor, -currentTemp);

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
}