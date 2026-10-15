using UnityEngine;
using UnityEngine.XR;

public class DryerController : MonoBehaviour
{
    public MeshColorController meshCtrl; // 把 TargetModel 拖进来

    private InputDevice leftHand;
    private InputDevice rightHand;

    void Update()
    {
        if (meshCtrl == null) return;

        // 初始化左右手设备
        if (!leftHand.isValid)
            leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (!rightHand.isValid)
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool leftPressed = false;
        bool rightPressed = false;

        // 检查左手扳机
        if (leftHand.isValid)
            leftHand.TryGetFeatureValue(CommonUsages.triggerButton, out leftPressed);

        // 检查右手扳机
        if (rightHand.isValid)
            rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out rightPressed);

        // 只要任意一只手按下扳机，就开启热风（反之松开则是冷风）
        meshCtrl.SetHotMode(leftPressed || rightPressed);
    }
}