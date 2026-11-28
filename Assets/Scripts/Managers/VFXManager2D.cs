using System.Collections.Generic;
using UnityEngine;

namespace SpaceKitchen.Managers
{
    /// <summary>
    /// Lightweight, zero-GC pooled 2D Particle Effects Manager for Space Kitchen.
    /// Creates ambient cosmic dust for Kitchen & Dining rooms and pooled burst emitters
    /// for chopping, cooking steam/sparkles, service delivery, and recycling.
    /// </summary>
    [DisallowMultipleComponent]
    public class VFXManager2D : MonoBehaviour
    {
        public static VFXManager2D Instance { get; private set; }

        [Header("Pool Settings")]
        [SerializeField] private int burstPoolSize = 14;

        [Header("Ambient Space Dust & Shooting Stars")]
        [SerializeField] private bool enableSpaceDust = true;
        [SerializeField] private bool enableShootingStars = true;
        [SerializeField] private Vector3 kitchenDustCenter = new Vector3(0f, 0f, 0f);
        [SerializeField] private Vector3 diningDustCenter = new Vector3(24f, 0f, 0f);

        private struct ShootingStarInstance
        {
            public GameObject root;
            public LineRenderer trail;
            public SpriteRenderer headGlow;
            public bool active;
            public float elapsed;
            public float duration;
            public Vector3 startPos;
            public Vector3 velocity;
            public float tailLength;
            public Color baseColor;
        }

        private const int ShootingStarPoolSize = 6;
        private static readonly Color[] ShootingStarPalette =
        {
            new Color(1f, 0.94f, 0.65f, 1f),
            new Color(0.60f, 0.92f, 1f, 1f),
            new Color(0.95f, 0.72f, 1f, 1f)
        };
        private readonly List<ParticleSystem> burstPool = new List<ParticleSystem>(16);
        private readonly ShootingStarInstance[] shootingStars = new ShootingStarInstance[ShootingStarPoolSize];
        private int poolCursor;
        private int starCursor;
        private float nextShootingStarTimer = 2.8f;
        private int pendingShowerCount;
        private float pendingShowerTimer;
        private Material sharedParticleMaterial;
        private Sprite softGlowSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            InitializeMaterial();
            InitializeBurstPool();

            if (enableSpaceDust)
            {
                CreateAmbientDustEmitter("VFX_SpaceDust_Kitchen", kitchenDustCenter);
                CreateAmbientDustEmitter("VFX_SpaceDust_Dining", diningDustCenter);
            }

            if (enableShootingStars)
            {
                InitializeShootingStarPool();
                nextShootingStarTimer = Random.Range(3.5f, 6.5f);
            }
        }

        private void Update()
        {
            if (!enableShootingStars || GameManager2D.IsGamePaused) return;

            if (pendingShowerCount > 0)
            {
                pendingShowerTimer -= Time.deltaTime;
                if (pendingShowerTimer <= 0f)
                {
                    pendingShowerCount--;
                    pendingShowerTimer = 0.18f;
                    LaunchShootingStar(GetActiveRoomCenterX());
                }
            }

            nextShootingStarTimer -= Time.deltaTime;
            if (nextShootingStarTimer <= 0f)
            {
                nextShootingStarTimer = Random.Range(3.5f, 6.5f);
                LaunchShootingStar(GetActiveRoomCenterX());
            }

            UpdateShootingStars();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeMaterial()
        {
            Texture2D glowTex = CreateSoftGlowTexture();
            softGlowSprite = Sprite.Create(glowTex, new Rect(0, 0, glowTex.width, glowTex.height), new Vector2(0.5f, 0.5f), 32f);

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            }

            if (shader != null)
            {
                sharedParticleMaterial = new Material(shader);
                sharedParticleMaterial.mainTexture = glowTex;
            }
        }

        private static Texture2D CreateSoftGlowTexture()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private void InitializeBurstPool()
        {
            for (int i = 0; i < burstPoolSize; i++)
            {
                GameObject go = new GameObject($"VFX_PooledBurst_{i}");
                go.transform.SetParent(transform, false);

                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                main.gravityModifier = 0f;
                main.maxParticles = 32;

                var emission = ps.emission;
                emission.enabled = false;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.25f;

                var sizeOverLifetime = ps.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                AnimationCurve curve = new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.7f, 0.8f),
                    new Keyframe(1f, 0f)
                );
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                {
                    if (sharedParticleMaterial != null)
                    {
                        renderer.sharedMaterial = sharedParticleMaterial;
                    }
                    renderer.sortingOrder = 45;
                }

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                burstPool.Add(ps);
            }
        }

        private void CreateAmbientDustEmitter(string emitterName, Vector3 centerPos)
        {
            Transform existing = transform.Find(emitterName);
            if (existing != null) return;

            GameObject go = new GameObject(emitterName);
            go.transform.SetParent(transform, false);
            go.transform.position = centerPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.58f, 0.96f, 0.28f),
                new Color(0.55f, 0.88f, 1.0f, 0.35f)
            );
            main.maxParticles = 28;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 4.5f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 9.5f, 0.1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                if (sharedParticleMaterial != null)
                {
                    renderer.sharedMaterial = sharedParticleMaterial;
                }
                renderer.sortingOrder = -5;
            }

            ps.Play();
        }

        private float GetActiveRoomCenterX()
        {
            if (RoomNavigationManager2D.Instance != null &&
                RoomNavigationManager2D.Instance.CurrentRoom == RoomView.ServiceArea)
            {
                return diningDustCenter.x;
            }
            return kitchenDustCenter.x;
        }

        private void InitializeShootingStarPool()
        {
            AnimationCurve widthCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)
            );

            for (int i = 0; i < ShootingStarPoolSize; i++)
            {
                GameObject root = new GameObject($"VFX_ShootingStar_{i}");
                root.transform.SetParent(transform, false);

                LineRenderer lr = root.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.widthMultiplier = 0.08f;
                lr.widthCurve = widthCurve;
                lr.numCapVertices = 2;
                lr.sortingOrder = -4;
                if (sharedParticleMaterial != null)
                {
                    lr.sharedMaterial = sharedParticleMaterial;
                }

                GameObject headGo = new GameObject("HeadGlow");
                headGo.transform.SetParent(root.transform, false);
                headGo.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
                SpriteRenderer sr = headGo.AddComponent<SpriteRenderer>();
                sr.sprite = softGlowSprite;
                sr.sortingOrder = -4;

                root.SetActive(false);

                shootingStars[i] = new ShootingStarInstance
                {
                    root = root,
                    trail = lr,
                    headGlow = sr,
                    active = false
                };
            }
        }

        private void LaunchShootingStar(float roomCenterX)
        {
            if (!enableShootingStars) return;

            int index = -1;
            for (int i = 0; i < ShootingStarPoolSize; i++)
            {
                int probe = (starCursor + i) % ShootingStarPoolSize;
                if (!shootingStars[probe].active)
                {
                    index = probe;
                    starCursor = (probe + 1) % ShootingStarPoolSize;
                    break;
                }
            }
            if (index < 0)
            {
                index = starCursor;
                starCursor = (starCursor + 1) % ShootingStarPoolSize;
            }

            ref ShootingStarInstance star = ref shootingStars[index];
            if (star.root == null) return;

            bool moveRight = Random.value > 0.45f;
            float startX = roomCenterX + (moveRight ? Random.Range(-8f, 1f) : Random.Range(-1f, 8f));
            float startY = Random.Range(1.2f, 4.6f);
            float angleDeg = moveRight ? Random.Range(-32f, -16f) : Random.Range(-164f, -148f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            float speed = Random.Range(11f, 16f);

            star.active = true;
            star.elapsed = 0f;
            star.duration = Random.Range(0.45f, 0.70f);
            star.startPos = new Vector3(startX, startY, 0f);
            star.velocity = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * speed;
            star.tailLength = Random.Range(1.4f, 2.3f);
            star.baseColor = ShootingStarPalette[Random.Range(0, ShootingStarPalette.Length)];

            star.root.SetActive(true);
            ApplyShootingStarVisual(ref star, 0f);
        }

        private void UpdateShootingStars()
        {
            for (int i = 0; i < ShootingStarPoolSize; i++)
            {
                if (!shootingStars[i].active) continue;

                shootingStars[i].elapsed += Time.deltaTime;
                float t = shootingStars[i].elapsed / Mathf.Max(0.05f, shootingStars[i].duration);

                if (t >= 1f)
                {
                    shootingStars[i].active = false;
                    if (shootingStars[i].root != null)
                    {
                        shootingStars[i].root.SetActive(false);
                    }
                    continue;
                }

                ApplyShootingStarVisual(ref shootingStars[i], t);
            }
        }

        private static void ApplyShootingStarVisual(ref ShootingStarInstance star, float t)
        {
            Vector3 headPos = star.startPos + star.velocity * star.elapsed;
            Vector3 dir = star.velocity.sqrMagnitude > 0.001f ? star.velocity.normalized : Vector3.right;
            float currentTail = star.tailLength * Mathf.Sin(t * Mathf.PI);
            Vector3 tailPos = headPos - dir * Mathf.Max(0.15f, currentTail);

            float alpha = t < 0.2f ? Mathf.InverseLerp(0f, 0.2f, t) : Mathf.InverseLerp(1f, 0.55f, t);
            Color headCol = new Color(star.baseColor.r, star.baseColor.g, star.baseColor.b, alpha * 0.95f);
            Color tailCol = new Color(star.baseColor.r, star.baseColor.g, star.baseColor.b, 0f);

            if (star.trail != null)
            {
                star.trail.SetPosition(0, headPos);
                star.trail.SetPosition(1, tailPos);
                star.trail.startColor = headCol;
                star.trail.endColor = tailCol;
            }

            if (star.headGlow != null)
            {
                star.headGlow.transform.position = headPos;
                star.headGlow.color = Color.Lerp(Color.white, headCol, 0.35f) * new Color(1f, 1f, 1f, alpha);
            }
        }

        /// <summary>
        /// Launches a celebratory shower of 3 shooting stars across the active room's cosmic view.
        /// </summary>
        public void PlayShootingStarShower()
        {
            if (!enableShootingStars) return;
            pendingShowerCount = Mathf.Min(6, pendingShowerCount + 3);
            pendingShowerTimer = 0f;
        }

        public void PlayChopBurst(Vector3 worldPos, Color primaryColor)
        {
            EmitBurst(
                worldPos,
                primaryColor,
                Color.Lerp(primaryColor, Color.white, 0.42f),
                count: 18,
                minSpeed: 1.7f,
                maxSpeed: 3.9f,
                minSize: 0.09f,
                maxSize: 0.18f,
                lifetime: 0.48f
            );
        }

        public void PlayChopProgressTick(Vector3 worldPos, Color ingredientColor)
        {
            EmitBurst(
                worldPos,
                ingredientColor,
                Color.Lerp(ingredientColor, Color.white, 0.5f),
                count: 6,
                minSpeed: 1.0f,
                maxSpeed: 2.3f,
                minSize: 0.06f,
                maxSize: 0.12f,
                lifetime: 0.28f
            );
        }

        public void PlayCookingSizzleTick(Vector3 worldPos)
        {
            EmitBurst(
                worldPos + new Vector3(0f, 0.2f, 0f),
                new Color(1f, 0.72f, 0.22f, 0.92f),
                new Color(1f, 0.95f, 0.65f, 0.85f),
                count: 5,
                minSpeed: 0.7f,
                maxSpeed: 1.9f,
                minSize: 0.06f,
                maxSize: 0.13f,
                lifetime: 0.40f
            );
        }

        public void PlayQuestCompleteBurst(Vector3 worldPos)
        {
            EmitBurst(
                worldPos,
                new Color(1f, 0.88f, 0.22f, 1f),
                new Color(0.32f, 0.96f, 0.62f, 1f),
                count: 28,
                minSpeed: 2.2f,
                maxSpeed: 5.2f,
                minSize: 0.11f,
                maxSize: 0.24f,
                lifetime: 0.75f
            );
        }

        public void PlayPotSplash(Vector3 worldPos)
        {
            EmitBurst(
                worldPos,
                new Color(1f, 0.85f, 0.45f, 0.85f),
                new Color(1f, 0.96f, 0.85f, 0.65f),
                count: 12,
                minSpeed: 0.8f,
                maxSpeed: 2.2f,
                minSize: 0.10f,
                maxSize: 0.20f,
                lifetime: 0.55f
            );
        }

        public void PlayCookCompleteBurst(Vector3 worldPos)
        {
            EmitBurst(
                worldPos,
                new Color(1f, 0.84f, 0.25f, 1f),
                new Color(0.45f, 1f, 0.65f, 1f),
                count: 22,
                minSpeed: 1.8f,
                maxSpeed: 4.2f,
                minSize: 0.10f,
                maxSize: 0.22f,
                lifetime: 0.65f
            );
        }

        public void PlayDeliveryBurst(Vector3 worldPos)
        {
            EmitBurst(
                worldPos,
                new Color(0.45f, 0.95f, 1f, 1f),
                new Color(1f, 0.85f, 0.3f, 1f),
                count: 20,
                minSpeed: 1.5f,
                maxSpeed: 3.8f,
                minSize: 0.09f,
                maxSize: 0.20f,
                lifetime: 0.6f
            );
        }

        public void PlayRecycleBurst(Vector3 worldPos)
        {
            EmitBurst(
                worldPos,
                new Color(0.55f, 0.85f, 1f, 0.9f),
                new Color(0.7f, 0.5f, 1f, 0.9f),
                count: 12,
                minSpeed: 1.0f,
                maxSpeed: 2.5f,
                minSize: 0.07f,
                maxSize: 0.15f,
                lifetime: 0.4f
            );
        }

        private void EmitBurst(
            Vector3 worldPos,
            Color colorA,
            Color colorB,
            int count,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float lifetime)
        {
            if (burstPool.Count == 0) return;

            ParticleSystem ps = burstPool[poolCursor];
            poolCursor = (poolCursor + 1) % burstPool.Count;

            if (ps == null) return;

            ps.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.75f, lifetime * 1.15f);

            ps.Emit(count);
        }
    }
}
