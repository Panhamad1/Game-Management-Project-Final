using UnityEngine;

[RequireComponent(typeof(EnemyHealth))]
public class ShieldStaminaBar : MonoBehaviour
{
    [SerializeField] private float heightAboveCenter = 1.25f;

    private static readonly Color EmptyColor = new Color(0.26f, 0.26f, 0.26f);
    private EnemyHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !health.IsAlive) return;

        Camera camera = Camera.main;
        if (camera == null) return;

        Vector3 position = camera.WorldToScreenPoint(transform.position + Vector3.up * heightAboveCenter);
        if (position.z <= camera.nearClipPlane) return;

        const float segmentWidth = 24f;
        const float segmentHeight = 8f;
        const float gap = 3f;
        int capacity = health.ShieldCapacity;
        float width = capacity * segmentWidth + (capacity - 1) * gap;
        float x = position.x - width / 2f;
        float y = Screen.height - position.y;

        Color previousColor = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - gap, y - gap, width + 2f * gap, segmentHeight + 2f * gap), Texture2D.whiteTexture);

        for (int segment = 0; segment < capacity; segment++)
        {
            GUI.color = segment < health.ShieldStamina ? Color.white : EmptyColor;
            float segmentX = x + segment * (segmentWidth + gap);
            GUI.DrawTexture(new Rect(segmentX, y, segmentWidth, segmentHeight), Texture2D.whiteTexture);
        }

        GUI.color = previousColor;
    }
}
