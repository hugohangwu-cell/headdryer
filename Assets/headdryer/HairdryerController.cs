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
    private Quaternion initialRootRotation;

    void Start()
    {
        initialRootRotation = dryerRoot != null ? dryerRoot.localRotation : Quaternion.identity;
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        UpdateParticleColors();
        SetMode(false); // 默认冷风
        if (colorMenuUI != null) colorMenuUI.SetActive(false); // 开局隐藏菜单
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
            }
            else if (pressed && triggerPressedLastFrame) // 持续按住
            {
                triggerHoldTime += Time.deltaTime;
                if (triggerHoldTime > 0.5f && !isMenuOpen) // 长按 0.5 秒开菜单
                {
                    ToggleMenu(true);
                }
            }
            else if (!pressed && triggerPressedLastFrame) // 松开瞬间
            {
                // 短按且菜单未开，才切换模式
                if (triggerHoldTime < 0.5f && !isMenuOpen)
                {
                    SetMode(!isHotMode);
                }
                triggerHoldTime = 0f;
            }
            triggerPressedLastFrame = pressed;
        }
    }

    void ToggleMenu(bool open)
    {
        isMenuOpen = open;
        if (colorMenuUI != null) colorMenuUI.SetActive(open);

        // 打开菜单时，根据当前模式显示对应面板
        if (open) UpdateMenuUI();
    }

    // 新增方法：根据冷热模式更新 UI 面板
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

        // 如果菜单当前开着，切换模式时也要把面板跟着换掉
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