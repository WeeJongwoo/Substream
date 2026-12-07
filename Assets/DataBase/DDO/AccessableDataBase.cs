using UnityEngine;

public class AccessableDataBase : MonoBehaviour
{
    protected DataBaseManager DataBase;
    protected ResourceManager Resources;
    protected bool ConnectDataBase(DataBaseManager DBM, ResourceManager resourceManager)
    {
        if (DBM == null) return false;
        else DataBase = DBM;
        if (resourceManager == null) return false;
        else Resources = resourceManager;
        return true;
    }
}