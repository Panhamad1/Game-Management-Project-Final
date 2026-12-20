using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackRadius = 1f;
    [SerializeField] private float attackStaminaCost = 15f;
    [SerializeField] private float comboResetTime = 1.2f;
    [SerializeField] private float attackCooldown = 0.35f;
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
    public float BlockDamageMultiplier => blockDamageMultiplier;

    public event Action<float, float> OnStaminaChanged;
    public event Action OnParrySuccess;

    private bool IsBlockHeld => blockAction != null && blockAction.action.IsPressed();

    private int comboStep;
    private float lastAttackTime = -999f;
    private float parryTimer;
    private float parrySuccessTimer;
    private float lastStaminaUseTime;

    private void Awake()
    {
        CurrentStamina = maxStamina;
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
    }

    private void Update()
    {
        if (parryTimer > 0f)
            parryTimer -= Time.deltaTime;

        if (parrySuccessTimer > 0f)
            parrySuccessTimer -= Time.deltaTime;

        UpdateBlock();
        RegenerateStamina();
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
        OnParrySuccess?.Invoke();
        Debug.Log("Parry!");
        return true;
    }

    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        if (IsBlocking || Time.time - lastAttackTime < attackCooldown || !ConsumeStamina(attackStaminaCost))
            return;

        if (Time.time - lastAttackTime > comboResetTime)
            comboStep = 0;

        comboStep = (comboStep % 3) + 1;
        lastAttackTime = Time.time;

        PerformHitCheck();
        Debug.Log($"Attack Combo Hit {comboStep}/3");
    }

    private void PerformHitCheck()
    {
        Vector3 hitCenter = transform.position + transform.forward * (attackRange * 0.5f) + Vector3.up;
        Collider[] hits = Physics.OverlapSphere(hitCenter, attackRadius, enemyLayer);

        foreach (Collider hit in hits)
        {
            if (hit.TryGetComponent(out IDamageable target) && hit.gameObject != gameObject)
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
