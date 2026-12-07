using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEditor.Timeline.TimelinePlaybackControls;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.UI.CanvasScaler;

public class BattleFacade
{
    private readonly MasterManager m_masterManager;
    private readonly CharacterManager m_characterManager;
    private readonly MonsterManager m_monsterManager;
    private readonly CardManager m_cardManager;
    private readonly TurnManager m_turnManager;

    public BattleFacade(MasterManager masterManager,
        CharacterManager characterManager,
        MonsterManager monsterManager,
        CardManager cardManager,
        TurnManager turnManager)
    {
        m_characterManager = characterManager;
        m_monsterManager = monsterManager;
        m_cardManager = cardManager;
        m_turnManager = turnManager;
        m_masterManager = masterManager;
    }

    public Unit GetCurrentUnit()
    {
        return m_turnManager.CurrentTurnUnit;
    }

    public bool IsAlive(Unit unit)
    {
        if (unit.IsCharacter)
        {
            return m_characterManager.IsAlive(unit);
        }
        else
        {
            return m_monsterManager.IsAlive(unit);
        }
    }

    private Unit GetInspectionTarget(ETargetType TriggerTargetType, CardAbilityFlowInput Input, Unit Target)
    {
        // =========================================================
        // 이번 TargetType이 어느 Unit 군을 대상으로 하는지 결정
        //
        // Character =  1
        // Monster   = -1
        //
        // Allies =  1
        // Enemy  = -1
        //
        // Character * Allies =  1 *  1 =  1 => Character 대상
        // Character * Enemy  =  1 * -1 = -1 => Monster 대상
        // Monster   * Allies = -1 *  1 = -1 => Monster 대상
        // Monster   * Enemy  = -1 * -1 =  1 => Character 대상
        // =========================================================

        switch (TriggerTargetType)
        {
            case ETargetType.E_NONE:
                return null;
            case ETargetType.E_SELECT:
                return Input.SelectUnit;
            case ETargetType.E_CASTER:
                return Input.CasterUnit;
            case ETargetType.E_TARGET:
                return Target;

            case ETargetType.E_ALLIES:
            case ETargetType.E_ENEMY:
            case ETargetType.E_ADJACENT:
            case ETargetType.E_CHAINBEHIND:
                Debug.Log("스킬 발동 조건에 인접 공격과 관통 공격이 섞여 있습니다. 데이터를 확인해주세요.");
                return null;
        }
        return null;
    }

    private void GetInspectionValue(EValueSource ValueType, Unit InspectionUnit, out bool Result, out float Value, float TotalDamage, float DamageInflicted, Unit target)
    {
        Result = true;
        Value = 0;
        switch (ValueType)
        {
            case EValueSource.E_NONE:
            case EValueSource.E_FIXED:
                Result = false;
                Value = 0;
                break;
            case EValueSource.E_MAXAETHER:
                Value = m_turnManager.CurrentTurnMaxAetherCount;
                break;
            case EValueSource.E_AETHER:
                Value = m_turnManager.CurrentAetherCount;
                break;
            case EValueSource.E_MAXSKILLPOINT:
                Value = InspectionUnit.MaxSkillPointValue.Now;
                break;
            case EValueSource.E_SKILLPOINT:
                Value = InspectionUnit.SkillPointValue.Now;
                break;
            case EValueSource.E_DECK:
                Value = m_cardManager.Hand.Count;
                break;
            case EValueSource.E_POSITION:
                Value = InspectionUnit.Position;
                break;
            case EValueSource.E_DISTANCE:
                if (InspectionUnit == null || target == null)
                {
                    Debug.LogError(
                        "DISTANCE Scale 계산에 필요한 Unit이 없습니다. ");// +
                        //"SkillID : " + context.SkillData.ID);

                    Value = 0.0f;
                }
                Value = InspectionUnit.Position * (InspectionUnit.IsCharacter ? 1 : -1) 
                    - target.Position * (target.IsCharacter ? 1 : -1) - ((InspectionUnit.IsCharacter && target.IsCharacter) == false ? 1 : -1);
                break;
            case EValueSource.E_DAMAGED_INFLICTED:
                Value = DamageInflicted;
                break;
            case EValueSource.E_TOTALDAMAGE:
                Value = TotalDamage;
                break;
            case EValueSource.E_MAXHP:
                Value = InspectionUnit.MaxHealthValue.Now;
                break;
            case EValueSource.E_DEFAULTHP:
                Value = InspectionUnit.MaxHealthValue.Base;
                break;
            case EValueSource.E_LOSTHP:
                Value = InspectionUnit.MaxHealthValue.Now - InspectionUnit.HealthValue.Now;
                break;
            case EValueSource.E_HP:
                Value = InspectionUnit.HealthValue.Now;
                break;
            case EValueSource.E_DEFAULTATK:
                Value = InspectionUnit.AttackValue.Base;
                break;
            case EValueSource.E_ATK:
                Value = InspectionUnit.AttackValue.Now;
                break;
            case EValueSource.E_DEFAULTDEF:
                Value = InspectionUnit.DefendValue.Base;
                break;
            case EValueSource.E_DEF:
                Value = InspectionUnit.DefendValue.Now;
                break;
            case EValueSource.E_SPEED:
                Value = InspectionUnit.SpeedValue.Now;
                break;
            case EValueSource.E_CRITICALRATE:
                Value = InspectionUnit.CriticalRateValue.Now;
                break;
            case EValueSource.E_CRITICALDAMAGE:
                Value = InspectionUnit.CriticalDamageValue.Now;
                break;
            case EValueSource.E_AETHERRECOVER:
                Value = InspectionUnit.AetherRecoverValue.Now;
                break;
            case EValueSource.E_PENETRATION:
                Value = InspectionUnit.PenetrationRate.Now;
                break;
            case EValueSource.E_AGGRORATE:
                Value = InspectionUnit.AggroRateValue.Now;
                break;
            case EValueSource.E_SHIELD:
                Value = InspectionUnit.ShieldValue.Now;
                break;
            case EValueSource.E_BLEED:
                Value = InspectionUnit.GetSpecialStatusEffect(EStatusEffectType.E_BLEED);
                break;
            case EValueSource.E_SHOCK:
                Value = InspectionUnit.GetSpecialStatusEffect(EStatusEffectType.E_SHOCK);
                break;
            case EValueSource.E_OVERLOAD:
                Value = InspectionUnit.GetSpecialStatusEffect(EStatusEffectType.E_OVERLOAD);
                break;
            case EValueSource.E_PROVOKE:
                Value = InspectionUnit.GetSpecialStatusEffect(EStatusEffectType.E_PROVOKE);
                break;
        }
    }

    private bool CheckTrigger(Flow flow, BattleContext context, Unit target)
    {
        if (target == null) return false;

        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        // =========================================================
        // 이번 TargetType이 어느 Unit 군을 대상으로 하는지 결정
        //
        // Character =  1
        // Monster   = -1
        //
        // Allies =  1
        // Enemy  = -1
        //
        // Character * Allies =  1 *  1 =  1 => Character 대상
        // Character * Enemy  =  1 * -1 = -1 => Monster 대상
        // Monster   * Allies = -1 *  1 = -1 => Monster 대상
        // Monster   * Enemy  = -1 * -1 =  1 => Character 대상
        // =========================================================

        int a = Input.CasterUnit.IsCharacter ? 1 : -1;
        int b = 0;

        bool TargetIsCharacter = a * b > 0 ? true : false;

        float conditionValue = context.SkillData.TriggerConditionValue;
        float inspectionValue;
        bool inspectionTest;
        GetInspectionValue(
            context.SkillData.TriggerConditionSource,
            GetInspectionTarget(context.SkillData.TriggerTargetType, Input, target), 
            out inspectionTest, out inspectionValue,
            flow.TotalDamage, flow.DamageInflicted(context.SkillData.ID), target);

        if (!inspectionTest)
        {
            return true;
        }

        switch (context.SkillData.TriggerCompareType)
        {
            case ETriggerCompareType.E_GREATER:
                if (inspectionValue > conditionValue) return true;
                break;
            case ETriggerCompareType.E_GREATER_EQUAL:
                if (inspectionValue >= conditionValue) return true;
                break;
            case ETriggerCompareType.E_LESS:
                if (inspectionValue < conditionValue) return true;
                break;
            case ETriggerCompareType.E_LESS_EQUAL:
                if (inspectionValue <= conditionValue) return true;
                break;
            case ETriggerCompareType.E_EQUAL:
                if (inspectionValue == conditionValue) return true;
                break;
            case ETriggerCompareType.E_NOT_EQUAL:
                if (inspectionValue != conditionValue) return true;
                break;
        }

        return false;
    }

    private void RecordPresentation(Flow flow, BattleContext context, CardAbilityFlowInput Input)
    {
        if (context.SkillData.PresentationType == EPresentationType.E_DEFAULT)
        {
            return;
        }

        if (context.PresentationTargetUnit == null) Debug.Log("????");

        var result = new UnitAnimationResult()
        {
            Unit = Input.CasterUnit,
            PresentationType = context.SkillData.PresentationType,
            Target = context.PresentationTargetUnit
        };

        flow.Record(result);
    }

    // 전투 관련
    public void ApplyDamage(Flow flow, BattleContext context)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;
        
        RecordPresentation(flow, context, Input);

        // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = target.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.DamageToUnit(flow, context, target);
                m_characterManager.AddStatusEffectToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.DamageToUnit(flow, context, target);
                m_monsterManager.AddStatusEffectToUnit(flow, context, target);
            }
        }
    }

    public void ApplySelfHarm(Flow flow, BattleContext context)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;

        RecordPresentation(flow, context, Input);

        // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = target.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.SelfHarmToUnit(flow, context, target);
                m_characterManager.AddStatusEffectToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.SelfHarmToUnit(flow, context, target);
                m_monsterManager.AddStatusEffectToUnit(flow, context, target);
            }
        }
    }
        
    public void ApplyBounce(Flow flow, BattleContext context)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;

        RecordPresentation(flow, context, Input);

        // 실제 처리
        bool isCharacter = target.IsCharacter;

        if (isCharacter)
        {
            if (CheckTrigger(flow, context, target))
            {
                for (int j = 0; j < m_characterManager.BounceCount(flow, context); j++)
                {
                    int NewTarget = UnityEngine.Random.Range(0, m_characterManager.AliveUnits.Count);
                    target = m_characterManager.AliveUnits[NewTarget];
                    m_characterManager.BounceDamageToUnit(flow, context, target);
                    m_characterManager.AddStatusEffectToUnit(flow, context, target);
                }
            }
        }
        else
        {
            if (CheckTrigger(flow, context, target))
            {
                for (int j = 0; j < m_monsterManager.BounceCount(flow, context); j++)
                {
                    int NewTarget = UnityEngine.Random.Range(0, m_monsterManager.AliveUnits.Count);
                    target = m_monsterManager.AliveUnits[NewTarget];
                    m_monsterManager.BounceDamageToUnit(flow, context, target);
                    m_monsterManager.AddStatusEffectToUnit(flow, context, target);
                }
            }
             
        }
    }

    // 전투 관련
    public void ApplyHeal(Flow flow, BattleContext context)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;

        RecordPresentation(flow, context, Input);

        // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = target.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.HealToUnit(flow, context, DTU);
                m_characterManager.AddStatusEffectToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.HealToUnit(flow, context, DTU);
                m_monsterManager.AddStatusEffectToUnit(flow, context, target);
            }
        }
    }

    public void ApplyShield(Flow flow, BattleContext context )
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;

        RecordPresentation(flow, context, Input);

        // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = target.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.ShieldToUnit(flow, context, target);
                m_characterManager.AddStatusEffectToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.ShieldToUnit(flow, context, target);
                m_monsterManager.AddStatusEffectToUnit(flow, context, target);
            }
        }
    }

    // 수치 변화
    public void ApplyChangeVariation(Flow flow, BattleContext context, Unit CasterUnit)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;
        
        RecordPresentation(flow, context, Input);

        if (CheckTrigger(flow, context, target))
        {
            switch (context.SkillData.TargetStatSource)
            {
                // 타겟 없어도 작동해야됨 
                case EStatSource.E_MAXAETHER:
                    if (context.SkillData.RoundDuration < 0 && context.SkillData.TurnDuration < 0) m_turnManager.ExpendBattleModifieAetherCount(flow, (int)context.SkillData.EffectValue);
                    else m_turnManager.ExpendModifieAetherCount(flow, (int)context.SkillData.EffectValue, (int)context.SkillData.RoundDuration, (int)context.SkillData.TurnDuration);
                    return;
                case EStatSource.E_AETHER:
                    int CoverAether = 0;
                    if (context.SkillData.EffectValue >= 99)
                        CoverAether = m_turnManager.CurrentTurnMaxAetherCount - m_turnManager.CurrentAetherCount;
                    else CoverAether = (int)context.SkillData.EffectValue;
                    m_turnManager.RecoverAether(flow, CoverAether);
                    return;
                case EStatSource.E_MAXSKILLPOINT:
                    return;
                case EStatSource.E_SKILLPOINT:
                    return;
            }
        }

            // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = target.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.NumericStatusEffecttToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.NumericStatusEffecttToUnit(flow, context, target);
            }
        }
    }

    // 단일 상태이상 관련만
    public void ApplyStatusEffect(Flow flow, BattleContext context , Unit CasterUnit)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = context.PresentationTargetUnit;

        RecordPresentation(flow, context, Input);

        // 실제 처리
        foreach (var DTU in context.EffectTargetUnits)
        {
            target = DTU;

            if (!CheckTrigger(flow, context, target))
            {
                continue;
            }

            bool isCharacter = DTU.IsCharacter;

            if (isCharacter)
            {
                m_characterManager.AddStatusEffectToUnit(flow, context, target);
            }
            else
            {
                m_monsterManager.AddStatusEffectToUnit(flow, context, target);
            }
        }
    }

    // 카드 관련
    public void DrawCard(Flow flow, CardAbilityFlowInput input, BattleContext context)
    {
        CardAbilityFlowInput Input = flow.Input as CardAbilityFlowInput;

        Unit target = input.CasterUnit;

        RecordPresentation(flow, context, Input);

        if (!CheckTrigger(flow, context, target))
        {
            return;
        }

        flow.Record(new CardDrawResult()
        {
            Drawer = target,
            Cards = m_cardManager.DrawCard(input.CasterUnit, (int)context.SkillData.EffectValue)
        });
    }

    // 턴 관련
    public void TurnEnd(Flow flow, TurnEndActionContext context )
    {
        m_masterManager.ApplySetTurn(flow);

        flow.Record(new TurnEndResult()
        { });
    }

    public void RoundEnd(Flow flow, RoundEndActionContext context)
    {
        m_masterManager.ApplySetRound(flow);

        flow.Record(new RoundEndResult()
        { });
    }

    public void UnitDying(Flow flow, UnitDyingActionContext context)
    {
        UnitDyingFlowInput input = (UnitDyingFlowInput)flow.Input;

        // 실제 사망 확정은 Death Flow가 실행될 때 한다.
        if (input.Victim.IsDead) return;

        input.Victim.IsDead = true;

        m_masterManager.ApplyUnitDying(flow);

        flow.Record(
            new UnitDyingResult()
            {
                Victim = input.Victim
            }
        );
    }
}