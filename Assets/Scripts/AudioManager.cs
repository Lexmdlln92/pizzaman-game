using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AudioManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Fuentes de audio")]
    public AudioSource sfxSource;
    public AudioSource musicaSource;

    [Header("Efectos")]
    public AudioClip jumpClip;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 1f;
    [SerializeField, Min(0f)] private float jumpDuration;
    [SerializeField, Range(0.1f, 3f)] private float jumpPitch = 1f;

    public AudioClip fallClip;
    [SerializeField, Range(0f, 1f)] private float fallVolume = 1f;
    [SerializeField, Min(0f)] private float fallDuration;
    [SerializeField, Range(0.1f, 3f)] private float fallPitch = 1f;

    public AudioClip coinClip;
    [SerializeField, Range(0f, 1f)] private float coinVolume = 1f;
    [SerializeField, Min(0f)] private float coinDuration;
    [SerializeField, Range(0.1f, 3f)] private float coinPitch = 1f;

    public AudioClip pizzaBoxExplosionClip;
    [SerializeField, Range(0f, 1f)] private float pizzaBoxExplosionVolume = 1f;
    [SerializeField, Min(0f)] private float pizzaBoxExplosionDuration;
    [SerializeField, Range(0.1f, 3f)] private float pizzaBoxExplosionPitch = 1f;

    // ---------- NUEVO: Sonido de caminata del Alien ----------
    [Header("Alien")]
    public AudioClip alienWalkClip;
    [SerializeField, Range(0f, 1f)] private float alienWalkVolume = 1f;
    [SerializeField, Min(0f)] private float alienWalkDuration;
    [SerializeField, Range(0.1f, 3f)] private float alienWalkPitch = 1f;

    // ---------- NUEVO: Sonido de golpe al Alien (pisotón en la cabeza) ----------
    public AudioClip hitAlienClip;
    [SerializeField, Range(0f, 1f)] private float hitAlienVolume = 1f;
    [SerializeField, Min(0f)] private float hitAlienDuration;
    [SerializeField, Range(0.1f, 3f)] private float hitAlienPitch = 1f;

    // ---------- NUEVO: Sonido de muerte del Alien ----------
    public AudioClip deathAlienClip;
    [SerializeField, Range(0f, 1f)] private float deathAlienVolume = 1f;
    [SerializeField, Min(0f)] private float deathAlienDuration;
    [SerializeField, Range(0.1f, 3f)] private float deathAlienPitch = 1f;

    // ---------- NUEVO: Sonido del botiquín (Medicine / HealthPickup) ----------
    [Header("Botiquín")]
    public AudioClip healClip; // Asigna aquí el clip "botiquin_sfx"
    [SerializeField, Range(0f, 1f)] private float healVolume = 1f;
    [SerializeField, Min(0f)] private float healDuration;
    [SerializeField, Range(0.1f, 3f)] private float healPitch = 1f;

    // ---------- NUEVO: Sonido ambiental del Metro ----------
    [Header("Metro Ambiental")]
    public AudioClip metroClip;
    [SerializeField, Range(0f, 1f)] private float metroVolume = 1f;
    [SerializeField, Range(0.1f, 3f)] private float metroPitch = 1f;
    private AudioSource metroSource; // Fuente dedicada exclusivamente para reproducir el metro en bucle

    private void Awake()
    {
        // Patrón Singleton: solo debe existir un AudioManager en toda la escena[cite: 1]
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        // ---------- NUEVO: Inicializar la fuente de audio del Metro ----------
        metroSource = gameObject.AddComponent<AudioSource>();
        metroSource.loop = true;          // El sonido del metro se repetirá constantemente
        metroSource.playOnAwake = false;
        
        if (metroClip != null)
        {
            metroSource.clip = metroClip;
            metroSource.volume = 0f;      // Inicia en silencio hasta que el jugador se acerque
            metroSource.pitch = metroPitch;
            metroSource.Play();
        }
    }

    public void ReproducirSFX(AudioClip clip, float volumen = 1f)
    {
        PlayEffect(clip, volumen, 0f, 1f);
    }

    public void PlayJump() => PlayEffect(jumpClip, jumpVolume, jumpDuration, jumpPitch);
    public void PlayFall() => PlayEffect(fallClip, fallVolume, fallDuration, fallPitch);
    public void PlayCoin() => PlayEffect(coinClip, coinVolume, coinDuration, coinPitch);
    public void PlayPizzaBoxExplosion() => PlayEffect(pizzaBoxExplosionClip, pizzaBoxExplosionVolume, pizzaBoxExplosionDuration, pizzaBoxExplosionPitch);

    // ---------- NUEVO: Sonido de caminata del Alien ----------
    public void PlayAlienWalk() => PlayEffect(alienWalkClip, alienWalkVolume, alienWalkDuration, alienWalkPitch);

    // ---------- NUEVO: Sonido de golpe al Alien ----------
    public void PlayHitAlien() => PlayEffect(hitAlienClip, hitAlienVolume, hitAlienDuration, hitAlienPitch);

    // ---------- NUEVO: Sonido de muerte del Alien ----------
    public void PlayDeathAlien() => PlayEffect(deathAlienClip, deathAlienVolume, deathAlienDuration, deathAlienPitch);

    // ---------- NUEVO: Sonido del botiquín (usado por HealthPickup/Medicine) ----------
    public void PlayHeal() => PlayEffect(healClip, healVolume, healDuration, healPitch);

    // ---------- NUEVO: Método para actualizar el volumen del metro según la distancia al jugador ----------
    public void ActualizarVolumenMetro(float distancia, float distanciaMaxima)
    {
        if (metroSource == null || metroClip == null) return;

        if (distancia >= distanciaMaxima)
        {
            metroSource.volume = 0f; // Silencio si está fuera del radio máximo
        }
        else
        {
            // Calcula un factor de atenuación lineal: mientras más cerca, mayor volumen
            float factorAtenuacion = 1f - (distancia / distanciaMaxima);
            metroSource.volume = factorAtenuacion * metroVolume;
        }
    }

    private void PlayEffect(AudioClip clip, float volume, float duration, float pitch)
    {
        if (clip == null || sfxSource == null)
        {
            return;
        }

        StartCoroutine(PlayEffectRoutine(clip, volume, duration, pitch));
    }

    private System.Collections.IEnumerator PlayEffectRoutine(AudioClip clip, float volume, float duration, float pitch)
    {
        AudioSource source = CreateTemporaryAudioSource();
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();

        float playTime = duration > 0f ? duration : clip.length / Mathf.Abs(pitch);
        yield return new WaitForSeconds(playTime);

        if (source != null)
        {
            Destroy(source.gameObject);
        }
    }

    private AudioSource CreateTemporaryAudioSource()
    {
        GameObject sourceObject = new GameObject("SFX Source");
        sourceObject.transform.SetParent(transform);
        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }
}