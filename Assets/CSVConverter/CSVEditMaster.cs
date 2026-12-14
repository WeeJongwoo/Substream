using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CSVEditMaster : MonoBehaviour
{
    [SerializeField]
    DataTableLoadManager DontDestroyOnLoadManager;

    void Start()
    {
        DontDestroyOnLoadManager.Initialize();
#if UNITY_EDITOR
        EditorUtility.SetDirty(DontDestroyOnLoadManager.CardTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.SkillTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.UnitTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.UseCardDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.MonsterGroupTableData);
        AssetDatabase.SaveAssets();
#endif
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
