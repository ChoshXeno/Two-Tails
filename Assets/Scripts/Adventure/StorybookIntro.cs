using System;
using TMPro;
using UnityEngine;

namespace TwoTails.Adventure
{
    [CreateAssetMenu(menuName = "Two Tails/Storybook Intro")]
    public sealed class StorybookIntro : ScriptableObject
    {
        public enum Speaker { Narrator, Fox, Monkey }

        [Serializable]
        public sealed class Dialogue
        {
            public Speaker speaker;
            [TextArea] public string text;
        }

        [Serializable]
        public sealed class Panel
        {
            public string pageId;
            public Texture2D illustration;
            public Speaker speaker;
            [TextArea] public string caption;
            public Dialogue[] dialogue;
            public AudioClip audio;
            public AudioClip ambience;
            [Min(0)] public float fadeOverride;

            public int EntryCount => Mathf.Max(1, dialogue?.Length ?? 0);
        }

        public Panel[] panels;
        public TMP_FontAsset font;
        [Min(.01f)] public float fadeDuration = .7f;
        [Min(.01f)] public float textFadeDuration = .25f;
        [Min(.05f)] public float minimumInputInterval = .2f;
        [Min(.01f)] public float finalFadeDuration = 1f;
        [Min(.01f)] public float chapterDuration = 3f;
        public string destinationScene;
        public string onlineDestinationScene;
        public AudioClip music;
        public AudioClip pageTurn;
        public AudioClip chapterMusic;

        public float FadeFor(int index) => index >= 0 && index < panels.Length && panels[index].fadeOverride > 0
            ? panels[index].fadeOverride : Mathf.Max(.01f, fadeDuration);
    }
}
