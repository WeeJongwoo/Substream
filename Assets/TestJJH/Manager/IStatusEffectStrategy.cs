using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

public interface IStatusEffectStrategy
{
    public void Execute(Flow flow, Unit unit);
}

public class NoneStatusEffectStrategy : IStatusEffectStrategy
{
    public void Execute(Flow flow, Unit unit)
    {

    }
}


public class BleedStatusEffectStrategy : IStatusEffectStrategy
{
    // "현재 체력의 0.67% + 스택당 0.33%의 쉴드를 무시하는 피해를 입힘"
    public void Execute(Flow flow, Unit unit)
    {
        float HPRate = 0.0067f;

        float DEFPoint = unit.DefendValue.Now;

        float amount = unit.GetSpecialStatusEffect(EStatusEffectType.E_BLEED) > 0 ? HPRate : 0 + HPRate * 0.33f * unit.HealthValue.Now * unit.GetSpecialStatusEffect(EStatusEffectType.E_BLEED) * (1 - DEFPoint / (DEFPoint + 1000));

        // 쉴드를 무시하고 피해량 적용
        if (amount > 0)
        {
            Debug.Log("출혈 피해");
            // 쉴드를 무시하고 피해량 기록
            var Record = new ChangeHPResult()
            {
                Target = unit,
                ChangeType = EChangeType.Remove,
                ChangeSource = EChangeSource.Bleed,
                Amount = amount,
            };
            unit.HealthValue.ChangeValue(-amount);
            Record.CurrentAmount = unit.HealthValue.Now;
            flow.Record(Record);
        }
    }
}

public class ShockStatusEffectStrategy : IStatusEffectStrategy
{
    // "스택당 10의 고정 피해를 입힘"
    public void Execute(Flow flow, Unit unit)
    {
        float Fixed = 10f;

        float amount = Fixed * unit.GetSpecialStatusEffect(EStatusEffectType.E_SHOCK);

        // 피해량 쉴드에 적용
        float absorbed =
            Mathf.Min(unit.ShieldValue.Now / 2, amount);


        if (absorbed > 0)
        {
            Debug.Log("감전 피해 쉴드 두배");
            var absorbedRecord = new ChangeShieldResult()
            {
                Target = unit,
                ChangeType = EChangeType.Adjust,
                ChangeSource = EChangeSource.Shock,
                Amount = -absorbed,
            };
            
            unit.ShieldValue.ChangeValue(-absorbed * 2);
            absorbedRecord.CurrentAmount = unit.ShieldValue.Now;
            flow.Record(absorbedRecord);
        }

        amount -= absorbed;

        // 쉴드 감쇄가 들어가도 피해량 남았으면 피해량 적용
        if (amount > 0)
        {
            Debug.Log("감전 피해");
            float actualDamage = Mathf.Min(unit.HealthValue.Now + 0.0001f, amount);

            // 쉴드를 제외한 실제 피해량만 기록
            var Record = new ChangeHPResult()
            {
                Target = unit,
                ChangeType = EChangeType.Remove,
                ChangeSource = EChangeSource.Shock,
                Amount = amount,
            };
            unit.HealthValue.ChangeValue(-actualDamage);
            Record.CurrentAmount = unit.HealthValue.Now;
            flow.Record(Record);
        }
    }
}

public class OverLoadStatusEffectStrategy : IStatusEffectStrategy
{
    // "스택당 현재 체력의 0.25%의 고정 피해를 입힘"
    public void Execute(Flow flow, Unit unit)
    {
        float HPRate = 0.0025f;

        float amount = HPRate * unit.MaxHealthValue.Now * unit.GetSpecialStatusEffect(EStatusEffectType.E_OVERLOAD);

        // 피해량 쉴드에 적용
        float absorbed =
            Mathf.Min(unit.ShieldValue.Now, amount);


        if (absorbed > 0)
        {
            Debug.Log("과부하 피해 쉴드에 막힘");
            var absorbedRecord = new ChangeShieldResult()
            {
                Target = unit,
                ChangeType = EChangeType.Adjust,
                ChangeSource = EChangeSource.Overload,
                Amount = -absorbed,
            };
            unit.ShieldValue.ChangeValue(-absorbed);
            absorbedRecord.CurrentAmount = unit.ShieldValue.Now;
            flow.Record(absorbedRecord);
        }

        amount -= absorbed;

        // 쉴드 감쇄가 들어가도 피해량 남았으면 피해량 적용
        if (amount > 0)
        {
            Debug.Log("과부하 피해");

            float actualDamage = Mathf.Min(unit.HealthValue.Now + 0.0001f, amount);

            // 쉴드를 제외한 실제 피해량만 기록
            var Record = new ChangeHPResult()
            {
                Target = unit,
                ChangeType = EChangeType.Remove,
                ChangeSource = EChangeSource.Overload,
                Amount = amount,
            };
            unit.HealthValue.ChangeValue(-actualDamage);
            Record.CurrentAmount = unit.HealthValue.Now;
            flow.Record(Record);
        }
    }
}

public class ProvokeStatusEffectStrategy : IStatusEffectStrategy
{
    public void Execute(Flow flow, Unit unit)
    {

    }
}