using UnityEditor;
using UnityEngine;

namespace HollowHalls.Editor
{
    public static partial class BuildFoundation
    {
        static Material PhotoMaterial(string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/StreetFront/" + name + ".jpg");
            if (!texture) throw new System.InvalidOperationException("Missing exterior texture: " + name);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", .18f);
            return SaveAsset(material, Root + "/Materials/Street" + name + ".mat");
        }

        static void BuildStreetFront(Transform facade, Rect parkingCutout)
        {
            // All distances are in scene metres. The recording has no measured baseline.
            void Solid(string name, float x, float y, float z, float w, float h, float d, Material mat, Transform parent = null)
                => Box(name, new Vector3(x,y,z), new Vector3(w,h,d), mat, parent ?? facade, false);

            void Panel(string name, float x, float y, float z, float w, float h, Material mat, float yaw = 0, Transform parent = null)
            {
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                face.name = name;
                face.transform.SetParent(parent ?? facade, false);
                face.transform.position = new Vector3(x,y,z);
                face.transform.rotation = Quaternion.Euler(0,yaw,0);
                face.transform.localScale = new Vector3(w,h,1);
                face.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(face.GetComponent<Collider>());
            }

            var concrete = PhotoMaterial("Concrete");
            concrete.SetTextureScale("_BaseMap", new Vector2(18,10));
            EditorUtility.SetDirty(concrete);
            BuildForecourtSurface(facade, concrete, parkingCutout);
            var road = Mat("StreetRoadSurface", new Color(.31f, .33f, .35f), .18f);
            road.SetTexture("_BaseMap", concrete.GetTexture("_BaseMap"));
            road.SetTextureScale("_BaseMap", new Vector2(18f, 8f));
            EditorUtility.SetDirty(road);
            Box("Street pavement", new Vector3(18f, -.16f, -31f), new Vector3(86f, .18f, 36f), road, facade);
            Box("Street sidewalk", new Vector3(14f, -.085f, -12.51f), new Vector3(52f, .15f, 1.04f), concrete, facade);
            Solid("Street curb",14f,-.04f,-13.01f,52f,.12f,.18f,concrete);
            Panel("Canopy lettering and cladding",21.55f,4.50f,-3.84f,12.26f,1.61f,PhotoMaterial("Canopy"));
            Panel("Roof STI sign",34.6f,11.4f,-.55f,3.2f,1.65f,PhotoMaterial("SchoolSign"));
            Panel("Be More Be STI banner",34.6f,6.4f,-.54f,1.6f,6.6f,PhotoMaterial("VerticalBanner"));
            var shutter = PhotoMaterial("Shutter");
            foreach(float x in new[]{16.9f,26.1f})
                Panel("Corrugated entrance shutter",x,1.75f,-.52f,3.45f,3.12f,shutter);
            // The stall fronts and continuous low awning end before the parking ramp.
            const float shopStart = 6.5f;
            const float shopEnd = 18.35f;
            const float shopDepth = shopEnd - shopStart;
            const float shopMidpoint = (shopStart + shopEnd) * .5f;
            Solid("Courtyard shop row",7.5f,1.55f,shopMidpoint,3.5f,3.1f,shopDepth,plaster);
            var stallAwning = Box("Courtyard shop sloping awning",new Vector3(9.62f,3.01f,shopMidpoint),
                new Vector3(1.45f,.10f,shopDepth),metal,facade,false);
            stallAwning.transform.rotation = Quaternion.Euler(0f,0f,-13f);
            Solid("Courtyard shop awning fascia",10.32f,2.84f,shopMidpoint,.08f,.24f,shopDepth,dark);
            foreach(float z in new[]{8.43f,12.35f,16.30f})
            {
                Panel("Courtyard shop shutter",9.27f,1.43f,z,3.72f,2.8f,shutter,-90f);
                Solid("Courtyard shop shutter header",9.30f,2.89f,z,.10f,.16f,3.72f,dark);
            }
            Panel("Photocopy shop board",9.9f,.84f,9.7f,.68f,1.68f,PhotoMaterial("ShopMenu"),-115f);

            // The adjacent street frontage shows a low black shop canopy against a red and white wall.
            var storefrontRed = Mat("StreetFrontageRed", new Color(.41f,.10f,.085f));
            EditorUtility.SetDirty(storefrontRed);
            Solid("Street neighbor white frontage",43.58f,4.7f,1.82f,6.75f,9.4f,3.7f,plaster);
            Solid("Street neighbor red edge",40.46f,4.7f,-.14f,.43f,9.4f,.32f,storefrontRed);
            Solid("Street neighbor red fascia",43.65f,9.14f,-.20f,6.82f,.53f,.64f,storefrontRed);
            Solid("Minute Burger storefront",38.27f,1.52f,-1.91f,5.45f,3.04f,2.3f,dark);
            Solid("Minute Burger canopy",38.28f,3.16f,-2.25f,5.65f,.48f,2.07f,dark);
            Solid("Minute Burger yellow fascia",37.4f,2.8f,-3.13f,3.4f,.30f,.15f,yellow);
            Solid("Minute Burger counter opening",38.05f,1.65f,-3.08f,2.46f,1.3f,.12f,metal);
            for(int bar=0;bar<4;bar++)
                Solid("Minute Burger counter grille",38.05f,1.25f+bar*.29f,-3.17f,2.45f,.06f,.05f,dark);
            Sign("MINUTE BURGER",new Vector3(39.52f,3.18f,-3.305f),0f,2.4f,.31f,
                HorrorPalette.SchoolYellow,facade);

            void Wheel(float x,float y,float z,float diameter, Transform parent = null)
            {
                var tire = Cylinder("Tire",new Vector3(x,y,z),diameter,.16f,dark,parent ?? facade,false);
                tire.transform.rotation = Quaternion.Euler(0,0,90);
                var hub = Cylinder("Hub",new Vector3(x,y,z),diameter*.48f,.18f,metal,parent ?? facade,false);
                hub.transform.rotation = tire.transform.rotation;
            }
            // Keep the white van at the far end of the open drive with its cab toward the school.
            // Build the body at the origin so its front, rear and side use the same local axes.
            var van = new GameObject("STI courtyard van").transform;
            van.SetParent(facade,false);
            Solid("Campus van body",0f,1.31f,0f,1.95f,1.8f,4.4f,plaster,van);
            Solid("Van cab and hood",0f,1.12f,2.45f,1.9f,1.36f,.75f,plaster,van);
            Panel("Van rear",0f,1.32f,-2.21f,1.93f,1.75f,PhotoMaterial("VanRear"),0f,van);
            Panel("Campus van livery",-.99f,1.33f,0f,4.35f,1.73f,PhotoMaterial("VanSide"),90f,van);
            Panel("Van front windshield",0f,1.57f,2.83f,1.48f,.62f,glass,180f,van);
            Panel("Van cab side window",-.965f,1.57f,2.42f,.68f,.58f,glass,90f,van);
            Solid("Van front bumper",0f,.48f,2.89f,1.72f,.19f,.18f,metal,van);
            Solid("Van rear bumper",0f,.49f,-2.26f,1.77f,.14f,.13f,dark,van);
            foreach(float x in new[]{-.66f,.66f})
                Solid("Van headlamp",x,.79f,2.86f,.31f,.23f,.055f,metal,van);
            foreach(float x in new[]{-.97f,.97f})
                foreach(float z in new[]{-1.5f,1.55f})
                    Wheel(x,.42f,z,.84f,van);
            van.SetLocalPositionAndRotation(new Vector3(7.15f,0f,15.95f),Quaternion.Euler(0f,17f,0f));

            // The yellow tricycle sits on the shutter side at the mouth of the courtyard.
            var tricycle = new GameObject("Courtyard entrance tricycle").transform;
            tricycle.SetParent(facade,false);
            const float sidecarX = -.46f;
            const float bikeX = .71f;
            Solid("Yellow sidecar",sidecarX,.66f,0f,1.03f,.84f,1.48f,yellow,tricycle);
            var triangle = new Mesh { name = "Sidecar blue front triangle" };
            triangle.vertices = new[]{new Vector3(-.38f,.36f,-.747f),new Vector3(0f,1.03f,-.747f),new Vector3(.38f,.36f,-.747f)};
            triangle.triangles = new[]{0,1,2};
            triangle.RecalculateNormals();
            triangle.RecalculateBounds();
            var triangleObject = new GameObject("Sidecar blue front triangle",typeof(MeshFilter),typeof(MeshRenderer));
            triangleObject.transform.SetParent(tricycle,false);
            triangleObject.transform.localPosition = new Vector3(sidecarX,0f,0f);
            triangleObject.GetComponent<MeshFilter>().sharedMesh = SaveAsset(triangle,Root+"/Meshes/StreetSidecarTriangle.asset");
            triangleObject.GetComponent<MeshRenderer>().sharedMaterial = blue;
            Solid("Sidecar seat",sidecarX,.93f,.08f,.83f,.17f,.72f,dark,tricycle);
            Solid("Tricycle canopy",-.08f,1.96f,0f,2.05f,.13f,1.95f,dark,tricycle);
            foreach(float x in new[]{sidecarX-.47f,sidecarX+.47f})
                foreach(float z in new[]{-.66f,.58f})
                    Solid("Sidecar roof support",x,1.49f,z,.044f,.84f,.044f,yellow,tricycle);
            Solid("Sidecar clear windscreen",sidecarX,1.42f,-.70f,.79f,.67f,.035f,glass,tricycle);
            Solid("Motorcycle frame",bikeX,.58f,0f,.33f,.42f,1.45f,metal,tricycle);
            Solid("Motorcycle fuel tank",bikeX,.91f,-.12f,.52f,.38f,.64f,dark,tricycle);
            Solid("Motorcycle seat",bikeX,.94f,.24f,.41f,.12f,.84f,dark,tricycle);
            Solid("Motorcycle handlebar",bikeX,1.14f,-.7f,.68f,.055f,.08f,metal,tricycle);
            Solid("Motorcycle headlight",bikeX,1.0f,-.76f,.25f,.18f,.14f,metal,tricycle);
            foreach (float attachmentZ in new[] { -.47f, .50f })
                Solid("Sidecar chassis brace", .32f, .54f, attachmentZ, .62f, .065f, .085f, metal, tricycle);
            Wheel(bikeX,.34f,-.88f,.68f,tricycle);
            Wheel(bikeX,.34f,.75f,.68f,tricycle);
            Wheel(sidecarX-.47f,.32f,.15f,.64f,tricycle);
            tricycle.SetLocalPositionAndRotation(new Vector3(17.55f,0f,-2.61f),Quaternion.Euler(0f,-52f,0f));

            // The foreground white vehicle is partly cropped at the street edge.
            Solid("White street vehicle",21,.81f,-14.5f,4.2f,.87f,1.85f,plaster);
            Solid("Street vehicle glazing",21.05f,1.43f,-14.5f,2.72f,.66f,1.67f,glass);
            Solid("Street vehicle roof",21.05f,1.79f,-14.5f,2.78f,.10f,1.72f,plaster);
            foreach(float x in new[]{19.64f,22.36f})
                foreach(float z in new[]{-15.4f,-13.6f})
                {
                    var tire=Cylinder("Street vehicle tire",new Vector3(x,.35f,z),.7f,.18f,dark,facade,false);
                    tire.transform.rotation=Quaternion.Euler(90,0,0);
                }

            var scooter = new GameObject("Courtyard shop scooter").transform;
            scooter.SetParent(facade, false);
            const float scooterX = 8.2f;
            const float scooterZ = 11.30f;
            scooter.position = new Vector3(scooterX, 0f, scooterZ);
            Solid("Shop scooter body", scooterX, .68f, scooterZ, .43f, .62f, 1.33f, dark, scooter);
            Solid("Shop scooter seat", scooterX, 1.01f, scooterZ + .12f, .46f, .15f, .86f, dark, scooter);
            Solid("Shop scooter handlebar", scooterX, 1.23f, scooterZ + .59f, .61f, .07f, .07f, metal, scooter);
            Solid("Shop scooter tail light", scooterX, .79f, scooterZ - .69f, .32f, .08f, .08f, storefrontRed, scooter);
            Wheel(scooterX, .28f, scooterZ - .78f, .56f, scooter);
            Wheel(scooterX, .28f, scooterZ + .69f, .56f, scooter);

            void Beam(string name, Vector3 from, Vector3 to, float width, Material material)
            {
                var axis=to-from;
                var beam=Box(name,(from+to)*.5f,new Vector3(width,axis.magnitude,width),material,facade,false);
                beam.transform.rotation=Quaternion.FromToRotation(Vector3.up,axis);
            }
            Solid("Street utility pole", -7f, 6.2f, -5.52f, .32f, 12.4f, .32f, metal);
            for(int i=0;i<6;i++)
            {
                var left=new Vector3(-7,11.3f+i*.19f,-6.2f+i*.28f);
                var right=new Vector3(40,8.8f+i*.27f,-5.4f+i*.22f);
                var middle=(left+right)*.5f-Vector3.up*.36f;
                Beam("Overhead wire",left,middle,.024f,dark);
                Beam("Overhead wire",middle,right,.024f,dark);
            }
            var parking = PhotoMaterial("ReservedParking");
            // Both posts line the right-hand edge of the drive between the van and apron.
            var parkingPoints = new[]{new Vector2(12.05f,13.25f),new Vector2(12.48f,7.22f)};
            foreach(var p in parkingPoints)
            {
                Solid("Parking sign stand",p.x,.43f,p.y,.07f,.86f,.07f,blue);
                for(int stripe=0;stripe<4;stripe++)
                    Solid("Parking stand yellow stripe",p.x,.18f+stripe*.17f,p.y,.075f,.075f,.075f,yellow);
                Solid("Parking sign foot",p.x,.045f,p.y,.55f,.08f,.34f,blue);
                Solid("Parking sign back",p.x,.97f,p.y,.69f,.43f,.055f,blue);
                Panel("Reserved parking",p.x,.97f,p.y-.045f,.68f,.42f,parking);
            }
            // The light rope droops between the two signposts.
            var cableStart = new Vector3(parkingPoints[0].x,.45f,parkingPoints[0].y);
            var cableEnd = new Vector3(parkingPoints[1].x,.45f,parkingPoints[1].y);
            var cableMid = (cableStart+cableEnd)*.5f + Vector3.down*.23f;
            Beam("Parking barrier cable left",cableStart,cableMid,.025f,dark);
            Beam("Parking barrier cable right",cableMid,cableEnd,.025f,dark);
        }
    }
}
