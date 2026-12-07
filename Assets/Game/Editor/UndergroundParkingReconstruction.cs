using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowHalls.Editor
{
    /// <summary>Targeted, repeatable basement update. It never rebuilds the existing floors or stairs.</summary>
    public static class UndergroundParkingReconstruction
    {
        const float Floor = -2.85f;
        static Material concrete, plaster, blue, yellow, metal, stairMetal, stairTread, dark, glass, red;

        [MenuItem("No Way Out/Update Underground Parking Only")]
        public static void ApplyScene()
        {
            var school = GameObject.Find("SchoolEnvironment")?.transform;
            var facade = school?.Find("Exterior_MainBuilding");
            var parking = facade?.Find("Courtyard_UndergroundParking");
            if (parking == null) throw new InvalidOperationException("Open Foundation.unity with the courtyard parking before updating it.");
            ApplyTo(parking, facade);
            EditorSceneManager.MarkSceneDirty(parking.gameObject.scene);
        }

        public static void ApplyTo(Transform parking, Transform facade)
        {
            var old = parking.Find("ReferenceVideo_BasementParking");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            // Restore the courtyard slabs from the superseded exterior-stair placement.
            foreach (var owner in new[] { parking, facade })
            foreach (Transform part in owner)
                if ((part.name == "CourtyardExteriorSubstrate" || part.name == "PavedForecourt") &&
                    !part.gameObject.activeSelf && part.GetComponent<Renderer>() is Renderer r &&
                    r.bounds.min.x < 6f && r.bounds.max.x > 8f && r.bounds.min.z < 22f && r.bounds.max.z > 25f)
                    Toggle(part.gameObject, true);
            concrete = Mat(parking, "CoveredParkingConcrete", "CourtyardConcrete");
            plaster = Mat(parking, "CoveredParkingRightWall", "PaleBluePlaster");
            blue = Mat(parking, "ParkingLeftWall", "SchoolBlue");
            yellow = Mat(parking, "YellowRampEdge", "SchoolYellow");
            metal = Mat(parking, "OpenGarageGateBar", "Aluminum");
            dark = Mat(parking, "LimitOfVisibleParking", "DarkCeilingAndComputers");
            var adminStair = facade.parent?.Find("Admission_WinderStaircase");
            var adminParts = adminStair?.GetComponentsInChildren<Renderer>(true);
            glass = adminParts?.FirstOrDefault(r => r.name == "Tempered glass panel")?.sharedMaterial
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/TintedGlazing.mat") ?? plaster;
            stairMetal = adminParts?.FirstOrDefault(r => r.name == "Round brushed stainless handrail")?.sharedMaterial ?? metal;
            stairTread = adminParts?.FirstOrDefault(r => r.name == "Tread 01")?.sharedMaterial ?? dark;
            red = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/EmergencyRed.mat") ?? yellow;

            // Retain the previously modeled vehicle ramp, divider, warning stripes, drain and gate.
            foreach (Transform part in parking)
                if (part.name == "CoveredParkingConcrete" || part.name == "CoveredParkingRightWall" ||
                    part.name == "LimitOfVisibleParking" || part.name.StartsWith("ParkedMotorcycle"))
                    Toggle(part.gameObject, false);

            var root = NewGroup("ReferenceVideo_BasementParking", parking);
            CutInteriorStairOpening(facade.parent, root);
            BuildGarage(root);
            BuildPedestrianStair(root);
            EditorSceneManager.MarkSceneDirty(parking.gameObject.scene);
        }

        static Material Mat(Transform root, string child, string fallback)
        {
            var r = root.Cast<Transform>().FirstOrDefault(t => t.name == child)?.GetComponent<Renderer>();
            return r != null ? r.sharedMaterial : AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/" + fallback + ".mat");
        }

        static Transform NewGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Add underground parking");
            return go.transform;
        }

        static void Toggle(GameObject go, bool state)
        {
            if (go.activeSelf == state) return;
            Undo.RecordObject(go, "Update underground parking");
            go.SetActive(state);
        }

        static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static readonly Rect InteriorHole = Rect.MinMaxRect(5.85f, 31.04f, 9.18f, 33.60f);

        static void CutInteriorStairOpening(Transform school, Transform root)
        {
            var original = school?.Find("GroundFloor_FromReference/Room_rear102/Floor");
            if (original == null) throw new InvalidOperationException("The Room 102 floor for the interior stair is missing.");
            var source = original.GetComponent<MeshFilter>().sharedMesh;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            void Add(List<Vector3> polygon)
            {
                if (polygon.Count < 3) return;
                int start = vertices.Count;
                foreach (var v in polygon) { vertices.Add(v); uv.Add(new Vector2(v.x / .6f, v.z / .6f)); }
                for (int i=1; i<polygon.Count-1; i++) { indices.Add(start); indices.Add(start+i); indices.Add(start+i+1); }
            }
            List<Vector3> Clip(List<Vector3> polygon, Func<Vector3,float> side)
            {
                var result = new List<Vector3>();
                for (int i=0; i<polygon.Count; i++)
                {
                    var a=polygon[i]; var b=polygon[(i+1)%polygon.Count];
                    float fa=side(a), fb=side(b);
                    if (fa>=0) result.Add(a);
                    if ((fa<0 && fb>0) || (fa>0 && fb<0)) result.Add(Vector3.Lerp(a,b,fa/(fa-fb)));
                }
                return result;
            }
            var tri=source.triangles; var src=source.vertices;
            for(int i=0; i<tri.Length; i+=3)
            {
                var remaining=new List<Vector3> { original.TransformPoint(src[tri[i]]), original.TransformPoint(src[tri[i+1]]), original.TransformPoint(src[tri[i+2]]) };
                Add(Clip(remaining, v=>InteriorHole.xMin-v.x));
                remaining=Clip(remaining, v=>v.x-InteriorHole.xMin);
                Add(Clip(remaining, v=>v.x-InteriorHole.xMax));
                remaining=Clip(remaining, v=>InteriorHole.xMax-v.x);
                Add(Clip(remaining, v=>InteriorHole.yMin-v.z));
                remaining=Clip(remaining, v=>v.z-InteriorHole.yMin);
                Add(Clip(remaining, v=>v.z-InteriorHole.yMax));
            }
            if (indices.Count<6) throw new InvalidOperationException("The interior stair opening did not leave a valid floor mesh.");
            var mesh = new Mesh { name="Room 102 floor with basement stair opening", vertices=vertices.ToArray(), triangles=indices.ToArray(), uv=uv.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            const string path="Assets/Game/Meshes/UndergroundParkingStairRoomFloor.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null) { AssetDatabase.CreateAsset(mesh,path); saved=mesh; }
            else { EditorUtility.CopySerialized(mesh,saved); UnityEngine.Object.DestroyImmediate(mesh); }
            var replacement = new GameObject("Room 102 tiled floor around basement stair", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            replacement.transform.SetParent(root,false);
            replacement.GetComponent<MeshFilter>().sharedMesh=saved;
            replacement.GetComponent<MeshRenderer>().sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
            replacement.GetComponent<MeshCollider>().sharedMesh=saved;
            Toggle(original.gameObject,false);
        }

        static void BuildGarage(Transform root)
        {
            // The video shows a broad, low, columned space: motorcycles on both sides,
            // a central circulation aisle, cars farther inside and storage at the rear.
            const float west = .305f, east = 16.2f, mouth = 25.45f, rear = 43.7f;
            Box("Basement concrete floor", new Vector3((west+east)*.5f, Floor-.12f, (mouth+rear)*.5f),
                new Vector3(east-west, .24f, rear-mouth), concrete, root);
            // Keep a clear vertical shaft below the interior stair opening.
            void Roof(float x0,float x1,float z0,float z1)
            {
                if(x1-x0<.01f || z1-z0<.01f) return;
                Box("Low concrete roof", new Vector3((x0+x1)*.5f,-.30f,(z0+z1)*.5f),
                    new Vector3(x1-x0,.24f,z1-z0), plaster, root);
            }
            Roof(west,InteriorHole.xMin,mouth,rear);
            Roof(InteriorHole.xMax,east,mouth,rear);
            Roof(InteriorHole.xMin,InteriorHole.xMax,mouth,InteriorHole.yMin);
            Roof(InteriorHole.xMin,InteriorHole.xMax,InteriorHole.yMax,rear);
            Box("West perimeter wall", new Vector3(.185f, -1.50f, 37.10f), new Vector3(.24f, 2.7f, 13.2f), plaster, root);
            Box("East perimeter wall", new Vector3(east+.12f, -1.50f, (mouth+rear)*.5f),
                new Vector3(.24f, 2.7f, rear-mouth), plaster, root);
            Box("Rear perimeter wall", new Vector3((west+east)*.5f, -1.50f, rear+.10f),
                new Vector3(east-west, 2.7f, .20f), plaster, root);
            // Only the original vehicle-ramp opening remains in this edge.
            Box("Front retaining wall",new Vector3((4.06f+east)*.5f,-1.50f,mouth+.10f),
                new Vector3(east-4.06f,2.7f,.20f),plaster,root);
            foreach (float x in new[] {4.8f, 9.25f, 13.6f})
            foreach (float z in new[] {29.0f, 35.2f, 41.0f})
            {
                Box("Square concrete column", new Vector3(x, -1.46f, z), new Vector3(.46f, 2.78f, .46f), plaster, root);
                Box("Column blue foot", new Vector3(x, Floor+.22f, z), new Vector3(.48f, .44f, .48f), blue, root, false);
            }
            foreach (float z in new[] {29.0f, 35.2f, 41.0f})
                Box("Exposed cross beam", new Vector3(8.25f, -.58f, z), new Vector3(15.6f, .40f, .55f), plaster, root);
            foreach (float x in new[] {4.8f, 9.25f, 13.6f})
                Box("Exposed long beam", new Vector3(x, -.53f, 34.55f), new Vector3(.42f, .30f, 17.9f), plaster, root);
            for (float z = 27f; z < 43f; z += 4.3f)
            {
                Box("Red exposed service pipe", new Vector3(7.7f, -.48f, z), new Vector3(12.6f, .045f, .045f), red, root, false);
                Box("Fluorescent housing", new Vector3(7.9f, -.81f, z+.6f), new Vector3(1.35f, .09f, .18f), metal, root, false);
                Box("Fluorescent lens", new Vector3(7.9f, -.87f, z+.6f), new Vector3(1.21f, .03f, .12f), plaster, root, false);
                var light = new GameObject("Basement fluorescent light").AddComponent<Light>();
                light.transform.SetParent(root);
                light.transform.position = new Vector3(7.9f, -1.00f, z+.6f);
                light.type = LightType.Point; light.color = new Color(.77f,.86f,1f); light.intensity = .62f; light.range = 5.7f;
            }
            foreach (float z in new[] {27.5f, 31.0f, 34.5f, 38.0f, 41.1f})
            {
                Motorcycle(root, 1.45f, z, false);
                Motorcycle(root, 15.1f, z, true);
            }
            Box("Silver parked car body", new Vector3(11.1f, Floor+.70f, 37.2f),
                new Vector3(1.72f, .80f, 3.35f), metal, root);
            Box("Silver parked car cabin", new Vector3(11.1f, Floor+1.28f, 37.15f),
                new Vector3(1.37f, .58f, 1.68f), dark, root);
            foreach (float x in new[] {10.34f, 11.86f}) foreach (float z in new[] {36.0f, 38.35f})
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Car tyre"; wheel.transform.SetParent(root); wheel.transform.position = new Vector3(x, Floor+.31f, z);
                wheel.transform.localScale = new Vector3(.56f, .10f, .56f);
                wheel.transform.rotation = Quaternion.Euler(0,0,90);
                wheel.GetComponent<Renderer>().sharedMaterial = dark;
            }
            // The far end contains a barred storage enclosure rather than an invented through exit.
            Box("Storage mesh backing", new Vector3(8.2f, -1.63f, 43.40f), new Vector3(5.4f, 2.25f, .04f), dark, root, false);
            for(float x=5.5f; x<11f; x+=.30f)
                Box("Storage vertical grille", new Vector3(x, -1.61f, 43.32f), new Vector3(.025f, 2.25f, .04f), metal, root, false);
            foreach(float y in new[] {-2.70f, -1.62f, -.56f})
                Box("Storage horizontal grille", new Vector3(8.2f, y, 43.32f), new Vector3(5.4f, .03f, .04f), metal, root, false);
        }

        static void Motorcycle(Transform root, float x, float z, bool redPaint)
        {
            var bike = NewGroup(redPaint ? "Parked red motorcycle" : "Parked dark motorcycle", root);
            var paint = redPaint ? yellow : dark;
            foreach (float dz in new[] {-.48f, .48f})
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel"; wheel.transform.SetParent(bike); wheel.transform.position = new Vector3(x, Floor+.29f, z+dz);
                wheel.transform.localScale = new Vector3(.55f,.09f,.55f); wheel.transform.rotation = Quaternion.Euler(0,0,90);
                wheel.GetComponent<Renderer>().sharedMaterial = dark;
            }
            Box("Body", new Vector3(x, Floor+.65f, z), new Vector3(.42f,.40f,1.28f), paint, bike);
            Box("Seat", new Vector3(x, Floor+.91f, z+.15f), new Vector3(.34f,.10f,.62f), dark, bike, false);
            Box("Handlebar", new Vector3(x, Floor+1.03f, z-.43f), new Vector3(.73f,.04f,.05f), metal, bike, false);
            Box("Vehicle collision", new Vector3(x, Floor+.67f, z), new Vector3(.72f,1.25f,1.65f), dark, bike).GetComponent<Renderer>().enabled=false;
        }

        static void BuildPedestrianStair(Transform root)
        {
            var stair = NewGroup("Ground floor to underground parking stair", root);
            // The entrance is inside the open right side of the existing Admission stair bay.
            // Its two straight flights turn below the intact second-floor flight overhead.
            const float firstZ=31.73f, returnZ=32.94f, run=.30f, rise=2.85f/16f;
            Box("Flush tiled entry",new Vector3(9.10f,-.05f,firstZ),new Vector3(.26f,.10f,1.10f),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/FloorTile.mat") ?? concrete,stair);
            Box("Underfloor west concrete enclosure",new Vector3(5.76f,-1.425f,32.32f),new Vector3(.18f,2.85f,2.70f),plaster,stair);
            Box("Underfloor south concrete enclosure",new Vector3(7.50f,-1.425f,31.01f),new Vector3(3.48f,2.85f,.16f),plaster,stair);
            Box("Underfloor north concrete enclosure",new Vector3(7.50f,-1.425f,33.68f),new Vector3(3.48f,2.85f,.16f),plaster,stair);
            Box("South blue skirting continuation",new Vector3(7.5f,-2.65f,31.11f),new Vector3(3.32f,.30f,.04f),blue,stair,false);
            Box("North blue skirting continuation",new Vector3(7.5f,-2.65f,33.58f),new Vector3(3.32f,.30f,.04f),blue,stair,false);
            for(int i=0;i<8;i++)
            {
                float x=9.00f-(i+.5f)*run;
                float top=-(i+1)*rise;
                Box("Descending first flight concrete",new Vector3(x,top-.08f,firstZ),new Vector3(run+.01f,.16f,1.10f),concrete,stair);
                Box("Charcoal first flight tread",new Vector3(x,top+.012f,firstZ),new Vector3(run+.005f,.024f,1.10f),stairTread,stair,false);
                Box("First flight riser",new Vector3(x+run*.5f,top+rise*.5f,firstZ),new Vector3(.06f,rise,1.10f),plaster,stair);
            }
            Box("Concrete 180-degree landing",new Vector3(6.19f,-8*rise-.10f,32.34f),new Vector3(.84f,.20f,2.32f),concrete,stair);
            Box("Charcoal landing finish",new Vector3(6.19f,-8*rise+.012f,32.34f),new Vector3(.84f,.024f,2.32f),stairTread,stair,false);
            for(int i=0;i<8;i++)
            {
                float x=6.60f+(i+.5f)*run;
                float top=-(8+i+1)*rise;
                Box("Descending return flight concrete",new Vector3(x,top-.08f,returnZ),new Vector3(run+.01f,.16f,1.10f),concrete,stair);
                Box("Charcoal return flight tread",new Vector3(x,top+.012f,returnZ),new Vector3(run+.005f,.024f,1.10f),stairTread,stair,false);
                Box("Return flight riser",new Vector3(x-run*.5f,top+rise*.5f,returnZ),new Vector3(.06f,rise,1.10f),plaster,stair);
            }
            // Glass stays visible like the existing stair. The hidden full-height collider
            // closes the space between flights so the player cannot slip below the guard.
            for(int i=0;i<8;i++)
            {
                float x=9.00f-(i+.5f)*run;
                float top=-(i+1)*rise;
                Box("Tempered glass panel",new Vector3(x,top+.53f,32.34f),new Vector3(run+.005f,1.06f,.035f),glass,stair);
                Box("Brushed stainless handrail",new Vector3(x,top+1.08f,32.34f),new Vector3(run+.02f,.06f,.06f),stairMetal,stair,false);
                // Exposed outside edges receive the same continuous glass guarding as the up stair.
                Box("Outer tempered glass panel",new Vector3(x,top+.53f,firstZ-.55f),new Vector3(run+.01f,1.06f,.035f),glass,stair);
                Box("Outer brushed stainless rail",new Vector3(x,top+1.08f,firstZ-.55f),new Vector3(run+.03f,.06f,.06f),stairMetal,stair,false);
                float returnX=6.60f+(i+.5f)*run;
                float returnTop=-(8+i+1)*rise;
                Box("Return outer tempered glass panel",new Vector3(returnX,returnTop+.53f,returnZ+.55f),new Vector3(run+.01f,1.06f,.035f),glass,stair);
                Box("Return outer brushed stainless rail",new Vector3(returnX,returnTop+1.08f,returnZ+.55f),new Vector3(run+.03f,.06f,.06f),stairMetal,stair,false);
            }
            var divider=Box("Full stair separation collision",new Vector3(7.8f,-.87f,32.34f),
                new Vector3(2.45f,3.95f,.10f),glass,stair);
            divider.GetComponent<Renderer>().enabled=false;
            // A matching glass guard protects the hole beside the existing upward stair.
            Box("Ground-level tempered glass guard",new Vector3(7.10f,.58f,31.04f),
                new Vector3(2.48f,1.16f,.05f),glass,stair);
            Box("Ground-level stainless handrail",new Vector3(7.10f,1.17f,31.04f),
                new Vector3(2.50f,.06f,.06f),stairMetal,stair,false);
        }
    }
}
