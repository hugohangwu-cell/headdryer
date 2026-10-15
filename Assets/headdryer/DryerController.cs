using UnityEngine;
using UnityEngine.XR;

public class DryerController : MonoBehaviour
{
    public MeshColorController meshCtrl; // 把 TargetModel 拖进来

    private InputDevice rightHand;

    void Update()
    {
        if (meshCtrl == null) return;

        if (!rightHand.isValid)
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (rightHand.isValid &&
            rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            meshCtrl.SetHotMode(pressed);   // 扳机按下 → 热风，松开 → 冷风
        }
        else
        {
            meshCtrl.SetHotMode(false);     // 手柄无效时默认冷风
        }
    }
}