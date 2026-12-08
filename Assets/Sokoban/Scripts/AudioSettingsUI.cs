using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider sfxSlider;

    private const string MasterKey = "MasterVolume";
    private const string SfxKey = "SFXVolume";

    private void Start()
    {
        float master = PlayerPrefs.GetFloat(MasterKey, 1f);
        float sfx = PlayerPrefs.GetFloat(SfxKey, 1f);

        masterSlider.SetValueWithoutNotify(master);
        sfxSlider.SetValueWithoutNotify(sfx);

        masterSlider.onValueChanged.AddListener(SetMasterVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);

        ApplyVolume("MasterVolume", master);
        ApplyVolume("SFXVolume", sfx);
    }

    public void SetMasterVolume(float value)
    {
        ApplyVolume("MasterVolume", value);
        PlayerPrefs.SetFloat(MasterKey, value);
    }

    public void SetSFXVolume(float value)
    {
        ApplyVolume("SFXVolume", value);
        PlayerPrefs.SetFloat(SfxKey, value);
    }

    private void ApplyVolume(string parameterName, float value)
    {
        float decibels = value <= 0.0001f
            ? -80f
            : Mathf.Log10(value) * 20f;

        mixer.SetFloat(parameterName, decibels);
    }

    private void OnDestroy()
    {
        if (masterSlider != null)
            masterSlider.onValueChanged.RemoveListener(SetMasterVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);

        PlayerPrefs.Save();
    }
}