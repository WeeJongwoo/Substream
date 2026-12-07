using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MonsterGroupUnitTableData
{
    public int ID;
    public List<int> UnitID = new List<int>();
}

[CreateAssetMenu(
    fileName = "MonsterGroupUnitDataBase",
    menuName = "DataBase/MonsterGroupUnitTable"
)]
public class MonsterGroupUnitTableDataBase : DataScriptableObjects
{
    [NonSerialized]
    //key 는 int 형, CardData의 ID
    public Dictionary<int, MonsterGroupUnitTableData> MonsterGroupUnitTable = new Dictionary<int, MonsterGroupUnitTableData>();

    public List<MonsterGroupUnitTableData> MonsterGroupUnitTableList = new List<MonsterGroupUnitTableData>();

    public override bool TranslateListToDic()
    {
        bool result = true;
        foreach (var data in MonsterGroupUnitTableList)
        {
            if (!MonsterGroupUnitTable.TryAdd(data.ID, data))
            {
                result = false;
            }
        }
        return result;
    }

    public override void TranslateDicToListAtSaveDatas()
    {
        foreach (var data in MonsterGroupUnitTableList)
        {
            //딕셔너리 데이터를 리스트로 재저장하여 수정
            //수정할 데이터는 key값이 아닌 모든 값
        }
    }

    public override void ClearContainer()
    {
        MonsterGroupUnitTableList.Clear();
        MonsterGroupUnitTable.Clear();
    }
}
