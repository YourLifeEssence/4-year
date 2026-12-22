#if UNITY_ANDROID
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Northlight.Fitting;

public static class VerifyFitting
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new System.InvalidOperationException(message);
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Northlight.unity");
        var ui=Object.FindFirstObjectByType<FittingAR>();
        Atelier.SetDetailMeshes(ui.cubeMesh,ui.sphereMesh);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab3/Prefabs/InteractiveMannequin.prefab");
        var root=new GameObject("Test marker");
        var camera=new GameObject("Observer");
        try
        {
            var control=root.AddComponent<Wardrobe>();
            for(int pass=0;pass<2;pass++)
            {
                root.transform.rotation=Quaternion.Euler(pass==0?0:-90,0,0);
                camera.transform.position=new Vector3(0,.15f,-.5f);
                var body=Object.Instantiate(source,root.transform,false).transform;
                FittingAR.Align(body,camera.transform);
                Check(Vector3.Dot(body.up,Vector3.up)>.99f && body.forward.z<-.99f,"Pose");
                control.Attach(body);
                Transform Find(Garment g)=>body.GetComponentsInChildren<Transform>(true).Single(t=>t.name==g.ToString());
                void Verify()
                {
                    for(int i=0;i<6;i++)
                    {
                        var g=(Garment)i;
                        var piece=Find(g);
                        Check(piece.gameObject.activeInHierarchy==control.Current.IsWorn(g),"Visibility "+g);
                        Check(piece.GetComponentsInChildren<MeshFilter>(true).All(m=>m.sharedMesh!=null),"Mesh "+g);
                        Check(piece.GetComponentsInChildren<Collider>(true).Length==0,"Collider "+g);
                        float h=body.InverseTransformPoint(piece.position).y;
                        if(i<4) Check(piece.parent.name.EndsWith("Head") && Mathf.Abs(h-.23f)<.002f,"Hat height "+h);
                        Check(Mathf.Abs(piece.lossyScale.x/body.lossyScale.x-1/7.5f)<.001f,"Scale "+g);
                    }
                }
                Verify();
                control.Select(Garment.Scarf); control.Select(Garment.Vest);
                for(int i=0;i<4;i++){control.Select((Garment)i); Verify();}
                body.Rotate(0,79,0);body.localScale*=1.8f;Verify();
                control.Select(Garment.Bucket);Verify();
                control.Clear();Verify();
                control.Select(Garment.Cap);control.Select(Garment.Scarf);Verify();
                Check(Find(Garment.Cap).gameObject.activeSelf && !Find(Garment.Fedora).gameObject.activeSelf,"Wrong hat");
                Object.DestroyImmediate(body.gameObject);
            }
            Debug.Log("PASS AR: saved meshes, 6 garments, monitor, table, scale, swap, remove, reset, retrack");
        }
        finally { Object.DestroyImmediate(root); Object.DestroyImmediate(camera); }
    }
}
#endif
