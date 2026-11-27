using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public abstract class BaseSystem : BaseManager
{
    public event Action OnSynchronization;
    public override void Synchronization()
    {
        if (OnSynchronization != null)
        {
            Action clone = (Action)OnSynchronization.Clone();
            clone?.Invoke();
        }
    }

    public virtual void OnBattleStart(Flow flow)
    {
    }

    public virtual void OnTurnEnd(Flow flow)
    {
    }

    public virtual void OnRoundEnd(Flow flow)
    {
    }

    public virtual void UnitDying(Flow flow)
    {
    }
}

public abstract class UnitManagingSystem : BaseSystem
{
    [SerializeField]
    protected Dictionary<int, Unit> m_units;
    
    [SerializeField]
    protected LinkedList<Unit> m_deadUnits;

    public bool IsAlive(Unit unit)
    {
        return !unit.IsDead;
    }

    public Unit DeadUnit(int position)
    {
        foreach (var deadunit in m_deadUnits)
        {
            if (deadunit.Position == position) return deadunit;
        }
        return null;
    }

    protected int m_partyCount;

    protected bool m_isSystemAboutCharacter;

    protected TurnManager m_turnManager;
    protected CardManager m_cardManager;

    public readonly Dictionary<EStatusEffectType, IStatusEffectStrategy> StatusEffectExecuteStrategy = new Dictionary<EStatusEffectType, IStatusEffectStrategy> {
        {EStatusEffectType.E_NONE, new NoneStatusEffectStrategy() },
        {EStatusEffectType.E_BLEED, new BleedStatusEffectStrategy() },
        {EStatusEffectType.E_SHOCK, new ShockStatusEffectStrategy() },
        {EStatusEffectType.E_OVERLOAD, new OverLoadStatusEffectStrategy() },
        {EStatusEffectType.E_PROVOKE, new ProvokeStatusEffectStrategy() },
        };

    public List<Unit> AliveUnits
    {
        get
        {
            return m_units.Values.Where(unit => !unit.IsDead).ToList();
        }
    }

    public List<Unit> Units
    {
        get 
        {
            return m_units.Values.ToList();
        }
    }

    public List<Unit> DeadUnits
    {
        get
        {
            return m_units.Values.Where(unit => unit.IsDead).ToList();
        }
    }

    // 활용했을때 생존했는지 꼭 확인하기
    public Unit UnitByPosition(int position)
    {
        return m_units.Values
        .FirstOrDefault(unit => unit.Position == position);
    }

    public Unit UnitByBattleKey(int identifierKey)
    {
        return m_units[identifierKey];
    }

    public override void OnTurnEnd(Flow flow)
    {
        foreach (var u in m_units)
        {
            u.Value.SetTurn(flow);
        }
    }

    public override void OnRoundEnd(Flow flow)
    {
        foreach (var u in m_units)
        {
            u.Value.SetRound(flow);
        }
    }

    public void CheckUnitDying()
    {
        foreach (var unit in AliveUnits)
        {
            if (unit.HealthValue.Now <= 0)
            {
                m_masterManager.RequestUnitDying(unit);
            }
        }
    }


    private float ResolveUnitStatValue(EStatSource source, Unit unit)
    {
        switch (source)
        {

            case EStatSource.E_MAXSKILLPOINT:
                return unit.MaxSkillPointValue.Now;
            case EStatSource.E_SKILLPOINT:
                return unit.SkillPointValue.Now;
            case EStatSource.E_POSITION:
                return unit.Position;

            case EStatSource.E_MAXHP:
                return unit.MaxHealthValue.Now;
            case EStatSource.E_DEFAULTHP:
                return unit.MaxHealthValue.Base;
            case EStatSource.E_LOSTHP:
                return Math.Max(unit.MaxHealthValue.Now - unit.HealthValue.Now, 0);
            case EStatSource.E_HP:
                return unit.HealthValue.Now;


            case EStatSource.E_DEFAULTATK:
                return unit.AttackValue.Base;
            case EStatSource.E_ATK:
                return unit.AttackValue.Now;


            case EStatSource.E_DEFAULTDEF:
                return unit.DefendValue.Base;
            case EStatSource.E_DEF:
                return unit.DefendValue.Now;


            case EStatSource.E_SPEED:
                return unit.SpeedValue.Now;


            case EStatSource.E_CRITICALRATE:
                return unit.CriticalRateValue.Now;
            case EStatSource.E_CRITICALDAMAGE:
                return unit.CriticalDamageValue.Now;


            case EStatSource.E_AETHERRECOVER:
                return unit.AetherRecoverValue.Now;
            case EStatSource.E_PENETRATION:
                return unit.PenetrationRate.Now;
            case EStatSource.E_SHIELD:
                return unit.ShieldValue.Now;


            case EStatSource.E_AGGRORATE:
                return unit.AggroRateValue.Now;
            case EStatSource.E_ASSIMILATION:
                Debug.Log("증폭에 동화율이 있으면 안됩니다. 테이블을 확인해주세요");
                break;
            default:
                Debug.LogError(
                    $"Unit Stat으로 해석할 수 없는 Source : {source}"
                );
                break;
        }
        return 0;
    }

    private float ResolveActionUseStatValue(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput input =
            flow.Input as CardAbilityFlowInput;

        EStatSource source =
            context.SkillData.SkillSource;

        // ====================================
        // Unit이 필요 없는 Source
        // ====================================

        switch (source)
        {
            case EStatSource.E_NONE:
                return 0;

            case EStatSource.E_FIXED:
                return 1;

            case EStatSource.E_MAXAETHER:
                return m_turnManager.CurrentTurnMaxAetherCount;

            case EStatSource.E_AETHER:
                return m_turnManager.CurrentAetherCount;

            case EStatSource.E_DECK:
                return m_cardManager.Hand.Count;

            case EStatSource.E_DAMAGED_INFLICTED:
                return flow.DamageInflicted(context.SkillData.ID);
            case EStatSource.E_TOTALDAMAGE:
                return flow.TotalDamage;
        }

        // ====================================
        // 이하 Source는 Unit 필요
        // ====================================

        Unit sourceUnit = null;

        switch (context.SkillData.SkillSourceTargetType)
        {
            case ETargetType.E_SELECT:
                sourceUnit = input.SelectUnit;
                break;

            case ETargetType.E_CASTER:
                sourceUnit = input.CasterUnit;
                break;

            case ETargetType.E_TARGET:
                sourceUnit = target;
                break;

            default:
                Debug.LogError(
                    $"Unit이 필요한 SkillSource에 잘못된 TargetType이 지정되었습니다. " +
                    $"Source : {source}, TargetType : {context.SkillData.SkillSourceTargetType}"
                );

                return 0;
        }

        return ResolveUnitStatValue(
            source,
            sourceUnit
        );
    }

    private float InvalidScaleUnit(BattleContext context, EValueSource source)
    {
        Debug.LogError(
            "Unit이 필요한 ScaleType에 Unit이 지정되지 않았습니다. " +
            "SkillID : " + context.SkillData.ID +
            " / ScaleType : " + source +
            " / ScaleTargetType : " +
            context.SkillData.ScaleTargetType);

        return 0.0f;
    }

    private float ResolveScaleValue(Flow flow, BattleContext context, Unit unit, Unit target)
    {
        EValueSource source = context.SkillData.ScaleType;

        int limit = context.SkillData.ScaleLimit;

        float result = 0.0f;

        switch (source)
        {
            // =========================================
            // Unit 불필요
            // =========================================
            case EValueSource.E_NONE:
                result = 0.0f;
                break;
            case EValueSource.E_FIXED:
                result = 1.0f;
                break;
            case EValueSource.E_MAXAETHER:
                result = m_turnManager.CurrentTurnMaxAetherCount;
                break;
            case EValueSource.E_AETHER:
                result = m_turnManager.CurrentAetherCount;
                break;
            case EValueSource.E_DECK:
                result = m_cardManager.Hand.Count;
                break;
            case EValueSource.E_DAMAGED_INFLICTED:
                result = flow.DamageInflicted(context.SkillData.ID);
                break;
            case EValueSource.E_TOTALDAMAGE:
                result = flow.TotalDamage;
                break;


            // =========================================
            // Unit 관계
            // =========================================
            case EValueSource.E_DISTANCE:
                if (unit == null || target == null)
                {
                    Debug.LogError(
                        "DISTANCE Scale 계산에 필요한 Unit이 없습니다. " +
                        "SkillID : " + context.SkillData.ID);

                    return 0.0f;
                }
                result = unit.Position * (unit.IsCharacter ? 1 : -1) - target.Position * (target.IsCharacter ? 1 : -1) - ((unit.IsCharacter && target.IsCharacter) == false ? 1 : -1);
                break;


            // =========================================
            // Unit 필요
            // =========================================
            case EValueSource.E_POSITION:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.Position;
                break;
            case EValueSource.E_MAXHP:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.MaxHealthValue.Now;
                break;
            case EValueSource.E_DEFAULTHP:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.MaxHealthValue.Base;
                break;
            case EValueSource.E_LOSTHP:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = Mathf.Max(unit.MaxHealthValue.Now - unit.HealthValue.Now, 0.0f);
                break;
            case EValueSource.E_HP:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.HealthValue.Now;
                break;
            case EValueSource.E_DEFAULTATK:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.AttackValue.Base;
                break;
            case EValueSource.E_ATK:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.AttackValue.Now;
                break;
            case EValueSource.E_DEFAULTDEF:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.DefendValue.Base;
                break;
            case EValueSource.E_DEF:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.DefendValue.Now;
                break;
            case EValueSource.E_SPEED:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.SpeedValue.Now;
                break;
            case EValueSource.E_CRITICALRATE:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.CriticalRateValue.Now;
                break;
            case EValueSource.E_CRITICALDAMAGE:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.CriticalDamageValue.Now;
                break;
            case EValueSource.E_AETHERRECOVER:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.AetherRecoverValue.Now;
                break;
            case EValueSource.E_PENETRATION:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.PenetrationRate.Now;
                break;
            case EValueSource.E_AGGRORATE:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.AggroRateValue.Now;
                break;
            case EValueSource.E_SHIELD:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.ShieldValue.Now;
                break;
            case EValueSource.E_MAXSKILLPOINT:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.MaxSkillPointValue.Now;
                break;
            case EValueSource.E_SKILLPOINT:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.SkillPointValue.Now;
                break;
            case EValueSource.E_BLEED:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.GetSpecialStatusEffect(EStatusEffectType.E_BLEED);
                break;
            case EValueSource.E_SHOCK:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.GetSpecialStatusEffect(EStatusEffectType.E_SHOCK);
                break;
            case EValueSource.E_OVERLOAD:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.GetSpecialStatusEffect(EStatusEffectType.E_OVERLOAD);
                break;
            case EValueSource.E_PROVOKE:
                if (unit == null) return InvalidScaleUnit(context, source);
                result = unit.GetSpecialStatusEffect(EStatusEffectType.E_PROVOKE);
                break;
        }

        if (limit >= 999 && result > limit)
        {
            result = limit;
        }

        return result;
    }

    public float ResolveActionScaleStatValue(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput input = flow.Input as CardAbilityFlowInput;

        Unit scaleUnit = null;

        switch (context.SkillData.ScaleTargetType)
        {
            // Unit이 필요 없는 Scale
            case ETargetType.E_NONE:
                break;

            // 특정 Unit을 기준으로 계산
            case ETargetType.E_SELECT:
                scaleUnit = input.SelectUnit;
                break;

            case ETargetType.E_CASTER:
                scaleUnit = input.CasterUnit;
                break;

            case ETargetType.E_TARGET:
                scaleUnit = target;
                break;

            // Scale Source 대상으로 허용하지 않음
            case ETargetType.E_ADJACENT:
            case ETargetType.E_CHAINBEHIND:
            case ETargetType.E_ENEMY:
            case ETargetType.E_ALLIES:
                Debug.LogError(
                    "허용되지 않은 Scale TargetType입니다. " +
                    "SkillID : " + context.SkillData.ID +
                    " / ScaleTargetType : " +
                    context.SkillData.ScaleTargetType);

                return 0.0f;
        }

        return ResolveScaleValue(flow, context, scaleUnit, target);
    }

    public void DamageToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용
                        
            float ScaleCount = ResolveActionScaleStatValue(flow, context, target);

            // 증폭 효과
            float ScaleAmount = (ScaleCount * context.SkillData.ScaleFactor);

            // 고정 피해량
            float FinalAmount = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_FINAL_MULTIPLY =>
                    Stat * EffectValue * (1.0f + ScaleAmount),

                EScaleApplyType.E_COEFFICIENT_ADD =>
                    Stat * (EffectValue + ScaleAmount),

                EScaleApplyType.E_JUST_SCALE =>
                    Stat * EffectValue * ScaleAmount,

                _ => Stat * EffectValue
            };

            // 고정 피해가 아니면, 방어력에 의해 피해량 감소, 증폭 계수에 의해 피해량 증폭
            if (!context.SkillData.IsFixed)
            {
                // 피해량 계산
                FinalAmount *= (1.0f + (context.IsCritical ? CastUnit.CriticalDamageValue.Now : 0.0f));

                float DEFPoint = target.DefendValue.Now;

                DEFPoint *= 1.0f - Mathf.Clamp01(CastUnit.PenetrationRate.Now);

                // 방어력 + 감쇄 효과
                FinalAmount *= (1 - DEFPoint / (DEFPoint + 600));
            }

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            float HitScale = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_HITCOUNT_ADD => ScaleAmount,

                _ => 0
            };

            for (int i = 0; i < (context.SkillData.HitCount + HitScale); i++)
            {
                // 피해량 적용
                target.ToDamage(flow, FinalAmount);
            }
        }
    }

    public void SelfHarmToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용

            float ScaleCount = ResolveActionScaleStatValue(flow, context, target);

            // 증폭 효과
            float ScaleAmount = (ScaleCount * context.SkillData.ScaleFactor);

            // 고정 피해량
            float FinalAmount = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_FINAL_MULTIPLY =>
                    Stat * EffectValue * (1.0f + ScaleAmount),

                EScaleApplyType.E_COEFFICIENT_ADD =>
                    Stat * (EffectValue + ScaleAmount),

                EScaleApplyType.E_JUST_SCALE =>
                    Stat * EffectValue * ScaleAmount,

                _ => Stat * EffectValue
            };

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            for (int i = 0; i < context.SkillData.HitCount; i++)
            {
                // 피해량 적용
                target.SelfHarm(flow, FinalAmount);
            }
        }
    }

    public void BounceDamageToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용

            // 고정 피해량
            float FinalAmount = EffectValue * Stat;

            // 고정 피해가 아니면, 방어력에 의해 피해량 감소, 증폭 계수에 의해 피해량 증폭
            if (!context.SkillData.IsFixed)
            {
                // 피해량 계산
                FinalAmount *= (1.0f + (context.IsCritical ? CastUnit.CriticalDamageValue.Now : 0.0f));

                float DEFPoint = target.DefendValue.Now;

                DEFPoint *= 1.0f - Mathf.Clamp01(CastUnit.PenetrationRate.Now);

                // 방어력 + 감쇄 효과
                FinalAmount *= (1 - DEFPoint / (DEFPoint + 600));
            }

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            // 피해량 적용
            target.ToDamage(flow, FinalAmount);
        }
    }

    public int BounceCount(Flow flow, BattleContext context)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        float ScaleCount = 0.0f;

        // 증폭에 사용할 스탯 결정
        switch (context.SkillData.ScaleTargetType)
        {
            case ETargetType.E_NONE:
            case ETargetType.E_ADJACENT:
            case ETargetType.E_CHAINBEHIND:
            case ETargetType.E_ENEMY:
            case ETargetType.E_ALLIES:
            case ETargetType.E_TARGET:
                break;
            case ETargetType.E_SELECT:
                ScaleCount = ResolveActionScaleStatValue(flow, context, Input.SelectUnit);
                break;
            case ETargetType.E_CASTER:
                ScaleCount = ResolveActionScaleStatValue(flow, context, Input.CasterUnit);
                break;
        }

        // 증폭 효과 +1은 int 캐스팅 버림을 올림으로 적용하는 보정
        // 만약 애초에 0이었어도 1로 보정하는건 1번이라도 Bounce가 될 수 있도록 의도한 것
        return ((int)(ScaleCount * context.SkillData.ScaleFactor) + 1);
    }

    public void HealToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용

            float ScaleCount = ResolveActionScaleStatValue(flow, context, target);

            // 증폭 효과
            float ScaleAmount = (ScaleCount * context.SkillData.ScaleFactor);

            // 고정 피해량
            float FinalAmount = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_FINAL_MULTIPLY =>
                    Stat * EffectValue * (1.0f + ScaleAmount),

                EScaleApplyType.E_COEFFICIENT_ADD =>
                    Stat * (EffectValue + ScaleAmount),

                EScaleApplyType.E_JUST_SCALE =>
                    Stat * EffectValue * ScaleAmount,

                _ => Stat * EffectValue
            };

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            for (int i = 0; i < context.SkillData.HitCount; i++)
            {
                // 피해량 적용
                target.ToHeal(flow, FinalAmount);
            }
        }
    }

    public void ShieldToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용

            float ScaleCount = ResolveActionScaleStatValue(flow, context, target);

            // 증폭 효과
            float ScaleAmount = (ScaleCount * context.SkillData.ScaleFactor);

            // 고정 피해량
            float FinalAmount = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_FINAL_MULTIPLY =>
                    Stat * EffectValue * (1.0f + ScaleAmount),

                EScaleApplyType.E_COEFFICIENT_ADD =>
                    Stat * (EffectValue + ScaleAmount),

                EScaleApplyType.E_JUST_SCALE =>
                    Stat * EffectValue * ScaleAmount,

                _ => Stat * EffectValue
            };

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            for (int i = 0; i < context.SkillData.HitCount; i++)
            {
                // 피해량 적용
                target.ToShield(flow, FinalAmount);
            }
        }
    }

    public void NumericStatusEffecttToUnit(Flow flow, BattleContext context, Unit target)
    {
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        Unit CastUnit = Input.CasterUnit;

        if (target != null)
        { // 단일 타겟 공격

            float Stat = ResolveActionUseStatValue(flow, context, target);

            // 피해량 계수
            float EffectValue = context.SkillData.EffectValue; // 카드 강화시에는 강화 계수 사용

            float ScaleCount = ResolveActionScaleStatValue(flow, context, target);

            // 증폭 효과
            float ScaleAmount = (ScaleCount * context.SkillData.ScaleFactor);

            // 고정 피해량
            float FinalAmount = context.SkillData.ScaleApplyType switch
            {
                EScaleApplyType.E_FINAL_MULTIPLY =>
                    Stat * EffectValue * (1.0f + ScaleAmount),

                EScaleApplyType.E_COEFFICIENT_ADD =>
                    Stat * (EffectValue + ScaleAmount),

                EScaleApplyType.E_JUST_SCALE =>
                    Stat * EffectValue * ScaleAmount,

                _ => Stat * EffectValue
            };

            FinalAmount = FinalAmount
                * (1.0f + (float)(Input.CasterUnit.ASSIMILATION / 100f))
                * (1.0f + (float)(Input.CasterCard.MemoryImprintRate / 100f));

            for (int i = 0; i < context.SkillData.HitCount; i++)
            {
                // 피해량 적용
                target.AddStatusEffect(flow,
                    context.SkillData.TargetStatSource, context.SkillData.StatusType,
                    context.SkillData.StatusCount,
                    context.SkillData.RoundDuration, context.SkillData.TurnDuration,
                    FinalAmount);
            }
        }
    }

    public void AddStatusEffectToUnit(Flow flow, BattleContext context, Unit target)
    {
        Unit CastUnit;
        CardAbilityFlowInput Input = (CardAbilityFlowInput)flow.Input;
        CastUnit = Input.CasterUnit;

        target.AddStatusEffect(flow,
            context.SkillData.TargetStatSource, context.SkillData.StatusType,
            context.SkillData.StatusCount,
            context.SkillData.RoundDuration, context.SkillData.TurnDuration,
            context.SkillData.StatusCount);
    }

    public override void DiscardCard(Card card)
    {
        foreach (var unit in m_units)
        {
            if (!m_deadUnits.Contains(unit.Value))
            {
                if (unit.Value.DiscardCard(card))
                {
                    /// 버리기에 의한 패시브 스킬 발동시
                    /// MasterManager를 통해 FlowScheduleManager에 0순위 끼어들기 등록 요청
                }
            }
        }
    }
}