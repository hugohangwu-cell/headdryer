using System.Collections;
using System.Diagnostics;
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
    public GameObject colorMenuUI;
    public GameObject hotColorPanel;
    public GameObject coldColorPanel;

    [Header("Menu Settings")]
    public float menuDistance = 0.5f;
    public float menuVerticalOffset = -0.1f;

    [Header("Audio Effects")]
    public AudioSource audioSource;
    public AudioClip loopClip;
    public AudioClip clickClip;
    [Range(0f, 1f)]
    public float volume = 0.8f;
    [Range(0f, 2f)]
    public float fadeDuration = 0.3f;

    [Header("State")]
    public bool isHotMode = false;
    public bool isActive = false;   // check is work or not

    [Header("Custom Colors")]
    public Color hotColor = new Color(1f, 0.2f, 0f);
    public Color coldColor = new Color(0.2f, 0.6f, 1f);

    public Transform CurrentNozzle => isHotMode ? hotNozzle : coldNozzle;
    public bool IsHot => isHotMode;
    public bool IsWorking => isActive;

    private InputDevice handDevice;
    private bool triggerPressedLastFrame = false;
    private bool gripPressedLastFrame = false;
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
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // Force 2D sound for Meta Link compatibility
            audioSource.mute = false;
            audioSource.volume = volume;
        }

        UpdateParticleColors();
        isActive = false; // Force OFF at start
        SetMode(true); // hot initial (pointing straight)
        UpdateParticleAndAudioState(); // state for particle and audio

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

        //control stop/start
        if (handDevice.TryGetFeatureValue(CommonUsages.gripButton, out bool gripPressed))
        {
            if (gripPressed && !gripPressedLastFrame)
            {
                isActive = !isActive; 
                if (clickClip != null)
                {
                    audioSource.PlayOneShot(clickClip, volume);
                }
                UpdateParticleAndAudioState();
                UnityEngine.Debug.Log($"{gameObject.name} state: {(isActive ? "start" : "stop")}");
            }
            gripPressedLastFrame = gripPressed;
        }

        // control change mode and menu
        if (handDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed))
        {
            if (pressed && !triggerPressedLastFrame)
            {
                triggerHoldTime = 0f;
                menuActionTriggered = false;
            }
            else if (pressed && triggerPressedLastFrame)
            {
                triggerHoldTime += Time.deltaTime;
                if (triggerHoldTime > 0.5f && !menuActionTriggered)
                {
                    menuActionTriggered = true;
                    ToggleMenu(!isMenuOpen);
                }
            }
            else if (!pressed && triggerPressedLastFrame)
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

        UpdateParticleAndAudioState(); // update state

        if (isMenuOpen) UpdateMenuUI();
    }

    // control stop and start for particle and audio
    void UpdateParticleAndAudioState()
    {
        // particle control
        if (isActive)
        {
            if (isHotMode)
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
        else
        {
            if (hotParticles != null) hotParticles.Stop();
            if (coldParticles != null) coldParticles.Stop();
        }

        // audio control - simplified: just loop with fade
        if (audioSource == null || loopClip == null) return;

        if (isActive)
        {
            if (audioSource.clip != loopClip)
            {
                audioSource.Stop();
                audioSource.clip = loopClip;
                audioSource.loop = true;
                audioSource.volume = 0f; // Start at 0 for fade in
            }
            if (!audioSource.isPlaying)
            {
                audioSource.enabled = true;
                audioSource.mute = false;
                audioSource.Play();
                StartCoroutine(FadeIn());
            }
        }
        else
        {
            if (audioSource.isPlaying)
            {
                StartCoroutine(FadeOut());
            }
        }
    }

    IEnumerator FadeIn()
    {
        float startVolume = 0f;
        float endVolume = volume;
        float elapsed = 0f;

        audioSource.volume = startVolume;

        while (elapsed < fadeDuration && isActive)
        {
            audioSource.volume = Mathf.Lerp(startVolume, endVolume, elapsed / fadeDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        audioSource.volume = endVolume;
    }

    IEnumerator FadeOut()
    {
        float startVolume = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeDuration && !isActive)
        {
            audioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = startVolume; // Reset for next use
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