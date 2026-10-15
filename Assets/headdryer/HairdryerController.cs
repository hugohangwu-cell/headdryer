using UnityEngine;
using UnityEngine.XR;

public class HairdryerController : MonoBehaviour
{
    public enum HandType { Left, Right }
    public HandType handType = HandType.Right;

    [Header("References")]
    public Transform dryerRoot;
    public Transform hotNozzle;
    public Transform coldNozzle;
    public ParticleSystem hotParticles;
    public ParticleSystem coldParticles;

    [Header("Menu UI")]
    public GameObject colorMenuUI;       // 整个菜单的根节点
    public GameObject hotColorPanel;     // 热风调色面板
    public GameObject coldColorPanel;    // 冷风调色面板

    [Header("Menu Settings")]
    public float menuDistance = 0.5f;    // 菜单出现在手柄前方多远（米）
    public float menuVerticalOffset = -0.1f; // 菜单稍微向下偏移，方便看

    [Header("State")]
    public bool isHotMode = false;

    [Header("Custom Colors")]
    public Color hotColor = new Color(1f, 0.2f, 0f);
    public Color coldColor = new Color(0.2f, 0.6f, 1f);

    public Transform CurrentNozzle => isHotMode ? hotNozzle : coldNozzle;
    public bool IsHot => isHotMode;

    private InputDevice handDevice;
    private bool triggerPressedLastFrame = false;
    private float triggerHoldTime = 0f;
    private bool isMenuOpen = false;
    private bool menuActionTriggered = false; // 防止长按一直触发开/关
    private Quaternion initialRootRotation;

    void Start()
    {
        initialRootRotation = dryerRoot != null ? dryerRoot.localRotation : Quaternion.identity;
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        UpdateParticleColors();
        SetMode(false); // 默认冷风

        // 【关键修正1】让菜单脱离手柄，成为场景中独立存在的物体
        if (colorMenuUI != null)
        {
            colorMenuUI.transform.SetParent(null); // 解除父子关系
            colorMenuUI.SetActive(false);          // 开局隐藏
        }
    }

    void Update()
    {
        XRNode node = (handType == HandType.Left) ? XRNode.LeftHand : XRNode.RightHand;
        if (!handDevice.isValid) handDevice = InputDevices.GetDeviceAtXRNode(node);
        if (!handDevice.isValid) return;

        if (handDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            if (pressed && !triggerPressedLastFrame) // 按下瞬间
            {
                triggerHoldTime = 0f;
                menuActionTriggered = false;
            }
            else if (pressed && triggerPressedLastFrame) // 持续按住
            {
                triggerHoldTime += Time.deltaTime;

                // 长按 0.5 秒触发开/关菜单
                if (triggerHoldTime > 0.5f && !menuActionTriggered)
                {
                    menuActionTriggered = true;
                    ToggleMenu(!isMenuOpen); // 开着就关，关着就开
                }
            }
            else if (!pressed && triggerPressedLastFrame) // 松开瞬间
            {
                // 如果没到长按时间，且菜单没开，则是短按，切换模式
                if (triggerHoldTime < 0.5f && !isMenuOpen)
                {
                    SetMode(!isHotMode);
                }
                triggerHoldTime = 0f;
            }
            triggerPressedLastFrame = pressed;
        }

        // 【关键修正2】增加 B 键 / Y 键快捷关闭菜单的功能
        if (handDevice.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondaryPressed))
        {
            if (secondaryPressed && isMenuOpen)
            {
                ToggleMenu(false);
            }
        }
    }

    void ToggleMenu(bool open)
    {
        isMenuOpen = open;

        if (colorMenuUI != null)
        {
            colorMenuUI.SetActive(open);

            if (open)
            {
                // 获取玩家头部（摄像机）的位置和朝向
                Transform head = Camera.main.transform;

                // 把菜单放在手柄前方一点，但朝向完全基于玩家的视线
                Vector3 spawnPos = transform.position + head.forward * menuDistance;
                spawnPos += Vector3.up * menuVerticalOffset; // 世界空间向下偏移，不再用手柄的up

                colorMenuUI.transform.position = spawnPos;

                // 计算菜单到玩家的方向（忽略Y轴，避免菜单前后倾斜）
                Vector3 lookDir = colorMenuUI.transform.position - head.position;
                lookDir.y = 0; // 强制水平朝向

                if (lookDir != Vector3.zero)
                {
                    // 让菜单正面朝向玩家
                    colorMenuUI.transform.rotation = Quaternion.LookRotation(lookDir);
                    // Canvas 的正面通常背对摄像机，所以旋转180度修正
                    colorMenuUI.transform.Rotate(0, 180, 0);
                }

                UpdateMenuUI();
            }
        }
    }

    void UpdateMenuUI()
    {
        if (hotColorPanel != null) hotColorPanel.SetActive(isHotMode);
        if (coldColorPanel != null) coldColorPanel.SetActive(!isHotMode);
    }

    void SetMode(bool hot)
    {
        isHotMode = hot;
        if (dryerRoot != null)
            dryerRoot.localRotation = hot ? initialRootRotation : initialRootRotation * Quaternion.Euler(0, 180, 0);

        if (hot)
        {
            if (coldParticles != null) coldParticles.Stop();
            if (hotParticles != null) hotParticles.Play();
        }
        else
        {
            if (hotParticles != null) hotParticles.Stop();
            if (coldParticles != null) coldParticles.Play();
        }

        if (isMenuOpen) UpdateMenuUI();
    }

    public void SetHotColor(Color newColor)
    {
        hotColor = newColor;
        UpdateParticleColors();
    }

    public void SetColdColor(Color newColor)
    {
        coldColor = newColor;
        UpdateParticleColors();
    }

    void UpdateParticleColors()
    {
        if (hotParticles != null)
        {
            var main = hotParticles.main;
            main.startColor = hotColor;
        }
        if (coldParticles != null)
        {
            var main = coldParticles.main;
            main.startColor = coldColor;
        }
    }
}