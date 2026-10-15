using System.Diagnostics;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshColorController : MonoBehaviour
{
    [Header("Heat Source")]
    public Transform heatSource;          // 把 Nozzle 空物体拖进来
    public bool isHotMode = false;        // 由 DryerController 控制

    [Header("Effect Settings")]
    public float baseRadius = 0.5f;       // 基础影响半径（米）
    public float maxSpeedMultiplier = 3f; // 最近处的速度倍率
    public float minSpeedMultiplier = 0.5f; // 最远处的速度倍率
    public float recoverySpeed = 0.5f;    // 离开热源后的恢复速度
    public int updateInterval = 2;        // 每 N 帧更新一次，提高性能

    [Header("Colors")]
    public Color32 hotColor = new Color32(255, 50, 0, 255);   // 热风 → 红
    public Color32 coldColor = new Color32(50, 150, 255, 255); // 冷风 → 蓝

    private Mesh mesh;
    private Vector3[] vertices;
    private Color32[] colors;
    private Color32[] baseColors;
    private int frameCounter;

    void Start()
    {
        var meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        // 检查 Mesh 是否可读
        if (!mesh.isReadable)
        {
            UnityEngine.Debug.LogError($"Mesh on {gameObject.name} is not readable. 请在模型导入设置中勾选 Read/Write Enabled。", this);
            enabled = false;
            return;
        }

        vertices = mesh.vertices;
        int vertexCount = vertices.Length;

        // 获取或生成基准顶点色
        var originalColors = mesh.colors32;
        if (originalColors != null && originalColors.Length == vertexCount)
        {
            baseColors = originalColors;
        }
        else
        {
            baseColors = new Color32[vertexCount];
            for (int i = 0; i < vertexCount; i++)
                baseColors[i] = new Color32(255, 255, 255, 255);
        }

        colors = new Color32[vertexCount];
        System.Array.Copy(baseColors, colors, vertexCount);
        mesh.colors32 = colors;
    }

    void Update()
    {
        if (heatSource == null || mesh == null) return;

        frameCounter++;
        if (frameCounter % updateInterval != 0) return;

        Vector3 heatPosLocal = transform.InverseTransformPoint(heatSource.position);
        bool changed = false;

        for (int i = 0; i < vertices.Length; i++)
        {
            float dist = Vector3.Distance(vertices[i], heatPosLocal);

            // 距离越近，影响半径越小，速度越快
            float t = Mathf.Clamp01(dist / baseRadius);
            float influenceRadius = baseRadius * Mathf.Lerp(0.3f, 1f, t);
            float speedMultiplier = Mathf.Lerp(maxSpeedMultiplier, minSpeedMultiplier, t);

            if (dist <= influenceRadius)
            {
                float intensity = 1f - (dist / influenceRadius);
                Color32 target = isHotMode ? hotColor : coldColor;
                float lerpFactor = Mathf.Clamp01(intensity * speedMultiplier * Time.deltaTime * updateInterval);
                Color32 newColor = Color32.Lerp(colors[i], target, lerpFactor);

                if (!ColorsEqual(colors[i], newColor))
                {
                    colors[i] = newColor;
                    changed = true;
                }
            }
            else
            {
                // 恢复基准色
                float lerpFactor = Mathf.Clamp01(recoverySpeed * Time.deltaTime * updateInterval);
                Color32 newColor = Color32.Lerp(colors[i], baseColors[i], lerpFactor);
                if (!ColorsEqual(colors[i], newColor))
                {
                    colors[i] = newColor;
                    changed = true;
                }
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