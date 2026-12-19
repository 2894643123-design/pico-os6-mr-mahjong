#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using System.IO;
using UnityEditor.Media;
using UnityEngine;

public partial class NightTable {
    // Opt in only for a dedicated editor run. Each lesson is sampled once
    // at its own clock, independently of the machine's rendering speed.
    public void TrialFilm(){
        if(System.Environment.GetEnvironmentVariable("MR_TUTORIAL_FILM")!="1")return;
        if(!school||schoolGroup>=0||lessonId!=-1)
            throw new System.InvalidOperationException("MR_FILM requires the tutorial index.");
        bool closeUp=System.Environment.GetEnvironmentVariable("MR_TUTORIAL_WAITS")=="1";
        int width=closeUp?1440:960,height=closeUp?1008:672,fps=closeUp?30:18;
        string folder=Path.GetFullPath("../../Output/MR-Preview");
        Directory.CreateDirectory(folder);
        string output=Path.Combine(folder,closeUp?"复合听牌.mp4":"麻将教程.mp4");
        string working=Path.Combine(folder,"tutorial-"+System.Guid.NewGuid().ToString("N")+".mp4");
        var track=new VideoTrackAttributes{
            width=(uint)width,height=(uint)height,frameRate=new MediaRational(fps,1),
            includeAlpha=false,bitRateMode=UnityEditor.VideoBitrateMode.High
        };
        var oldActive=RenderTexture.active;
        var oldTarget=eye.targetTexture;
        var oldEyes=eye.stereoTargetEye;
        var oldPosition=eye.transform.localPosition;
        var oldRotation=eye.transform.localRotation;
        float oldFov=eye.fieldOfView,oldStart=lessonStart;
        int oldGroup=schoolGroup,oldLesson=lessonId;
        var oldColors=new Color[labels.Length];
        for(int i=0;i<labels.Length;i++)oldColors[i]=labels[i].color;
        RenderTexture target=null;
        Texture2D framePixels=null;
        int written=0;
        try{
            target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            framePixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var area=new Rect(0,0,width,height);
            eye.stereoTargetEye=StereoTargetEyeMask.None;
            eye.targetTexture=target;
            using(var encoder=new MediaEncoder(working,track)){
                for(int g=0;g<units.Length;g++){
                    schoolGroup=g;
                    foreach(int id in units[g]){
                        if(closeUp&&id!=15)continue;
                        SetLesson(id);
                        Draw();
                        // The alignment gesture reaches past both near corners.
                        // Pull back for this lesson so both wrists stay in view.
                        eye.transform.position=rack.TransformPoint(0,id==0?.57f:.46f,-.615f);
                        eye.transform.LookAt(rack.TransformPoint(0,.042f,-.202f),rack.up);
                        eye.fieldOfView=id==0?63:57;
                        if(closeUp){
                            eye.transform.position=rack.TransformPoint(0,.44f,-.60f);
                            eye.transform.LookAt(rack.TransformPoint(0,.042f,-.171f),rack.up);
                            eye.fieldOfView=60;
                        }
                        int count=Mathf.CeilToInt(lessonLengths[id]*fps);
                        Debug.Log("MR_FILM "+departments[g]+" / "+lessons[id]+"  "+count+" frames");
                        for(int f=0;f<count;f++){
                            ShowLesson(f/(float)fps);
                            eye.Render();
                            RenderTexture.active=target;
                            framePixels.ReadPixels(area,0,0,false);
                            framePixels.Apply(false,false);
                            RenderTexture.active=oldActive;
                            if(!encoder.AddFrame(framePixels))
                                throw new System.InvalidOperationException("H.264 rejected frame "+f+" in "+lessons[id]);
                            written++;
                        }
                    }
                }
            }
            if(written==0||!File.Exists(working)||new FileInfo(working).Length<1024)
                throw new System.IO.IOException("The editor produced no MP4. Check H.264 encoder availability.");
            // Publish only after Dispose has flushed the MP4 index.
            if(File.Exists(output))File.Replace(working,output,null);
            else File.Move(working,output);
            Debug.Log("MR_FILM complete "+written+" frames at "+fps+" fps  "+output);
        }catch(System.Exception ex){
            throw new System.InvalidOperationException(
                "MR_FILM could not export the tutorial MP4 at frame "+written+
                ". Check editor H.264 support, graphics and output folder. "+ex.Message,ex);
        }finally{
            eye.targetTexture=oldTarget;
            eye.stereoTargetEye=oldEyes;
            eye.fieldOfView=oldFov;
            eye.transform.localPosition=oldPosition;
            eye.transform.localRotation=oldRotation;
            RenderTexture.active=oldActive;
            if(target)RenderTexture.ReleaseTemporary(target);
            if(framePixels)DestroyImmediate(framePixels);
            schoolGroup=oldGroup;
            lessonStart=oldStart;
            SetLesson(oldLesson);
            Draw();
            for(int i=0;i<labels.Length;i++)labels[i].color=oldColors[i];
            if(File.Exists(working))File.Delete(working);
        }
    }
}
#endif
