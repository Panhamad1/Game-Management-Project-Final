using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackRange = 1.9f;
    [SerializeField] private float attackRadius = 0.85f;
    [SerializeField] private float swingActiveStartNormalized = 0.18f;
    [SerializeField] private float swingActiveEndNormalized = 0.78f;
    [SerializeField] private float hitstopDuration = 0.045f;
    [SerializeField] private float attackStaminaCost = 15f;
    [SerializeField] private float comboResetTime = 1.6f;
    [SerializeField] private float attackCooldown = 0.85f;
    [SerializeField] private float attackMoveLockTime = 0.85f;
    [SerializeField] private float attackYawOffset = 15f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Block & Parry")]
    [SerializeField] private float parryWindow = 0.25f;
    [SerializeField] private float blockDamageMultiplier = 0.3f;
    [SerializeField] private float blockStaminaDrainPerSec = 10f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 15f;
    [SerializeField] private float staminaRegenDelay = 1f;

    [Header("Input")]
    [SerializeField] private InputActionReference attackAction;
    [SerializeField] private InputActionReference blockAction;

    public float CurrentStamina { get; private set; }
    public bool IsBlocking { get; private set; }
    public bool IsAttacking => Time.time - lastAttackTime < attackMoveLockTime;
    public float BlockDamageMultiplier => blockDamageMultiplier;

    public event Action<float, float> OnStaminaChanged;
    public event Action OnParrySuccess;

    private bool IsBlockHeld => blockAction != null && blockAction.action.IsPressed();

    private int comboStep;
    private float lastAttackTime = -999f;
    private bool queuedAttack;
    private bool swingWindowOpen;
    private float hitstopTimer;
    private float parryTimer;
    private float parrySuccessTimer;
    private float lastStaminaUseTime;
    private Animator animator;
    private PlayerHealth health;
    private SwordHitbox swordHitbox;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int ComboStepHash = Animator.StringToHash("ComboStep");
    private static readonly int FinisherVariantHash = Animator.StringToHash("FinisherVariant");
    private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");
    private static readonly int BlockImpactHash = Animator.StringToHash("BlockImpact");
    private static readonly int Slash1Hash = Animator.StringToHash("Slash1");
    private static readonly int Slash2Hash = Animator.StringToHash("Slash2");
    private static readonly int FinisherJumpHash = Animator.StringToHash("FinisherJump");
    private static readonly int FinisherSpinHash = Animator.StringToHash("FinisherSpin");

    private void Awake()
    {
        CurrentStamina = maxStamina;
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<PlayerHealth>();
        swordHitbox = GetComponentInChildren<SwordHitbox>();
        if (swordHitbox != null)
        {
            swordHitbox.Configure(gameObject, enemyLayer, attackDamage);
            swordHitbox.OnHitLanded += HandleSwordHit;
        }
    }

    private void OnDestroy()
    {
        if (swordHitbox != null)
            swordHitbox.OnHitLanded -= HandleSwordHit;
    }

    private void OnEnable()
    {
        if (attackAction != null)
        {
            attackAction.action.Enable();
            attackAction.action.performed += OnAttackPerformed;
        }

        if (blockAction != null)
        {
            blockAction.action.performed += OnBlockPerformed;
            blockAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (attackAction != null)
        {
            attackAction.action.performed -= OnAttackPerformed;
            attackAction.action.Disable();
        }

        if (blockAction != null)
        {
            blockAction.action.performed -= OnBlockPerformed;
            blockAction.action.Disable();
        }

        IsBlocking = false;
        parryTimer = 0f;
        queuedAttack = false;
        swingWindowOpen = false;
        if (swordHitbox != null)
            swordHitbox.EndSwing();
        if (animator != null)
            animator.SetBool(IsBlockingHash, false);
    }

    private void Update()
    {
        if (parryTimer > 0f)
            parryTimer -= Time.deltaTime;

        if (parrySuccessTimer > 0f)
            parrySuccessTimer -= Time.deltaTime;

        if (hitstopTimer > 0f)
        {
            hitstopTimer -= Time.unscaledDeltaTime;
            if (hitstopTimer <= 0f && animator != null)
                animator.speed = 1f;
        }

        UpdateSwingHitbox();

        UpdateBlock();
        RegenerateStamina();

        // Fire a buffered combo click only after the current swing finishes (>= 0.85 normalizedTime).
        if (queuedAttack && CanStartNextAttack())
        {
            queuedAttack = false;
            ExecuteAttack();
        }

        if (animator != null)
            animator.SetBool(IsBlockingHash, IsBlocking);
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        float center = Screen.width * 0.5f;

        if (parrySuccessTimer > 0f)
            GUI.Box(new Rect(center - 90f, 20f, 180f, 40f), "PARRY!");
        else if (parryTimer > 0f)
            GUI.Box(new Rect(center - 90f, 20f, 180f, 40f), "PARRY READY");
        else if (IsBlocking)
            GUI.Box(new Rect(center - 90f, 20f, 180f, 40f), "BLOCKING");

        GUI.Box(new Rect(center - 90f, 66f, 180f, 30f),
            $"STAMINA: {Mathf.CeilToInt(CurrentStamina)} / {Mathf.CeilToInt(maxStamina)}");
    }
#endif

    public bool TryParry()
    {
        if (parryTimer <= 0f)
            return false;

        parryTimer = 0f;
        parrySuccessTimer = 0.8f;
        TriggerBlockImpact();
        OnParrySuccess?.Invoke();
        Debug.Log("Parry!");
        return true;
    }

    public void TriggerBlockImpact()
    {
        if (animator != null)
            animator.SetTrigger(BlockImpactHash);
    }

    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        bool blockActive = IsBlocking || (IsBlockHeld && CurrentStamina > 0f);
        if ((health != null && health.IsDead) || blockActive)
            return;

        if (!CanStartNextAttack())
        {
            // Buffer the next combo click instead of cutting the current swing short.
            if (comboStep < 3)
                queuedAttack = true;
            return;
        }

        ExecuteAttack();
    }

    private bool CanStartNextAttack()
    {
        if (Time.time - lastAttackTime < attackCooldown)
            return false;

        if (animator != null && !animator.IsInTransition(0))
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (IsAttackState(state) && state.normalizedTime < 0.85f)
                return false;
        }

        return true;
    }

    private static bool IsAttackState(AnimatorStateInfo state)
    {
        return state.shortNameHash == Slash1Hash ||
               state.shortNameHash == Slash2Hash ||
               state.shortNameHash == FinisherJumpHash ||
               state.shortNameHash == FinisherSpinHash;
    }

    private void ExecuteAttack()
    {
        bool blockActive = IsBlocking || (IsBlockHeld && CurrentStamina > 0f);
        if ((health != null && health.IsDead) || blockActive || !ConsumeStamina(attackStaminaCost))
            return;

        if (Time.time - lastAttackTime > comboResetTime)
            comboStep = 0;

        comboStep = (comboStep % 3) + 1;
        lastAttackTime = Time.time;

        // Snap facing toward camera forward (with slight yaw offset to counter Mixamo's left-angled swing).
        if (Camera.main != null)
        {
            Vector3 lookForward = Camera.main.transform.forward;
            lookForward.y = 0f;
            if (lookForward.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookForward.normalized) * Quaternion.Euler(0f, attackYawOffset, 0f);
        }

        if (animator != null)
        {
            animator.SetInteger(ComboStepHash, comboStep);
            if (comboStep == 3)
                animator.SetInteger(FinisherVariantHash, UnityEngine.Random.Range(0, 2));
            animator.SetTrigger(AttackHash);
        }

        if (swordHitbox != null)
        {
            // Refresh in case Inspector values changed during testing.
            swordHitbox.Configure(gameObject, enemyLayer, attackDamage);
            swingWindowOpen = false;
        }
        else
        {
            // Fallback when no sword mesh is attached (e.g., unit test capsule).
            PerformHitCheck();
        }
        Debug.Log($"Attack Combo Hit {comboStep}/3");
    }

    private void HandleSwordHit()
    {
        if (animator == null || hitstopDuration <= 0f)
            return;

        // Brief impact freeze adds physical weight when the blade connects.
        animator.speed = 0f;
        hitstopTimer = hitstopDuration;
    }

    private void UpdateSwingHitbox()
    {
        if (swordHitbox == null)
            return;

        bool shouldBeOpen = false;
        if (animator != null)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            float t = state.normalizedTime;
            shouldBeOpen = IsAttackState(state) && t >= swingActiveStartNormalized && t <= swingActiveEndNormalized;
        }

        if (shouldBeOpen && !swingWindowOpen)
        {
            swingWindowOpen = true;
            swordHitbox.BeginSwing();
        }
        else if (!shouldBeOpen && swingWindowOpen)
        {
            swingWindowOpen = false;
            swordHitbox.EndSwing();
        }
    }

    private void PerformHitCheck()
    {
        Vector3 hitCenter = transform.position + transform.forward * (attackRange * 0.5f) + Vector3.up;
        Collider[] hits = Physics.OverlapSphere(hitCenter, attackRadius, enemyLayer);

        foreach (Collider hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            if (hit.TryGetComponent(out EnemyHealth enemy))
                enemy.TakeDamage(attackDamage, transform.position);
            else if (hit.TryGetComponent(out IDamageable target))
                target.TakeDamage(attackDamage);
        }
    }

    private void OnBlockPerformed(InputAction.CallbackContext ctx)
    {
        if (CurrentStamina > 0f)
            parryTimer = parryWindow;
    }

    private void UpdateBlock()
    {
        IsBlocking = IsBlockHeld && CurrentStamina > 0f;
        if (!IsBlocking)
            return;

        float drain = blockStaminaDrainPerSec * Time.deltaTime;
        IsBlocking = CurrentStamina > drain;
        if (!IsBlocking)
            parryTimer = 0f;
        ConsumeStamina(Mathf.Min(drain, CurrentStamina));
    }

    private bool ConsumeStamina(float amount)
    {
        if (CurrentStamina < amount)
            return false;

        CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
        lastStaminaUseTime = Time.time;
        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
        return true;
    }

    private void RegenerateStamina()
    {
        if (IsBlockHeld || Time.time - lastStaminaUseTime < staminaRegenDelay || CurrentStamina >= maxStamina)
            return;

        CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenRate * Time.deltaTime);
        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
    }
}
