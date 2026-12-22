using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Northlight.Fitting
{
    // Dimensions in metres for the 1.80 m display mannequin.
    public static class Atelier
    {
#if UNITY_ANDROID
        // Clothing details have no physics. Reference the meshes directly so
        // stripped player builds don't depend on BoxCollider or SphereCollider.
        static Mesh cubeMesh, sphereMesh;
        public static void SetDetailMeshes(Mesh cube, Mesh sphere)
        {
            if (!cube || !sphere) throw new System.InvalidOperationException("Missing clothing detail meshes");
            cubeMesh = cube;
            sphereMesh = sphere;
        }
#endif
        static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        public static Material Paint(string hex, bool flat = false)
        {
            string key = hex + flat;
            if (palette.TryGetValue(key, out var mat) && mat) return mat;
            mat = new Material(Shader.Find(flat ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            mat.SetColor("_BaseColor", color);
            if (!flat) mat.SetFloat("_Smoothness", .24f);
            mat.SetFloat("_Cull", 0);
            mat.name = hex;
            palette[key] = mat;
            return mat;
        }

        public static Transform Node(Transform parent, string name, Vector3 pos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static Transform Shape(Transform parent, string name, string color, Vector3 pos, Vector3 size,
            PrimitiveType type = PrimitiveType.Cube, bool flat = false)
        {
#if UNITY_ANDROID
            var detail = type == PrimitiveType.Cube ? cubeMesh : sphereMesh;
            if (!detail) throw new System.InvalidOperationException("Detail meshes not initialized");
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.GetComponent<MeshFilter>().sharedMesh = detail;
#else
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            if (obj.TryGetComponent<Collider>(out var collider)) collider.enabled = false;
#endif
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = Paint(color, flat);
            return obj.transform;
        }

        // Each ring defines height, half-width, depth and forward offset.
        static void Profile(Transform parent, string color, params Vector4[] rings)
        {
            const int n = 48;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int j = 0; j < rings.Length; j++)
            {
                var r = rings[j];
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2 * Mathf.PI / n;
                    points.Add(new Vector3(r.y * Mathf.Sin(a), r.x, r.w + r.z * Mathf.Cos(a)));
                    if (j == 0) continue;
                    int u = (j - 1) * n + i, v = (j - 1) * n + (i + 1) % n;
                    faces.AddRange(new[] {u,v,u+n, v,v+n,u+n});
                }
            }
            var mesh = new Mesh { name = "Tailored profile" };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            var node = Node(parent, "Panel", Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
        }
        static Vector4 R(float y, float x, float z, float shift = 0) => new Vector4(y,x,z,shift);
        static void Band(Transform t, string hex, float y, float h, float x, float z)
        {
            Profile(t,hex,R(y,0,0),R(y,x,z),R(y+h,x,z),R(y+h,0,0));
        }

        public static Transform Make(Transform parent, Garment item)
        {
            var t = Node(parent, item.ToString(), Vector3.zero);
            const string ink = "202839", gold = "E9BA72", wine = "AC3746", teal = "176C69";
            switch (item)
            {
                case Garment.Fedora:
                    Band(t,"B97443",0,.012f,.177f,.19f);
                    Profile(t,"C58B58",R(.01f,.109f,.122f),R(.113f,.095f,.105f),R(.125f,.068f,.088f),R(.11f,0,0));
                    Band(t,ink,.014f,.028f,.111f,.123f);
                    Shape(t,"Pin",gold,new Vector3(.052f,.028f,.111f),new Vector3(.024f,.014f,.01f));
                    break;
                case Garment.Cap:
                    Profile(t,teal,R(0,.108f,.123f),R(.047f,.105f,.12f),R(.089f,.083f,.092f),R(.113f,.047f,.054f),R(.121f,0,0));
                    Shape(t,"Visor",teal,new Vector3(0,0,.117f),new Vector3(.21f,.018f,.161f),PrimitiveType.Sphere);
                    Shape(t,"Crest",gold,new Vector3(0,.053f,.118f),new Vector3(.035f,.035f,.008f)).localRotation=Quaternion.Euler(0,0,45);
                    Shape(t,"Button",gold,new Vector3(0,.121f,0),Vector3.one*.015f,PrimitiveType.Sphere);
                    break;
                case Garment.TopHat:
                    Band(t,ink,0,.015f,.156f,.172f);
                    Profile(t,ink,R(.012f,.111f,.124f),R(.095f,.105f,.119f),R(.193f,.121f,.134f),R(.195f,0,0));
                    Band(t,wine,.017f,.041f,.112f,.126f);
                    Band(t,gold,.058f,.005f,.111f,.124f);
                    break;
                case Garment.Bucket:
                    Profile(t,"DB9B32",R(-.024f,.16f,.177f),R(.021f,.112f,.125f),R(.105f,.095f,.111f),R(.11f,0,0));
                    Band(t,"FFF0CE",.023f,.019f,.114f,.127f);
                    Band(t,ink,.04f,.005f,.113f,.126f);
                    break;
                case Garment.Scarf:
                    Profile(t,wine,R(-.071f,.086f,.095f),R(-.05f,.126f,.166f),R(-.021f,.124f,.168f),R(.004f,.108f,.136f),R(.033f,.108f,.114f),R(.042f,.067f,.07f));
                    Band(t,"76243B",-.008f,.009f,.119f,.155f);
                    for (int i=0;i<2;i++)
                    {
                        float len=i==0?.34f:.245f;
                        var tail=Node(t,"Woven end",new Vector3(i==0?-.043f:.045f,-.027f,.163f));
                        tail.localRotation=Quaternion.Euler(-9,0,i==0?-6:9);
                        Shape(tail,"Wool",wine,new Vector3(0,-len/2,0),new Vector3(.078f,len,.024f));
                        foreach(float d in new[]{.024f,.04f})
                            Shape(tail,"Stripe",gold,new Vector3(0,d-len,.013f),new Vector3(.079f,.007f,.003f));
                    }
                    break;
                case Garment.Vest:
                    Profile(t,teal,R(-.32f,.174f,.161f),R(-.23f,.152f,.149f),R(-.093f,.179f,.154f,.017f),
                        R(.014f,.196f,.159f,.015f),R(.094f,.202f,.15f),R(.156f,.207f,.138f),R(.18f,.191f,.121f),R(.187f,.076f,.078f));
                    Band(t,ink,-.325f,.024f,.177f,.164f);
                    for(int i=0;i<4;i++)
                        Shape(t,"Brass",gold,new Vector3(0,-.268f+i*.079f,i<2?.155f:.17f),Vector3.one*.018f,PrimitiveType.Sphere);
                    break;
            }
            return t;
        }

        public static GameObject[] Dress(Transform body)
        {
            var rig=body.GetComponentsInChildren<Transform>();
            Transform Bone(string suffix) => rig.First(x=>x.name.EndsWith(suffix));
            var head=Bone("Head");
            foreach(string side in new[]{"Left","Right"})
            {
                var arm=Bone(side+"Arm");
                var axis=Vector3.Cross(Bone(side+"ForeArm").position-arm.position,-body.up);
                arm.rotation=Quaternion.AngleAxis(47,axis)*arm.rotation;
            }
            var neck=Bone("Neck");
            float scale=body.lossyScale.x/7.5f;
            var result=new GameObject[6];
            for(int i=0;i<6;i++)
            {
                var piece=Make(body,(Garment)i);
                piece.gameObject.SetActive(false);
                piece.localScale=Vector3.one/7.5f;
                piece.position=neck.position + (body.up*(i==5?-.167f:.019f) + body.forward*(i==5?.035f:.032f))*scale;
                if(i<4)
                {
                    piece.position=body.TransformPoint(new Vector3(0,1.725f,-.002f)/7.5f);
                    piece.SetParent(head,true);
                }
                result[i]=piece.gameObject;
            }
            return result;
        }
    }
}



