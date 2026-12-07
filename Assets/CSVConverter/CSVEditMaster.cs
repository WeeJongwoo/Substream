using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CSVEditMaster : MonoBehaviour
{
    [SerializeField]
    DataTableLoadManager DontDestroyOnLoadManager;
    [SerializeField]
    ResourceManager ResourceManager;

    void Start()
    {
        DontDestroyOnLoadManager.Initialize();
        ResourceManager.Initialize();

#if UNITY_EDITOR
        EditorUtility.SetDirty(DontDestroyOnLoadManager.CardTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.SkillTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.UnitTableDataBase);
        EditorUtility.SetDirty(DontDestroyOnLoadManager.UseCardDataBase);
        AssetDatabase.SaveAssets();
#endif
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
