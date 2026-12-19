#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
public static partial class BakeNight {
    static Dictionary<string,Mesh> shapes;
    static Dictionary<string,Material[]> swatches;
    static Dictionary<string,Material> colors;
    static string ReadStr(BinaryReader b){return new string(b.ReadChars(b.ReadInt32()));}
    static Vector3 XYZ(BinaryReader b){return new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());}
#if TABLE_SOLO
    static string DaylightFinish(string name,string original){
        switch(name){
            case "felt":return "2D8874";
            case "jade":return "277E6C";
            case "shell":return "445A59";
            case "trim":return "637775";
            case "carbon":return "2B3C43";
            case "enamel":return "26867E";
            default:return original;
        }
    }

    const int IrradianceSize=192;
    // The mill exports UV0 as a top projection in desk space. Only the fixed
    // rim of Top can shadow the baize here. The dome, slots, racks, hands and
    // tiles all remain independent of this bake as the table moves or scales.
    static float[] BakeBaizeLighting(){
        var top=shapes["Top"];
        var vertices=top.vertices;
        var frame=new List<int>();
        Bounds field=default;
        for(int i=0;i<top.subMeshCount;i++){
            int[] indices=top.GetTriangles(i);
            if(swatches["Top"][i]!=colors["felt"]){frame.AddRange(indices);continue;}
            field=new Bounds(vertices[indices[0]],Vector3.zero);
            foreach(int index in indices)field.Encapsulate(vertices[index]);
        }
        if(field.size.x<=0||field.size.z<=0||frame.Count==0)
            throw new System.InvalidOperationException("Missing baize or fixed table frame");

        var mesh=new Mesh{name="Bake rim",hideFlags=HideFlags.HideAndDontSave};
        var temp=new GameObject("Rim sampler"){hideFlags=HideFlags.HideAndDontSave};
        try{
            mesh.vertices=vertices;
            mesh.SetTriangles(frame,0);
            var rim=temp.AddComponent<MeshCollider>();
            rim.sharedMesh=mesh;
            Physics.SyncTransforms();
            // Cosine-weighted hemisphere for diffuse occlusion and a wide
            // disk around the key light for a short, feathered contact shade.
            const int samples=48;
            const float reach=.064f;
            var sky=new Vector3[samples];
            var disk=new Vector3[samples];
            for(int s=0;s<samples;s++){
                float t=(s+.5f)/samples,r=Mathf.Sqrt(t),angle=s*2.39996323f;
                float x=r*Mathf.Cos(angle),z=r*Mathf.Sin(angle);
                sky[s]=new Vector3(x,Mathf.Sqrt(1-t),z);
                disk[s]=DeskLightRotation*new Vector3(x*.55f,z*.55f,-1).normalized;
            }
            var map=new float[IrradianceSize*IrradianceSize];
            var edge=field.min;
            float darkest=1;
            for(int i=0;i<map.Length;i++){
                var p=new Vector3(edge.x+field.size.x*(i%IrradianceSize+.5f)/IrradianceSize,
                    field.max.y+.0003f,edge.z+field.size.z*(i/IrradianceSize+.5f)/IrradianceSize);
                float ambient=0,direct=0;
                for(int s=0;s<samples;s++){
                    if(rim.Raycast(new Ray(p,sky[s]),out var hit,reach)){
                        float weight=1-hit.distance/reach;
                        ambient+=weight*weight;
                    }
                    if(rim.Raycast(new Ray(p,disk[s]),out hit,reach))direct+=1-hit.distance/reach;
                }
                map[i]=Mathf.Max(.77f,1-(.34f*ambient+.15f*direct)/samples);
                darkest=Mathf.Min(darkest,map[i]);
            }
            float centre=map[map.Length/2+IrradianceSize/2];
            if(darkest>=.99f||centre<.99f)
                throw new System.InvalidOperationException("Unexpected rim occlusion on baize");
            Debug.Log($"MR_SOLO baked baize AO + soft light {IrradianceSize}x{IrradianceSize}, {samples*2} rays/texel, min={darkest:F3}, centre={centre:F3}");
            return map;
        }finally{
            Object.DestroyImmediate(temp);
            Object.DestroyImmediate(mesh);
        }
    }
    static void BindCloth(string name,float[] light){
        const int size=1024;
        var material=colors[name];
        var cloth=new Texture2D(size,size,TextureFormat.RGB24,true,false){wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
        var pixels=new Color32[size*size];
        var random=new System.Random(524);
        for(int i=0;i<pixels.Length;i++){
            float shade=1;
            if(light!=null){
                float u=Mathf.Clamp((i%size+.5f)*IrradianceSize/size-.5f,0,IrradianceSize-1);
                float v=Mathf.Clamp((i/size+.5f)*IrradianceSize/size-.5f,0,IrradianceSize-1);
                int x=Mathf.Min((int)u,IrradianceSize-2),y=Mathf.Min((int)v,IrradianceSize-2);
                int a=y*IrradianceSize+x,b=a+IrradianceSize;
                shade=Mathf.Lerp(Mathf.Lerp(light[a],light[a+1],u-x),Mathf.Lerp(light[b],light[b+1],u-x),v-y);
            }
            // Store irradiance in sRGB in the existing albedo texture. No
            // extra sampler, lightmap UVs or per-frame lighting pass required.
            float grain=.925f+.075f*(float)random.NextDouble();
            byte l=(byte)Mathf.RoundToInt(255*Mathf.LinearToGammaSpace(shade*grain));
            pixels[i]=new Color32(l,l,l,255);
        }
        cloth.SetPixels32(pixels);cloth.Apply();cloth.Compress(true);
        AssetDatabase.CreateAsset(cloth,dir+name+"Grain.asset");
        material.mainTexture=cloth;
        if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",cloth);
        EditorUtility.SetDirty(material);
    }
#endif
    static void ImportWorkshop(){
        shapes=new Dictionary<string,Mesh>();swatches=new Dictionary<string,Material[]>();colors=new Dictionary<string,Material>();
        using(var b=new BinaryReader(File.OpenRead("Assets/Ivory/Joinery.bytes"))){
            int count=b.ReadInt32();
            for(int k=0;k<count;k++){
                string name=ReadStr(b),rgb=ReadStr(b);
#if TABLE_SOLO
                rgb=DaylightFinish(name,rgb);
#endif
                float gloss=b.ReadSingle(),metal=b.ReadSingle()*.49f;
#if TABLE_SOLO
                if(name=="trim"||name=="shell"||name=="carbon")gloss=Mathf.Min(.26f,gloss);
#endif
                var m=Paint("Mill_"+name,rgb,gloss,metal);
                if(name=="led"||name=="light"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",m.color*.66f);}
#if !TABLE_SOLO
                if(name=="felt"||name=="jade"){
                    var cloth=new Texture2D(1024,1024,TextureFormat.RGB24,true);
                    var px=new Color32[1024*1024];var rng=new System.Random(524);
                    for(int j=0;j<px.Length;j++){
                        float x=(j%1024-512)/512f,y=(j/1024-512)/512f;
                        float r=Mathf.Sqrt(x*x+y*y),q=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                        float shade=1-.15f*(x*x+y*y)-.32f*Mathf.Pow(q,16)-.2f*Mathf.Exp(-r*r*19);
                        float grain=(float)rng.NextDouble()*.16f-.08f;
                        byte s=(byte)Mathf.Clamp(244*(shade+grain),0,255);
                        px[j]=new Color32(s,s,s,255);
                    }
                    cloth.SetPixels32(px);cloth.Apply();cloth.anisoLevel=4;cloth.Compress(true);
                    AssetDatabase.CreateAsset(cloth,dir+name+"Grain.asset");m.mainTexture=cloth;
                    if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",cloth);
                }
#endif
                colors.Add(name,m);
            }
            count=b.ReadInt32();
            for(int k=0;k<count;k++){
                string name=ReadStr(b);int n=b.ReadInt32(),sets=b.ReadInt32();
                var pos=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
                for(int j=0;j<n;j++){pos[j]=XYZ(b);normals[j]=XYZ(b);uv[j]=new Vector2(b.ReadSingle(),b.ReadSingle());}
                var mesh=new Mesh{name=name,indexFormat=n>65000?IndexFormat.UInt32:IndexFormat.UInt16,vertices=pos,normals=normals,uv=uv,subMeshCount=sets};
                var mats=new Material[sets];
                for(int i=0;i<sets;i++){
                    mats[i]=colors[ReadStr(b)];
                    int[] tri=new int[b.ReadInt32()];
                    for(int j=0;j<tri.Length;j++)tri[j]=b.ReadInt32();
                    mesh.SetTriangles(tri,i);
                }
                mesh.RecalculateBounds();shapes.Add(name,mesh);swatches.Add(name,mats);
                AssetDatabase.CreateAsset(mesh,dir+"Mill_"+name+".asset");
            }
            if(b.BaseStream.Position!=b.BaseStream.Length)throw new System.Exception("Invalid workshop export");
        }
#if TABLE_SOLO
        BindCloth("felt",BakeBaizeLighting());
        BindCloth("jade",null);
#endif
    }
    static Transform Part(Transform p,string name,float x=0,float y=0,float z=0,bool hit=false){
        var tr=Node(p,name,x,y,z);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=shapes[name];
        tr.gameObject.AddComponent<MeshRenderer>().sharedMaterials=swatches[name];
        if(hit){
            var box=tr.gameObject.AddComponent<BoxCollider>();box.center=shapes[name].bounds.center;
            box.size=Vector3.Max(shapes[name].bounds.size,new Vector3(.023f,.018f,.026f));
        }
        return tr;
    }
    static void Machine(Transform desk){
        ImportWorkshop();
        Part(desk,"Cabinet");
#if TABLE_SOLO
        // The frame casts baked shadows only, but still receives tile shadows.
        Part(desk,"Top").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
#else
        Part(desk,"Top");
#endif
#if TABLE_VRC
        Part(desk,"Dome");
#else
        game.dome=Part(desk,"Dome");
#endif
        var physical=Node(desk,"Collision",0,-.057f,0).gameObject.AddComponent<BoxCollider>();
        physical.size=new Vector3(.94f,.115f,.94f);
        for(int i=0;i<4;i++){
            Part(desk,"inner"+i);Part(desk,"outer"+i);
        }
    }
    [System.Serializable] sealed class Place {public int x,z,labelX,labelZ;}
    [System.Serializable] sealed class TrayPlan {
        public int x,z,top,width,depth;
        public Place[] places;
    }
    static void Props(Transform rack){
        // Layout coordinates and mesh are exported from the same millimetre drawing.
        var plan=JsonUtility.FromJson<TrayPlan>(File.ReadAllText("Assets/Ivory/TrayLayout.json"));
        if(plan.places.Length!=11 || Mathf.Abs(shapes["Tray"].bounds.size.z-plan.depth*.001f)>.0005f ||
            Mathf.Abs(shapes["Tray"].bounds.size.x-plan.width*.001f)>.0005f)
            throw new System.Exception("Tray model does not match the layout");
        for(int sign=-1;sign<=1;sign+=2)Part(rack,"Tray",sign*plan.x*.001f,0,plan.z*.001f);
        game.oracle=Part(rack,"Oracle",.319f,.041f,-.421f,true);
        game.slide=Part(game.oracle,"Slide",0,0,0,true);
        game.seal=Letter(game.oracle,"",-.019f,.0142f,0,.032f,90,true);
        game.lensSpot=Node(game.oracle,"Seal",-.007f,.022f,0);
        game.resultDot=Disc(game.oracle,colors["led"],-.019f,.014f,0,.041f,.0001f);
#if TABLE_VRC
        game.stock=new UnityEngine.UI.Text[10];
#else
        game.stock=new TextMesh[10];
#endif
        game.props=new Transform[11];
        int[] ids={4,1,10,0,2,3,5,6,7,8,9};
        for(int k=0;k<ids.Length;k++){
            int i=ids[k];var at=plan.places[i];
            float scale=i==1||i==4||i==10?1f:.79f;
            float height=plan.top*.001f-shapes["P"+i].bounds.min.y*scale;
            var t=Part(rack,"P"+i,at.x*.001f,height,at.z*.001f,true);
            game.props[k]=t;t.localScale=Vector3.one*scale;
            if(i==10)continue;
            bool wide=i==1||i==4;
            float size=i==1?.0119f:wide?.0138f:i==3?.0102f:.0117f;
            game.stock[i]=Letter(rack,"",at.labelX*.001f,(plan.top+2.5f)*.001f,at.labelZ*.001f,size,74,true);
        }
        game.lens=Node(game.props[3],"Focus",0,0,.015f);
        var smoke=game.props[0];var bottle=game.props[1];var lighter=game.props[2];
        smoke.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        var glow=Paint("Coal","FF4612",.12f);
        glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(2.1f,.145f,.009f));
        game.ember=Shape(smoke,"Ember",glow,0,0,.049f,.0109f,.0109f,.012f,false,PrimitiveType.Sphere);
        var ash=Shape(game.ember,"Ash",colors["trim"],0,0,.34f,.92f,.92f,.58f,false,PrimitiveType.Sphere);
        ash.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        game.basePoint=Node(bottle,"Contact",0,-.083f,0);
        game.wick=Node(lighter,"Spark",0,.05f,0);
        game.flame=Shape(game.wick,"Flame",colors["light"],0,.004f,0,.013f,.028f,.013f,false,PrimitiveType.Sphere);
        Shape(game.wick,"Core",cream,0,.003f,-.004f,.009f,.019f,.009f,false,PrimitiveType.Sphere).SetParent(game.flame,true);
        game.shards=new Transform[12];
        for(int i=0;i<12;i++)game.shards[i]=Shape(rack,"Shard",i%4==0?gold:glass,0,0,0,.008f,.019f,.004f);
        game.flame.gameObject.SetActive(false);game.ember.gameObject.SetActive(false);
        foreach(var t in game.shards)t.gameObject.SetActive(false);
    }
    static void Controls(Transform rack){
        for(int i=0;i<8;i++){
            float x=i<6?(i-2.5f)*.087f:(i==6?-.321f:.2175f);
            var key=Part(rack,"Keys",x,.025f,-.423f,true);
            var materials=key.GetComponent<Renderer>().sharedMaterials;
            if(i==0||i==5)for(int j=0;j<materials.Length;j++)if(materials[j]==colors["shell"])materials[j]=colors[i==0?"enamel":"brick"];
            key.GetComponent<Renderer>().sharedMaterials=materials;
            game.keys[i]=key;game.labels[i]=Letter(rack,"",x,.032f,-.423f,.0178f,90,true);
        }
        Part(rack,"Plate",0,.01f,.182f);
        game.heading=Letter(rack,"",0,.017f,.208f,.019f);
        game.status=Letter(rack,"",0,.017f,.181f,.026f,90,true);
        game.other=Letter(rack,"",0,.017f,.15f,.016f);
        game.tip=Letter(rack,"",0,.004f,-.271f,.017f,90,true);
        game.showcase=new Transform[13];
        int[] values={0,1,2,3,4,5,6,7,8,27,28,32,33};
        for(int i=0;i<13;i++){
            var tr=Tile(rack,(i-6)*.029f,.021f,.312f,32,false);
            tr.GetComponent<MeshFilter>().sharedMesh=game.faces[values[i]];
            game.showcase[i]=tr;
        }
        game.curtain=new Transform[17];
        for(int i=0;i<17;i++){
            var back=Tile(rack,(i-8)*.0267f,.021f,.316f,180,false);
            back.GetComponent<MeshFilter>().sharedMesh=game.faces[31];
            game.curtain[i]=back;
        }
        var banner=Node(rack,"Attract",0,.026f,-.292f);
        var name=Part(banner,"Plate");name.localScale=new Vector3(.93f,1,1.48f);
#if TABLE_PICO
        Letter(banner,"开始人机",0,.007f,.018f,.046f,90,true);
        Letter(banner,"A   /   X",0,.007f,-.031f,.019f);
        game.hover=new Transform[2];
        for(int h=0;h<2;h++)game.hover[h]=Shape(rack,"Touch feedback",colors["led"],0,0,0,.05f,.003f,.006f);
#else
        Letter(banner,GameTitle,0,.007f,0,.041f,90,true);
        
#endif
        game.banner=banner;
        Props(rack);
    }
}
