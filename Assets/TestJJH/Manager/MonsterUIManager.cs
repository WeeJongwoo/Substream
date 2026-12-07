using System.Collections;
using UnityEngine;

public class MonsterUIManager : UnitUIManager<MonsterManager>
{
    protected override void ConfigureUnitSlot(Unit unit, UnitSlot slot)
    {
        slot.UnitSpine.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
    }
}