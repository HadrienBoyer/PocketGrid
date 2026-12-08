using System;
using System.Globalization;
using UnityEngine;

namespace PocketGrid.Data
{
    public struct FloatingTextStyle
    {
        public Font Font;
        public int FontSize;
        public Color TextColor;
        public Color OutlineColor;
        public float OutlineWidth;
        public float BounceScale;

        public static FloatingTextStyle Default(Color color) => new FloatingTextStyle
        {
            Font = null,
            FontSize = 26,
            TextColor = color,
            OutlineColor = new Color(0.06f, 0.05f, 0.08f, 1f),
            OutlineWidth = 2.2f,
            BounceScale = 1.3f
        };
    }

    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/FeedbackEventChannel.png")]
    [CreateAssetMenu(menuName = "PocketGrid/Feedback/Feedback Event Channel")]
    public sealed class FeedbackEventChannel : ScriptableObject
    {
        public event Action<FeedbackCueSO, Vector3, Transform> Requested;
        public event Action<float> CameraShakeRequested;
        public event Action<string, Vector3, Transform, Color> FloatingTextRequested;
        public event Action<string, Vector3, Transform, FloatingTextStyle> FloatingStyledTextRequested;

        public void SpawnNumber(int amount, Transform target, bool showPositiveSign = false, Color? color = null)
        {
            string format = showPositiveSign ? "+0;-0;0" : "0";
            SpawnWords(amount.ToString(format, CultureInfo.InvariantCulture), target, color);
        }

        public void SpawnWords(string text, Transform target, Color? color = null)
        {
            if (target != null) FloatingTextRequested?.Invoke(text, target.position, target, color ?? Color.white);
        }

        public void SpawnWords(string text, Vector3 position, Color? color = null)
        {
            FloatingTextRequested?.Invoke(text, position, null, color ?? Color.white);
        }

        public void SpawnStyledWords(string text, Vector3 position, Transform target, FloatingTextStyle style)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            FloatingStyledTextRequested?.Invoke(text, position, target, style);
        }

        public void Play(FeedbackCueSO cue, Vector3 position, Transform target = null)
        {
            if (cue == null) return;
            Requested?.Invoke(cue, position, target);
            if (cue.cameraShakeIntensity > 0f)
            {
                CameraShakeRequested?.Invoke(cue.cameraShakeIntensity);
            }
            if (!string.IsNullOrWhiteSpace(cue.popupText))
            {
                SpawnStyledWords(cue.popupText, position, target, cue.ToFloatingTextStyle());
            }
        }

        public void RequestCameraShake(float intensity)
        {
            if (intensity <= 0f) return;
            CameraShakeRequested?.Invoke(intensity);
        }
    }
}
