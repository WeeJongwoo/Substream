using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using UnityEngine.UI;
using System.Text;


public class ResourceManager : MonoBehaviour
{
    [SerializeField]
    private ResourceDataBase ResourceDataBase;

    StringBuilder m_keyBuilder = new StringBuilder();

    private Dictionary<string, Sprite> Battle_BGI_Dic = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> Card_Cost_Dic = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> Card_Image_Dic = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> Card_Frame_Dic = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> Unit_Portrait_Dic = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> Status_Effect_Image_Dic = new Dictionary<string, Sprite>();

    public Sprite Battle_BGI(int id)
    {
        return Battle_BGI_Dic[KeyConvert(id)];
    }
    public Sprite Card_Cost(int id)
    {
        return Card_Cost_Dic[KeyConvert(id)];
    }
    public Sprite Card_Image(int id)
    {
        return Card_Image_Dic[KeyConvert(id)];
    }
    public Sprite Card_Frame(int id)
    {
        return Card_Frame_Dic[KeyConvert(id)];
    }
    public Sprite Unit_Portrait(int id)
    {
        return Unit_Portrait_Dic[KeyConvert(id)];
    }
    public Sprite Status_Effect_Image(int id)
    {
        return Status_Effect_Image_Dic[KeyConvert(id)];
    }

    public void Initialize()
    {
        foreach (var bgi in ResourceDataBase.Battle_BGI)
        {
            Battle_BGI_Dic.Add(GetLastEightCharacters(bgi.name), bgi);
        }
        foreach (var cost in ResourceDataBase.Card_Cost)
        {
            Card_Cost_Dic.Add(GetLastEightCharacters(cost.name), cost);
        }
        foreach (var cardbgi in ResourceDataBase.Card_Image)
        {
            Card_Image_Dic.Add(GetLastEightCharacters(cardbgi.name), cardbgi);
        }
        foreach (var cardframe in ResourceDataBase.Card_Frame)
        {
            Card_Frame_Dic.Add(GetLastEightCharacters(cardframe.name), cardframe);
        }
        foreach (var portrait in ResourceDataBase.Unit_Portrait)
        {
            Unit_Portrait_Dic.Add(GetLastEightCharacters(portrait.name), portrait);
        }
        foreach (var statuseffect in ResourceDataBase.Status_Effect_Image)
        {
            Status_Effect_Image_Dic.Add(GetLastEightCharacters(statuseffect.name), statuseffect);
        }
    }


    private object GetFieldByString(string fieldName)
    {
        // Reflection을 사용하여 필드에 접근
        FieldInfo field = GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        if (field != null)
        {
            return field.GetValue(this); // 필드의 값을 반환
        }
        else
        {
            Console.WriteLine($"{fieldName} not found.");
#if UNITY_EDITOR
            Debug.Log($"{fieldName} not found.");
            return null;
#endif
        }
    }

    public string KeyConvert(int id)
    {
        m_keyBuilder.Clear();
        for (int k = 7; k > -1; k--)
        {
            int cost = id;
            int p = (int)Math.Pow(10, k);
            int c = cost / p;
            if (c == 0) m_keyBuilder.Append(c);
            else
            {
                m_keyBuilder.Append(id);
                break;
            }
        }
        return m_keyBuilder.ToString();
    }

    public string GetLastEightCharacters(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < 8)
            return "ERROR";

        string result = value.Substring(value.Length - 8);

        if (result.Contains("_"))
            return "ERROR";

        return result;
    }
}
