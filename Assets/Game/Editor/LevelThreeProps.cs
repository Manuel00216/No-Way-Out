using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    public static partial class LevelThreeInstaller
    {
        static RaycastHit FindAnchorMount()
        {
            Physics.SyncTransforms();float best=float.PositiveInfinity;RaycastHit selected=default;
            var intended=new Vector3(14.65f,4.95f,20.8f);
            for(float x=13.5f;x<18;x+=.5f)for(float z=18;z<24;z+=.5f)
            {
                if(!NavMesh.SamplePosition(new Vector3(x,3.8f,z),out var stand,.25f,NavMesh.AllAreas)||Mathf.Abs(stand.position.y-3.8f)>.2f)continue;
                if(Physics.CheckCapsule(stand.position+Vector3.up*.3f,stand.position+Vector3.up*1.5f,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                foreach(var dir in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
                {
                    if(!Physics.Raycast(stand.position+Vector3.up*1.15f,dir,out var hit,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    var b=hit.collider.bounds;
                    if(hit.collider.transform.IsChildOf(root)||Mathf.Abs(hit.normal.y)>.1f||b.size.y<1.5f||Mathf.Max(b.size.x,b.size.z)<1.5f)continue;
                    float cost=Vector3.Distance(intended,hit.point);if(cost<best){selected=hit;best=cost;}
                }
            }
            if(!float.IsFinite(best))throw new InvalidOperationException("No reachable existing wall near the third-floor stair anchor.");return selected;
        }
        // Tube surfaces are actual saved 3D meshes, not billboards or reference-sheet textures.
        static GameObject Tube(string name,IReadOnlyList<Vector3> points,float radius,Material material,Transform parent)
        {
            const int sides=8;int count=points.Count;
            var vertices=new Vector3[count*sides];var uv=new Vector2[vertices.Length];var indices=new List<int>();
            for(int i=0;i<count;i++)
            {
                var tangent=(points[Mathf.Min(count-1,i+1)]-points[Mathf.Max(0,i-1)]).normalized;
                var right=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.9f?Vector3.forward:Vector3.up).normalized;
                var up=Vector3.Cross(right,tangent).normalized;
                for(int j=0;j<sides;j++)
                {
                    float angle=j*Mathf.PI*2/sides;
                    vertices[i*sides+j]=points[i]+radius*(Mathf.Cos(angle)*right+Mathf.Sin(angle)*up);
                    uv[i*sides+j]=new Vector2(j/(float)sides,i/(float)(count-1));
                    if(i==count-1)continue;
                    int a=i*sides+j,b=i*sides+(j+1)%sides,c=(i+1)*sides+j,d=(i+1)*sides+(j+1)%sides;
                    indices.AddRange(new[]{a,c,b,b,c,d});
                }
            }
            // Close the two visible ends.
            for(int j=1;j<sides-1;j++){indices.AddRange(new[]{0,j+1,j});int end=(count-1)*sides;indices.AddRange(new[]{end,end+j,end+j+1});}
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
            string assetPath="Assets/Game/Meshes/Level3_"+name.Replace(" ","_")+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if(saved==null){AssetDatabase.CreateAsset(mesh,assetPath);saved=mesh;}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
            var go=Group(name,parent.position,parent);go.AddComponent<MeshFilter>().sharedMesh=saved;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
        }
        static Vector3[] Ring(Vector3 center,float radius,bool upright=false)
        {
            var p=new Vector3[25];for(int i=0;i<p.Length;i++){float a=i*Mathf.PI*2/(p.Length-1);p[i]=center+(upright?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0):new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)))*radius;}return p;
        }
        static void RopePickup(Vector3 p,Transform container)
        {
            var pickup=Pickup("Coiled rope","l3.rope",p,"Rope found. Collect the grappling hook too, then secure both at the second-floor stair anchor.");pickup.transform.SetParent(container,true);
            var rope=Material("Rope",new Color(.48f,.35f,.19f),"Level3");
            var points=new List<Vector3>();for(int i=0;i<=108;i++){float a=i*Mathf.PI*2/36;points.Add(new Vector3(Mathf.Cos(a)*.125f,i/108f*.075f,Mathf.Sin(a)*.125f));}
            Tube("Coiled rope turns",points,.021f,rope,pickup.transform);
            Tube("Rope loose end",new[]{new Vector3(.125f,0,0),new Vector3(.16f,0,.03f),new Vector3(.20f,-.01f,.05f)},.021f,rope,pickup.transform);
        }
        static void HookGeometry(Transform parent,string prefix)
        {
            Cylinder("Hook steel shaft",parent.position+Vector3.up*.075f,.034f,.18f,metal,parent);
            Tube(prefix+" attachment eye",Ring(new Vector3(0,.20f,0),.037f,true),.009f,metal,parent);
            for(int arm=0;arm<4;arm++)
            {
                float angle=arm*Mathf.PI*.5f;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var p=new List<Vector3>();for(int i=0;i<=10;i++){float a=i*Mathf.PI*.75f/10;p.Add(direction*(Mathf.Sin(a)*.12f)+Vector3.up*(.07f-Mathf.Cos(a)*.11f));}
                Tube(prefix+" prong "+arm,p,.014f,metal,parent);
            }
        }
        static void HookPickup(Vector3 p,Transform container)
        {
            var pickup=Pickup("Grappling hook","l3.grappling_hook",p,"Grappling hook found. Bring it and the rope to the marked third-floor stair anchor.");pickup.transform.SetParent(container,true);HookGeometry(pickup.transform,"Pickup hook");
        }
        static GameObject BuildClimbingAnchor(Vector3 p)
        {
            var anchor=Group("Third-floor climbing anchor",p).transform;
            Box("Steel anchor mounting plate",p,new Vector3(.24f,.30f,.035f),metal,anchor,false);
            foreach(float x in new[]{-.085f,.085f})foreach(float y in new[]{-.11f,.11f})Cylinder("Anchor bolt",p+new Vector3(x,y,-.025f),.028f,.015f,brass,anchor,Quaternion.Euler(90,0,0));
            Tube("Anchor steel eye",Ring(new Vector3(0,-.035f,-.06f),.075f,true),.014f,metal,anchor);
            var target=anchor.gameObject.AddComponent<BoxCollider>();target.size=new Vector3(.55f,.65f,.45f);target.isTrigger=true;
            anchor.gameObject.AddComponent<ClimbingAnchorInteractable>();
            Box("Anchor instruction backing",p+new Vector3(0,.32f,-.055f),new Vector3(1.6f,.35f,.025f),dark,anchor,false);
            Label(anchor,"THIRD-FLOOR STAIR ANCHOR\n[E] SECURE ROPE + HOOK",p+new Vector3(0,.32f,-.10f),Quaternion.identity,.55f,1.5f,.3f);
            var installed=Group("Secured rope and hook",p+new Vector3(0,-.18f,-.10f),anchor).transform;
            HookGeometry(installed,"Installed hook");
            var rope=Material("Rope",new Color(.48f,.35f,.19f),"Level3");
            Tube("Installed rope knot",Ring(new Vector3(0,.20f,-.015f),.04f),.018f,rope,installed);
            Tube("Installed rope tail",new[]{new Vector3(.04f,.20f,-.015f),new Vector3(.11f,.12f,-.04f),new Vector3(.10f,-.10f,-.04f),new Vector3(.08f,-.45f,-.03f),new Vector3(.06f,-.77f,-.01f)},.018f,rope,installed);
            installed.gameObject.SetActive(false);return installed.gameObject;
        }
    }
}
