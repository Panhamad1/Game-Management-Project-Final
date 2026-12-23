using System;
using System.Collections.Generic;
using UnityEngine;

// Real trigger hitbox attached directly to the sword blade.
// Only active while the attack animation is in its swing window.
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class SwordHitbox : MonoBehaviour
{
    public event Action OnHitLanded;

    private Collider hitboxCollider;
    private GameObject owner;
    private LayerMask enemyLayer;
    private float damage;
    private bool isActive;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider[] nearbyTargets = new Collider[16];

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
        hitTargets.Clear();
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

    public void CheckForwardReach(float range)
    {
        Vector3 origin = owner.transform.position + Vector3.up;
        int count = Physics.OverlapSphereNonAlloc(origin, range, nearbyTargets, enemyLayer, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider target = nearbyTargets[i];
            Vector3 direction = target.bounds.center - origin;
            float height = direction.y;
            direction.y = 0f;
            if (Mathf.Abs(height) > 1.4f || Vector3.Dot(owner.transform.forward, direction.normalized) < 0.65f)
                continue;
            TryHit(target);
        }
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

        if (!target.IsAlive || !hitTargets.Add(target))
            return;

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
