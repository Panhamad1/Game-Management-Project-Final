using System;
using System.Collections.Generic;
using UnityEngine;

// Real trigger hitbox attached directly to the sword blade.
// Only active while the attack animation is in its swing window.
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class SwordHitbox : MonoBehaviour
{
    [SerializeField] private float rehitCooldown = 0.30f;

    public event Action OnHitLanded;

    private Collider hitboxCollider;
    private GameObject owner;
    private LayerMask enemyLayer;
    private float damage;
    private bool isActive;
    private readonly Dictionary<IDamageable, float> lastHitTimes = new Dictionary<IDamageable, float>();

    private void Awake()
    {
        hitboxCollider = GetComponent<Collider>();
        hitboxCollider.isTrigger = true;
        hitboxCollider.enabled = false;

        // Unity requires a Rigidbody on at least one side of a moving Trigger collider.
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    public void Configure(GameObject ownerObject, LayerMask targetLayers, float attackDamage)
    {
        owner = ownerObject;
        enemyLayer = targetLayers;
        damage = attackDamage;
    }

    public void BeginSwing()
    {
        lastHitTimes.Clear();
        isActive = true;
        if (hitboxCollider != null)
            hitboxCollider.enabled = true;
    }

    public void EndSwing()
    {
        isActive = false;
        if (hitboxCollider != null)
            hitboxCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other) => TryHit(other);
    private void OnTriggerStay(Collider other) => TryHit(other);

    private void TryHit(Collider other)
    {
        if (!isActive || other.gameObject == owner)
            return;

        if (((1 << other.gameObject.layer) & enemyLayer.value) == 0)
            return;

        if (!other.TryGetComponent(out IDamageable target))
            return;

        // Allow multi-hit swings (e.g., spin/double slash) to hit again after rehitCooldown.
        if (lastHitTimes.TryGetValue(target, out float lastTime) && Time.time - lastTime < rehitCooldown)
            return;

        lastHitTimes[target] = Time.time;
        if (target is EnemyHealth enemy)
            enemy.TakeDamage(damage, owner.transform.position);
        else
            target.TakeDamage(damage);
        OnHitLanded?.Invoke();
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null)
            return;

        Gizmos.color = isActive ? new Color(1f, 0.15f, 0.15f, 0.85f) : new Color(1f, 0.9f, 0.1f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
