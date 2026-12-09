using UnityEngine;
using UnityEngine.Audio;

namespace TwoTails.Adventure
{
    [CreateAssetMenu(menuName = "Two Tails/Adventure Audio")]
    public sealed class AdventureAudio : ScriptableObject
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup music, sfx;
        private static readonly string[] Parameters = { "MasterVolume", "MusicVolume", "SFXVolume" };

        public AudioMixerGroup Music => music;
        public AudioMixerGroup Sfx => sfx;
        public float GetVolume(int channel) => PlayerPrefs.GetFloat("TwoTails.Audio." + Parameters[channel], 100f);

        public void ApplySaved()
        {
            for (int channel = 0; channel < Parameters.Length; channel++)
                Apply(channel, GetVolume(channel));
        }

        public void SetVolume(int channel, float value)
        {
            value = Mathf.Clamp(value, 0, 100);
            PlayerPrefs.SetFloat("TwoTails.Audio." + Parameters[channel], value);
            Apply(channel, value);
        }

        private void Apply(int channel, float value)
        {
            if (mixer != null)
                mixer.SetFloat(Parameters[channel], value <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(value / 100f)));
        }
    }
}
