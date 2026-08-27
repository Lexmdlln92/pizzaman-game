using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Audio;

public class MenuOptions : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer; // Reference to the AudioMixer component
public void Fullscreen(bool fullscreen)
{
    Screen.fullScreen = fullscreen; 
}
public void ChangeVolume(float volumen)
{
    audioMixer.SetFloat("Volumen", volumen); // Set the volume parameter in the AudioMixer
}
public void ChangeQuality(int index)
{
    QualitySettings.SetQualityLevel(index); // Set the quality level based on the selected index
}
}