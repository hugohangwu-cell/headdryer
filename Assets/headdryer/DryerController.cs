using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.XR;

public class DryerController : MonoBehaviour
{
    [Header("Target Models")]
    //list to the model
    public List<MeshColorController> meshCtrls = new List<MeshColorController>();

    [Header("Particle Effects")]
    public ParticleSystem hotParticles;  // red wind particle
    public ParticleSystem coldParticles; // blue wind particle

    private InputDevice leftHand;
    private InputDevice rightHand;
    private bool leftTriggerPressedLastFrame = false;
    private bool rightTriggerPressedLastFrame = false;

    void Awake()
    {
        // stop all the particle
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Start()
    {
        // initial particle
        UpdateParticleEffects();
    }

    void Update()
    {
        if (meshCtrls.Count == 0) return;

        // initial left right
        if (!leftHand.isValid)
            leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (!rightHand.isValid)
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool leftPressed = false;
        bool rightPressed = false;

        if (leftHand.isValid)
            leftHand.TryGetFeatureValue(CommonUsages.triggerButton, out leftPressed);
        if (rightHand.isValid)
            rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out rightPressed);

        // check trigger
        bool toggleMode = false;
        if (leftPressed && !leftTriggerPressedLastFrame) toggleMode = true;
        if (rightPressed && !rightTriggerPressedLastFrame) toggleMode = true;

        if (toggleMode)
        {
            // get mode
            bool newHotMode = !meshCtrls[0].isHotMode;

            // foreach list
            foreach (var ctrl in meshCtrls)
            {
                ctrl.SetHotMode(newHotMode);
            }

            // change particle
            UpdateParticleEffects();

            UnityEngine.Debug.Log($"模式已切换: {(newHotMode ? "热风 (红)" : "冷风 (蓝)")}");
        }

        leftTriggerPressedLastFrame = leftPressed;
        rightTriggerPressedLastFrame = rightPressed;
    }

    void UpdateParticleEffects()
    {
        // check hot or cold
        bool isHot = meshCtrls.Count > 0 && meshCtrls[0].isHotMode;

        if (isHot)
        {
            if (coldParticles != null) coldParticles.Stop();
            if (hotParticles != null) hotParticles.Play();
        }
        else
        {
            if (hotParticles != null) hotParticles.Stop();
            if (coldParticles != null) coldParticles.Play();
        }
    }
}