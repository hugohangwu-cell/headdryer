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
    public GameObject colorMenuUI;       // color menu
    public GameObject hotColorPanel;     // panel hot
    public GameObject coldColorPanel;    // panel cold

    [Header("Menu Settings")]
    public float menuDistance = 0.5f;
    public float menuVerticalOffset = -0.1f;

    [Header("Audio Effects")]
    public AudioSource audioSource;      // audio component
    public AudioClip hotAirClip;         // hot audio
    public AudioClip coldAirClip;        // cold audio
    [Range(0f, 1f)]
    public float volume = 0.8f;          // audio strength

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
    private bool menuActionTriggered = false;
    private Quaternion initialRootRotation;

    void Start()
    {
        initialRootRotation = dryerRoot != null ? dryerRoot.localRotation : Quaternion.identity;
        if (hotParticles != null) hotParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (coldParticles != null) coldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (audioSource != null)
        {
            audioSource.loop = true; // loop
            audioSource.playOnAwake = false;
        }

        UpdateParticleColors();
        SetMode(false); // initial cold

        if (colorMenuUI != null)
        {
            colorMenuUI.transform.SetParent(null);
            colorMenuUI.SetActive(false);
        }
    }

    void Update()
    {
        XRNode node = (handType == HandType.Left) ? XRNode.LeftHand : XRNode.RightHand;
        if (!handDevice.isValid) handDevice = InputDevices.GetDeviceAtXRNode(node);
        if (!handDevice.isValid) return;

        if (handDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            if (pressed && !triggerPressedLastFrame) // press
            {
                triggerHoldTime = 0f;
                menuActionTriggered = false;
            }
            else if (pressed && triggerPressedLastFrame) // long press
            {
                triggerHoldTime += Time.deltaTime;
                if (triggerHoldTime > 0.5f && !menuActionTriggered)
                {
                    menuActionTriggered = true;
                    ToggleMenu(!isMenuOpen);
                }
            }
            else if (!pressed && triggerPressedLastFrame) // no press
            {
                if (triggerHoldTime < 0.5f && !isMenuOpen)
                {
                    SetMode(!isHotMode);
                }
                triggerHoldTime = 0f;
            }
            triggerPressedLastFrame = pressed;
        }

        if (handDevice.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondaryPressed))
        {
            if (secondaryPressed && isMenuOpen) ToggleMenu(false);
        }
    }

    void ToggleMenu(bool open)
    {
        isMenuOpen = open;

        if (colorMenuUI != null)
        {
            colorMenuUI.SetActive(open);
            if (open)
            {
                Transform head = Camera.main.transform;
                Vector3 spawnPos = transform.position + head.forward * menuDistance;
                spawnPos += Vector3.up * menuVerticalOffset;
                colorMenuUI.transform.position = spawnPos;

                Vector3 lookDir = colorMenuUI.transform.position - head.position;
                lookDir.y = 0;
                if (lookDir != Vector3.zero)
                {
                    colorMenuUI.transform.rotation = Quaternion.LookRotation(lookDir);
                    colorMenuUI.transform.Rotate(0, 180, 0);
                }
                UpdateMenuUI();
            }
        }
    }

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

        // change audio
        PlayAudio(hot);

        if (isMenuOpen) UpdateMenuUI();
    }

    void PlayAudio(bool hot)
    {
        if (audioSource == null) return;

        AudioClip targetClip = hot ? hotAirClip : coldAirClip;

        
        if (audioSource.clip == targetClip && audioSource.isPlaying) return;

        if (targetClip != null)
        {
            audioSource.Stop();
            audioSource.clip = targetClip;
            audioSource.volume = volume;
            audioSource.Play();
        }
        else
        {
            audioSource.Stop(); // stop audio
        }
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