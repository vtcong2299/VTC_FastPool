using System.Collections;
using UnityEngine;

namespace Vtcong.Pool
{
    /// <summary>
    /// Tu ReturnPool object khi het lifetime, hoac khi moi particle / audio duoc chon da chay xong
    /// (dieu kien nao den truoc). Chi chay voi object lay tu VtcFastPool.GetPool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FastPoolDespawner : MonoBehaviour, IPoolable
    {
        [Tooltip("Giay. <= 0 la khong gioi han. Dung lam chot an toan cho particle/audio loop.")]
        [SerializeField] private float lifetime;

        [SerializeField] private bool useUnscaledTime;
        [SerializeField] private bool waitForParticles;
        [SerializeField] private bool waitForAudio;

        [Tooltip("Clear + Play lai moi ParticleSystem moi lan spawn.")]
        [SerializeField] private bool restartParticlesOnSpawn;

        private ParticleSystem[] _particles;
        private AudioSource[] _audios;
        private Coroutine _routine;
        // con dang cho tra ve: object bi tat (hoac parent bi tat) se chay tiep khi bat lai
        private bool _armed;
        private float _elapsed;

        private bool HasWaitCondition => waitForParticles || waitForAudio;

        private void Awake()
        {
            EnsureCached();

            if (waitForParticles && _particles.Length == 0)
                Debug.LogWarning($"[FastPoolDespawner] '{name}' bat waitForParticles nhung khong co ParticleSystem.");

            if (waitForAudio && _audios.Length == 0)
                Debug.LogWarning($"[FastPoolDespawner] '{name}' bat waitForAudio nhung khong co AudioSource.");

            if (lifetime <= 0f && !HasWaitCondition)
                Debug.LogWarning($"[FastPoolDespawner] '{name}' khong co dieu kien nao, se khong bao gio tu tra ve.");
        }

        // OnSpawn co the chay truoc Awake khi object duoc spawn duoi parent dang tat
        private void EnsureCached()
        {
            if (_particles != null) return;
            _particles = GetComponentsInChildren<ParticleSystem>(true);
            _audios = GetComponentsInChildren<AudioSource>(true);
        }

        public void OnSpawn()
        {
            EnsureCached();
            if (restartParticlesOnSpawn)
            {
                for (int i = 0; i < _particles.Length; i++)
                {
                    _particles[i].Clear(false);
                    _particles[i].Play(false);
                }
            }

            _elapsed = 0f;
            _armed = lifetime > 0f || HasWaitCondition;
            TryStartRoutine();
        }

        private void OnEnable()
        {
            TryStartRoutine();
        }

        private void OnDisable()
        {
            // Unity da dung coroutine khi object bi tat
            _routine = null;
        }

        private void TryStartRoutine()
        {
            // StartCoroutine loi khi object chua active trong hierarchy (vd spawn duoi parent dang tat): doi OnEnable
            if (_armed && _routine == null && isActiveAndEnabled) _routine = StartCoroutine(DespawnRoutine());
        }

        public void OnReturn()
        {
            _armed = false;
            if (_routine == null) return;

            StopCoroutine(_routine);
            _routine = null;
        }

        private IEnumerator DespawnRoutine()
        {
            while (true)
            {
                // cho 1 frame truoc khi kiem tra: OnSpawn cua component khac co the moi goi Play().
                yield return null;

                _elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                if (lifetime > 0f && _elapsed >= lifetime) break;
                if (HasWaitCondition && !IsWaitingParticles() && !IsWaitingAudio()) break;
            }

            _routine = null;
            _armed = false;
            VtcFastPool.ReturnPool(gameObject);
        }

        private bool IsWaitingParticles()
        {
            if (!waitForParticles) return false;

            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].IsAlive(false)) return true;
            }

            return false;
        }

        private bool IsWaitingAudio()
        {
            if (!waitForAudio) return false;

            for (int i = 0; i < _audios.Length; i++)
            {
                if (_audios[i].isPlaying) return true;
            }

            return false;
        }
    }
}
