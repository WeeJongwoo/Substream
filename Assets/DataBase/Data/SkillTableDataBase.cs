using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.VisualScripting;
using UnityEngine;

[System.Serializable]
public class SkillTableData
{
    public int ID;
    public ESkillType SkillType;
    public EPresentationType PresentationType;
    public EPresentationGroupType PresentationGroupType;

    public EValueSource TriggerConditionSource;
    public ETargetType TriggerTargetType;
    public ETriggerCompareType TriggerCompareType;
    public int TriggerConditionValue;

    public ETargetType SkillSourceTargetType;
    public EStatSource SkillSource;
    public float EffectValue;
    public float UpgradeValue;
    public bool IsFixed;
    public int HitCount;

    public ETargetType ScaleTargetType;
    public EScaleApplyType ScaleApplyType;
    public EValueSource ScaleType;
    public float ScaleFactor;
    public int ScaleLimit;

    public EStatusEffectType StatusType;
    public int StatusCount;
    public int RoundDuration;
    public int TurnDuration;

    public EAnchorResolveType AnchorResolveType;
    public bool ConditionIsHighest;
    public EStatSource ConditionStat;
    public bool ConditionTargetIsAlies;
    public bool SaveAnchor;

    public ETargetResolveMode TargetResolveMode;
    public ETargetRuleSource TargetRuleSource;
    public bool TargetTeamScope;
    public ETargetRuleOperation TargetRuleOperation;

    public int TargetRange;
    public int TargetCount;
    public bool SaveTarget;

    public EStatSource TargetStatSource;

    public SkillTableData Clone()
    {
        return (SkillTableData)MemberwiseClone();
    }
}

[CreateAssetMenu(
    fileName = "SkillTableDataBase",
    menuName = "DataBase/SkillTable"
)]
public class SkillTableDataBase : DataScriptableObjects
{
    [NonSerialized]
    //key 는 int 형, CardData의 ID
    public Dictionary<int, SkillTableData> SkillTable = new Dictionary<int, SkillTableData>();

    public List<SkillTableData> SkillTableList = new List<SkillTableData>();
    public override bool TranslateListToDic()
    {
        bool result = true;
        foreach (var data in SkillTableList)
        {
            if (!SkillTable.TryAdd(data.ID, data))
            {
                result = false;
            }
        }
        return result;
    }

    public override void TranslateDicToListAtSaveDatas()
    {
        foreach (var data in SkillTableList)
        {
            //딕셔너리 데이터를 리스트로 재저장하여 수정
            //수정할 데이터는 key값이 아닌 모든 값
        }
    }

    public override void ClearContainer()
    {
        SkillTable.Clear();
        SkillTableList.Clear();
    }
}