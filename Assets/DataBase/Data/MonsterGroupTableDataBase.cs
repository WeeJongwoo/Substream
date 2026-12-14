using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MonsterGroupTableData
{
    public int GroupID;
    public List<int> MonsterID = new List<int>();
    public float Scale;
}

[CreateAssetMenu(
    fileName = "MonsterGroupUnitDataBase",
    menuName = "DataBase/MonsterGroupUnitTable"
)]
public class MonsterGroupTableDataBase : DataScriptableObjects
{
    [NonSerialized]
    //key 는 int 형, CardData의 ID
    public Dictionary<int, MonsterGroupTableData> MonsterGroupTable = new Dictionary<int, MonsterGroupTableData>();

    public List<MonsterGroupTableData> MonsterGroupTableList = new List<MonsterGroupTableData>();

    public override bool TranslateListToDic()
    {
        bool result = true;
        foreach (var data in MonsterGroupTableList)
        {
            if (!MonsterGroupTable.TryAdd(data.GroupID, data))
            {
                result = false;
            }
        }
        return result;
    }

    public override void TranslateDicToListAtSaveDatas()
    {
        foreach (var data in MonsterGroupTableList)
        {
            //딕셔너리 데이터를 리스트로 재저장하여 수정
            //수정할 데이터는 key값이 아닌 모든 값
        }
    }

    public override void ClearContainer()
    {
        MonsterGroupTableList.Clear();
        MonsterGroupTable.Clear();
    }
}
