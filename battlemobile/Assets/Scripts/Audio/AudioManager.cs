using UnityEngine;

namespace BR
{
    /// <summary>音频播放：2D 提示音 + 3D 空间音效（对象池）+ 跳伞风声循环。</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;

        AudioSource _ui;
        AudioSource[] _pool;
        int _poolIdx;
        AudioSource _wind;

        void Awake()
        {
            Instance = this;

            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false;
            _ui.spatialBlend = 0f;
            _ui.volume = 0.9f;

            _pool = new AudioSource[16];
            for (int i = 0; i < _pool.Length; i++)
            {
                // 每个 3D 音源独立子物体，避免改 transform.position 影响根节点
                var child = new GameObject("Sfx3D_" + i);
                child.transform.SetParent(transform, false);
                var s = child.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 8f;
                s.maxDistance = 180f;
                s.dopplerLevel = 0f;
                _pool[i] = s;
            }

            _wind = gameObject.AddComponent<AudioSource>();
            _wind.clip = ProceduralAudio.Get("wind_loop");
            _wind.loop = true;
            _wind.spatialBlend = 0f;
            _wind.volume = 0f;
            _wind.playOnAwake = false;
            if (_wind.clip != null) _wind.Play();
        }

        public static AudioClip GetClip(string id)
        {
            return ProceduralAudio.Get(id);
        }

        public static void Play2D(string id, float volume = 1f)
        {
            if (Instance == null) return;
            var clip = ProceduralAudio.Get(id);
            if (clip == null) return;
            Instance._ui.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public static void Play3D(string id, Vector3 pos, float volume = 1f)
        {
            if (Instance == null) return;
            var clip = ProceduralAudio.Get(id);
            if (clip == null) return;
            var s = Instance._pool[Instance._poolIdx];
            Instance._poolIdx = (Instance._poolIdx + 1) % Instance._pool.Length;
            s.transform.position = pos;
            s.volume = Mathf.Clamp01(volume);
            s.clip = clip;
            s.Play();
        }

        public static void SetWind(bool on)
        {
            if (Instance == null || Instance._wind == null) return;
            Instance._wind.volume = Mathf.MoveTowards(Instance._wind.volume, on ? 0.45f : 0f, Time.deltaTime * 2.5f);
        }
    }
}
