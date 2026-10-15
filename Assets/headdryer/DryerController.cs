using System.Diagnostics;
using UnityEngine;
using UnityEngine.XR;

public class DryerController : MonoBehaviour
{
    public MeshColorController meshCtrl; // take TargetModel

    private InputDevice leftHand;
    private InputDevice rightHand;

    // memorize state of the trigger
    private bool leftTriggerPressedLastFrame = false;
    private bool rightTriggerPressedLastFrame = false;

    void Update()
    {
        if (meshCtrl == null) return;

        // initial left and right
        if (!leftHand.isValid)
            leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (!rightHand.isValid)
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool leftPressed = false;
        bool rightPressed = false;

        // read valid
        if (leftHand.isValid)
            leftHand.TryGetFeatureValue(CommonUsages.triggerButton, out leftPressed);

        if (rightHand.isValid)
            rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out rightPressed);

        // check press or not
        bool toggleMode = false;

        if (leftPressed && !leftTriggerPressedLastFrame)
            toggleMode = true;  // left press

        if (rightPressed && !rightTriggerPressedLastFrame)
            toggleMode = true;  // right press

        // change the mode
        if (toggleMode)
        {
       
            meshCtrl.SetHotMode(!meshCtrl.isHotMode);

            UnityEngine.Debug.Log($"mode change: {(meshCtrl.isHotMode ? "hot wind" : "cold wind")}");
        }

        // memorise state
        leftTriggerPressedLastFrame = leftPressed;
        rightTriggerPressedLastFrame = rightPressed;
    }
}