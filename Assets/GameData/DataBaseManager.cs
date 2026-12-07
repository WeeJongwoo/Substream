using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "DataBaseManager",
    menuName = "GameData/DataBaseManager")]
public class DataBaseManager : ScriptableObject
{
    [SerializeField]
    private CardTableDataBase m_cardTable;

    [SerializeField]
    private SkillTableDataBase m_skillTable;

    [SerializeField]
    private UnitTableDataBase m_unitTable;

    [SerializeField]
    private UseCardTableDataBase m_useCardTable;

    [SerializeField]
    private MonsterGroupUnitTableDataBase m_monsterGroupUnitTable;

    public CardTableDataBase CardTableDataBase { get => m_cardTable; }
    public SkillTableDataBase SkillTableDataBase { get => m_skillTable; }
    public UnitTableDataBase UnitTableDataBase { get => m_unitTable; }
    public UseCardTableDataBase UseCardDataBase { get => m_useCardTable; }
    public MonsterGroupUnitTableDataBase MonsterGroupUnitTableDataBase { get => m_monsterGroupUnitTable; }

    public CardTableData CardTable(int ID)
    {
        return m_cardTable.CardTable[ID];
    }

    public SkillTableData SkillTable(int ID)
    {
        return m_skillTable.SkillTable[ID];
    }

    public UnitTableData UnitTable(int ID)
    {
        return m_unitTable.UnitTable[ID];
    }

    public UseCardTableData UseCard(int PrototypeUnitID, int CardID)
    {
        return m_useCardTable.UseCardTable[(PrototypeUnitID, CardID)];
    }

    public MonsterGroupUnitTableData MonsterGroupUnitTable(int ID)
    {
        return m_monsterGroupUnitTable.MonsterGroupUnitTable[ID];
    }

    public void Initialize()
    {
        m_cardTable.TranslateListToDic();
        m_skillTable.TranslateListToDic();
        m_unitTable.TranslateListToDic();
        m_useCardTable.TranslateListToDic();
        m_monsterGroupUnitTable.TranslateListToDic();
    }
}
