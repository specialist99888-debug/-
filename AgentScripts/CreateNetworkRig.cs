using UnityEngine;
using UnityEditor;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Transporting.Tugboat;
public static class CreateNetworkRig {
    public static string Run(){
        if(!Application.isBatchMode||Application.isPlaying)throw new System.Exception("Batch Edit Mode only");
        var root=new GameObject("Участок 17     FishNet");
        try{
            root.SetActive(false);
            root.AddComponent<FishGate>();
            root.AddComponent<Tugboat>();
            var manager=root.AddComponent<NetworkManager>();
            manager.SpawnablePrefabs=AssetDatabase.LoadAssetAtPath<DefaultPrefabObjects>("Assets/DefaultPrefabObjects.asset");
            if(!manager.SpawnablePrefabs)throw new System.Exception("Default prefab registry missing");
            var asset=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Brigade.prefab");
            if(!asset||asset.activeSelf||!asset.GetComponent<NetworkManager>().SpawnablePrefabs)throw new System.Exception("Bad network rig");
            return "PASS FishNet inactive rig with explicit prefab registry";
        }finally{Object.DestroyImmediate(root);}
    }
}
