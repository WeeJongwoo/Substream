using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

[System.Serializable]
public class DataTableLoadManager : MonoBehaviour
{
    private DataTableLoadManager instance;

    [SerializeField]
    private CSVManager m_CSVManager;

    private Dictionary<string, DataScriptableObjects> m_dataTables;

    [SerializeField]
    private CardTableDataBase m_cardTable;
    [SerializeField]
    private SkillTableDataBase m_skillTable;
    [SerializeField]
    private UseCardTableDataBase m_useCardTable;
    [SerializeField]
    private UnitTableDataBase m_unitTable;


    public CardTableDataBase CardTableDataBase { get => m_cardTable; }
    public UnitTableDataBase UnitTableDataBase { get => m_unitTable; }
    public SkillTableDataBase SkillTableDataBase { get => m_skillTable; }
    public UseCardTableDataBase UseCardDataBase { get => m_useCardTable; }

    public void Initialize()
    { 
        m_dataTables = new Dictionary<string, DataScriptableObjects>();

        m_dataTables.Add("CardTable", m_cardTable);
        m_dataTables.Add("SkillTable", m_skillTable);
        m_dataTables.Add("UnitTable", m_unitTable);
        m_dataTables.Add("UseCardTable", m_useCardTable);

        foreach (var DB in m_dataTables)
        {
            DB.Value.ClearContainer();
        }

        m_CSVManager.Initialize(m_dataTables);

        foreach (var DB in m_dataTables)
        {
            //DB.Value.TranslateListToDic();
        }
    }
}
