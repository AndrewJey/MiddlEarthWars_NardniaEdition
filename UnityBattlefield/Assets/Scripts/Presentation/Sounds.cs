using System;
using System.Collections.Generic;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Plays the sound effects of Resources/Sounds by name. Tools/make_sounds.py makes the files.</summary>
    public sealed class Sounds : MonoBehaviour
    {
        public const string Miss = "miss";
        public const string Advance = "advance";
        public const string Retreat = "retreat";

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioSource _source;

        public event Action<string> Played;

        public void Initialize(float volume)
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.volume = volume;
            foreach (var clip in Resources.LoadAll<AudioClip>("Sounds"))
            {
                _clips[clip.name] = clip;
            }
        }

        public void Play(string sound)
        {
            _source.PlayOneShot(_clips[sound]);
            Played?.Invoke(sound);
        }
    }
}
