using System.Collections.Generic;
using UnityEngine;

namespace BalconyDefense
{
    /// <summary>音频管理：加载 Resources/Audio 下程序合成音效，2D/3D 播放 + 音高随机 + 背景音乐。</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfx2d, musicSrc;
        readonly List<AudioSource> pool3d = new List<AudioSource>();
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();

        void Awake()
        {
            I = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            sfx2d = gameObject.AddComponent<AudioSource>();
            sfx2d.spatialBlend = 0f;
            sfx2d.volume = 0.7f;
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.spatialBlend = 0f;
            musicSrc.loop = true;
            musicSrc.volume = 0.3f;
        }
        void OnDestroy() { if (I == this) I = null; }

        void Start() { PlayMusic(); }

        public void PlayMusic()
        {
            if (clips.TryGetValue("music", out var c)) { musicSrc.clip = c; musicSrc.Play(); }
        }

        public bool IsPlaying(string name) { return sfx2d.isPlaying && sfx2d.clip != null && sfx2d.clip.name == name; }

        /// <summary>2D 播放（枪声、UI）。同名音效 30ms 内去重防爆音。</summary>
        public void Play(string name, float volume = 1f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var t) && now - t < 0.03f) return;
            lastPlay[name] = now;
            sfx2d.pitch = Random.Range(0.94f, 1.06f);
            sfx2d.PlayOneShot(c, volume);
        }

        /// <summary>3D 定位播放（僵尸、爆炸）。</summary>
        public void PlayAt(string name, Vector3 pos, float volume = 0.8f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            AudioSource s = null;
            foreach (var p in pool3d) if (p != null && !p.isPlaying) { s = p; break; }
            if (s == null)
            {
                var go = new GameObject("sfx3d");
                go.transform.SetParent(transform, false);
                s = go.AddComponent<AudioSource>();
                s.spatialBlend = 1f;
                s.maxDistance = 60f;
                s.rolloffMode = AudioRolloffMode.Linear;
                pool3d.Add(s);
            }
            s.transform.position = pos;
            s.pitch = Random.Range(0.9f, 1.12f);
            s.PlayOneShot(c, volume);
        }
    }
}
