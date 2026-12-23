using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemyController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private Transform model;
    [SerializeField] private EnemyAnimator animationDriver;

    private const int ComboDamage = 10;
    private const float StaggerDuration = 1.5f;
    private CharacterController controller;
    private float fallSpeed;
    private float nextAttackTime;
    private float staggerUntil;
    private bool windingUp;
    private bool heavyAttack;
    private bool comboNext;
    private int comboHitsLeft;

    public bool CanBlock => staggerUntil <= 0f && !windingUp &&
        (animationDriver == null || !animationDriver.IsAttacking);

    public void SetTarget(Transform player)
    {
        target = player;
    }

    public void BreakGuard(float duration)
    {
        StaggerFor(duration);
        nextAttackTime = Mathf.Max(nextAttackTime, staggerUntil + attackInterval);
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (animationDriver == null) animationDriver = GetComponentInChildren<EnemyAnimator>();
        if (animationDriver == null)
        {
            Debug.LogError("Enemy needs an EnemyAnimator to time its attacks.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        fallSpeed += 9.81f * Time.deltaTime;
        CollisionFlags ground = controller.Move(Vector3.down * (fallSpeed * Time.deltaTime));
        if ((ground & CollisionFlags.Below) != 0) fallSpeed = 2f;

        if (staggerUntil > 0f)
        {
            if (Time.time < staggerUntil) return;
            ClearStagger();
        }

        if (target == null || !target.gameObject.activeInHierarchy ||
            (target.TryGetComponent(out IDamageable health) && !health.IsAlive))
        {
            ResetAttack();
            animationDriver.SetMoving(false);
            return;
        }

        // shortcut: flat ground only, use navigation when the map has obstacles.
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        float distance = direction.magnitude;
        if (distance > 0.001f && !heavyAttack)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        const float rangeTolerance = 0.01f;
        bool inRange = distance <= stopDistance + rangeTolerance;
        animationDriver.SetMoving(!inRange && !windingUp);

        if (windingUp)
        {
            bool facingTarget = !heavyAttack || Vector3.Dot(transform.forward, direction.normalized) >= 0.6f;
            UpdateAttack(inRange && facingTarget, health);
        }
        else if (!inRange)
        {
            float step = Mathf.Min(moveSpeed * Time.deltaTime, distance - stopDistance);
            controller.Move(direction.normalized * step);
        }
        else if (Time.time >= nextAttackTime)
        {
            windingUp = true;
            bool isCombo = comboNext;
            comboNext = animationDriver.HasCombo && !comboNext;
            heavyAttack = animationDriver.HasCombo && !isCombo;
            comboHitsLeft = isCombo ? 2 : 0;
            animationDriver.PlayAttack(isCombo);
            if (heavyAttack)
                CombatFeedback.Show(transform, "HEAVY ATTACK", new Color(1f, 0.55f, 0.3f));
            else if (animationDriver.HasShield)
                CombatFeedback.Show(transform, "GUARD OPEN", Color.yellow);
        }
    }

    private void UpdateAttack(bool inRange, IDamageable health)
    {
        if (!animationDriver.HasReachedHit(comboHitsLeft)) return;

        if (inRange && health != null)
        {
            int damage = comboHitsLeft > 0 ? ComboDamage : attackDamage;
            Debug.Log("Enemy attacked!", this);
            health.TakeDamage(damage, Stagger);
            if (!windingUp) return; // A parry cancels the rest of the attack.
        }

        if (comboHitsLeft == 2)
        {
            comboHitsLeft = 1;
            return;
        }

        ResetAttack();
        nextAttackTime = Time.time + attackInterval;
    }

    private void OnDisable()
    {
        ResetAttack();
        ClearStagger();
    }

    private void Stagger()
    {
        StaggerFor(StaggerDuration);
    }

    private void StaggerFor(float duration)
    {
        ResetAttack();
        if (animationDriver != null) animationDriver.PlayStagger();
        staggerUntil = Mathf.Max(staggerUntil, Time.time + duration);
        if (model != null) model.localRotation = Quaternion.Euler(0f, 0f, 15f);
        Debug.Log($"Enemy staggered for {duration} seconds.", this);
    }

    private void ClearStagger()
    {
        if (staggerUntil <= 0f) return;

        staggerUntil = 0f;
        if (model != null) model.localRotation = Quaternion.identity;
        if (animationDriver != null) animationDriver.EndStagger();
    }

    private void ResetAttack()
    {
        windingUp = false;
        heavyAttack = false;
        comboHitsLeft = 0;
    }
}
