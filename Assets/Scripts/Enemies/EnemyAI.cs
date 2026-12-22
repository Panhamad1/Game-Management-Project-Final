using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemyAI : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float windupDuration = 0.5f;
    [SerializeField] private Transform model;
    [SerializeField] private EnemyAnimator animationDriver;
    [SerializeField] private bool showPlaceholderWindup;
    [SerializeField] private bool useTwoHitCombo;

    private const int ComboDamage = 10;
    private const float ComboWindup = 0.5f;
    private const float ComboHitGap = 0.35f;
    private const float StaggerDuration = 1.5f;
    private CharacterController controller;
    private float nextAttackTime;
    private float attackHitTime;
    private float staggerUntil;
    private bool windingUp;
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
    }

    private void Update()
    {
        if (staggerUntil > 0f)
        {
            if (Time.time < staggerUntil) return;
            ClearStagger();
        }

        if (target == null || !target.gameObject.activeInHierarchy ||
            (target.TryGetComponent(out IDamageable health) && !health.IsAlive))
        {
            ResetAttackPose();
            if (animationDriver != null) animationDriver.SetMoving(false);
            return;
        }

        // shortcut: flat ground only; use navigation when the map has obstacles.
        Vector3 targetPosition = target.position;
        targetPosition.y = transform.position.y;

        Vector3 direction = targetPosition - transform.position;
        float distance = direction.magnitude;
        if (distance > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        const float rangeTolerance = 0.01f;
        bool inRange = distance <= stopDistance + rangeTolerance;
        if (animationDriver != null) animationDriver.SetMoving(!inRange && !windingUp);

        if (windingUp)
        {
            bool readyToHit = animationDriver != null && (!useTwoHitCombo || animationDriver.HasCombo)
                ? animationDriver.HasReachedHit(comboHitsLeft)
                : Time.time >= attackHitTime;
            if (!readyToHit) return;

            int damage = comboHitsLeft > 0 ? ComboDamage : attackDamage;
            if (inRange) Attack(damage);
            if (!windingUp) return;

            if (comboHitsLeft == 2)
            {
                comboHitsLeft = 1;
                attackHitTime = Time.time + ComboHitGap;
                if (showPlaceholderWindup && model != null) model.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            }
            else
            {
                ResetAttackPose();
                nextAttackTime = Time.time + attackInterval;
            }
            return;
        }

        if (!inRange)
        {
            float step = Mathf.Min(moveSpeed * Time.deltaTime, distance - stopDistance);
            controller.Move(direction.normalized * step);
        }
        else if (Time.time >= nextAttackTime)
        {
            windingUp = true;
            bool isCombo = useTwoHitCombo && comboNext;
            comboNext = useTwoHitCombo && !comboNext;
            comboHitsLeft = isCombo ? 2 : 0;
            attackHitTime = Time.time + (isCombo ? ComboWindup : windupDuration);
            if (animationDriver != null) animationDriver.PlayAttack(isCombo);
            if (showPlaceholderWindup && model != null) model.localRotation = Quaternion.Euler(-25f, 0f, 0f);
        }
    }

    private void OnDisable()
    {
        ResetAttackPose();
        ClearStagger();
    }

    private void Stagger()
    {
        StaggerFor(StaggerDuration);
    }

    private void StaggerFor(float duration)
    {
        ResetAttackPose();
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

    private void ResetAttackPose()
    {
        if (!windingUp) return;

        if (showPlaceholderWindup && model != null) model.localRotation = Quaternion.identity;
        windingUp = false;
        comboHitsLeft = 0;
    }

    private void Attack(int damage)
    {
        Debug.Log("Enemy attacked!", this);
        if (target.TryGetComponent(out IDamageable health))
        {
            health.TakeDamage(damage, Stagger);
        }
    }
}
