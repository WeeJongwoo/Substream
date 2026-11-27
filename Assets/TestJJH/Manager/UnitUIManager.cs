using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class UnitUIManager<TSystem> : BaseUI<TSystem>
    where TSystem : UnitManagingSystem
{
    [SerializeField] protected float battleSpeed = 1.0f;
    [SerializeField] private AmountText m_amountTextPrefab;
    [SerializeField] private Transform m_amountTextParent;
    [SerializeField] private UnitSlot m_unitPrefab;
    [SerializeField] private RectTransform[] m_unitUIPosition;

    private Dictionary<Unit, UnitSlot> m_unitUISlot;
    private ObjectPool<AmountText> m_textPool;

    private bool m_entryStarted = false;

    public bool IsEntryCompleted { get; private set; }

    // =====================================================
    // UnitSlot / initialization
    // =====================================================

    public UnitSlot UnitSlot(Unit unit)
    {
        return m_unitUISlot[unit];
    }

    public bool TryGetUnitSlot(Unit unit, out UnitSlot slot)
    {
        slot = null;
        return unit != null && m_unitUISlot != null &&
            m_unitUISlot.TryGetValue(unit, out slot) && slot != null;
    }

    public UnitSlot UnitSlotByKey(int identifierKey)
    {
        return UnitSlot(m_model.UnitByBattleKey(identifierKey));
    }

    public Vector3 UnitTransformPosition(Unit unit)
    {
        return UnitSlot(unit).transform.position;
    }

    // Current visual position, independent of the formation slot.
    public Vector3 UnitSpinePosition(Unit unit)
    {
        return UnitSlot(unit).UnitSpine.transform.position;
    }

    // Preserve existing MonsterUIManager.UnitPos callers.
    public Vector3 UnitPos(Unit unit)
    {
        return UnitTransformPosition(unit);
    }

    public override void Initialize()
    {
        m_textPool = new ObjectPool<AmountText>(
            m_amountTextPrefab, 64, m_amountTextParent);
    }

    // InitializeReference is inherited from BaseManager;
    // it assigns m_masterManager.
    public override void DataInitialize()
    {
        m_unitUISlot = new Dictionary<Unit, UnitSlot>(4);

        int i = 0;
        foreach (Unit unit in m_model.Units)
        {
            UnitSlot slot = Instantiate(m_unitPrefab);
            slot.transform.parent = transform;
            slot.Initialize();
            slot.GetComponent<RectTransform>().position =
                m_unitUIPosition[i].position;
            slot.gameObject.name += (i + 1).ToString();

            ConfigureUnitSlot(unit, slot);
            m_unitUISlot.Add(unit, slot);
            i++;
        }

        m_entryStarted = false;
        IsEntryCompleted = false;
    }

    protected virtual void ConfigureUnitSlot(Unit unit, UnitSlot slot)
    {
    }

    public override void Synchronization()
    {
        foreach (Unit unit in m_model.Units)
        {
            UnitSlot slot = UnitSlot(unit);
            HealthBarState state = slot.HealthBarState;

            state.HP = unit.HealthValue.Now;
            state.MaxHP = unit.MaxHealthValue.Now;
            state.Shield = unit.ShieldValue.Now;

            InitializeSliderRange(slot);

            ApplyHealthBar(
                slot,
                state.HP,
                state.MaxHP,
                state.Shield
            );
        }

        // 최초 Synchronization에서만 입장 연출 실행
        if (!m_entryStarted)
        {
            m_entryStarted = true;
            StartCoroutine(EntryProcess());
        }
    }

    private IEnumerator EntryProcess()
    {
        List<Coroutine> entryCoroutines =
            new List<Coroutine>();

        foreach (var pair in m_unitUISlot)
        {
            if (pair.Key.IsDead)
                continue;

            Coroutine coroutine = StartCoroutine(
                EntryEvent(pair.Value)
            );

            entryCoroutines.Add(coroutine);
        }

        // 모든 유닛의 입장 애니메이션 완료 대기
        foreach (Coroutine coroutine in entryCoroutines)
        {
            yield return coroutine;
        }

        IsEntryCompleted = true;
    }

    private IEnumerator EntryEvent(UnitSlot slot)
    {
        if (slot == null ||
            slot.SkeletonAnimation == null)
        {
            yield break;
        }

        // 초기화 시점의 Spine 상태 보장
        slot.SkeletonAnimation.Initialize(false);

        if (!CanPlayAnimation(slot))
            yield break;

        while (slot.IsAnimationBusy)
        {
            if (!CanPlayAnimation(slot))
                yield break;

            yield return null;
        }

        if (!CanPlayAnimation(slot))
            yield break;

        slot.IsAnimationBusy = true;

        try
        {
            if (HasAnimation(slot, "entry"))
            {
                bool entryCompleted = false;

                yield return SkeletonAnimationController.PlayOnce(
                    slot.SkeletonAnimation,
                    "entry",
                    result => entryCompleted = result
                );

                if (!entryCompleted)
                {
                    Debug.LogWarning(
                        "Entry animation interrupted.",
                        slot
                    );
                }
            }
            else
            {
                Debug.LogWarning(
                    "Missing Spine animation: entry",
                    slot
                );
            }
        }
        finally
        {
            // Idle 루프 재생 및 Busy 해제
            FinishAnimation(slot);
        }
    }

    public void SetNowTurnIndicator(Unit unit)
    {
        foreach (var pair in m_unitUISlot)
            pair.Value.NowTurnIndicator.gameObject.SetActive(false);

        if (TryGetUnitSlot(unit, out UnitSlot slot))
            slot.NowTurnIndicator.gameObject.SetActive(true);
    }

    // =====================================================
    // Shared animation state management
    // =====================================================

    private bool CanPlayAnimation(UnitSlot slot)
    {
        if (slot == null || slot.UnitSpine == null ||
            !slot.UnitSpine.activeInHierarchy)
            return false;

        var animation = slot.SkeletonAnimation;
        if (animation == null || !animation.isActiveAndEnabled ||
            animation.AnimationState == null || animation.Skeleton == null)
            return false;

        return animation.AnimationState.GetCurrent(0)?.Animation?.Name
            != "death";
    }

    private bool HasAnimation(UnitSlot slot, string animationName)
    {
        return slot != null && slot.SkeletonAnimation != null &&
            slot.SkeletonAnimation.Skeleton?.Data.FindAnimation(animationName) != null;
    }

    private void RestoreIdle(UnitSlot slot)
    {
        if (!CanPlayAnimation(slot))
            return;

        var animation = slot.SkeletonAnimation;
        var track = animation.AnimationState.GetCurrent(0);
        if (track?.Animation?.Name == "idle" && track.Loop)
            return;

        if (!HasAnimation(slot, "idle"))
        {
            Debug.LogWarning("Missing Spine animation: idle", slot);
            return;
        }

        SkeletonAnimationController.PlayLoop(animation, "idle");
    }

    private void FinishAnimation(UnitSlot slot, Vector3? originalLocalPosition = null)
    {
        if (slot == null)
            return;

        try
        {
            if (CanPlayAnimation(slot))
            {
                if (originalLocalPosition.HasValue)
                    slot.UnitSpine.transform.localPosition = originalLocalPosition.Value;

                RestoreIdle(slot);
            }
        }
        finally
        {
            slot.IsAnimationBusy = false;
        }
    }

    public IEnumerator UnitAnim(Unit unit, EUnitAnimType animType, Unit target)
    {
        if (animType == EUnitAnimType.E_DEFAULT ||
            !TryGetUnitSlot(unit, out UnitSlot slot))
            yield break;

        while (slot.IsAnimationBusy)
        {
            if (unit.IsDead || !CanPlayAnimation(slot))
                yield break;
            yield return null;
        }

        if (unit.IsDead || !CanPlayAnimation(slot))
            yield break;

        slot.IsAnimationBusy = true;
        // Save the visual offset relative to its parent, not the slot's world position.
        Vector3 originalLocalPosition = slot.UnitSpine.transform.localPosition;
        bool retreatStarted = false;

        try
        {
            switch (animType)
            {
                case EUnitAnimType.E_CASTING:
                    yield return CastEvent(unit);
                    break;

                case EUnitAnimType.E_ATTACK:
                    {
                        bool attackCompleted = false;
                        yield return AttackEvent(unit, target,
                            completed => attackCompleted = completed);

                        if (attackCompleted && CanPlayAnimation(slot))
                        {
                            StartCoroutine(ReturnToIdleWithFlag(slot, originalLocalPosition));
                            retreatStarted = true;
                        }
                        break;
                    }

                case EUnitAnimType.E_SPECIAL:
                    yield return SpecialEvent(unit);
                    if (CanPlayAnimation(slot))
                    {
                        StartCoroutine(ReturnToIdleWithFlag(slot, originalLocalPosition));
                        retreatStarted = true;
                    }
                    break;
            }
        }
        finally
        {
            // When retreat is started, ownership is transferred to it.
            if (!retreatStarted)
                FinishAnimation(slot, originalLocalPosition);
        }
    }

    // Translate a world-space destination into the Spine object's parent space.
    // InverseTransformPoint accounts for the monster rotation and parent scale.
    protected Vector3 ToSpineLocalPosition(UnitSlot slot, Vector3 worldPosition)
    {
        Transform parent = slot.UnitSpine.transform.parent;
        return parent != null ? parent.InverseTransformPoint(worldPosition) : worldPosition;
    }

    // Only the visual child may move during an animation.
    // The destination is expressed in the parent's local coordinates.
    protected IEnumerator MoveSpine(UnitSlot slot, Vector3 endLocalPosition, float duration)
    {
        if (slot == null || slot.UnitSpine == null)
            yield break;

        Transform spine = slot.UnitSpine.transform;
        if (!spine.gameObject.activeInHierarchy)
            yield break;

        Vector3 startLocalPosition = spine.localPosition;
        if (duration <= 0f)
        {
            spine.localPosition = endLocalPosition;
            yield break;
        }

        float elapsedTime = 0f;
        const float curve = 3f;
        float logMax = Mathf.Log(1f + curve);

        while (elapsedTime < duration)
        {
            if (spine == null || !spine.gameObject.activeInHierarchy)
                yield break;

            elapsedTime += Time.unscaledDeltaTime * battleSpeed;
            float t = Mathf.Clamp01(elapsedTime / duration);
            float logT = Mathf.Log(1f + curve * t) / logMax;
            float easedT = 1f - Mathf.Pow(1f - logT, 2.5f);
            spine.localPosition = Vector3.Lerp(startLocalPosition, endLocalPosition, easedT);
            yield return null;
        }

        if (spine != null && spine.gameObject.activeInHierarchy)
            spine.localPosition = endLocalPosition;
    }

    private bool TryGetTargetPosition(Unit target, out Vector3 position)
    {
        position = default;
        if (target == null || m_masterManager == null)
            return false;

        UnitSlot targetSlot;
        bool found = target.IsCharacter
            ? m_masterManager.CharacterUIManager.TryGetUnitSlot(target, out targetSlot)
            : m_masterManager.MonsterUIManager.TryGetUnitSlot(target, out targetSlot);

        if (!found || !targetSlot.gameObject.activeInHierarchy)
            return false;

        position = targetSlot.transform.position;
        return true;
    }

    private IEnumerator AttackEvent(Unit unit, Unit target, Action<bool> onFinished)
    {
        UnitSlot slot = UnitSlot(unit);
        if (!CanPlayAnimation(slot) || !HasAnimation(slot, "attack") ||
            !TryGetTargetPosition(target, out Vector3 targetPosition))
        {
            Debug.LogWarning("AttackEvent: invalid target or animation.", slot);
            onFinished?.Invoke(false);
            yield break;
        }

        Vector3 attackPosition = new Vector3(
            targetPosition.x - 280f * (unit.IsCharacter ? 1f : -1f),
            targetPosition.y, targetPosition.z);

        // Preserve the old attack endpoint, including the Spine's initial
        // world-space offset from the slot (which does not move anymore).
        Vector3 spineOffset = slot.UnitSpine.transform.position - slot.transform.position;
        Vector3 attackLocalPosition = ToSpineLocalPosition(slot, attackPosition + spineOffset);

        yield return MoveSpine(slot, attackLocalPosition, 0.2f);

        if (!CanPlayAnimation(slot))
        {
            onFinished?.Invoke(false);
            yield break;
        }

        bool attackCompleted = false;
        yield return SkeletonAnimationController.PlayOnce(
            slot.SkeletonAnimation, "attack", result => attackCompleted = result);

        onFinished?.Invoke(attackCompleted);
    }

    private IEnumerator ReturnToIdleWithFlag(UnitSlot slot, Vector3 originalLocalPosition)
    {
        try
        {
            yield return ReturnToIdle(slot, originalLocalPosition);
        }
        finally
        {
            FinishAnimation(slot, originalLocalPosition);
        }
    }

    private IEnumerator ReturnToIdle(UnitSlot slot, Vector3 originalLocalPosition)
    {
        if (!CanPlayAnimation(slot))
            yield break;

        if (!HasAnimation(slot, "damaged"))
        {
            yield return MoveSpine(slot, originalLocalPosition, 0.2f);
            yield break;
        }

        var animation = slot.SkeletonAnimation;
        float duration = SkeletonAnimationController.GetAnimationDuration(
            animation, "damaged") * 0.4f;

        bool retreatCompleted = false;
        Coroutine retreatAnimation = StartCoroutine(
            SkeletonAnimationController.PlayOnce(animation, "damaged",
                result => retreatCompleted = result));

        yield return MoveSpine(slot, originalLocalPosition, duration);
        yield return retreatAnimation;

        if (!retreatCompleted)
            Debug.LogWarning("Retreat animation interrupted.", slot);
    }

    private IEnumerator HitEvent(Unit unit)
    {
        if (!TryGetUnitSlot(unit, out UnitSlot slot))
            yield break;

        // Do not check unit.IsDead: the logic may already have calculated death,
        // while the UI still needs to present the final hit.
        while (slot.IsAnimationBusy)
        {
            if (!CanPlayAnimation(slot))
                yield break;
            yield return null;
        }

        if (!CanPlayAnimation(slot) || !HasAnimation(slot, "damaged"))
            yield break;

        slot.IsAnimationBusy = true;
        try
        {
            bool hitCompleted = false;
            yield return SkeletonAnimationController.PlayOnce(
                slot.SkeletonAnimation, "damaged", result => hitCompleted = result);

            if (!hitCompleted)
                Debug.LogWarning("Hit animation interrupted.", slot);
        }
        finally
        {
            FinishAnimation(slot);
        }
    }

    // Override animation details only; UnitAnim owns the busy flag.
    public virtual IEnumerator CastEvent(Unit unit)
    {
        UnitSlot slot = UnitSlot(unit);
        if (slot.UnitSpine == null)
            yield break;

        Transform spine = slot.UnitSpine.transform;
        Vector3 originalLocalPosition = spine.localPosition;
        Vector3 floatingLocalPosition = ToSpineLocalPosition(
            slot, spine.position + Vector3.up * 30f);

        try
        {
            yield return MoveSpine(slot, floatingLocalPosition, 0.2f);
            yield return new WaitForSecondsRealtime(0.1f / battleSpeed);
            yield return MoveSpine(slot, originalLocalPosition, 0.2f);
        }
        finally
        {
            if (spine != null)
                spine.localPosition = originalLocalPosition;
        }
        // UnitAnim owns and releases IsAnimationBusy.
    }

    public virtual IEnumerator SpecialEvent(Unit unit)
    {
        yield return null;
    }

    public override IEnumerator UnitDying(Unit unit)
    {
        if (!TryGetUnitSlot(unit, out UnitSlot slot))
            yield break;

        while (slot.IsAnimationBusy)
        {
            if (!CanPlayAnimation(slot))
                yield break;
            yield return null;
        }

        if (!CanPlayAnimation(slot) || !HasAnimation(slot, "death"))
            yield break;

        slot.IsAnimationBusy = true;
        try
        {
            bool deathCompleted = false;
            yield return SkeletonAnimationController.PlayOnce(
                slot.SkeletonAnimation, "death", result => deathCompleted = result);

            // Preserve the existing policy: hide only after normal completion.
            if (deathCompleted && slot != null)
                slot.gameObject.SetActive(false);
        }
        finally
        {
            // Death does not return to idle.
            if (slot != null)
                slot.IsAnimationBusy = false;
        }
    }

    // =====================================================
    // HP / Shield / amount text
    // =====================================================

    public IEnumerator StartHPChangeEvent(Unit unit, EChangeType changeType,
        EChangeSource source, int amount)
    {
        UnitSlot slot = UnitSlot(unit);
        switch (changeType)
        {
            case EChangeType.Remove:
                ShowChangeAmount(slot, changeType, source, amount, false, true);
                if (source != EChangeSource.System)
                    yield return HitEvent(unit);
                break;
            case EChangeType.Add:
                ShowChangeAmount(slot, changeType, source, amount, false, false);
                break;
        }
    }

    public void StartShieldChangeEvent(Unit unit, EChangeType changeType,
        EChangeSource source, int amount)
    {
        UnitSlot slot = UnitSlot(unit);
        switch (changeType)
        {
            case EChangeType.Remove:
                ShowChangeAmount(slot, changeType, source, amount, true, true);
                break;
            case EChangeType.Add:
                ShowChangeAmount(slot, changeType, source, amount, true, false);
                break;
        }
    }

    private void ShowChangeAmount(UnitSlot slot, EChangeType changeType,
        EChangeSource source, int amount, bool isShield, bool isDecrease)
    {
        if (source == EChangeSource.System || amount == 0)
            return;

        ESkillType skillType;
        if (isShield)
        {
            if (changeType == EChangeType.Broken)
                return;
            skillType = ESkillType.E_SHIELD;
        }
        else
        {
            switch (changeType)
            {
                case EChangeType.Remove:
                    skillType = ESkillType.E_DAMAGE;
                    break;
                case EChangeType.Add:
                    skillType = ESkillType.E_HEAL;
                    break;
                case EChangeType.Adjust:
                    skillType = isDecrease ? ESkillType.E_DAMAGE : ESkillType.E_HEAL;
                    break;
                default:
                    return;
            }
        }

        var text = m_textPool.GetObject();
        Vector3 textPosition = slot.UnitSpine != null
            ? slot.UnitSpine.transform.position
            : slot.transform.position;
        textPosition += new Vector3(0, 430, 0);
        text.Initialize(Mathf.Abs(amount).ToString(), skillType, source,
            textPosition, m_textPool);
    }

    private void InitializeSliderRange(UnitSlot slot)
    {
        slot.HealthPointSlider.minValue = 0f;
        slot.HealthPointSlider.maxValue = 1f;
        slot.ShieldPointSlider.minValue = 0f;
        slot.ShieldPointSlider.maxValue = 1f;
    }

    private void ApplyHealthBar(UnitSlot slot, float hp, float maxHP, float shield)
    {
        float total = maxHP + shield;
        slot.HealthPointSlider.value = total > 0f ? Mathf.Clamp01(hp / total) : 0f;
        slot.ShieldPointSlider.value = total > 0f ? Mathf.Clamp01((hp + shield) / total) : 0f;
    }

    public IEnumerator HPSliderChangeEvent(Unit unit, HealthBarState state)
    {
        const float changeDuration = 0.3f;
        UnitSlot slot = UnitSlot(unit);
        HealthBarState previous = slot.HealthBarState;
        float previousHP = previous.HP;
        float previousMaxHP = previous.MaxHP;
        float previousShield = previous.Shield;
        float currentHP = state.HP;
        float currentMaxHP = state.MaxHP;
        float currentShield = state.Shield;

        InitializeSliderRange(slot);
        float elapsedTime = 0f;

        while (elapsedTime < changeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime * battleSpeed;
            float t = Mathf.Clamp01(elapsedTime / changeDuration);

            ApplyHealthBar(slot,
                Mathf.Lerp(previousHP, currentHP, t),
                Mathf.Lerp(previousMaxHP, currentMaxHP, t),
                Mathf.Lerp(previousShield, currentShield, t));
            yield return null;
        }

        ApplyHealthBar(slot, currentHP, currentMaxHP, currentShield);
        previous.HP = currentHP;
        previous.MaxHP = currentMaxHP;
        previous.Shield = currentShield;
    }

    // =====================================================
    // Status effects
    // =====================================================

    public IEnumerator NewStack(Unit unit, EStatusEffectType statusType, int stack)
    {
        switch (statusType)
        {
            case EStatusEffectType.E_BLEED:
            case EStatusEffectType.E_SHOCK:
            case EStatusEffectType.E_OVERLOAD:
            case EStatusEffectType.E_PROVOKE:
                UnitSlot(unit).NewStatusEffect(
                    ResourcesManager.Status_Effect_Image((int)statusType), statusType, stack);
                break;
        }
        yield return new WaitForSecondsRealtime(0.1f / battleSpeed);
    }

    public IEnumerator ChangeStack(Unit unit, EStatusEffectType statusType, int stack)
    {
        switch (statusType)
        {
            case EStatusEffectType.E_BLEED:
            case EStatusEffectType.E_SHOCK:
            case EStatusEffectType.E_OVERLOAD:
            case EStatusEffectType.E_PROVOKE:
                UnitSlot(unit).ChangeStatusEffect(
                    ResourcesManager.Status_Effect_Image((int)statusType), statusType, stack);
                break;
        }
        yield return new WaitForSecondsRealtime(0.1f / battleSpeed);
    }
}
