using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class ColorMenuButton : MonoBehaviour
{
    public HairdryerController targetDryer; // 把这把吹风机拖进来
    public bool isHotColorButton = true;    // 这个按钮是调热风还是冷风
    public Color buttonColor = Color.red;   // 这个按钮代表的颜色

    void Start()
    {
        // 自动把按钮背景设成它代表的颜色，方便识别
        var img = GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.color = buttonColor;

        // 绑定点击事件
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (targetDryer == null) return;

        if (isHotColorButton)
            targetDryer.SetHotColor(buttonColor);
        else
            targetDryer.SetColdColor(buttonColor);
    }
}