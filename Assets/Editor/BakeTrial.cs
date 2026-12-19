using System;
using System.IO;
using System.Xml;
using UnityEngine;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;

public static partial class BakeNight {
    static void ConfigureTrial(){
        var android=NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android,"com.deadtable.mrmahjong.solo");
        PlayerSettings.bundleVersion="1.0.2";
#if TRIAL_OPENXR
        PlayerSettings.bundleVersion="1.0.1";
        OpenXRTrialSetup.Configure();
        PlayerSettings.Android.bundleVersionCode=5;
#elif TRIAL_OS5
        PlayerSettings.Android.bundleVersionCode=10;
#else
        PlayerSettings.Android.bundleVersionCode=11;
#endif
        PlayerSettings.Android.forceInternetPermission=false;
        PlayerSettings.Android.useCustomKeystore=false; // Re-sign after final verification, outside the editor.
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.development=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        var flat=Brand("Icon");
        var back=Brand("Background");
        var front=Brand("Foreground");
        foreach(var kind in PlayerSettings.GetSupportedIconKinds(android)){
            var slots=PlayerSettings.GetPlatformIcons(android,kind);
            foreach(var icon in slots){
                icon.SetTexture(icon.maxLayerCount>1?back:flat,0);
                if(icon.maxLayerCount>1)icon.SetTexture(front,1);
            }
            PlayerSettings.SetPlatformIcons(android,kind,slots);
        }
        if(GameObject.Find("Velvet room")||game.rack.Find("Rooms")||game.eye.backgroundColor.a!=0f||
            game.eye.clearFlags!=CameraClearFlags.SolidColor)throw new Exception("Unexpected trial environment");
        AssetDatabase.SaveAssets();
    }
    static Texture2D Brand(string stem){
        var path="Assets/Brand/"+stem+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.SaveAndReimport();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!tex||tex.width!=1024||tex.height!=1024)throw new Exception(path);
        return tex;
    }
    public static void Smoke(){
        Scene();
        ConfigureTrial();
        EditorSceneManager.OpenScene("Assets/NightTable.unity");
        var instance=UnityEngine.Object.FindObjectOfType<NightTable>();
        var smoke=typeof(NightTable).GetMethod("TrialSmoke");
        if(smoke==null)throw new Exception("TrialSmoke not synced");
        smoke.Invoke(instance,null);
        Debug.Log("MR_SOLO smoke passed");
    }
}

// This runs after the PICO plugin has finished generating its VR application
// and tracking metadata. Keep the compositor VST and input declarations.
public sealed class TrialManifest : IPostGenerateGradleAndroidProject {
    const string Android="http://schemas.android.com/apk/res/android";
    public int callbackOrder{get{return 11000;}}
    public void OnPostGenerateGradleAndroidProject(string path){
        var file=Path.Combine(path,"src/main/AndroidManifest.xml");
        var doc=new XmlDocument{XmlResolver=null};
        doc.Load(file);
        var root=doc.DocumentElement;
        bool hand=false,vst=false,controller=false,joints=false;
        foreach(XmlElement e in root.SelectNodes("uses-permission|uses-feature|application/meta-data")){
            var name=e.GetAttribute("name",Android);
            if(name=="com.picovr.permission.HAND_TRACKING")hand=true;
            if(name=="enable_vst"&&e.GetAttribute("value",Android)=="1")vst=true;
            if(name=="handtracking"&&e.GetAttribute("value",Android)=="1")joints=true;
            if(name=="controller"&&e.GetAttribute("value",Android)=="1")controller=true;
            if(name=="android.hardware.microphone"||name=="android.permission.INTERNET"||
               name=="android.permission.BLUETOOTH"||name=="android.permission.WRITE_SETTINGS"||
               name=="android.permission.RECORD_AUDIO"||name=="android.permission.MODIFY_AUDIO_SETTINGS"||
               name=="android.permission.ACCESS_NETWORK_STATE")e.ParentNode.RemoveChild(e);
        }
        if(!vst||!hand||!joints||!controller)throw new InvalidDataException("Missing VST, hand or controller declaration");
        root["application"].RemoveAttribute("requestLegacyExternalStorage",Android);
        doc.Save(file);
        InstallLauncherIcon(Path.GetFullPath(Path.Combine(path,"..","launcher","src","main")));
        Debug.Log("MR_SOLO VST, hands, controllers and launcher icon enabled");
    }
    // The launcher directory is regenerated for every Android export. Install
    // the verified pico-cli output there, retaining Unity's legacy mipmaps.
    static void InstallLauncherIcon(string main){
        var source=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Tools/SoloIcon/Spatial"));
        foreach(var asset in new[]{"drawable/icon_3d_layer_0.png","drawable/icon_3d_layer_1.png",
            "drawable/icon_3d_sdf_0.png","drawable/icon_3d_sdf_1.png","values/drawables_3d.xml",
            "mipmap-xxxhdpi/ic_spatial_launcher.png"}){
            var dest=Path.Combine(main,"res",asset);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Copy(Path.Combine(source,asset),dest,true);
        }
        string manifest=Path.Combine(main,"AndroidManifest.xml");
        var doc=new XmlDocument{XmlResolver=null};
        doc.Load(manifest);
        var app=doc.DocumentElement["application"];
#if !TRIAL_OS5
        app.SetAttribute("icon",Android,"@mipmap/ic_spatial_launcher");
        app.SetAttribute("roundIcon",Android,"@mipmap/ic_spatial_launcher");
#endif
        foreach(var type in new[]{"3d","sdf"}){
            var key="icon."+type+".list";
            XmlElement meta=null;
            foreach(XmlElement node in app.SelectNodes("meta-data"))
                if(node.GetAttribute("name",Android)==key)meta=node;
            if(meta==null){
                meta=doc.CreateElement("meta-data");
                app.AppendChild(meta);
            }
            meta.SetAttribute("name",Android,key);
            meta.SetAttribute("resource",Android,"@array/icon_"+type+"_list");
        }
        doc.Save(manifest);
    }
}
