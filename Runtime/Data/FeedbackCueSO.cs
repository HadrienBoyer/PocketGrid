using UnityEngine;

namespace PocketGrid.Data
{
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/FeedbackCueSO.png")]
    [CreateAssetMenu(menuName = "PocketGrid/Feedback/Feedback Cue")]
    public sealed class FeedbackCueSO : ScriptableObject
    {
        [Header("Audio & Particles")]
        public AudioCueSO audioCue;
        public ParticleSystem particlePrefab;
        public bool overrideParticleColor;
        public Color particleColor = Color.white;

        [Header("Scale Punch & Camera Shake")]
        public bool punchTargetScale = true;
        [Min(0f)] public float punchStrength = 0.22f;
        [Min(0.02f)] public float punchDuration = 0.18f;
        [Min(0f)] public float cameraShakeIntensity;

        [Header("Character Hit Outline Effect")]
        public bool triggerHitOutline = true;
        public Color hitOutlineColor = new Color(1f, 0.90f, 0.30f, 1f);
        [Range(0.02f, 0.25f)] public float hitOutlineThickness = 0.09f;
        [Range(0.05f, 0.50f)] public float hitOutlineDuration = 0.18f;

        [Header("Floating Pop-Up Feedback Text")]
        [Tooltip("Optional juicy text that pops above the character (e.g. '+10!', 'HUGEE!', 'POW!').")]
        public string popupText;
        public Font popupFont;
        [Range(14, 72)] public int popupFontSize = 28;
        public Color popupTextColor = new Color(1f, 0.90f, 0.35f, 1f);
        public Color popupOutlineColor = new Color(0.07f, 0.06f, 0.10f, 1f);
        [Range(0f, 6f)] public float popupOutlineWidth = 2.5f;
        [Range(0.8f, 2.2f)] public float popupBounceScale = 1.35f;

        public FloatingTextStyle ToFloatingTextStyle() => new FloatingTextStyle
        {
            Font = popupFont,
            FontSize = Mathf.Clamp(popupFontSize, 14, 72),
            TextColor = popupTextColor,
            OutlineColor = popupOutlineColor,
            OutlineWidth = Mathf.Clamp(popupOutlineWidth, 0f, 6f),
            BounceScale = Mathf.Clamp(popupBounceScale, 0.8f, 2.2f)
        };
    }
}
