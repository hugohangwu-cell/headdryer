using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;
using static System.Net.Mime.MediaTypeNames;

public class ColorMenuButton : MonoBehaviour
{
    public HairdryerController targetDryer; // headdryer
    public bool isHotColorButton = true;    // hot or cold
    public Color buttonColor = Color.red;   // button color
    public UnityEngine.UI.Text feedbackText;

    private UnityEngine.UI.Button button;
    private UnityEngine.UI.Image image;

    void Start()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        image = GetComponent<UnityEngine.UI.Image>();

        if (image != null) image.color = buttonColor;
        if (button != null) button.onClick.AddListener(OnClick);

        if (feedbackText != null) feedbackText.text = ""; // delete text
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

        // feedback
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