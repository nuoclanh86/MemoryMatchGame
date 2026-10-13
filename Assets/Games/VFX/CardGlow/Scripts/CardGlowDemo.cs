using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VFX.CardGlow
{
    /// <summary>
    /// Interactive demonstration and verification controller for CardGlowEffect.
    /// Provides UI controls to test Play(), Stop(), SetColor(), and SetIntensity().
    /// </summary>
    public class CardGlowDemo : MonoBehaviour
    {
        [Header("Target Effect")]
        [SerializeField] private CardGlowEffect targetGlowEffect;

        [Header("UI Status Displays (Optional)")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Interactive Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button stopButton;
        [SerializeField] private Button colorButton;
        [SerializeField] private Button intensityButton;

        private readonly Color[] _presetColors = new Color[]
        {
            new Color(1.0f, 0.85f, 0.35f, 1.0f),  // Royal Gold
            new Color(0.35f, 0.95f, 0.85f, 1.0f),  // Mystic Cyan
            new Color(1.0f, 0.45f, 0.85f, 1.0f),  // Arcane Violet
            new Color(0.45f, 1.0f, 0.45f, 1.0f),  // Emerald Glow
        };

        private readonly string[] _colorNames = new string[]
        {
            "Royal Gold",
            "Mystic Cyan",
            "Arcane Violet",
            "Emerald Glow"
        };

        private int _currentColorIndex = 0;
        private bool _isHighIntensity = false;

        private void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (stopButton != null) stopButton.onClick.AddListener(OnStopClicked);
            if (colorButton != null) colorButton.onClick.AddListener(OnCycleColorClicked);
            if (intensityButton != null) intensityButton.onClick.AddListener(OnToggleIntensityClicked);

            UpdateStatusText();
        }

        public void OnPlayClicked()
        {
            if (targetGlowEffect != null)
            {
                // Can be called repeatedly to verify duplicate coroutine prevention
                targetGlowEffect.Play();
                UpdateStatusText();
            }
        }

        public void OnStopClicked()
        {
            if (targetGlowEffect != null)
            {
                targetGlowEffect.Stop();
                UpdateStatusText();
            }
        }

        public void OnCycleColorClicked()
        {
            if (targetGlowEffect == null) return;

            _currentColorIndex = (_currentColorIndex + 1) % _presetColors.Length;
            targetGlowEffect.SetColor(_presetColors[_currentColorIndex]);
            UpdateStatusText();
        }

        public void OnToggleIntensityClicked()
        {
            if (targetGlowEffect == null) return;

            _isHighIntensity = !_isHighIntensity;
            float newIntensity = _isHighIntensity ? 1.8f : 1.0f;
            targetGlowEffect.SetIntensity(newIntensity);
            UpdateStatusText();
        }

        private void UpdateStatusText()
        {
            if (statusText == null) return;

            bool isPlaying = targetGlowEffect != null && targetGlowEffect.IsPlaying;
            string stateStr = isPlaying ? "<color=#55FF55>PLAYING</color>" : "<color=#FF5555>STOPPED</color>";
            string colorStr = _colorNames[_currentColorIndex];
            string intensityStr = _isHighIntensity ? "1.8x (Boosted)" : "1.0x (Standard)";

            statusText.text = $"Status: {stateStr}\nColor: <b>{colorStr}</b>\nIntensity: <b>{intensityStr}</b>";
        }
    }
}
