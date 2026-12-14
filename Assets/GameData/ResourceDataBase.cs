using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(
    fileName = "ResourceDataBase",
    menuName = "GameData/ResourceDataBase")]
public class ResourceDataBase : ScriptableObject
{
    [SerializeField]
    private List<Sprite> Battle_BGI_List = new List<Sprite>();
    [SerializeField]
    private List<Sprite> Card_Cost_List = new List<Sprite>();
    [SerializeField]
    private List<Sprite> Card_Image_List = new List<Sprite>();
    [SerializeField]
    private List<Sprite> Card_Frame_List = new List<Sprite>();
    [SerializeField]
    private List<Sprite> Unit_Portrait_List = new List<Sprite>();
    [SerializeField]
    private List<Sprite> Status_Effect_Image_List = new List<Sprite>();
    [SerializeField]
    private List<GameObject> Unit_Spine_List = new List<GameObject>();
    [SerializeField]
    private List<Sprite> Unit_ART_List = new List<Sprite>();

    public List<Sprite> Battle_BGI => Battle_BGI_List;
    public List<Sprite> Card_Cost => Card_Cost_List;
    public List<Sprite> Card_Image => Card_Image_List;
    public List<Sprite> Card_Frame => Card_Frame_List;
    public List<Sprite> Unit_Portrait => Unit_Portrait_List;
    public List<Sprite> Status_Effect_Image => Status_Effect_Image_List;
    public List<GameObject> Unit_Spine => Unit_Spine_List;
    public List<Sprite> Unit_ART => Unit_ART_List;
}
