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
    private MonsterGroupTableDataBase m_monsterGroupUnitTable;

    public CardTableDataBase CardTableDataBase { get => m_cardTable; }
    public SkillTableDataBase SkillTableDataBase { get => m_skillTable; }
    public UnitTableDataBase UnitTableDataBase { get => m_unitTable; }
    public UseCardTableDataBase UseCardDataBase { get => m_useCardTable; }
    public MonsterGroupTableDataBase MonsterGroupUnitTableDataBase { get => m_monsterGroupUnitTable; }

    public CardTableData CardTable(int ID)
    {
        if (m_cardTable.CardTable.ContainsKey(ID)) return m_cardTable.CardTable[ID];
        return null;
    }

    public SkillTableData SkillTable(int ID)
    {
        if (m_skillTable.SkillTable.ContainsKey(ID)) return m_skillTable.SkillTable[ID];
        return null;
    }

    public UnitTableData UnitTable(int ID)
    {
        if (m_unitTable.UnitTable.ContainsKey(ID)) return m_unitTable.UnitTable[ID];
        return null;
    }

    public UseCardTableData UseCard(int PrototypeUnitID, int CardID)
    {
        if (m_useCardTable.UseCardTable.ContainsKey((PrototypeUnitID,CardID))) return m_useCardTable.UseCardTable[(PrototypeUnitID, CardID)];
        return null;
    }

    public MonsterGroupTableData MonsterGroupUnitTable(int ID)
    {
        if (m_monsterGroupUnitTable.MonsterGroupTable.ContainsKey(ID)) return m_monsterGroupUnitTable.MonsterGroupTable[ID];
        return null;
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
