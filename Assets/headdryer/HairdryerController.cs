using System.Diagnostics;
using UnityEngine;
using UnityEngine.XR;

public class HairdryerController : MonoBehaviour
{
    public enum HandType { Left, Right }
    public HandType handType = HandType.Right; // left or right

    [Header("References")]
    public Transform dryerRoot;           // 需要旋转180度的根节点（拖 LeftHairdryer 自身）
    public Transform hotNozzle;           // 热风口位置
    public Transform coldNozzle;          // 冷风口位置
    public ParticleSystem hotParticles;   // 热风粒子
    public ParticleSystem coldParticles;  // 冷风粒子

    [Header("State")]
    public bool isHotMode = false;        // 当前是否热风

    // 供模型读取的公共属性
    public Transform CurrentNozzle => isHotMode ? hotNozzle : coldNozzle;
    public bool IsHot => isHotMode;

    private InputDevice handDevice;
    private bool triggerPressedLastFrame = false;
    private Quaternion initialRootRotation;

    void Start()
    {
        // 记录初始旋转（热风状态）
        initialRootRotation = dryerRoot != null ? dryerRoot.localRotation : Quaternion.identity;

        // 强制初始化粒子状态
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 默认开启冷风（进风口朝前）
        SetMode(false);
    }

    void Update()
    {
        // 根据左右手获取对应的 XR 设备
        XRNode node = (handType == HandType.Left) ? XRNode.LeftHand : XRNode.RightHand;

        if (!handDevice.isValid)
            handDevice = InputDevices.GetDeviceAtXRNode(node);

        if (!handDevice.isValid) return;

        // 读取扳机键
        if (handDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            // 边沿检测：按下瞬间切换
            if (pressed && !triggerPressedLastFrame)
            {
                SetMode(!isHotMode);
            }
            triggerPressedLastFrame = pressed;
        }
    }

    void SetMode(bool hot)
    {
        isHotMode = hot;

        // 1. 旋转模型 180 度
        if (dryerRoot != null)
        {
            // 如果是热风，恢复初始旋转；如果是冷风，绕 Y 轴旋转 180 度
            dryerRoot.localRotation = hot ? initialRootRotation : initialRootRotation * Quaternion.Euler(0, 180, 0);
        }

        // 2. 切换粒子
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

        UnityEngine.Debug.Log($"{gameObject.name} 切换为: {(hot ? "热风 (出风口)" : "冷风 (进风口)")}");
    }
}