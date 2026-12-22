using UnityEngine;
using UnityEditor;
using System.Linq;
public static class MeasureRig {
 public static void Run(){
 var rig=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab2/Prefabs/Mannequin.prefab"));
 rig.transform.localScale=Vector3.one*7.5f;
 foreach(var t in rig.GetComponentsInChildren<Transform>())
 if(!t.name.Contains("Hand")) Debug.Log("BONE "+t.name+" "+t.position.ToString("F4"));
 var vs=rig.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r=>{var m=new Mesh();r.BakeMesh(m);return m.vertices.Select(v=>r.transform.TransformPoint(v));}).ToArray();
 for(float y=.85f;y<1.95f;y+=.025f){
 var a=vs.Where(v=>Mathf.Abs(v.y-y)<.014f && Mathf.Abs(v.x)<.26f).ToArray();
 if(a.Length>0)Debug.Log($"BODY {y:F3} x={a.Max(v=>v.x):F3} z={a.Min(v=>v.z):F3}..{a.Max(v=>v.z):F3}");
 }
 }
}
