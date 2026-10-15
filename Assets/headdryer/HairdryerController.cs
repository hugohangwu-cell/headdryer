using System.Diagnostics;
using UnityEngine;
using UnityEngine.XR;

public class HairdryerController : MonoBehaviour
{
    public enum HandType { Left, Right }
    public HandType handType = HandType.Right; // left or right

    [Header("References")]
    public Transform dryerRoot;           // rotation 180
    public Transform hotNozzle;           // position hot wind
    public Transform coldNozzle;          // position cold wind
    public ParticleSystem hotParticles;   // particle hot
    public ParticleSystem coldParticles;  // particle cold

    [Header("State")]
    public bool isHotMode = false;        // check is hot or not

    // read model
    public Transform CurrentNozzle => isHotMode ? hotNozzle : coldNozzle;
    public bool IsHot => isHotMode;

    private InputDevice handDevice;
    private bool triggerPressedLastFrame = false;
    private Quaternion initialRootRotation;

    void Start()
    {
        // memorize rotation initial
        initialRootRotation = dryerRoot != null ? dryerRoot.localRotation : Quaternion.identity;

        // stop particle
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // initial cold wind
        SetMode(false);
    }

    void Update()
    {
        // take machine from hands
        XRNode node = (handType == HandType.Left) ? XRNode.LeftHand : XRNode.RightHand;

        if (!handDevice.isValid)
            handDevice = InputDevices.GetDeviceAtXRNode(node);

        if (!handDevice.isValid) return;

        // read trigger
        if (handDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            // press change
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

        // 1. rotate 180
        if (dryerRoot != null)
        {
            // hot change to initial , cold rotate 180
            dryerRoot.localRotation = hot ? initialRootRotation : initialRootRotation * Quaternion.Euler(0, 180, 0);
        }

        // 2. change particle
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

        UnityEngine.Debug.Log($"{gameObject.name} change: {(hot ? "hott wind" : "cold wind")}");
    }
}