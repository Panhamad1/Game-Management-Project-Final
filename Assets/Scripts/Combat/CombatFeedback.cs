using System.Collections.Generic;
using UnityEngine;

public class CombatFeedback : MonoBehaviour
{
    public enum Sound { SwordHit, ShieldBlock, Parry }

    private const float Lifetime = 0.85f;
    private static readonly AudioClip[] clips = new AudioClip[3];
    private readonly List<Popup> popups = new List<Popup>();
    private GUIStyle style;

    public static void Play(Transform fighter, Sound sound)
    {
        int index = (int)sound;
        if (clips[index] == null) clips[index] = Resources.Load<AudioClip>($"CombatAudio/{sound}");
        if (clips[index] == null) return;

        if (!fighter.TryGetComponent(out AudioSource source))
        {
            source = fighter.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        source.PlayOneShot(clips[index], 0.6f);
    }

    private struct Popup
    {
        public Vector3 Position;
        public string Text;
        public Color Color;
        public float StartTime;
    }

    public static void Show(Transform fighter, string text, Color color)
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        if (!camera.TryGetComponent(out CombatFeedback feedback))
            feedback = camera.gameObject.AddComponent<CombatFeedback>();

        float height = 1.5f;
        if (fighter.TryGetComponent(out CharacterController body))
            height = body.bounds.max.y - fighter.position.y + 0.18f;

        feedback.popups.Add(new Popup
        {
            Position = fighter.position + Vector3.up * height,
            Text = text,
            Color = color,
            StartTime = Time.time
        });
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0f) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 25,
                wordWrap = false
            };
        }

        Camera camera = GetComponent<Camera>();
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup popup = popups[i];
            float progress = (Time.time - popup.StartTime) / Lifetime;
            if (progress >= 1f)
            {
                popups.RemoveAt(i);
                continue;
            }

            Vector3 point = camera.WorldToScreenPoint(popup.Position + Vector3.up * progress * 0.65f);
            if (point.z <= 0f) continue;
            Rect rect = new Rect(point.x - 125f, Screen.height - point.y - 18f, 250f, 36f);
            float opacity = 1f - Mathf.InverseLerp(0.55f, 1f, progress);
            style.normal.textColor = new Color(0f, 0f, 0f, opacity);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), popup.Text, style);
            style.normal.textColor = new Color(popup.Color.r, popup.Color.g, popup.Color.b, opacity);
            GUI.Label(rect, popup.Text, style);
        }
    }
}
