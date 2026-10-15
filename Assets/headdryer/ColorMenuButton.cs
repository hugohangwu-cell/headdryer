using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class ColorMenuButton : MonoBehaviour
{
    public HairdryerController targetDryer; // 把这把吹风机拖进来
    public bool isHotColorButton = true;    // 这个按钮是调热风还是冷风
    public Color buttonColor = Color.red;   // 这个按钮代表的颜色
    public UnityEngine.UI.Text feedbackText;               // 可选：拖一个文字UI进来显示“已选中”

    private UnityEngine.UI.Button button;
    private UnityEngine.UI.Image image;

    void Start()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        image = GetComponent<UnityEngine.UI.Image>();

        if (image != null) image.color = buttonColor;
        if (button != null) button.onClick.AddListener(OnClick);

        if (feedbackText != null) feedbackText.text = ""; // 清空初始文字
    }

    void OnClick()
    {
        UnityEngine.Debug.Log($"[ColorMenuButton] press button: {gameObject.name}, headdryer: {(targetDryer != null ? targetDryer.name : "no")}");

        if (targetDryer == null)
        {
            UnityEngine.Debug.LogError($"[ColorMenuButton] button {gameObject.name} no headdryer！", this);
            return;
        }

        if (isHotColorButton)
            targetDryer.SetHotColor(buttonColor);
        else
            targetDryer.SetColdColor(buttonColor);

        // 视觉反馈：让按钮闪一下白，并在文字上提示
        if (feedbackText != null)
            feedbackText.text = $"already chosse: {gameObject.name}";

        StartCoroutine(FlashButton());
    }

    System.Collections.IEnumerator FlashButton()
    {
        Color originalColor = image.color;
        image.color = Color.white;
        yield return new WaitForSeconds(0.15f);
        image.color = originalColor;
    }
}