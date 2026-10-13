using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VFX.CardGlow
{
    /// <summary>
    /// Premium golden sparkling visual effect for UI cards/images in casual games.
    /// Provides glowing border pulse, rotating magical energy ring, and floating twinkling sparkles.
    /// Fully unscaled-time driven, zero-allocation during animation, Canvas-native and raycast-safe.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class CardGlowEffect : MonoBehaviour
    {
        [Header("Visual Components")]
        [Tooltip("The 9-sliced glowing border UI Image.")]
        [SerializeField] private Image glowBorderImage;

        [Tooltip("The rotating magical energy ring UI Image.")]
        [SerializeField] private Image magicRingImage;

        [Tooltip("Optional ambient warm backglow/aura UI Image.")]
        [SerializeField] private Image auraImage;

        [Tooltip("Parent RectTransform containing all sparkle UI Images.")]
        [SerializeField] private RectTransform sparklesContainer;

        [Tooltip("Sprite used for individual sparkles.")]
        [SerializeField] private Sprite sparkleSprite;

        [Tooltip("Additive glow material applied to UI Images.")]
        [SerializeField] private Material additiveMaterial;

        [Header("General Settings")]
        [Tooltip("Base tint color of the effect.")]
        [SerializeField] private Color baseColor = new Color(1.0f, 0.85f, 0.35f, 1.0f);

        [Tooltip("Multiplier for effect brightness and visibility.")]
        [Range(0f, 3f)]
        [SerializeField] private float intensity = 1.0f;

        [Tooltip("Automatically start the effect when enabled/awake.")]
        [SerializeField] private bool playOnAwake = true;

        [Header("Glow Border Pulse")]
        [Tooltip("Speed of the smooth border glow pulsing.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float glowSpeed = 2.4f;

        [Tooltip("Minimum alpha multiplier during pulse.")]
        [Range(0f, 1f)]
        [SerializeField] private float glowMinAlpha = 0.45f;

        [Tooltip("Maximum alpha multiplier during pulse.")]
        [Range(0.5f, 2f)]
        [SerializeField] private float glowMaxAlpha = 1.0f;

        [Tooltip("Scale expansion range during pulse.")]
        [Range(0f, 0.15f)]
        [SerializeField] private float glowScalePulse = 0.035f;

        [Header("Magic Ring")]
        [Tooltip("Continuous rotation speed of the magical ring in degrees per second.")]
        [SerializeField] private float ringRotationSpeed = 40.0f;

        [Tooltip("Scale wobble amplitude for the magical ring.")]
        [Range(0f, 0.2f)]
        [SerializeField] private float ringPulseAmplitude = 0.04f;

        [Tooltip("Scale wobble frequency for the magical ring.")]
        [SerializeField] private float ringPulseSpeed = 2.0f;

        [Header("Sparkles")]
        [Tooltip("Number of sparkling elements active around the card.")]
        [Range(0, 32)]
        [SerializeField] private int sparkleCount = 14;

        [Tooltip("Base size/scale for the sparkles in pixels.")]
        [Range(8f, 64f)]
        [SerializeField] private float sparkleScale = 22.0f;

        [Tooltip("Drift speed of sparkles moving along the card edge.")]
        [Range(0f, 1f)]
        [SerializeField] private float sparkleDriftSpeed = 0.08f;

        [Tooltip("Offset distance outside/inside the card border for sparkle spawn path.")]
        [SerializeField] private float sparkleEdgePadding = 6.0f;

        // Internal sparkle tracking structure (struct to avoid GC)
        private struct SparkleItem
        {
            public Image image;
            public RectTransform rectTransform;
            public float perimeterPos; // 0..1 along card edge
            public float driftDirection;
            public float twinkleOffset;
            public float twinkleFrequency;
            public float scaleFrequency;
            public float scaleOffset;
            public float rotationSpeed;
            public float currentRotation;
            public float perpendicularOffset;
            public Color tintColor;
        }

        private RectTransform _rootRectTransform;
        private List<SparkleItem> _sparkles = new List<SparkleItem>();
        private List<Image> _sparkleImagePool = new List<Image>();

        private Coroutine _animationCoroutine;
        private bool _isPlaying = false;
        private Color _currentColor;
        private float _currentIntensity;
        private float _currentRingAngle;
        private Vector3 _initialGlowScale = Vector3.one;
        private Vector3 _initialRingScale = Vector3.one;

        /// <summary>
        /// True if the VFX is currently playing animations.
        /// </summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>
        /// Current base color of the effect.
        /// </summary>
        public Color CurrentColor => _currentColor;

        /// <summary>
        /// Current intensity multiplier.
        /// </summary>
        public float CurrentIntensity => _currentIntensity;

        private void Awake()
        {
            _rootRectTransform = GetComponent<RectTransform>();
            _currentColor = baseColor;
            _currentIntensity = intensity;

            if (glowBorderImage != null)
            {
                _initialGlowScale = glowBorderImage.rectTransform.localScale;
                glowBorderImage.raycastTarget = false;
                if (additiveMaterial != null && glowBorderImage.material == null)
                {
                    glowBorderImage.material = additiveMaterial;
                }
            }

            if (magicRingImage != null)
            {
                _initialRingScale = magicRingImage.rectTransform.localScale;
                magicRingImage.raycastTarget = false;
                if (additiveMaterial != null && magicRingImage.material == null)
                {
                    magicRingImage.material = additiveMaterial;
                }
            }

            if (auraImage != null)
            {
                auraImage.raycastTarget = false;
                if (additiveMaterial != null && auraImage.material == null)
                {
                    auraImage.material = additiveMaterial;
                }
            }

            EnsureSparklesContainer();
            SetupSparklePool();
        }

        private void OnEnable()
        {
            if (playOnAwake && !_isPlaying)
            {
                Play();
            }
        }

        private void OnDisable()
        {
            Stop();
        }

        private void OnDestroy()
        {
            Stop();
            _sparkles.Clear();
            _sparkleImagePool.Clear();
        }

        /// <summary>
        /// Enable and start the complete golden sparkling effect.
        /// Safe to call multiple times without duplicate coroutines.
        /// </summary>
        public void Play()
        {
            if (_isPlaying && _animationCoroutine != null)
            {
                // Already playing; ensure elements are active
                SetVisualsActive(true);
                return;
            }

            _isPlaying = true;
            SetVisualsActive(true);

            // Rebuild sparkles if count was changed
            if (_sparkles.Count != sparkleCount)
            {
                SetupSparklePool();
            }

            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
            }
            _animationCoroutine = StartCoroutine(AnimateEffectRoutine());
        }

        /// <summary>
        /// Stop all animations and hide the effect cleanly.
        /// </summary>
        public void Stop()
        {
            _isPlaying = false;
            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
                _animationCoroutine = null;
            }

            ResetVisualState();
            SetVisualsActive(false);
        }

        /// <summary>
        /// Dynamically update the tint color of all effect components.
        /// </summary>
        public void SetColor(Color color)
        {
            _currentColor = color;
            UpdateSparkleColors();
        }

        /// <summary>
        /// Dynamically adjust the brightness / intensity multiplier.
        /// </summary>
        public void SetIntensity(float newIntensity)
        {
            _currentIntensity = Mathf.Max(0f, newIntensity);
        }

        private void SetVisualsActive(bool active)
        {
            if (glowBorderImage != null) glowBorderImage.gameObject.SetActive(active);
            if (magicRingImage != null) magicRingImage.gameObject.SetActive(active);
            if (auraImage != null) auraImage.gameObject.SetActive(active);
            if (sparklesContainer != null) sparklesContainer.gameObject.SetActive(active);
        }

        private void ResetVisualState()
        {
            if (glowBorderImage != null)
            {
                glowBorderImage.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, 0f);
                glowBorderImage.rectTransform.localScale = _initialGlowScale;
            }

            if (magicRingImage != null)
            {
                magicRingImage.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, 0f);
                magicRingImage.rectTransform.localScale = _initialRingScale;
            }

            if (auraImage != null)
            {
                auraImage.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, 0f);
            }

            for (int i = 0; i < _sparkles.Count; i++)
            {
                if (_sparkles[i].image != null)
                {
                    _sparkles[i].image.color = Color.clear;
                }
            }
        }

        private void EnsureSparklesContainer()
        {
            if (sparklesContainer == null)
            {
                // Look for existing child named Sparkles
                Transform found = transform.Find("Sparkles");
                if (found != null)
                {
                    sparklesContainer = found.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject containerGo = new GameObject("Sparkles", typeof(RectTransform));
                    containerGo.transform.SetParent(transform, false);
                    sparklesContainer = containerGo.GetComponent<RectTransform>();
                    sparklesContainer.anchorMin = Vector2.zero;
                    sparklesContainer.anchorMax = Vector2.one;
                    sparklesContainer.sizeDelta = Vector2.zero;
                    sparklesContainer.anchoredPosition = Vector2.zero;
                }
            }
        }

        private void SetupSparklePool()
        {
            EnsureSparklesContainer();
            if (sparklesContainer == null) return;

            // Cache or create pooled Image elements
            while (_sparkleImagePool.Count < sparkleCount)
            {
                GameObject spGo = new GameObject($"Sparkle_{_sparkleImagePool.Count}", typeof(RectTransform), typeof(Image));
                spGo.transform.SetParent(sparklesContainer, false);
                Image img = spGo.GetComponent<Image>();
                img.raycastTarget = false;
                if (sparkleSprite != null) img.sprite = sparkleSprite;
                if (additiveMaterial != null) img.material = additiveMaterial;
                _sparkleImagePool.Add(img);
            }

            // Deactivate extra pooled items if count reduced
            for (int i = 0; i < _sparkleImagePool.Count; i++)
            {
                bool active = i < sparkleCount;
                _sparkleImagePool[i].gameObject.SetActive(active);
                if (active)
                {
                    if (sparkleSprite != null && _sparkleImagePool[i].sprite != sparkleSprite)
                        _sparkleImagePool[i].sprite = sparkleSprite;
                    if (additiveMaterial != null && _sparkleImagePool[i].material != additiveMaterial)
                        _sparkleImagePool[i].material = additiveMaterial;
                }
            }

            // Populate data list
            _sparkles.Clear();
            for (int i = 0; i < sparkleCount; i++)
            {
                Image img = _sparkleImagePool[i];
                RectTransform rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(sparkleScale, sparkleScale);

                // Alternating white-gold and warm-gold sparkles for depth
                Color sparkleTint = (i % 2 == 0)
                    ? new Color(1.0f, 1.0f, 0.95f, 1.0f)
                    : new Color(1.0f, 0.88f, 0.45f, 1.0f);

                SparkleItem item = new SparkleItem
                {
                    image = img,
                    rectTransform = rt,
                    perimeterPos = (float)i / Mathf.Max(1, sparkleCount),
                    driftDirection = (i % 2 == 0) ? 1.0f : -1.0f,
                    twinkleOffset = Random.Range(0f, Mathf.PI * 2f),
                    twinkleFrequency = Random.Range(3.5f, 6.5f),
                    scaleOffset = Random.Range(0f, Mathf.PI * 2f),
                    scaleFrequency = Random.Range(2.5f, 5.0f),
                    rotationSpeed = Random.Range(-70f, 70f),
                    currentRotation = Random.Range(0f, 360f),
                    perpendicularOffset = Random.Range(-sparkleEdgePadding, sparkleEdgePadding),
                    tintColor = sparkleTint
                };

                _sparkles.Add(item);
            }
        }

        private void UpdateSparkleColors()
        {
            for (int i = 0; i < _sparkles.Count; i++)
            {
                SparkleItem item = _sparkles[i];
                item.tintColor = (i % 2 == 0)
                    ? Color.Lerp(_currentColor, Color.white, 0.4f)
                    : _currentColor;
                _sparkles[i] = item;
            }
        }

        /// <summary>
        /// Main continuous animation loop driving glow pulse, ring rotation, and sparkles.
        /// Uses unscaled delta time to function seamlessly during pauses or slow-motion.
        /// </summary>
        private IEnumerator AnimateEffectRoutine()
        {
            float elapsed = 0f;

            while (_isPlaying)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                // 1. Smooth border glow pulse (sine wave on alpha and scale)
                float pulseSin = (Mathf.Sin(elapsed * glowSpeed) + 1.0f) * 0.5f; // 0..1
                float borderAlpha = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, pulseSin) * _currentIntensity;

                if (glowBorderImage != null)
                {
                    Color glowCol = _currentColor;
                    glowCol.a = Mathf.Clamp01(borderAlpha);
                    glowBorderImage.color = glowCol;

                    float scaleFactor = 1.0f + (pulseSin * glowScalePulse);
                    glowBorderImage.rectTransform.localScale = _initialGlowScale * scaleFactor;
                }

                // 2. Soft ambient aura pulse
                if (auraImage != null)
                {
                    Color auraCol = _currentColor;
                    float auraAlpha = Mathf.Lerp(0.2f, 0.55f, pulseSin) * _currentIntensity;
                    auraCol.a = Mathf.Clamp01(auraAlpha);
                    auraImage.color = auraCol;
                }

                // 3. Continuous magic ring rotation & slight scale breathing
                if (magicRingImage != null)
                {
                    _currentRingAngle = (_currentRingAngle + (ringRotationSpeed * dt)) % 360f;
                    magicRingImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, _currentRingAngle);

                    float ringWobble = 1.0f + Mathf.Sin(elapsed * ringPulseSpeed) * ringPulseAmplitude;
                    magicRingImage.rectTransform.localScale = _initialRingScale * ringWobble;

                    Color ringCol = _currentColor;
                    float ringAlpha = Mathf.Lerp(0.6f, 0.95f, pulseSin) * _currentIntensity;
                    ringCol.a = Mathf.Clamp01(ringAlpha);
                    magicRingImage.color = ringCol;
                }

                // 4. Update sparkles (perimeter movement, natural twinkle, scale and rotation)
                UpdateSparkles(elapsed, dt);

                yield return null;
            }
        }

        private void UpdateSparkles(float elapsed, float dt)
        {
            if (_sparkles.Count == 0) return;

            // Get target bounds from the parent card rect or root rect
            Rect cardBounds = _rootRectTransform.rect;
            float halfW = Mathf.Max(10f, cardBounds.width * 0.5f);
            float halfH = Mathf.Max(10f, cardBounds.height * 0.5f);

            for (int i = 0; i < _sparkles.Count; i++)
            {
                SparkleItem item = _sparkles[i];
                if (item.image == null || item.rectTransform == null) continue;

                // Drift around perimeter
                item.perimeterPos += item.driftDirection * sparkleDriftSpeed * dt;
                if (item.perimeterPos > 1.0f) item.perimeterPos -= 1.0f;
                else if (item.perimeterPos < 0f) item.perimeterPos += 1.0f;

                // Compute position along rectangular card perimeter
                Vector2 pos = CalculatePerimeterPosition(item.perimeterPos, halfW, halfH, item.perpendicularOffset);
                item.rectTransform.anchoredPosition = pos;

                // Independent Twinkle Alpha: fast sharp sparkle flashes
                float twinkleSin = Mathf.Sin(elapsed * item.twinkleFrequency + item.twinkleOffset);
                // Non-linear curve for crisp twinkle
                float sparkleAlpha = Mathf.Clamp01(Mathf.Pow(Mathf.Max(0f, twinkleSin), 1.8f) * 1.3f) * _currentIntensity;

                Color col = item.tintColor * _currentColor;
                col.a = sparkleAlpha;
                item.image.color = col;

                // Independent Twinkle Scale
                float scaleSin = (Mathf.Sin(elapsed * item.scaleFrequency + item.scaleOffset) + 1.0f) * 0.5f;
                float currentScale = sparkleScale * Mathf.Lerp(0.4f, 1.25f, scaleSin);
                item.rectTransform.sizeDelta = new Vector2(currentScale, currentScale);

                // Gentle rotation
                item.currentRotation = (item.currentRotation + item.rotationSpeed * dt) % 360f;
                item.rectTransform.localEulerAngles = new Vector3(0f, 0f, item.currentRotation);

                _sparkles[i] = item;
            }
        }

        /// <summary>
        /// Maps a normalized perimeter value [0, 1) to a 2D position along the card's boundary edges.
        /// </summary>
        private Vector2 CalculatePerimeterPosition(float t, float halfW, float halfH, float offset)
        {
            float w = halfW * 2f;
            float h = halfH * 2f;
            float totalPerimeter = (w + h) * 2f;
            if (totalPerimeter <= 0f) return Vector2.zero;

            float distance = (t % 1.0f) * totalPerimeter;

            // Edge 1: Top Edge (-halfW to +halfW at +halfH)
            if (distance < w)
            {
                float x = -halfW + distance;
                float y = halfH + offset;
                return new Vector2(x, y);
            }
            distance -= w;

            // Edge 2: Right Edge (+halfH to -halfH at +halfW)
            if (distance < h)
            {
                float x = halfW + offset;
                float y = halfH - distance;
                return new Vector2(x, y);
            }
            distance -= h;

            // Edge 3: Bottom Edge (+halfW to -halfW at -halfH)
            if (distance < w)
            {
                float x = halfW - distance;
                float y = -halfH - offset;
                return new Vector2(x, y);
            }
            distance -= w;

            // Edge 4: Left Edge (-halfH to +halfH at -halfW)
            {
                float x = -halfW - offset;
                float y = -halfH + distance;
                return new Vector2(x, y);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && _isPlaying)
            {
                _currentColor = baseColor;
                _currentIntensity = intensity;
                UpdateSparkleColors();
            }
        }
#endif
    }
}
