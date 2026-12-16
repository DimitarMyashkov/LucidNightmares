using System;
using System.Collections.Generic;
using UnityEngine;

namespace LucidNightmares.Game
{
    public enum Sfx { Click, Draw, Summon, Spell, Trap, Attack, Damage, Heal, Destroy, Win, Lose, Door, Pickup, Tarot }

    /// <summary>Drag your tracks and sounds into the empty slots. No code changes are needed.</summary>
    [CreateAssetMenu(menuName = "Lucid Nightmares/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            [Tooltip("A scene name, or an act's duel music key.")] public string key;
            public AudioClip clip;
        }

        [Serializable]
        public class Effect
        {
            public Sfx sfx;
            public AudioClip clip;
        }

        public List<Track> music = new List<Track>();
        public List<Effect> effects = new List<Effect>();

        public AudioClip Music(string key) => music.Find(t => t.key == key)?.clip;

        public AudioClip Sound(Sfx sfx) => effects.Find(e => e.sfx == sfx)?.clip;
    }
}
