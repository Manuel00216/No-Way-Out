using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HollowHalls.Editor
{
    [Serializable] public class PlanPoint { public float x,y; }
    [Serializable] public class PlanArea { public string id,label; public PlanPoint[] points; }
    [Serializable] public class PlanWall { public string id; public PlanPoint a,b; }
    [Serializable] public class PlanDoor
    {
        public string id,label,roomId,wallId;
        public PlanPoint a,b;
        public bool doubleLeaf,glass;
    }
    [Serializable] public class GroundFloorPlan
    {
        public int version;
        public float scaleMetresPerPixel;
        public PlanPoint origin;
        public PlanArea[] rooms,hallways;
        public PlanWall[] walls;
        public PlanDoor[] doors;
        public static GroundFloorPlan Load() => JsonUtility.FromJson<GroundFloorPlan>(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Editor/GroundFloorPlan.json").text);
        public Vector3 World(PlanPoint point,float y=0) =>
            new Vector3((point.x-origin.x)*scaleMetresPerPixel,y,(origin.y-point.y)*scaleMetresPerPixel);
    }

    /// <summary>Builds the room outlines, shared walls and door gaps from one traced plan.</summary>
    public static class GroundFloorBuilder
    {
        static GroundFloorPlan plan;
        static Transform root,ceilings,walls,doors;
        static Material plaster,blue,tile,wood,dark,green,glass,metal,lamp,textMaterial;
        static TMP_FontAsset font;
        const float Height=3.6f;

        public static void Build(Transform parent,Material[] materials,TMP_FontAsset face,Material lettering)
        {
            plan=GroundFloorPlan.Load();font=face;textMaterial=lettering;
            plaster=materials[0];blue=materials[1];tile=materials[2];wood=materials[3];dark=materials[4];
            green=materials[5];glass=materials[6];metal=materials[7];lamp=materials[8];
            root=Group("GroundFloor_FromReference",parent);
            ceilings=Group("GroundFloorCeilings",root);walls=Group("SharedWalls",root);doors=Group("Doorways",root);
            System.IO.Directory.CreateDirectory("Assets/Game/Meshes");AssetDatabase.Refresh();
            var courtMaterial=MaterialAsset("CourtyardConcrete",HorrorPalette.Tile*.6f);
            Box("Courtyard",new Vector3(16,-.34f,21),new Vector3(70,.3f,85),courtMaterial,root);
            foreach(var area in plan.hallways) Area(area,true);
            foreach(var area in plan.rooms) Area(area,false);
            foreach(var wall in plan.walls) BuildWall(wall);
            foreach(var door in plan.doors) Door(door);
            LabOne();LabTwo();Stairs();
            foreach(var room in plan.rooms.Where(r=>r.id!="lab1" && r.id!="lab2" && r.id!="room101"))
            {
                var pts=room.points.Select(p=>plan.World(p)).ToArray();
                float x=pts.Min(p=>p.x)+1.3f,z=pts.Max(p=>p.z)-1.2f;
                if(room.id=="kitchen") x+=1.5f;
                Box(room.id+"OfficeDesk",new Vector3(x,.77f,z),new Vector3(1.5f,.1f,.7f),wood,root);
            }
            for(int i=0;i<5;i++)
                Box("EntranceStep",new Vector3(21.6f,-.02f-i*.035f,-.35f-i*.35f),new Vector3(4.5f,.1f,.36f),plaster,root);
        }

        static Transform Group(string name,Transform parent)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;
        }
        static GameObject Box(string name,Vector3 p,Vector3 size,Material material,Transform parent,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);
            go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static Material MaterialAsset(string name,Color color)
        {
            string path="Assets/Game/Materials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);return material;
        }
        static Mesh SaveMesh(Mesh mesh,string id)
        {
            string path="Assets/Game/Meshes/"+id+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);return saved;
        }

        static void Area(PlanArea area,bool hallway)
        {
            var container=Group((hallway?"Hallway_":"Room_")+area.id,root);
            var vertices=area.points.Select(p=>plan.World(p)).ToArray();
            int[] triangles=Triangulate(area.points);
            var mesh=new Mesh{name=area.id+"Floor"};mesh.vertices=vertices;mesh.triangles=triangles;
            mesh.uv=vertices.Select(p=>new Vector2(p.x/.6f,p.z/.6f)).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
            mesh=SaveMesh(mesh,area.id+"Floor");
            var floor=new GameObject("Floor",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));floor.transform.SetParent(container,false);
            floor.GetComponent<MeshFilter>().sharedMesh=mesh;floor.GetComponent<MeshCollider>().sharedMesh=mesh;
            floor.GetComponent<MeshRenderer>().sharedMaterial=tile;
            var roof=new Mesh{name=area.id+"Ceiling"};roof.vertices=vertices.Select(p=>p+Vector3.up*Height).ToArray();
            roof.triangles=triangles.Reverse().ToArray();roof.RecalculateNormals();roof.RecalculateBounds();roof=SaveMesh(roof,area.id+"Ceiling");
            var ceiling=new GameObject(area.id+"Ceiling",typeof(MeshFilter),typeof(MeshRenderer));ceiling.transform.SetParent(ceilings,false);
            ceiling.GetComponent<MeshFilter>().sharedMesh=roof;ceiling.GetComponent<MeshRenderer>().sharedMaterial=dark;
            if(!hallway && area.id!="lab1" && area.id!="lab2")
            {
                var center=vertices.Aggregate(Vector3.zero,(sum,p)=>sum+p)/vertices.Length;
                Fixture(area.id+"Fixture",center+Vector3.up*3.2f,.75f);
            }
            if(hallway)
            {
                // Fixtures follow the real branches, including the northern leg.
                var samples=area.id=="main"?new[]{P(250,390),P(251,343),P(250,292),P(249,239)}:
                    area.id=="cross"?new[]{P(110,198),P(180,196),P(242,195),P(299,193)}:
                    area.id=="rear"?new[]{P(154,157),P(155,102),P(207,95),P(248,94)}:new[]{P(165,224)};
                foreach(var sample in samples)Fixture(area.id+"Fixture",plan.World(sample,3.2f),1.1f);
            }
        }
        public static PlanPoint P(float x,float y)=>new PlanPoint{x=x,y=y};

        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static int[] Triangulate(PlanPoint[] points)
        {
            var indices=Enumerable.Range(0,points.Length).ToList();
            float area=0;for(int i=0;i<points.Length;i++){var a=points[i];var b=points[(i+1)%points.Length];area+=a.x*b.y-b.x*a.y;}
            if(area<0)indices.Reverse();
            var result=new List<int>();int guard=points.Length*points.Length;
            Vector2 V(int i)=>new Vector2(points[i].x,points[i].y);
            while(indices.Count>3 && guard-->0)
            {
                bool clipped=false;
                for(int i=0;i<indices.Count;i++)
                {
                    int a=indices[(i+indices.Count-1)%indices.Count],b=indices[i],c=indices[(i+1)%indices.Count];
                    if(Cross(V(b)-V(a),V(c)-V(b))<=.001f)continue;
                    bool inside=indices.Any(j=>j!=a && j!=b && j!=c &&
                        Cross(V(b)-V(a),V(j)-V(a))>=-.001f && Cross(V(c)-V(b),V(j)-V(b))>=-.001f && Cross(V(a)-V(c),V(j)-V(c))>=-.001f);
                    if(inside)continue;result.AddRange(new[]{a,b,c});indices.RemoveAt(i);clipped=true;break;
                }
                if(!clipped)throw new InvalidOperationException("Unable to triangulate plan area; inspect polygon edges.");
            }
            if(indices.Count==3)result.AddRange(indices);
            return result.ToArray();
        }

        static void Segment(string name,Vector3 a,Vector3 b,float y,float height,Material material,Transform parent,float depth=.16f)
        {
            Vector3 direction=b-a;direction.y=0;if(direction.magnitude<.015f)return;
            var go=Box(name,(a+b)*.5f+Vector3.up*y,new Vector3(direction.magnitude,height,depth),material,parent);
            go.transform.rotation=Quaternion.LookRotation(Vector3.Cross(direction.normalized,Vector3.up));
        }
        static void WallPart(string name,Vector3 a,Vector3 b)
        {
            Segment(name,a,b,Height*.5f,Height,plaster,walls);
            Segment(name+"Skirting",a,b,.16f,.32f,blue,walls,.18f);
        }
        static void BuildWall(PlanWall wall)
        {
            Vector3 a=plan.World(wall.a),b=plan.World(wall.b),direction=(b-a).normalized;
            float length=Vector3.Distance(a,b),cursor=0;
            var gaps=plan.doors.Where(d=>d.wallId==wall.id).Select(d=>new{
                start=Vector3.Dot(plan.World(d.a)-a,direction),end=Vector3.Dot(plan.World(d.b)-a,direction)})
                .Select(d=>new{start=Mathf.Min(d.start,d.end),end=Mathf.Max(d.start,d.end)}).OrderBy(d=>d.start);
            foreach(var gap in gaps)
            {
                WallPart(wall.id,a+direction*cursor,a+direction*gap.start);
                Segment(wall.id+"Header",a+direction*gap.start,a+direction*gap.end,2.98f,1.24f,plaster,walls);
                cursor=gap.end;
            }
            WallPart(wall.id,a+direction*cursor,b);
        }

        static void Door(PlanDoor door)
        {
            var node=Group("Door_"+door.id,doors);
            Vector3 a=plan.World(door.a),b=plan.World(door.b),along=(b-a).normalized,center=(a+b)*.5f;
            Vector3 inward=Vector3.Cross(along,Vector3.up);
            var room=plan.rooms.FirstOrDefault(r=>r.id==door.roomId);
            if(room!=null)
            {
                Vector3 roomCenter=room.points.Select(p=>plan.World(p)).Aggregate(Vector3.zero,(sum,p)=>sum+p)/room.points.Length;
                if(Vector3.Dot(inward,roomCenter-center)<0)inward=-inward;
            }
            foreach(var edge in new[]{a,b})Box("DoorJamb",edge+Vector3.up*1.18f,new Vector3(.07f,2.36f,.07f),metal,node);
            Segment("DoorFrameTop",a,b,2.35f,.07f,metal,node,.09f);
            if(door.id!="front-entry" && door.id!="side-exit" && door.id!="washing")
            {
                float width=Vector3.Distance(a,b)-(door.doubleLeaf?.07f:.08f);
                Leaf(node,a,along,inward,door.doubleLeaf?width*.5f:width,door.glass);
                if(door.doubleLeaf)Leaf(node,b,-along,inward,width*.5f,door.glass);
            }
            var sign=new GameObject(door.label).AddComponent<TextMeshPro>();sign.transform.SetParent(node,false);
            sign.transform.position=center+Vector3.up*2.77f-inward*.13f;
            sign.transform.rotation=Quaternion.LookRotation(inward);
            sign.font=font;sign.fontSharedMaterial=textMaterial;sign.text=door.label;sign.fontSize=1.2f;
            sign.enableAutoSizing=true;sign.fontSizeMin=.65f;sign.fontSizeMax=1.4f;
            sign.rectTransform.sizeDelta=new Vector2(Mathf.Max(1.8f,Vector3.Distance(a,b)+.6f),.34f);
            sign.alignment=TextAlignmentOptions.Center;sign.color=HorrorPalette.Text;
        }
        static void Leaf(Transform parent,Vector3 hinge,Vector3 closedDirection,Vector3 inward,float width,bool glazing)
        {
            var direction=(closedDirection*.10f+inward*.995f).normalized;
            var leaf=Box("OpenDoorLeaf",hinge+direction*(width*.5f)+Vector3.up*1.15f,new Vector3(width,2.3f,.045f),glazing?glass:wood,parent);
            leaf.transform.rotation=Quaternion.LookRotation(Vector3.Cross(direction,Vector3.up));
            Box("DoorHandle",hinge+direction*(width*.85f)+Vector3.up*1.05f,new Vector3(.05f,.05f,.15f),metal,parent,false);
        }

        static void Fixture(string name,Vector3 p,float intensity)
        {
            Box(name+"Housing",p,new Vector3(.22f,.08f,1.1f),metal,root,false);
            Box(name+"Lens",p+Vector3.down*.05f,new Vector3(.16f,.02f,1f),lamp,root,false);
            var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(root);light.transform.position=p+Vector3.down*.18f;
            light.type=LightType.Point;light.color=HorrorPalette.Fluorescent;light.intensity=intensity;light.range=5;
        }
        static void Desk(Transform parent,Vector3 position,float yaw)
        {
            var node=Group("PerimeterWorkstation",parent);node.position=position;
            void Part(string name,Vector3 offset,Vector3 scale,Material material,bool solid=true)=>Box(name,position+offset,scale,material,node,solid);
            Part("Desktop",new Vector3(0,.77f,0),new Vector3(1.5f,.08f,.64f),wood);
            foreach(float x in new[]{-.65f,.65f})Part("DeskSupport",new Vector3(x,.38f,0),new Vector3(.08f,.76f,.6f),wood);
            Part("Monitor",new Vector3(0,1.11f,.1f),new Vector3(.53f,.33f,.045f),dark,false);
            Part("MonitorStand",new Vector3(0,.87f,.1f),new Vector3(.07f,.14f,.1f),metal,false);
            Part("Keyboard",new Vector3(0,.825f,-.18f),new Vector3(.43f,.025f,.12f),dark,false);
            Part("Mouse",new Vector3(.35f,.83f,-.18f),new Vector3(.06f,.03f,.09f),dark,false);
            Part("Tower",new Vector3(.42f,.3f,.02f),new Vector3(.18f,.5f,.42f),dark);
            Part("ChairSeat",new Vector3(0,.45f,-.48f),new Vector3(.43f,.06f,.4f),green);
            Part("ChairBack",new Vector3(0,.73f,-.65f),new Vector3(.43f,.5f,.045f),green);
            foreach(float x in new[]{-.16f,.16f})foreach(float z in new[]{-.33f,-.65f})
                Part("ChairLeg",new Vector3(x,.23f,z),new Vector3(.035f,.43f,.035f),green);
            node.rotation=Quaternion.Euler(0,yaw,0);
        }

        static void LabOne()
        {
            var lab=Group("ComputerLab1_ReferenceBlockout",root);
            // Perimeter seating supersedes the previously inferred center bank.
            for(int i=0;i<6;i++)
            {
                float z=29.35f+i*1.8f;
                Desk(lab,new Vector3(29.92f,0,z),90);
                if(i<5)Desk(lab,new Vector3(24.16f,0,z),-90);
                Box("ExposedCrossBeam",new Vector3(27.1f,3.43f,z),new Vector3(6.8f,.18f,.1f),metal,lab,false);
                if(i%2==0)Fixture("Lab1Fluorescent",new Vector3(27.1f,3.16f,z),1.2f);
            }
            Box("ExposedLongBeam",new Vector3(27.1f,3.44f,34.8f),new Vector3(.13f,.16f,12.9f),metal,lab,false);
            var screen=MaterialAsset("ProjectorScreen",HorrorPalette.Text);
            Box("ProjectionFrame",new Vector3(27.1f,2.06f,28.65f),new Vector3(2.9f,1.9f,.08f),dark,lab,false);
            Box("ProjectionScreen",new Vector3(27.1f,2.06f,28.71f),new Vector3(2.75f,1.76f,.035f),screen,lab,false);
            Box("CeilingProjector",new Vector3(27.1f,3.02f,32.5f),new Vector3(.5f,.2f,.4f),metal,lab,false);
            Box("ProjectorMount",new Vector3(27.1f,3.3f,32.5f),new Vector3(.05f,.4f,.05f),metal,lab,false);
            Box("SplitAirConditioner",new Vector3(25.1f,2.9f,28.62f),new Vector3(1.75f,.4f,.25f),plaster,lab,false);
            var curtain=MaterialAsset("GreenCurtain",HorrorPalette.GreenChair*.75f);
            for(int i=0;i<3;i++)
            {
                float z=30.7f+i*3.5f;
                Box("WindowCurtain",new Vector3(24,2.1f,z),new Vector3(.06f,1.8f,2.3f),curtain,lab,false);
                Box("CurtainFrame",new Vector3(24.05f,3,z),new Vector3(.08f,.06f,2.4f),metal,lab,false);
                var fan=GameObject.CreatePrimitive(PrimitiveType.Cylinder);fan.name="CeilingFan";fan.transform.SetParent(lab);
                fan.transform.position=new Vector3(25.8f,3.04f,z);fan.transform.localScale=new Vector3(.4f,.03f,.4f);
                fan.GetComponent<Renderer>().sharedMaterial=metal;UnityEngine.Object.DestroyImmediate(fan.GetComponent<Collider>());
            }
            // Glass and aluminum details follow the west-side entry instead of the wrong south wall.
            for(int i=0;i<4;i++)
            {
                float z=30+i*2.5f;
                Box("EntryPartitionPanel",new Vector3(23.74f,2.1f,z),new Vector3(.035f,1.5f,2.2f),glass,lab,false);
                Box("EntryPartitionMullion",new Vector3(23.79f,1.8f,z+1.1f),new Vector3(.04f,3.3f,.05f),metal,lab,false);
            }
        }
        static void LabTwo()
        {
            var lab=Group("ComputerLab2_FormerRoom103",root);
            foreach(float z in new[]{1.25f,2.95f,4.65f,6.25f})Desk(lab,new Vector3(13.75f,0,z),-90);
            foreach(float z in new[]{2.8f,4.5f,6.1f})Desk(lab,new Vector3(18.35f,0,z),90);
            Fixture("Lab2Fluorescent",new Vector3(16.2f,3.15f,2.1f),1.1f);
            Fixture("Lab2Fluorescent",new Vector3(16.2f,3.15f,5.5f),1.1f);
        }
        static void Stairs()
        {
            var stairs=Group("StairLandmarks",root);
            // Rear stair footprint inside the rear Room 102, beside its east doorway.
            for(int i=0;i<9;i++)
                Box("RearStairTread",plan.World(P(132,139+i*3),.1f+i*.17f),new Vector3(2.4f,.15f,.37f),metal,stairs);
            // Half-round exterior stair follows the registrar's western side.
            for(int i=0;i<12;i++)
            {
                float angle=Mathf.Lerp(-90,90,i/11f)*Mathf.Deg2Rad;
                var p=plan.World(P(175-Mathf.Cos(angle)*20,276+Mathf.Sin(angle)*27),.08f+i*.14f);
                var tread=Box("RegistrarCurvedStair",p,new Vector3(1.2f,.14f,.55f),metal,stairs);
                tread.transform.rotation=Quaternion.Euler(0,-i*180/11f,0);
            }
        }
    }
}
