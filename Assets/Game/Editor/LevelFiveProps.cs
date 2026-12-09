using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    public static partial class LevelFiveInstaller
    {
        static Mesh SaveMesh(string name, Vector3[] vertices, int[] triangles)
        {
            var mesh=new Mesh {name=name,vertices=vertices,triangles=triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path="Assets/Game/Meshes/Level5_"+name.Replace(" ","_")+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;
        }
        static GameObject MeshPart(string name, Mesh mesh, Vector3 position, Material material, Transform parent)
        {
            var go=Group(name,position,parent);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
        }
        static Mesh CutterJaw(bool right)
        {
            var polygon=new[]{new Vector2(-.18f,.018f),new Vector2(.025f,.018f),new Vector2(.025f,.065f),new Vector2(-.08f,.095f),new Vector2(-.17f,.060f)};
            var vertices=new Vector3[polygon.Length*2];var triangles=new List<int>();int n=polygon.Length;
            for(int layer=0;layer<2;layer++)for(int i=0;i<n;i++)vertices[layer*n+i]=new Vector3(polygon[i].x,(layer==0?-.018f:.018f),polygon[i].y*(right?-1:1));
            for(int i=1;i<n-1;i++){triangles.AddRange(new[]{0,i+1,i,n,n+i,n+i+1});}
            for(int i=0;i<n;i++){int j=(i+1)%n;triangles.AddRange(new[]{i,j,n+i,j,n+j,n+i});}
            if(!right)for(int i=0;i<triangles.Count;i+=3){int swap=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=swap;}
            return SaveMesh("Cutter jaw "+(right?"right":"left"),vertices,triangles.ToArray());
        }
        static PickupInteractable BuildCutters(Vector3 position, Transform parent)
        {
            var pickup=Pickup("Reusable bolt cutters","l5.bolt_cutters",position,"Bolt cutters found. Use them on gym chains; the tool remains reusable.");pickup.transform.SetParent(parent,true);
            foreach(int side in new[]{-1,1})
            {
                var arm=Group("Bolt cutter "+(side<0?"left":"right")+" arm",position+new Vector3(.015f,0,side*.045f),pickup.transform).transform;
                MeshPart("Opposed cutting jaw",CutterJaw(side<0),position,metal,arm);
                var handle=Box("Steel cutter handle",position+new Vector3(.235f,0,side*.075f),new Vector3(.43f,.033f,.025f),metal,arm,false);handle.transform.rotation=Quaternion.Euler(0,side*-4,0);
                var grip=Box("Red insulated cutter grip",position+new Vector3(.405f,0,side*.088f),new Vector3(.16f,.055f,.052f),red,arm,false);grip.transform.rotation=handle.transform.rotation;
                Box("Painted compound-action link",position+new Vector3(.035f,.025f,side*.045f),new Vector3(.115f,.018f,.034f),red,arm,false);
                foreach(float x in new[]{-.015f,.075f})Cylinder("Compound pivot bolt",position+new Vector3(x,.043f,side*.045f),.03f,.018f,metal,arm);
            }
            Box("Cutter linkage bridge",position+new Vector3(.075f,0,0),new Vector3(.025f,.035f,.115f),dark,pickup.transform,false);
            pickup.GetComponent<SphereCollider>().radius=.31f;return pickup;
        }
        static Mesh ChainLink(bool broken=false)
        {
            const int segments=28,sides=8;var vertices=new Vector3[(segments+1)*sides];var triangles=new List<int>();
            for(int i=0;i<=segments;i++)
            {
                float a=(broken?.35f:0)+i/(float)segments*(broken?Mathf.PI*1.55f:Mathf.PI*2);
                var center=new Vector3(Mathf.Cos(a)*.075f,Mathf.Sin(a)*.038f,0);
                var normal=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0).normalized;
                for(int j=0;j<sides;j++)
                {
                    float b=j*Mathf.PI*2/sides;vertices[i*sides+j]=center+.012f*(normal*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b));
                    if(i==segments)continue;int k=i*sides+j,l=i*sides+(j+1)%sides;triangles.AddRange(new[]{k,k+sides,l,l,k+sides,l+sides});
                }
            }
            if(broken)for(int j=1;j<sides-1;j++){triangles.AddRange(new[]{0,j+1,j});int end=segments*sides;triangles.AddRange(new[]{end,end+j,end+j+1});}
            return SaveMesh(broken?"Chain severed link":"Chain oval link",vertices,triangles.ToArray());
        }
        static void BuildBoardsAndChains(Vector3 position,float width,string name)
        {
            var original=LevelFourInstaller.BuildBoards(name+" removable boards",position,Quaternion.identity,width,"l5.gym_boards_removed");
            var boardObject=original.gameObject;UnityEngine.Object.DestroyImmediate(original);boardObject.AddComponent<NightmareObstruction>().Configure("l5.gym_boards_removed");
            var chain=Group(name+" cuttable chain",position+Vector3.back*.18f).transform;
            var link=ChainLink();
            for(int i=0;i<9;i++)
            {
                var part=MeshPart("Chain link "+i,link,chain.position+new Vector3((i-4)*.11f,1.18f,0),metal,chain);
                part.transform.rotation=Quaternion.Euler(i%2==0?0:90,0,0);
            }
            foreach(float side in new[]{-1f,1f})
            {
                Box("Chain attachment plate",chain.position+new Vector3(side*.52f,1.18f,.035f),new Vector3(.12f,.18f,.025f),metal,chain,false);
                Cylinder("Chain anchor bolt",chain.position+new Vector3(side*.52f,1.24f,.01f),.032f,.03f,brass,chain,Quaternion.Euler(90,0,0));
            }
            var ends=Group("Cut chain loose ends",chain.position,chain).transform;
            foreach(float side in new[]{-1f,1f})
            {
                for(int i=0;i<3;i++)
                {
                    var part=MeshPart("Loose chain link",i==2?ChainLink(true):link,chain.position+new Vector3(side*(.48f-i*.075f),1.18f-i*.065f,0),metal,ends);
                    part.transform.rotation=Quaternion.Euler(i%2==0?0:90,0,side*-30);
                }
            }
            ends.gameObject.SetActive(false);
            var collider=chain.gameObject.AddComponent<BoxCollider>();collider.center=Vector3.up*1.1f;collider.size=new Vector3(width,2.22f,.19f);
            chain.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var obstacle=chain.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;
            chain.gameObject.AddComponent<NightmareObstruction>().Configure("l5.gym_chains_cut",true,ends.gameObject);
        }
        static SwingDoorInteractable[] ConfigureGymDoors()
        {
            var result=new List<SwingDoorInteractable>();
            foreach(float x in new[]{23.99f,26.90f})
            {
                var parts=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>(r.name=="Open gym gate leaf"||r.name.StartsWith("Gym gate horizontal")||r.name.StartsWith("Gym gate diagonal"))&&Mathf.Abs(r.bounds.center.x-x)<.06f).ToArray();
                if(parts.Length==0)throw new InvalidOperationException("Existing gym gate leaf assembly missing.");
                var pivot=Group("Nightmare gym "+(x<25?"left":"right")+" hinge",new Vector3(x,Third,28.35f)).transform;
                foreach(var part in parts)part.transform.SetParent(pivot,true);
                float close=x<25?90:-90;pivot.rotation=Quaternion.Euler(0,close,0);
                var door=pivot.gameObject.AddComponent<SwingDoorInteractable>();door.Configure(pivot,-close,false,null,true);
                pivot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
                foreach(var leaf in parts.Where(r=>r.name=="Open gym gate leaf"))
                {var obstacle=leaf.gameObject.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=Vector3.one;obstacle.carving=true;obstacle.carveOnlyStationary=false;}
                result.Add(door);
            }
            var stairParts=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>(r.name=="Stairs door leaf"||r.name=="Stairs door handle")&&r.bounds.center.y>7).ToArray();
            if(stairParts.Length!=2)throw new InvalidOperationException("Existing far-right stair leaf/handle assembly missing.");
            var stairPivot=Group("Nightmare gym stair hinge",new Vector3(37.83f,Third,28.21f)).transform;
            foreach(var part in stairParts)part.transform.SetParent(stairPivot,true);
            stairPivot.rotation=Quaternion.Euler(0,90,0);
            var stairDoor=stairPivot.gameObject.AddComponent<SwingDoorInteractable>();stairDoor.Configure(stairPivot,-90,false,null,true);
            stairPivot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;result.Add(stairDoor);
            return result.ToArray();
        }
        static NightmareSwitch BuildSwitch(string name,Vector3 position,Quaternion rotation,bool power)
        {
            var panel=Group(name,position).transform;
            Box("Steel control enclosure",position,new Vector3(.31f,.43f,.085f),AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Level2_VaultPaint.mat"),panel,false);
            foreach(float x in new[]{-.13f,.13f})foreach(float y in new[]{-.19f,.19f})Cylinder("Control corner screw",position+new Vector3(x,y,-.05f),.018f,.012f,metal,panel,Quaternion.Euler(90,0,0));
            var lever=Group("Animated switch lever pivot",position+new Vector3(0,-.03f,-.07f),panel).transform;
            Box("Switch lever shaft",position+new Vector3(0,.035f,-.10f),new Vector3(.026f,.16f,.028f),metal,lever,false);
            Box("Insulated switch grip",position+new Vector3(0,.11f,-.10f),new Vector3(.045f,.095f,.05f),dark,lever,false);
            Label(panel,power?"GYM POWER":"BELL",position+new Vector3(0,.16f,-.051f),Quaternion.identity,.23f,.28f,.06f);
            Label(panel,"ON\n\nOFF",position+new Vector3(.10f,-.055f,-.052f),Quaternion.identity,.16f,.07f,.19f);
            Light Indicator(string label,float x,Material material,Color color)
            {
                var lens=Shape(label,PrimitiveType.Sphere,position+new Vector3(x,.085f,-.052f),Vector3.one*.034f,material,panel,false);
                var light=lens.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.range=.23f;light.intensity=.15f;light.shadows=LightShadows.None;return light;
            }
            var redLamp=Indicator("Red state lens",-.09f,red,Color.red);var greenLamp=Indicator("Green state lens",.09f,green,Color.green);
            redLamp.enabled=power;greenLamp.enabled=!power;
            var target=panel.gameObject.AddComponent<BoxCollider>();target.size=new Vector3(.38f,.5f,.20f);target.isTrigger=true;
            panel.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var control=panel.gameObject.AddComponent<NightmareSwitch>();control.Configure(power,lever,greenLamp,redLamp);
            panel.rotation=rotation;return control;
        }
        static CodeLockInteractable BuildGymDisplay(out NightmarePresentation presentation)
        {
            var p=new Vector3(32.1f,Third+1.35f,28.53f);var rotation=Quaternion.Euler(0,180,0);
            var terminal=LevelTwoInstaller.BuildKeypad("Gym timed circuit terminal",p,rotation);
            terminal.Configure("3862","gym circuit terminal");
            var frame=Box("Reused monitor-style circuit display frame",new Vector3(32.1f,Third+2.30f,28.54f),new Vector3(2.9f,.95f,.11f),metal,null,false);
            Box("Circuit display dark screen",frame.transform.position+Vector3.forward*.065f,new Vector3(2.75f,.80f,.025f),dark,null,false);
            var circuits=Label(root,"CIRCUIT DISPLAY\nPOWER OFF",frame.transform.position+new Vector3(0,.10f,.09f),rotation,1.45f,2.55f,.55f);
            var timer=Label(root,"READY\nCHECK CLUES BEFORE POWER",frame.transform.position+new Vector3(0,-.30f,.09f),rotation,1.0f,2.55f,.22f);
            var status=Label(root,"EXIT HAS NO POWER\nGYM CONTROL REQUIRED",new Vector3(3.30f,-.75f,25.97f),rotation,.35f,1.7f,.4f);
            var lights=new List<Light>();
            foreach(var location in new[]{new Vector3(29,9.9f,31),new Vector3(34,9.9f,38)})
            {var go=Group("Gym power light",location);var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.6f,.85f,1);light.range=12;light.intensity=0;light.shadows=LightShadows.None;lights.Add(light);}
            presentation=root.gameObject.AddComponent<NightmarePresentation>();presentation.Configure(circuits,timer,status,lights.ToArray());
            return terminal;
        }
        static void AddGymCoverage()
        {
            var p=new Vector3(36,Third,32.4f);Desk("Gym hiding and supply desk",p+Vector3.up*.74f);var desk=root.Find("Gym hiding and supply desk");DeskClearance(desk);
            var hide=Group("Gym concealed point",p+Vector3.up*.02f,desk).transform;var leave=Group("Gym clear hiding exit",p+Vector3.back*1.1f+Vector3.up*.04f,desk).transform;
            desk.gameObject.AddComponent<HidingSpotInteractable>().Configure(hide,false,leave);
            Bandage(p+new Vector3(-.25f,.82f,0),"l5.supply.bandage.gym");
            var battery=Pickup("Gym spare battery","l5.supply.battery.gym",p+new Vector3(.28f,.84f,0),"Gym battery found. F replaces an empty flashlight battery.").transform;
            Cylinder("Battery casing",battery.position,.065f,.17f,dark,battery);Cylinder("Battery terminal",battery.position+Vector3.up*.09f,.026f,.015f,brass,battery);
            foreach(var location in new[]{new Vector3(27,Third+.085f,32),new Vector3(35.5f,Third+.085f,44.5f)})
            {var coin=Pickup("Gym exploration coin","l5.coin.gym."+(location.z>40?"rear":"entry"),location,"Exploration token found. Each coin is rewarded once.").transform;Cylinder("Reward coin",location,.12f,.018f,brass,coin);}
        }
        internal static Transform HeldModel(Transform source,Transform camera,string name,Quaternion orientation,float size)
        {
            var held=Group(name,camera.position,camera).transform;held.localPosition=Vector3.zero;held.localRotation=Quaternion.identity;
            var geometry=Group("Reused volumetric held geometry",held.position,held).transform;
            void Copy(Transform original,Transform parent,bool top)
            {
                if(original.GetComponent<TMP_Text>()!=null)return;
                var part=new GameObject(original.name);part.transform.SetParent(parent,false);
                part.transform.localPosition=top?Vector3.zero:original.localPosition;
                part.transform.localRotation=top?Quaternion.identity:original.localRotation;
                part.transform.localScale=top?Vector3.one:original.localScale;
                var filter=original.GetComponent<MeshFilter>();var renderer=original.GetComponent<MeshRenderer>();
                if(filter!=null&&renderer!=null){part.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;part.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;}
                foreach(Transform child in original)Copy(child,part.transform,false);
            }
            Copy(source,geometry,true);
            geometry.localRotation=orientation;geometry.localScale=Vector3.one*size;held.gameObject.SetActive(false);return held;
        }
        static void BuildHeldMotion(FirstPersonMotor player,PickupInteractable pry,PickupInteractable cutters)
        {
            var camera=(Camera.main!=null?Camera.main:UnityEngine.Object.FindFirstObjectByType<Camera>()).transform;
            // An animated Extreme template may already contain generated view models.
            foreach(var old in root.GetComponents<NightmareToolMotion>())UnityEngine.Object.DestroyImmediate(old);
            foreach(Transform child in camera.Cast<Transform>().Where(t=>t.name.StartsWith("Animated held ")).ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            var heldPry=HeldModel(pry.transform,camera,"Animated held crowbar",Quaternion.Euler(0,0,65),.75f);
            var heldCut=HeldModel(cutters.transform,camera,"Animated held bolt cutters",Quaternion.Euler(0,0,65),.70f);
            var heldFlash=HeldModel(Item("flashlight").transform,camera,"Animated held flashlight",Quaternion.Euler(0,-90,0),.8f);
            var motorData=new SerializedObject(player);var light=(Light)motorData.FindProperty("flashlight").objectReferenceValue;
            var arms=heldCut.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Bolt cutter ")&&t.name.EndsWith(" arm")).ToArray();
            root.gameObject.AddComponent<NightmareToolMotion>().Configure(heldPry,heldCut,arms,heldFlash,light);
            if(player.GetComponent<NightmareViewMotion>()==null)player.gameObject.AddComponent<NightmareViewMotion>();
            foreach(var spot in root.GetComponentsInChildren<HidingSpotInteractable>())
            {
                if(spot.GetComponent<NightmareHidingMotion>()!=null)continue;
                var doors=spot.GetComponentsInChildren<Transform>().Where(t=>t.name=="Closet left door"||t.name=="Closet right door").OrderBy(t=>t.position.x).ToArray();
                if(doors.Length==0)continue;
                var pivots=doors.Select((door,i)=>{var bounds=door.GetComponent<Renderer>().bounds;var pivot=Group("Animated closet leaf hinge",new Vector3(i==0?bounds.min.x:bounds.max.x,spot.transform.position.y,bounds.center.z),spot.transform).transform;door.SetParent(pivot,true);return pivot;}).ToArray();
                spot.gameObject.AddComponent<NightmareHidingMotion>().Configure(pivots);
            }
        }
        internal static void AddGait(LevelOnePatrol enemy)
        {
            if(enemy.GetComponent<NightmareGait>()!=null)return;
            var legs=enemy.GetComponentsInChildren<Transform>().Where(t=>t.name=="Temporary leg").OrderBy(t=>t.position.x).ToArray();
            var pivots=legs.Select((leg,i)=>{var hip=Group("Animated "+(i==0?"left":"right")+" hip",leg.position+Vector3.up*.38f,enemy.transform).transform;leg.SetParent(hip,true);return hip;}).ToArray();
            enemy.gameObject.AddComponent<NightmareGait>().Configure(pivots[0],pivots[1]);
            var data=new SerializedObject(enemy);
            foreach(var name in new[]{"leftArm","rightArm"})
            {var arm=(Transform)data.FindProperty(name).objectReferenceValue;var shoulder=Group("Animated "+name+" shoulder",arm.position+Vector3.up*.28f,enemy.transform).transform;arm.SetParent(shoulder,true);data.FindProperty(name).objectReferenceValue=shoulder;}
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
