#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
#if TABLE_VRC
using VRC.SDK3.Components;
using UdonSharpEditor;
using UdonSharp;
#endif
public static partial class BakeNight {
#if TABLE_SOLO
    const string GameTitle="MR麻将单机试玩版";
#else
    const string GameTitle="VR麻将";
#endif
    static NightTable game;
    static Font font;
#if !TABLE_VRC
    static Material surfaceType;
#endif
    static string dir="Assets/NightGenerated/";
    static Material ivory,felt,gold,coal,oak,cream,ruby,teal,glass;
    static Shader lit;
#if TABLE_SOLO
    // Use the same table-local key for the cloth bake and moving pieces.
    static readonly Quaternion DeskLightRotation=Quaternion.Euler(64,-28,0);
#endif
#if !TABLE_SOLO
    static GameObject room;
#endif
    static Transform Node(Transform p,string title,float x,float y,float z){
        var t=new GameObject(title).transform;t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);return t;
    }
    static Material Paint(string name,string color,float smooth=.3f,float metal=0){
        var m=new Material(lit);Color c;ColorUtility.TryParseHtmlString("#"+color,out c);m.color=c;
        m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",smooth);m.SetFloat("_Smoothness",smooth);
        AssetDatabase.CreateAsset(m,dir+name+".mat");return m;
    }
    static Transform Shape(Transform p,string title,Material m,float x,float y,float z,float w,float h,float d,bool collider=false,PrimitiveType type=PrimitiveType.Cube){
        var go=GameObject.CreatePrimitive(type);go.name=title;
        var t=go.transform;t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
        go.GetComponent<Renderer>().sharedMaterial=m;
        if(!collider)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return t;
    }
    static Transform Disc(Transform p,Material m,float x,float y,float z,float w,float h){
        return Shape(p,"Turned",m,x,y,z,w,h*.5f,w,false,PrimitiveType.Cylinder);
    }
#if TABLE_VRC
    static UnityEngine.UI.Text Letter(Transform p,string body,float x,float y,float z,float h,float tilt=90,bool bright=false){
        var t=new GameObject("Inscription",typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
        t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);t.localEulerAngles=new Vector3(tilt,0,0);
        t.localScale=Vector3.one*(h/64f);t.sizeDelta=new Vector2(1500,96);
        var canvas=t.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        var label=new GameObject("Legend",typeof(RectTransform),typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
        label.rectTransform.SetParent(t,false);label.rectTransform.sizeDelta=t.sizeDelta;
        label.font=font;label.fontSize=64;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Overflow;
        label.color=bright?new Color(1,.94f,.75f):new Color(.94f,.72f,.39f);
        label.text=body;return label;
    }
#else
    static TextMesh Letter(Transform p,string body,float x,float y,float z,float h,float tilt=90,bool bright=false){
        var t=Node(p,"Inscription",x,y,z);t.localEulerAngles=new Vector3(tilt,0,0);
        var label=t.gameObject.AddComponent<TextMesh>();label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.font=font;label.fontSize=64;label.characterSize=h/6.4f;label.text=body;
        label.color=bright?new Color(1,.94f,.75f):new Color(.94f,.72f,.39f);
        label.GetComponent<MeshRenderer>().sharedMaterial=surfaceType;return label;
    }
#endif
    static Texture2D Map(string name,bool linear,bool normal){
        string path="Assets/Ivory/"+name+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=!linear;imp.maxTextureSize=normal?2048:4096;
        imp.wrapMode=TextureWrapMode.Clamp;imp.anisoLevel=4;imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Mesh[] Tiles(){
#if TABLE_SOLO
        var result=new Mesh[39];
#else
        var result=new Mesh[35];
#endif
        using(var b=new BinaryReader(File.OpenRead("Assets/Ivory/Ivory.bytes"))){
            for(int i=0;i<34;i++){
                int n=b.ReadInt32(),count=b.ReadInt32();
                var pos=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var tri=new int[count];
                for(int j=0;j<n;j++){
                    pos[j]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    normals[j]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    uv[j]=new Vector2(b.ReadSingle(),b.ReadSingle());
                }
                for(int j=0;j<count;j++)tri[j]=b.ReadUInt16();
                var mesh=new Mesh{name="Ivory"+i,vertices=pos,normals=normals,uv=uv,triangles=tri};
                mesh.RecalculateTangents();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,dir+"Tile"+i+".asset");result[i]=mesh;
            }
        }
        var wild=UnityEngine.Object.Instantiate(result[31]);var coords=wild.uv;
        for(int i=0;i<coords.Length;i++)if(wild.normals[i].z<-.98f)coords[i]=new Vector2(.8333f+wild.vertices[i].x*2.94f,.887f+wild.vertices[i].y*3.07f);
        wild.uv=coords;wild.name="Wild";AssetDatabase.CreateAsset(wild,dir+"Wild.asset");result[34]=wild;
#if TABLE_SOLO
        // Match the world atlas indices, leaving joker slot 35 reserved.
        result[35]=wild;
        for(int suit=0;suit<3;suit++){
            var red=UnityEngine.Object.Instantiate(result[31]);
            var uv=red.uv;
            var center=new Vector2((suit==2?7.5f:8.5f)/9f,suit==1?.725f:.564f);
            for(int i=0;i<uv.Length;i++)
                if(uv[i].x>=4f/9&&uv[i].x<=5f/9&&uv[i].y>=.484f&&uv[i].y<=.645f)
                    uv[i]+=center-new Vector2(.5004f,.5642f);
            red.uv=uv;red.name="RedFive"+suit;
            AssetDatabase.CreateAsset(red,dir+"Tile"+(36+suit)+".asset");
            result[36+suit]=red;
        }
#endif
        return result;
    }
    static Transform Tile(Transform p,float x,float y,float z,float tilt,bool pickup){
        var t=Node(p,"Tile",x,y,z);t.localEulerAngles=new Vector3(tilt,0,0);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=game.faces[0];
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ivory;
        t.localScale=Vector3.one*.8125f;
        if(pickup)t.gameObject.AddComponent<BoxCollider>().size=new Vector3(.033f,.046f,.024f);
        return t;
    }
    static void Materials(){
#if TABLE_PICO
        lit=Shader.Find("Standard");
#else
        lit=Shader.Find("Standard");
#endif
        font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Ivory/Night.ttf");
        if(lit==null||font==null)throw new Exception("Missing table assets");
#if !TABLE_VRC
        surfaceType=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Ivory/SurfaceType.shader"));
        surfaceType.mainTexture=font.material.mainTexture;
        AssetDatabase.CreateAsset(surfaceType,dir+"Lettering.mat");
#endif
#if TABLE_SOLO
        ivory=Paint("Bone","F4EFE3",.27f);
#else
        ivory=Paint("Bone","FFFAEB",.44f);
#endif
        var main=Map("tiles_test_v2.1",false,false);
        ivory.mainTexture=main;
        if(ivory.HasProperty("_BaseMap"))ivory.SetTexture("_BaseMap",main);
        ivory.SetTexture("_BumpMap",Map("tile_nom_v2",true,true));ivory.SetFloat("_BumpScale",.52f);ivory.EnableKeyword("_NORMALMAP");
        ivory.SetTexture("_ParallaxMap",Map("-displacement",true,false));ivory.SetFloat("_Parallax",.005f);ivory.EnableKeyword("_PARALLAXMAP");
        felt=Paint("Jade","10534D",.08f);oak=Paint("Rosewood","512524",.46f);
        gold=Paint("Champagne","DDA25C",.63f,.5f);cream=Paint("Paper","FFF2CC");
        coal=Paint("Lacquer","10222B",.5f);ruby=Paint("Cinnabar","B53629");
        teal=Paint("Turquoise","128B7E");glass=Paint("Bottle","146145",.76f,.15f);
    }
    static void Furniture(Transform desk){
        Machine(desk);
#if !TABLE_SOLO
        room=Node(null,"Velvet room",0,0,0).gameObject;
        var root=room.transform;
        Shape(root,"Floor",colors["floor"],0,-.05f,0,7,.1f,7,true);
        for(int k=0;k<4;k++){
            Transform wall=Node(root,"Screen",0,0,0);wall.localEulerAngles=new Vector3(0,90*k,0);
            Shape(wall,"Velvet",oak,0,1.65f,3.35f,6.8f,3.3f,.12f,true);
            for(int i=-6;i<=6;i++){
                Shape(wall,"Panel",coal,i*.515f,1.6f,3.26f,.48f,3.17f,.065f);
                Shape(wall,"Lattice",gold,i*.515f+.22f,1.6f,3.21f,.008f,3.1f,.01f);
            }
            for(int sign=-1;sign<=1;sign+=2){
                var lamp=Node(wall,"Lantern",sign*1.28f,1.65f,2.92f);
                Disc(lamp,colors["light"],0,0,0,.21f,.57f);
                for(int j=-3;j<=3;j++)Disc(lamp,gold,0,j*.095f,0,.217f,.009f);
            }
            Letter(wall,GameTitle,0,1.8f,3.1f,.19f,0);
        }
        Shape(root,"Ceiling",coal,0,3.32f,0,7,.08f,7).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
#endif
        RenderSettings.ambientMode=AmbientMode.Flat;
#if TABLE_SOLO
        var light=Node(desk,"Table light",0,2,0).gameObject.AddComponent<Light>();
        light.type=LightType.Directional;
        light.transform.localRotation=DeskLightRotation;
        light.color=new Color(1,.972f,.935f);
        NightTracking.SetDeskLight(light,1);
#if TRIAL_SPACEPRO
        light.shadows=LightShadows.Hard;
        light.shadowStrength=.54f;
        light.shadowBias=.09f;
        light.shadowNormalBias=.18f;
        light.shadowCustomResolution=2048;
        QualitySettings.shadowDistance=2.2f;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowProjection=ShadowProjection.StableFit;
        QualitySettings.shadowCascades=1;
#else
        light.shadows=LightShadows.Soft;
        light.shadowStrength=.38f;
        light.shadowBias=.03f;
        light.shadowNormalBias=.12f;
        light.shadowCustomResolution=1024;
#endif
#else
        RenderSettings.ambientLight=new Color(.275f,.29f,.32f);
        var light=Node(null,"Amber",0,2,0).gameObject.AddComponent<Light>();light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(62,-25,0);light.intensity=.62f;light.shadows=LightShadows.Soft;light.shadowStrength=.81f;light.shadowBias=.025f;light.shadowNormalBias=.15f;QualitySettings.shadowDistance=7;QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.High;light.color=new Color(1,.935f,.85f);
#endif
    }
    static void Layout(){
        var desk=Node(null,"Night Table",0,.74f,0);game.desk=desk;Furniture(desk);
        var rack=Node(desk,"Private",0,0,0);game.rack=rack;
        game.faces=Tiles();game.pieces=new Transform[34];game.river=new Transform[34];game.locked=new Transform[26];
        game.keys=new Transform[8];game.chips=new Transform[12];
#if TABLE_VRC
        game.labels=new UnityEngine.UI.Text[8];
#else
        game.labels=new TextMesh[8];
#endif
        game.frame=Part(rack,"HandRack",0,0,-.337f);
        var bounds=game.frame.gameObject.AddComponent<BoxCollider>();
        bounds.size=new Vector3(.46f,.007f,.055f);bounds.center=new Vector3(0,.005f,0);
        foreach(int sign in new[]{1}){
            var wall=game.frame.gameObject.AddComponent<BoxCollider>();
            wall.size=new Vector3(.44f,.016f,.004f);wall.center=new Vector3(0,wall.size.y*.5f,sign*.024f);
        }
        game.guides=new Transform[34];game.targets=new Transform[2];
        for(int h=0;h<2;h++)game.targets[h]=Shape(rack,"Landing",colors["led"],0,0,0,.026f,.0014f,.037f);
        for(int i=0;i<34;i++){
            float x=(i%17-8)*.0285f,z=-.219f+i/17*.064f;
            game.pieces[i]=Tile(rack,x,.017f+i/17*.003f,z,65,true);
            game.guides[i]=Shape(rack,"Guide",colors["led"],x,.003f,z-.026f,.018f,.001f,.003f);
        }
        for(int p=0;p<2;p++){
            Transform side=Node(desk,"Seat "+p,0,0,0);side.localEulerAngles=new Vector3(0,180*p,0);
            for(int i=0;i<17;i++)game.river[17*p+i]=Tile(side,(i%6-2.5f)*.0225f,.009f,-.027f-(i/6)*.033f,90,false);
            for(int i=0;i<17;i++)game.river[17*p+i].localScale=Vector3.one*.67f;
            for(int i=0;i<13;i++)game.locked[13*p+i]=Tile(side,(i-6)*.03f,.0303f,-.337f,37,false);

            for(int i=0;i<6;i++)game.chips[p*6+i]=Disc(side,ruby,-.247f+i*.026f,.004f,-.026f,.016f,.005f);
        }
        Controls(rack);game.sound=desk.gameObject.AddComponent<AudioSource>();game.sound.playOnAwake=false;
        game.sound.volume=.72f;
        game.clips=new AudioClip[18];
        for(int i=0;i<game.clips.Length;i++){
            var path="Assets/Ivory/Sound"+i+".wav";
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            var set=importer.defaultSampleSettings;set.loadType=AudioClipLoadType.DecompressOnLoad;set.compressionFormat=AudioCompressionFormat.PCM;
            importer.defaultSampleSettings=set;importer.SaveAndReimport();
            game.clips[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if(!game.clips[i])throw new Exception("Missing "+path);
        }
        game.taps=new AudioSource[6];
        for(int i=0;i<6;i++){
            var s=Node(rack,"Tile contact",0,0,0).gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;s.spatialBlend=.75f;s.minDistance=.52f;s.maxDistance=3;s.dopplerLevel=0;
            game.taps[i]=s;
        }
#if TABLE_VRC
        var descriptor=Node(null,"Night Court",0,0,0).gameObject.AddComponent<VRCSceneDescriptor>();
        descriptor.spawns=new[]{Node(null,"East",0,0,-.91f),Node(null,"South",0,0,.91f)};
        descriptor.spawns[1].rotation=Quaternion.Euler(0,180,0);
        game.rules=Node(null,"Dealer",0,0,0).gameObject.AddUdonSharpComponent<NightRules>();
        game.inspector=Node(null,"Local scoring",0,0,0).gameObject.AddUdonSharpComponent<NightRules>();
        game.boxes=new NightSeat[2];
        for(int i=0;i<2;i++){
            var relay=Node(null,"Seat "+i,0,0,0).gameObject.AddUdonSharpComponent<NightSeat>();relay.table=game;
            UdonSharpEditorUtility.CopyProxyToUdon(relay);game.boxes[i]=relay;
        }
        UdonSharpEditorUtility.CopyProxyToUdon(game);
#else
        SalonFurniture();
        var rig=Node(null,"Tracking",0,0,0);
        var cam=Node(rig,"Head",0,1.45f,-.708f);cam.gameObject.tag="MainCamera";
        game.eye=cam.gameObject.AddComponent<Camera>();game.eye.nearClipPlane=.025f;
        cam.LookAt(new Vector3(0,.74f,-.107f));game.eye.fieldOfView=48;
        cam.gameObject.AddComponent<AudioListener>();
#if TABLE_PICO
        cam.localPosition=Vector3.zero;cam.localRotation=Quaternion.identity;
        var tracked=cam.gameObject.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        tracked.ignoreTrackingState=true;
        tracked.positionInput=new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction("head",binding:"<XRHMD>/centerEyePosition"));
        tracked.rotationInput=new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction("look",binding:"<XRHMD>/centerEyeRotation"));
        rig.gameObject.AddComponent<ByteDance.PICO.XR.PXR_Manager>();
        var tracking=rig.gameObject.AddComponent<NightTracking>();tracking.eye=game.eye;tracking.desk=desk;
#if TABLE_SOLO
        game.eye.clearFlags=CameraClearFlags.SolidColor;
        game.eye.backgroundColor=Color.clear;
        // Preserve the alpha channel required by the MR compositor.
        game.eye.allowHDR=false;
#if TRIAL_SPACEPRO
        rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>().useRecommendedAntiAliasingLevel=false;
        game.eye.allowMSAA=true;
#else
        game.eye.allowMSAA=false;
#endif
        game.eye.allowDynamicResolution=false;
        game.eye.farClipPlane=5f;
#else
        tracking.room=room;
#endif
        tracking.cursors=new Transform[2];game.tracking=tracking;
        for(int i=0;i<2;i++)tracking.cursors[i]=Shape(rig,"Finger",gold,0,0,0,.012f,.012f,.012f,false,PrimitiveType.Sphere);
#else
        game.gameObject.AddComponent<NightProof>();
#endif
#endif
    }
    [MenuItem(GameTitle+"/生成牌桌场景")]
    public static void Scene(){
        PlayerSettings.productName=GameTitle;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Directory.CreateDirectory(dir);AssetDatabase.Refresh();Materials();
        var root=Node(null,"Match",0,0,0).gameObject;
#if TABLE_VRC
        foreach(string name in new[]{"NightRules","NightSeat","NightTable"}){
            var script=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/"+name+".cs");
            if(UdonSharpProgramAsset.GetProgramAssetForClass(script.GetClass())==null){
                var program=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
                program.sourceCsScript=script;program.ScriptVersion=UdonSharpProgramVersion.V1SerializationUpdate;AssetDatabase.CreateAsset(program,"Assets/"+name+".asset");
            }
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
        AssetDatabase.SaveAssets();
        game=root.AddUdonSharpComponent<NightTable>();
#else
        game=root.AddComponent<NightTable>();
#endif
        Layout();
        if(!EditorSceneManager.SaveScene(root.scene,"Assets/NightTable.unity"))throw new Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/NightTable.unity",true)};
        AssetDatabase.SaveAssets();Debug.Log("NIGHT_TABLE_READY");
    }
    public static void Build(){
        Scene();
#if TABLE_VRC
        Debug.Log("World ready for SDK");
#else
        PlayerSettings.companyName="Night Court";PlayerSettings.bundleVersion="1.3.1";
#if TABLE_PICO
#if TABLE_SOLO
        ConfigureTrial();
#else
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.deadtable.night");
        PlayerSettings.Android.bundleVersionCode=6;
        PlayerSettings.Android.forceInternetPermission=true;
#endif
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        var target=BuildTarget.Android;
#if TABLE_SOLO
        var path="TempBuild/MahjongTrial.apk";
#else
        var path="../../Output/"+GameTitle+".apk";
#endif
#else
        PlayerSettings.runInBackground=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
        var target=BuildTarget.StandaloneWindows64;var path="../Output/Desk/"+GameTitle+".exe";
#endif
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/NightTable.unity"},path,target,BuildOptions.None);
        Debug.Log("NIGHT_BUILD "+report.summary.result+" "+report.summary.totalErrors+" errors");
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
#endif
    }
}
