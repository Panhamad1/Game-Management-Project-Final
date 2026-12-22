using UnityEngine;

// Simple sandbox target that implements IDamageable so you can test combos without EnemyAI.
public class TrainingDummy : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 2f;

    private float currentHealth;
    private float hitFlashTimer;
    private float tiltAngle;
    private float respawnTimer;
    private bool defeated;

    public bool IsAlive => !defeated;

    private MeshRenderer[] renderers;
    private Color[] baseColors;
    private Transform healthBarFill;
    private Vector3 initialBarScale;
    private Quaternion baseRotation;

    private void Awake()
    {
        currentHealth = maxHealth;
        baseRotation = transform.rotation;
        renderers = GetComponentsInChildren<MeshRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].sharedMaterial != null && renderers[i].sharedMaterial.HasProperty("_BaseColor"))
                baseColors[i] = renderers[i].sharedMaterial.GetColor("_BaseColor");
        }

        healthBarFill = transform.Find("HealthBar/Fill");
        if (healthBarFill != null)
            initialBarScale = healthBarFill.localScale;
    }

    private void Update()
    {
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f)
                ApplyColor(useFlash: false);
        }

        if (tiltAngle > 0.01f)
        {
            tiltAngle = Mathf.Lerp(tiltAngle, 0f, 10f * Time.deltaTime);
            transform.rotation = baseRotation * Quaternion.Euler(-tiltAngle, 0f, 0f);
        }

        if (defeated)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                defeated = false;
                currentHealth = maxHealth;
                transform.rotation = baseRotation;
                UpdateHealthBar();
                SetBodyVisible(true);
            }
        }
    }

    public void TakeDamage(float amount, System.Action onParried = null)
    {
        if (defeated || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        hitFlashTimer = 0.12f;
        tiltAngle = 18f;
        ApplyColor(useFlash: true);
        UpdateHealthBar();
        Debug.Log($"TrainingDummy took {amount:F0} dmg ({currentHealth:F0}/{maxHealth:F0} HP)");

        if (currentHealth <= 0f)
        {
            defeated = true;
            respawnTimer = respawnDelay;
            SetBodyVisible(false);
            Debug.Log("TrainingDummy defeated! Respawning in 2s...");
        }
    }

    private void ApplyColor(bool useFlash)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || renderers[i].transform == healthBarFill)
                continue;
            if (renderers[i].material.HasProperty("_BaseColor"))
                renderers[i].material.SetColor("_BaseColor", useFlash ? Color.white : baseColors[i]);
        }
    }

    private void UpdateHealthBar()
    {
        if (healthBarFill == null)
            return;

        float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        healthBarFill.localScale = new Vector3(initialBarScale.x * ratio, initialBarScale.y, initialBarScale.z);
    }

    private void SetBodyVisible(bool visible)
    {
        foreach (var r in renderers)
        {
            if (r != null)
                r.enabled = visible;
        }
        var col = GetComponent<Collider>();
        if (col != null)
            col.enabled = visible;
    }

    private void OnDrawGizmos()
    {
        var col = GetComponent<CapsuleCollider>();
        if (col == null)
            return;

        Gizmos.color = hitFlashTimer > 0f ? new Color(0.2f, 1f, 0.2f, 0.95f) : new Color(0.1f, 0.85f, 1f, 0.7f);
        Vector3 center = transform.TransformPoint(col.center);
        Vector3 top = center + Vector3.up * (col.height * 0.5f - col.radius);
        Vector3 bottom = center - Vector3.up * (col.height * 0.5f - col.radius);
        Gizmos.DrawWireSphere(top, col.radius);
        Gizmos.DrawWireSphere(bottom, col.radius);
        Gizmos.DrawWireCube(center, new Vector3(col.radius * 2f, col.height, col.radius * 2f));
    }
}
