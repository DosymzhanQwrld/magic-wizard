using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class Juice : MonoBehaviour
{
    public static Juice Instance { get; private set; }
    public static bool Enabled { get; private set; } = true;
    public static bool CanFlash => Enabled && Instance != null && Instance.flashMaterial != null;

    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

    [SerializeField] float flashTime = 0.12f;

    ParticleSystem hitFx;
    ParticleSystem deathFx;
    ParticleSystem pickupFx;
    ParticleSystem dustFx;
    ParticleSystem winFx;
    Material particleMaterial;
    Material flashMaterial;
    MaterialPropertyBlock block;
    VolumeProfile profile;
    Volume volume;
    float hitStopUntil;
    bool hitStopping;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("Juice");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Juice>();
        go.AddComponent<FpsCounter>();
        Application.targetFrameRate = 60;
    }

    void Awake()
    {
        block = new MaterialPropertyBlock();
        particleMaterial = Resources.Load<Material>("ParticleMat");
        flashMaterial = Resources.Load<Material>("HitFlash");

        hitFx = MakeSystem("Hit Fx", new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.15f), 0.18f, 0.35f, 3f, 6f, 0.08f, 0.14f, 0f, false);
        deathFx = MakeSystem("Death Fx", new Color(0.75f, 0.2f, 0.25f), new Color(0.3f, 0.1f, 0.15f), 0.4f, 0.8f, 2f, 7f, 0.1f, 0.22f, 1.5f, false);
        pickupFx = MakeSystem("Pickup Fx", new Color(1f, 0.45f, 0.5f), new Color(1f, 0.85f, 0.9f), 0.4f, 0.7f, 1f, 3f, 0.08f, 0.14f, -0.6f, false);
        dustFx = MakeSystem("Dust Fx", new Color(0.8f, 0.72f, 0.6f, 0.8f), new Color(0.55f, 0.48f, 0.4f, 0.8f), 0.25f, 0.45f, 0.8f, 2.2f, 0.08f, 0.16f, 0.4f, false);
        winFx = MakeSystem("Win Fx", new Color(1f, 0.85f, 0.25f), new Color(0.45f, 0.85f, 1f), 0.9f, 1.6f, 4f, 9f, 0.1f, 0.18f, 1.2f, true);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDisable()
    {
        if (hitStopping && Time.timeScale == 0f && !IsPausedByGame()) Time.timeScale = 1f;
        hitStopping = false;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hitStopping = false;
        SetupVolume();
    }

    public static void SetEnabled(bool on)
    {
        Enabled = on;
        if (Instance != null) Instance.SetupVolume();
    }

    public static void Hit(Vector3 position) => Burst(Instance?.hitFx, position, 10);
    public static void Death(Vector3 position, bool big) => Burst(Instance?.deathFx, position, big ? 60 : 24);
    public static void Pickup(Vector3 position) => Burst(Instance?.pickupFx, position, 16);
    public static void Dust(Vector3 position) => Burst(Instance?.dustFx, position, 8);
    public static void Win(Vector3 position) => Burst(Instance?.winFx, position, 70);

    public static void Shake(float strength, float duration)
    {
        if (!Enabled) return;
        CameraFollow cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(strength, duration);
    }

    public static void HitStop(float duration)
    {
        if (!Enabled || Instance == null) return;
        if (Time.timeScale == 0f && !Instance.hitStopping) return;
        Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + duration);
        if (!Instance.hitStopping) Instance.StartCoroutine(Instance.HitStopRoutine());
    }

    public static void Flash(SpriteRenderer sr)
    {
        if (!Enabled || Instance == null || sr == null || Instance.flashMaterial == null) return;
        if (sr.sharedMaterial != Instance.flashMaterial) sr.sharedMaterial = Instance.flashMaterial;
        Instance.StartCoroutine(Instance.FlashRoutine(sr));
    }

    static void Burst(ParticleSystem system, Vector3 position, int count)
    {
        if (!Enabled || system == null) return;
        system.transform.position = position;
        system.Emit(count);
    }

    IEnumerator HitStopRoutine()
    {
        hitStopping = true;
        Time.timeScale = 0f;
        while (Time.unscaledTime < hitStopUntil && hitStopping) yield return null;
        if (hitStopping && Time.timeScale == 0f && !IsPausedByGame()) Time.timeScale = 1f;
        hitStopping = false;
    }

    static bool IsPausedByGame()
    {
        return PauseMenu.IsPaused || (GameSession.Instance != null && GameSession.Instance.IsLevelOver);
    }

    IEnumerator FlashRoutine(SpriteRenderer sr)
    {
        for (float t = 0f; t < flashTime; t += Time.unscaledDeltaTime)
        {
            if (sr == null) yield break;
            SetFlash(sr, 1f - t / flashTime);
            yield return null;
        }
        if (sr != null) SetFlash(sr, 0f);
    }

    void SetFlash(SpriteRenderer sr, float amount)
    {
        sr.GetPropertyBlock(block);
        block.SetFloat(FlashAmountId, amount);
        block.SetColor(FlashColorId, Color.white);
        sr.SetPropertyBlock(block);
    }

    void SetupVolume()
    {
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.6f);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.1f);
            color.contrast.Override(12f);
            color.saturation.Override(15f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.4f);
            vignette.color.Override(Color.black);
        }

        if (volume == null)
        {
            var go = new GameObject("Juice Volume");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
        volume.enabled = Enabled;

        Camera cam = Camera.main;
        if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData data))
            data.renderPostProcessing = Enabled;
    }

    ParticleSystem MakeSystem(string systemName, Color colorA, Color colorB, float lifeMin, float lifeMax,
        float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, bool unscaled)
    {
        var go = new GameObject(systemName);
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = unscaled;
        main.maxParticles = 300;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        renderer.sortingOrder = 20;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        system.Play();
        return system;
    }
}
