using UnityEngine;
using PandaMafia.Data.Weapons;

public class TempCatalogMaker
{
    [UnityEditor.MenuItem("PandaMafia/Temp/Create Weapon Catalog (Manual)")]
    static void Create()
    {
        var asset = ScriptableObject.CreateInstance<WeaponCatalog>();
        UnityEditor.AssetDatabase.CreateAsset(asset, "Assets/Scripts/Data/Weapons/WeaponCatalog.asset");
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("WeaponCatalog.asset created!");
    }
}
