using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using static UnityEditor.Timeline.TimelinePlaybackControls;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using static UnityEngine.UI.CanvasScaler;
using UnityEngine.UI;
using System;


[System.Serializable]
public class StatusEffect
{
    public EStatusEffectType Effect;
    public int TurnDuration;
    public int RoundDuration;
    public float Stack;

    public StatusEffect(EStatusEffectType effect, int roundDuration, int turnDuration, float value)
    {
        Effect = effect;
        TurnDuration = turnDuration;
        RoundDuration = roundDuration;
        Stack = value;
    }
}

[System.Serializable]
public class SpecialStatusEffect
{
    private List<StatusEffect> m_finityStatusEffect;
    private List<StatusEffect> m_infinityStatusEffect;

    public float Now
    {
        get
        {
            return m_infinityStatusEffect.Sum(r => r.Stack) + m_finityStatusEffect.Sum(r => r.RoundDuration > 0 || r.TurnDuration > 0 ? r.Stack : 0);
        }
    }

    public int RoundDuration
    {
        get
        {
            if (m_infinityStatusEffect.Count > 0)
                return -1;

            if (m_finityStatusEffect.Count == 0)
                return 0;

            return m_finityStatusEffect.Max(
                r => r.RoundDuration
            );
        }
    }

    public int TurnDuration
    {
        get
        {
            if (m_infinityStatusEffect.Count > 0)
                return -1;

            if (m_finityStatusEffect.Count == 0)
                return 0;

            return m_finityStatusEffect.Max(
                r => r.TurnDuration
            );
        }
    }

    public void SetTurn()
    {
        if (m_finityStatusEffect.Count == 0)
        {
            return;
        }

        // 지속시간 감소
        for (int i = 0; i < m_finityStatusEffect.Count; i++)
        {
            if (m_finityStatusEffect[i].RoundDuration > 0) continue;

            if (m_finityStatusEffect[i].TurnDuration > 0)
                m_finityStatusEffect[i].TurnDuration--;
        }

        // 지속시간 0인 상태이상 삭제
        m_finityStatusEffect.RemoveAll(se => se.TurnDuration < 1 && se.RoundDuration < 1);
    }

    public void SetRound()
    {
        if (m_finityStatusEffect.Count == 0)
        {
            return;
        }

        // 지속시간 감소
        for (int i = 0; i < m_finityStatusEffect.Count; i++)
        {
            if (m_finityStatusEffect[i].RoundDuration > 0)
                m_finityStatusEffect[i].RoundDuration--;
        }

        // 지속시간 0인 상태이상 삭제
        m_finityStatusEffect.RemoveAll(se => se.TurnDuration < 1 && se.RoundDuration < 1);
    }

    public SpecialStatusEffect()
    {
        m_infinityStatusEffect = new List<StatusEffect>();
        m_finityStatusEffect = new List<StatusEffect>();
    }

    // 일반적인 수치 변화
    public void AddInfinityStatusEffect(StatusEffect StatusEffect)
    {
        m_infinityStatusEffect.Add(StatusEffect);   
    }

    // 수치 상태이상
    public void AddFinityStatusEffect(StatusEffect statusEffect)
    {
        m_finityStatusEffect.Add(statusEffect);
    }

    public void RemoveStatusEffect(float RemoveStack)
    {
        float MaintainRemoveStack = RemoveStack > 0 ? RemoveStack : RemoveStack * -1;
        while(MaintainRemoveStack > 0)
        {
            List<StatusEffect> targetList;

            if (m_finityStatusEffect.Count > 0)
            {
                targetList = m_finityStatusEffect;
            }
            else if (m_infinityStatusEffect.Count > 0)
            {
                targetList = m_infinityStatusEffect;
            }
            else
            {
                break;
            }

            StatusEffect status = targetList[0];

            if (status.Stack > MaintainRemoveStack)
            {
                status.Stack -= MaintainRemoveStack;
                MaintainRemoveStack = 0;
            }
            else
            {
                MaintainRemoveStack -= status.Stack;
                targetList.RemoveAt(0);
            }
        }
    }

    public void RemoveAll()
    {
        m_finityStatusEffect.Clear();
        m_infinityStatusEffect.Clear();
    }
}

[System.Serializable]
public class Stat
{
    [SerializeField]
    private float m_base;

    private float m_valueChange;

    private List<StatusEffect> m_infinityNumericStatusEffect;
    private List<StatusEffect> m_finityNumericStatusEffect;

    public float Base => m_base;

    public float Now
    {
        get
        {
            return m_base + m_valueChange + m_infinityNumericStatusEffect.Sum(r => r.Stack) + m_finityNumericStatusEffect.Sum(r => r.RoundDuration > 0 || r.TurnDuration > 0 ? r.Stack : 0);
        }
    }

    public void SetTurn()
    {
        if (m_finityNumericStatusEffect.Count == 0)
        {
            return;
        }

        // 지속시간 감소
        for (int i = 0; i < m_finityNumericStatusEffect.Count; i++)
        {
            if (m_finityNumericStatusEffect[i].RoundDuration > 0) continue;

            if (m_finityNumericStatusEffect[i].TurnDuration > 0)
                m_finityNumericStatusEffect[i].TurnDuration--;
        }

        // 지속시간 0인 상태이상 삭제
        m_finityNumericStatusEffect.RemoveAll(se => se.TurnDuration < 1 && se.RoundDuration < 1);
    }

    public void SetRound()
    {
        if (m_finityNumericStatusEffect.Count == 0)
        {
            return;
        }

        // 지속시간 감소
        for (int i = 0; i < m_finityNumericStatusEffect.Count; i++)
        {
            if (m_finityNumericStatusEffect[i].RoundDuration > 0)
                m_finityNumericStatusEffect[i].RoundDuration--;
        }

        // 지속시간 0인 상태이상 삭제
        m_finityNumericStatusEffect.RemoveAll(se => se.TurnDuration < 1 && se.RoundDuration < 1);
    }

    public Stat(float baseValue)
    {
        m_base = baseValue;

        m_valueChange = 0;

        m_finityNumericStatusEffect = new List<StatusEffect>();
        m_infinityNumericStatusEffect = new List<StatusEffect>();
    }

    // 일반적인 수치 변화
    public void ChangeValue(float value)
    {
        m_valueChange += value;
    }

    // 수치 상태이상
    public void AddFinityModify(StatusEffect StatusEffect)
    {
        m_finityNumericStatusEffect.Add(StatusEffect);
    }

    public void AddInfinityModify(StatusEffect StatusEffect)
    {
        m_infinityNumericStatusEffect.Add(StatusEffect);
    }

    public void RemoveModify(EStatusEffectType effectType, float removeAmount)
    {
        float remainAmount = Mathf.Abs(removeAmount);

        remainAmount = RemoveModifyFromList(m_finityNumericStatusEffect, effectType, remainAmount);

        if (remainAmount <= 0)
            return;

        RemoveModifyFromList(m_infinityNumericStatusEffect ,effectType, remainAmount);
    }

    private float RemoveModifyFromList(List<StatusEffect> list, EStatusEffectType effectType, float removeAmount)
    {
        int index = 0;

        while (removeAmount > 0 &&
               index < list.Count)
        {
            StatusEffect status = list[index];

            // 제거하려는 BUFF/DEBUFF가 아니면 넘어감
            if (status.Effect != effectType)
            {
                index++;
                continue;
            }

            float statusAmount = Mathf.Abs(status.Stack);

            // 해당 StatusEffect 전체 제거
            if (statusAmount <= removeAmount)
            {
                removeAmount -= statusAmount;
                list.RemoveAt(index);

                continue;
            }

            // 부분 제거
            if (status.Stack > 0)
            {
                // BUFF를 0 방향으로 감소
                status.Stack -= removeAmount;
            }
            else
            {
                // DEBUFF를 0 방향으로 감소
                status.Stack += removeAmount;
            }

            removeAmount = 0;
        }

        return removeAmount;
    }

    public void RemoveAll(EStatusEffectType effectType)
    {
        m_finityNumericStatusEffect.RemoveAll(
            status => status.Effect == effectType
        );

        m_infinityNumericStatusEffect.RemoveAll(
            status => status.Effect == effectType
        );
    }
}

[System.Serializable]
public abstract class Unit
{
    private UnitManagingSystem m_system;
    private bool m_isCharacter = true;
    private int m_identifierKey;
    private int m_position = 0;

    private int m_assimilation;

    // 전투 시작 시 부여되고 절대 변하지 않는 식별값
    public int IdentitierKey => m_identifierKey;

    public void SetPosition(int position)
    {
        m_position = position;
    }

    // 전투 중 변경 가능한 실제 위치
    public int Position => m_position;

    public GameObject thisObject;
    public bool IsDead = false;
    public bool IsSkillUpgraded = false;

    public bool IsCharacter
    {
        get { return m_isCharacter; }
    }

    public abstract int IngameUnitID();


    // 전투 관련 스탯
    [SerializeField]
    private Dictionary<EStatSource, Stat> m_stats = new Dictionary<EStatSource, Stat>();

    public Stat GetStat(EStatSource source)
    {
        return m_stats[source];
    }

    public Stat MaxSkillPointValue => m_stats[EStatSource.E_MAXSKILLPOINT];
    public Stat SkillPointValue => m_stats[EStatSource.E_SKILLPOINT];
    public Stat MaxHealthValue => m_stats[EStatSource.E_MAXHP];
    public Stat HealthValue => m_stats[EStatSource.E_HP];
    public Stat AttackValue => m_stats[EStatSource.E_ATK];
    public Stat DefendValue => m_stats[EStatSource.E_DEF];
    public Stat SpeedValue => m_stats[EStatSource.E_SPEED];
    public Stat CriticalRateValue => m_stats[EStatSource.E_CRITICALRATE];
    public Stat CriticalDamageValue => m_stats[EStatSource.E_CRITICALDAMAGE];
    public Stat AetherRecoverValue => m_stats[EStatSource.E_AETHERRECOVER];
    public Stat PenetrationRate => m_stats[EStatSource.E_PENETRATION];
    public Stat AggroRateValue => m_stats[EStatSource.E_AGGRORATE];
    public Stat ShieldValue => m_stats[EStatSource.E_SHIELD];
    public int ASSIMILATION => m_assimilation;

    public void GetAssimilation(int amount)
    {
        m_assimilation += amount;
    }

    private EUnitAnimType m_anim1Type;
    private EUnitAnimType m_anim2Type;

    public EUnitAnimType UnitAnim1 => m_anim1Type;
    public EUnitAnimType UnitAnim2 => m_anim2Type;

    // 특수 상태 이상 관련 스탯
    [SerializeField]
    private Dictionary<EStatusEffectType, SpecialStatusEffect> m_specialStatusEffect = new Dictionary<EStatusEffectType, SpecialStatusEffect>();

    public int GetSpecialStatusEffect(EStatusEffectType source)
    {
        return (int)m_specialStatusEffect[source].Now;
    }

    public void Init(UnitManagingSystem system, 
        bool isCharacter, int pos, int identifierKey, 
        float hp, float atk, float def, float speed, 
        float CriticalTriggerRate, float CriticalValueRate, 
        float Penetration, int AetherRecoverPoint,
        float AggroRate, int MaxSkillPoint,
        EUnitAnimType anim1Type, EUnitAnimType anim2Type)
    {
        m_system = system;
        m_isCharacter = isCharacter;
        m_position = pos;
        m_identifierKey = identifierKey;

        m_anim1Type = anim1Type;
        m_anim2Type = anim2Type;

        m_stats.Add(EStatSource.E_MAXHP, new Stat(hp));
        m_stats.Add(EStatSource.E_HP, new Stat(hp));
        m_stats.Add(EStatSource.E_ATK, new Stat(atk));
        m_stats.Add(EStatSource.E_DEF, new Stat(def));
        m_stats.Add(EStatSource.E_SPEED, new Stat(speed));
        m_stats.Add(EStatSource.E_CRITICALRATE, new Stat(CriticalTriggerRate));
        m_stats.Add(EStatSource.E_CRITICALDAMAGE, new Stat(CriticalValueRate));
        m_stats.Add(EStatSource.E_AETHERRECOVER, new Stat(AetherRecoverPoint));
        m_stats.Add(EStatSource.E_PENETRATION, new Stat(Penetration));
        m_stats.Add(EStatSource.E_AGGRORATE, new Stat(AggroRate));

        m_stats.Add(EStatSource.E_SHIELD, new Stat(0));
        m_stats.Add(EStatSource.E_MAXSKILLPOINT, new Stat(MaxSkillPoint));
        m_stats.Add(EStatSource.E_SKILLPOINT, new Stat(0));
        m_stats.Add(EStatSource.E_ASSIMILATION, new Stat(0));


        m_specialStatusEffect.Add(EStatusEffectType.E_BLEED, new SpecialStatusEffect());
        m_specialStatusEffect.Add(EStatusEffectType.E_SHOCK, new SpecialStatusEffect());
        m_specialStatusEffect.Add(EStatusEffectType.E_OVERLOAD, new SpecialStatusEffect());
        m_specialStatusEffect.Add(EStatusEffectType.E_PROVOKE, new SpecialStatusEffect());
    }

    private void AdjustHealthToMax(Flow flow)
    {
        float maxHP = MaxHealthValue.Now;
        float currentHP = HealthValue.Now;

        if (currentHP <= maxHP)
            return;

        float removedHP = currentHP - maxHP;

        HealthValue.ChangeValue(-removedHP);

        flow.Record(new ChangeHPResult()
        {
            Target = this,
            ChangeType = EChangeType.Adjust,
            ChangeSource = EChangeSource.System,
            Amount = -removedHP
        });
    }

    // 수정해야함
    public void SetTurn(Flow flow)
    {
        // 전체 특수 상태 이상 순회
        foreach (var SE in m_specialStatusEffect)
        {
            int previousStack = (int)SE.Value.Now;

            // 상태이상 자체 효과 실행
            m_system.StatusEffectExecuteStrategy[SE.Key].Execute(flow, this);

            // 기존 지속시간 감소 및 만료 처리
            SE.Value.SetTurn();

            // Stack 변경이 있는 경우에만 Result 생성
            RecordSpecialStatusState(flow, SE.Key, previousStack);
        }

        foreach (var stat in m_stats)
        {
            if(stat.Key == EStatSource.E_MAXHP)
            {
                float Before = stat.Value.Now;
                stat.Value.SetTurn();
                float After = stat.Value.Now;

                float variable = After - Before;

                var Record = new ChangeMaxHPResult()
                {
                    Target = this,
                    ChangeType = EChangeType.Add,
                    ChangeSource = EChangeSource.System,
                    CurrentAmount = After,
                    Amount = 0,
                };

                // 변경된 최대 체력이 감소되었으면, 
                // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음
                if (variable < 0)
                {
                    float hpv = m_stats[EStatSource.E_HP].Now - m_stats[EStatSource.E_MAXHP].Now;

                    // 현재 체력이 최대 체력보다 높으면 보정(이때 체력 감소는 출력하지 않음)
                    if (hpv > 0)
                    {
                        var HPR = new ChangeHPResult()
                        {
                            Target = this,
                            ChangeType = EChangeType.Add,
                            ChangeSource = EChangeSource.System,
                            Amount = hpv
                        };
                        m_stats[EStatSource.E_HP].ChangeValue(-hpv);
                        HPR.CurrentAmount = HealthValue.Now;
                        flow.Record(HPR);
                    }

                    Record.ChangeType = EChangeType.Remove;
                    Record.Amount = HealthValue.Now;
                }

                if (variable != 0) flow.Record(Record);
            }
            else
            {
                stat.Value.SetTurn();
            }
        }
    }

    // 수정해야함
    public void SetRound(Flow flow)
    {
        // 전체 특수 상태 이상 순회
        foreach (var SE in m_specialStatusEffect)
        {
            int previousStack = (int)SE.Value.Now;

            // 기존 라운드 지속시간 감소 및 만료 처리
            SE.Value.SetRound();

            RecordSpecialStatusState(flow, SE.Key, previousStack);
        }

        foreach (var stat in m_stats)
        {
            if (stat.Key == EStatSource.E_MAXHP)
            {
                float Before = stat.Value.Now;
                stat.Value.SetRound();
                float After = stat.Value.Now;

                float variable = After - Before;

                // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음

                var Record = new ChangeMaxHPResult()
                {
                    Target = this,
                    ChangeType = EChangeType.Add,
                    ChangeSource = EChangeSource.System,
                    CurrentAmount = After,
                    Amount = 0
                };


                // 변경된 최대 체력이 감소되었으면, 
                // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음
                if (variable < 0)
                {
                    float hpv = m_stats[EStatSource.E_HP].Now - m_stats[EStatSource.E_MAXHP].Now;

                    // 현재 체력이 최대 체력보다 높으면 보정(이때 체력 감소는 출력하지 않음)
                    if (hpv > 0)
                    {
                        var HPR = new ChangeHPResult()
                        {
                            Target = this,
                            ChangeType = EChangeType.Add,
                            ChangeSource = EChangeSource.System,
                            Amount = hpv
                        };
                        m_stats[EStatSource.E_HP].ChangeValue(-hpv);
                        HPR.CurrentAmount = HealthValue.Now;
                        flow.Record(HPR);
                    }

                    Record.ChangeType = EChangeType.Remove;
                    Record.Amount = HealthValue.Now;
                }

                if (variable != 0) flow.Record(Record);
            }
            else
            {
                stat.Value.SetRound();
            }
        }
    }

    // 최대 체력 증가시에 대한 처리가 없음
    private void ChangeNumericStatusEffect(Flow flow, EStatSource statSource, EStatusEffectType effect, int statusCount, int roundDuration, int turnDuration, float absoluteValue)
    {
        StatusEffect newStatusEffect = new StatusEffect(absoluteValue >= 0 ? EStatusEffectType.E_BUFF : EStatusEffectType.E_DEBUFF, roundDuration, turnDuration, absoluteValue);

        if (statusCount > 0)
        {
            for (int i = 0; i < statusCount; i++)
            {
                AddNumericStatusEffect(flow, statSource, effect, roundDuration, turnDuration, absoluteValue);
            }

            return;
        }

        if (statusCount <= -99)
        {
            ClearNumericStatusEffect(flow, statSource, effect);

            return;
        }

        if (statusCount < 0)
        {
            for (int i = statusCount; i < 0; i++)
            {
                ConsumeNumericStatusEffect(flow, statSource, effect, absoluteValue);
            }

            return;
        }
    }

    private void AddNumericStatusEffect(Flow flow, EStatSource statSource, EStatusEffectType effect, int roundDuration, int turnDuration, float value)
    {
        Stat stat = m_stats[statSource];
        StatusEffect newStatusEffect = new StatusEffect(effect, roundDuration, turnDuration, value);

        if (statSource == EStatSource.E_MAXHP)
        {
            float Before = stat.Now;
            
            if (roundDuration > -1 || turnDuration > -1)
            {
                stat.AddFinityModify(newStatusEffect);
            }
            else
            {
                stat.AddInfinityModify(newStatusEffect);
            }

            float After = stat.Now;

            float variable = After - Before;

            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음

            var Record = new ChangeMaxHPResult()
            {
                Target = this,
                ChangeType = EChangeType.Add,
                ChangeSource = EChangeSource.System,
                CurrentAmount = After,
                Amount = 0
            };


            // 변경된 최대 체력이 감소되었으면, 
            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음
            if (variable < 0)
            {
                float hpv = m_stats[EStatSource.E_HP].Now - m_stats[EStatSource.E_MAXHP].Now;

                // 현재 체력이 최대 체력보다 높으면 보정(이때 체력 감소는 출력하지 않음)
                if (hpv > 0)
                {
                    var HPR = new ChangeHPResult()
                    {
                        Target = this,
                        ChangeType = EChangeType.Add,
                        ChangeSource = EChangeSource.System,
                        Amount = hpv
                    };
                    m_stats[EStatSource.E_HP].ChangeValue(-hpv);
                    HPR.CurrentAmount = HealthValue.Now;
                    flow.Record(HPR);
                }

                Record.ChangeType = EChangeType.Remove;
                Record.Amount = HealthValue.Now;
            }

            flow.Record(Record);
        }
        else
        {
            if (roundDuration > -1 || turnDuration > -1)
            {
                stat.AddFinityModify(newStatusEffect);
            }
            else
            {
                stat.AddInfinityModify(newStatusEffect);
            }
        }
    }

    private void ConsumeNumericStatusEffect(Flow flow, EStatSource statSource, EStatusEffectType effect, float consumeAmount)
    {
        Stat stat = m_stats[statSource];

        if (statSource == EStatSource.E_MAXHP)
        {
            float Before = stat.Now;
            stat.RemoveModify(effect, consumeAmount);
            float After = stat.Now;

            float variable = After - Before;

            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음

            var Record = new ChangeMaxHPResult()
            {
                Target = this,
                ChangeType = EChangeType.Add,
                ChangeSource = EChangeSource.System,
                CurrentAmount = After,
                Amount = 0
            };


            // 변경된 최대 체력이 감소되었으면, 
            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음
            if (variable < 0)
            {
                float hpv = m_stats[EStatSource.E_HP].Now - m_stats[EStatSource.E_MAXHP].Now;

                // 현재 체력이 최대 체력보다 높으면 보정(이때 체력 감소는 출력하지 않음)
                if (hpv > 0)
                {
                    var HPR = new ChangeHPResult()
                    {
                        Target = this,
                        ChangeType = EChangeType.Add,
                        ChangeSource = EChangeSource.System,
                        Amount = hpv
                    };
                    m_stats[EStatSource.E_HP].ChangeValue(-hpv);
                    HPR.CurrentAmount = HealthValue.Now;
                    flow.Record(HPR);
                }

                Record.ChangeType = EChangeType.Remove;
                Record.Amount = HealthValue.Now;
            }

            flow.Record(Record);
        }
        else
        {
            stat.RemoveModify(effect, consumeAmount);
        }

    }

    private void ClearNumericStatusEffect(Flow flow, EStatSource statSource, EStatusEffectType effectType)
    {
        Stat stat = m_stats[statSource];

        if (statSource == EStatSource.E_MAXHP)
        {
            float Before = stat.Now;
            stat.RemoveAll(effectType);
            float After = stat.Now;

            float variable = After - Before;

            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음

            var Record = new ChangeMaxHPResult()
            {
                Target = this,
                ChangeType = EChangeType.Add,
                ChangeSource = EChangeSource.System,
                CurrentAmount = After,
                Amount = 0
            };


            // 변경된 최대 체력이 감소되었으면, 
            // 이 경우에 최대 체력이 늘어나도 체력 회복 시켜주지 않음
            if (variable < 0)
            {
                float hpv = m_stats[EStatSource.E_HP].Now - m_stats[EStatSource.E_MAXHP].Now;

                // 현재 체력이 최대 체력보다 높으면 보정(이때 체력 감소는 출력하지 않음)
                if (hpv > 0)
                {
                    var HPR = new ChangeHPResult()
                    {
                        Target = this,
                        ChangeType = EChangeType.Add,
                        ChangeSource = EChangeSource.System,
                        Amount = hpv
                    };
                    m_stats[EStatSource.E_HP].ChangeValue(-hpv);
                    HPR.CurrentAmount = HealthValue.Now;
                    flow.Record(HPR);
                }

                Record.ChangeType = EChangeType.Remove;
                Record.Amount = HealthValue.Now;
            }

            flow.Record(Record);
        }
        else
        {
            stat.RemoveAll(effectType);
        }

    }

    // 특수 상태 이상 메서드
    private void ChangeSpecialStatusEffect(Flow flow, EStatusEffectType effect, int roundDuration, int turnDuration, float value)
    {
        if (value > 0)
        {
            AddSpecialStatusEffect(flow, effect, roundDuration, turnDuration, value);

            return;
        }

        if (value <= -99)
        {
            ClearSpecialStatusEffect(flow, effect);

            return;
        }

        if (value < 0)
        {
            ConsumeSpecialStatusEffect(flow, effect, -value);

            return;
        }
    }

    private void AddSpecialStatusEffect(Flow flow, EStatusEffectType effect, int roundDuration, int turnDuration, float value)
    {
        SpecialStatusEffect specialStatusEffect = m_specialStatusEffect[effect];

        int previousStack = (int)specialStatusEffect.Now;

        StatusEffect newStatusEffect = new StatusEffect(effect, roundDuration, turnDuration, value);

        if (roundDuration > -1 || turnDuration > -1)
        {
            specialStatusEffect.AddFinityStatusEffect(newStatusEffect);
        }
        else
        {
            specialStatusEffect.AddInfinityStatusEffect(newStatusEffect);
        }

        RecordSpecialStatusState(flow, effect, previousStack);
    }

    private void ConsumeSpecialStatusEffect(Flow flow, EStatusEffectType effect, float consumeAmount)
    {
        SpecialStatusEffect specialStatusEffect = m_specialStatusEffect[effect];

        int previousStack = (int)specialStatusEffect.Now;

        specialStatusEffect.RemoveStatusEffect(consumeAmount);

        RecordSpecialStatusState(flow, effect, previousStack);
    }

    private void ClearSpecialStatusEffect(Flow flow, EStatusEffectType effect)
    {
        SpecialStatusEffect specialStatusEffect = m_specialStatusEffect[effect];

        int previousStack = (int)specialStatusEffect.Now;

        specialStatusEffect.RemoveAll();

        RecordSpecialStatusState(flow, effect, previousStack);
    }

    private void RecordSpecialStatusState(Flow flow, EStatusEffectType effect, int previousStack)
    {
        SpecialStatusEffect effects = m_specialStatusEffect[effect];

        int currentStack = (int)effects.Now;

        // 스택 수량에 변화가 없다면 Result 생성 생략
        if (previousStack == currentStack)
            return;

        ChangeStackResult record = new ChangeStackResult()
        {
            Target = this,
            StatusType = effect,
            Stack = currentStack,

            // 존재하지 않던 상태이상이 새로 부여된 경우
            IsNew = previousStack == 0 && currentStack > 0
        };

        flow.Record(record);
    }

    public void AddStatusEffect(Flow flow, EStatSource statSource, EStatusEffectType statusEffectType, int statusCount, int roundDuration, int turnDuration, float value)
    {
        switch (statusEffectType)
        {
            case EStatusEffectType.E_NONE:
                break;
            case EStatusEffectType.E_BUFF:
            case EStatusEffectType.E_DEBUFF:
                ChangeNumericStatusEffect(flow, statSource, statusEffectType, statusCount, roundDuration, turnDuration, value);
                break;
            case EStatusEffectType.E_BLEED:
            case EStatusEffectType.E_SHOCK:
            case EStatusEffectType.E_OVERLOAD:
            case EStatusEffectType.E_PROVOKE:
                ChangeSpecialStatusEffect(flow, statusEffectType, roundDuration, turnDuration, statusCount);
                break;
        }
    }

    public void ToDamage(Flow flow, float amount)
    {
        // 피해량 쉴드에 적용
        float absorbed =
            Mathf.Min(ShieldValue.Now, amount);

        if(absorbed > 0)
        {
            var absorbedRecord = new ChangeShieldResult()
            {
                Target = this,
                ChangeType = EChangeType.Adjust,
                ChangeSource = EChangeSource.Card,
                Amount = -absorbed,
            };
            ShieldValue.ChangeValue(-absorbed);
            absorbedRecord.CurrentAmount = ShieldValue.Now;
            flow.Record(absorbedRecord);
        }

        amount -= absorbed;

        // 쉴드 감쇄가 들어가도 피해량 남았으면 피해량 적용
        if (amount > 0)
        {
            float actualDamage = Mathf.Min(HealthValue.Now, amount);

            // 쉴드를 제외한 실제 피해량만 기록
            var Record = new ChangeHPResult()
            {
                Target = this,
                ChangeType = EChangeType.Remove,
                ChangeSource = EChangeSource.Card,
                Amount = amount,
            };
            HealthValue.ChangeValue(-actualDamage);
            Record.CurrentAmount = HealthValue.Now;
            flow.Record(Record);
        }
    }

    public void ToHeal(Flow flow, float amount)
    {
        float overHeal = Mathf.Max(
            0,
            HealthValue.Now + amount - MaxHealthValue.Now
        );

        float actualHeal = amount - overHeal;

        // 오버 힐 처리

        var Record = new ChangeHPResult()
        {
            Target = this,
            ChangeType = EChangeType.Add,
            ChangeSource = EChangeSource.Card,
            Amount = actualHeal
        };
        HealthValue.ChangeValue(actualHeal);
        Record.CurrentAmount = HealthValue.Now;
        flow.Record(Record);
    }

    public void ToShield(Flow flow, float amount)
    {

        var Record = new ChangeShieldResult()
        {
            Target = this,
            ChangeType = EChangeType.Add,
            ChangeSource = EChangeSource.Card,
            Amount = amount
        };
        ShieldValue.ChangeValue(amount);
        Record.CurrentAmount = ShieldValue.Now;
        flow.Record(Record);
        
    }

    public void SelfHarm(Flow flow, float amount)
    {
        bool SelfHarmBreak = HealthValue.Now - amount < 0;
        
        var Record = new ChangeHPResult()
        {
            Target = this,
            ChangeType = EChangeType.Remove,
            ChangeSource = EChangeSource.Self,
        };

        if (SelfHarmBreak)
        {
            Record.Amount = HealthValue.Now - 1;
            HealthValue.ChangeValue(1 - HealthValue.Now);
        }
        else
        {
            Record.Amount = amount;
            HealthValue.ChangeValue(-amount);
        }
        Record.CurrentAmount = HealthValue.Now;
        flow.Record(Record);
    }

    public bool DiscardCard(Card card)
    {
        return false;
    }
}
