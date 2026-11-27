using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;

public class MonsterManager : UnitManagingSystem
{
    public override void Initialize()
    {
        m_isSystemAboutCharacter = false;
        m_units = new Dictionary<int, Unit>();
        m_deadUnits = new LinkedList<Unit>();
    }

    public override void InitializeReference(MasterManager masterManager)
    {
        m_masterManager = masterManager;
        m_turnManager = masterManager.TurnManager;
        m_cardManager = masterManager.CardManager;
    }

    public override void DataInitialize()
    {
        // 파티 정보
        int[] monsterID = { 1001 };
        int num = 1;
        foreach (var a in monsterID)
        {
            UnitTableData MU = DataBase.UnitTable(a);
            UnitTableData newUnit = new UnitTableData(MU);
            CardTableData UnitUltimateCard = DataBase.CardTable(a);

            newUnit.Init(this,
                false, num, a,
                MU.HP, MU.ATK, MU.DEF, MU.Speed,
                MU.CriticalRate, MU.CriticalDamage,
                MU.Penetration, MU.AetherRecoverPoint,
                MU.AggroRate, UnitUltimateCard.Cost,
                MU.Anim1Type, MU.Anim2Type
                );

            m_units.Add(newUnit.IdentitierKey, newUnit);
            num++;
        }
        m_partyCount = monsterID.Length;
    }

    public override void UnitDying(Flow flow)
    {
        UnitDyingFlowInput input = (UnitDyingFlowInput)flow.Input;

        if (!input.Victim.IsCharacter)
        {
            var deadKeys = m_units
                .Where(pair => pair.Value.IsDead)
                .Select(pair => pair.Key)
                .ToList();

            foreach (var key in deadKeys)
            {
                Unit deadUnit = m_units[key];

                if (!m_deadUnits.Contains(deadUnit))
                {
                    m_deadUnits.AddLast(deadUnit);
                }
            }
        }
    }
}
