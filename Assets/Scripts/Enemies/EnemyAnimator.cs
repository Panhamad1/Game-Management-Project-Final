using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EnemyAnimator : MonoBehaviour
{
    private static readonly int Moving = Animator.StringToHash("Moving");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Combo = Animator.StringToHash("Combo");
    private static readonly int ComboState = Animator.StringToHash("Base Layer.Combo");
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int BlockState = Animator.StringToHash("Base Layer.Block");
    private static readonly int StaggeredState = Animator.StringToHash("Base Layer.Staggered");
    [SerializeField, Range(0.05f, 0.95f)] private float hitPoint = 0.45f;
    [SerializeField] private float attackTurnDegrees;
    [SerializeField, Range(0.05f, 0.95f)] private float firstComboHit = 0.39f;
    [SerializeField, Range(0.05f, 0.95f)] private float secondComboHit = 0.78f;

    private Animator animator;

    public bool IsAttacking => IsAttackState(animator.GetCurrentAnimatorStateInfo(0)) ||
        (animator.IsInTransition(0) && IsAttackState(animator.GetNextAnimatorStateInfo(0)));

    public bool HasCombo => animator.HasState(0, ComboState);
    public bool HasShield => animator.HasState(0, BlockState);

    private static bool IsAttackState(AnimatorStateInfo state)
    {
        return state.shortNameHash == Attack || state.shortNameHash == Combo;
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void LateUpdate()
    {
        if (attackTurnDegrees == 0f) return;

        // Aim the wide slash at the player, then return the model to its normal pose.
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        float turn = 0f;
        if (state.shortNameHash == Attack)
        {
            float progress = Mathf.Clamp01(state.normalizedTime);
            turn = attackTurnDegrees * Mathf.Sin(progress * Mathf.PI);
        }
        transform.localRotation = Quaternion.Euler(0f, turn, 0f);
    }

    public void SetMoving(bool moving)
    {
        animator.SetBool(Moving, moving);
    }

    public void PlayAttack(bool combo)
    {
        if (combo) animator.CrossFadeInFixedTime(ComboState, 0.05f, 0);
        else animator.SetTrigger(Attack);
    }

    public bool HasReachedHit(int comboHitsLeft)
    {
        int attackState = comboHitsLeft == 0 ? Attack : Combo;
        float contact = comboHitsLeft switch
        {
            2 => firstComboHit,
            1 => secondComboHit,
            _ => hitPoint
        };

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash == attackState) return state.normalizedTime >= contact;

        if (!animator.IsInTransition(0)) return false;

        state = animator.GetNextAnimatorStateInfo(0);
        return state.shortNameHash == attackState && state.normalizedTime >= contact;
    }

    public void PlayBlock()
    {
        if (!animator.HasState(0, BlockState) || IsAttacking) return;

        animator.CrossFadeInFixedTime(BlockState, 0.05f, 0);
    }

    public void PlayStagger()
    {
        animator.ResetTrigger(Attack);
        SetMoving(false);
        animator.Play(animator.HasState(0, StaggeredState) ? StaggeredState : Idle, 0, 0f);
    }

    public void EndStagger()
    {
        if (animator.GetCurrentAnimatorStateInfo(0).fullPathHash == StaggeredState)
            animator.CrossFadeInFixedTime(Idle, 0.05f, 0);
    }
}
