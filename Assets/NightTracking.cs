#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_PICO
using System.Collections.Generic;
using ByteDance.PICO.XR;
#if TRIAL_OPENXR
using ByteDance.PICO.OpenXR;
#endif
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

public class NightTracking : MonoBehaviour {
    public Camera eye;
    public Transform desk;
    public Transform[] cursors;
#if !TABLE_SOLO
    public GameObject room;
#endif
    public Vector3[] points=new Vector3[2];
    // World-space grasp point, index for pokes, and palm/grip for the hand pose.
    public Vector3[] indexTips=new Vector3[2],thumbTips=new Vector3[2],palms=new Vector3[2];
    public bool[] fingers=new bool[2];
    public Quaternion[] angles=new Quaternion[2];
    public bool[] began=new bool[2],ended=new bool[2],action=new bool[2];
    bool[] down=new bool[2];
    public bool[] pinching=new bool[2];
    bool[] seenHand=new bool[2],seenPad=new bool[2];
    readonly SalonGlove[] gloves=new SalonGlove[2];
    readonly float[] curl=new float[2];
    bool initialized;
    public bool startKey,resetKey,calibrating,calibrated;
    public bool[] valid=new bool[2], triggerDown=new bool[2];
    bool[] lastPrimary=new bool[2],lastSecondary=new bool[2],lastTrigger=new bool[2],padMode=new bool[2];
    float deadline;
    public void Recover(){
        placed=false;locating=false;calibrating=false;hold=0;
#if TABLE_SOLO
        manualSeat=false;
        ResetPlacement();
        if(Application.isPlaying)desk.gameObject.SetActive(false);
#endif
        ClearInput();
    }
    void ClearInput(){
        for(int i=0;i<2;i++){
            down[i]=began[i]=ended[i]=valid[i]=fingers[i]=pinching[i]=padMode[i]=false;
            gloves[i]?.Hide();
            if(cursors!=null&&cursors.Length>i&&cursors[i])cursors[i].gameObject.SetActive(false);
        }
    }
    void OnApplicationFocus(bool focus){
        if(!focus)ClearInput();
#if TABLE_SOLO
        else if(initialized&&XRSettings.isDeviceActive)Apply();
#endif
    }
    void OnDestroy(){foreach(var glove in gloves)glove?.Dispose();}
#if TABLE_SOLO && !TRIAL_OPENXR
    void OnEnable(){PXR_Manager.VstDisplayStatusChanged+=VstChanged;}
    void OnDisable(){PXR_Manager.VstDisplayStatusChanged-=VstChanged;}
    void VstChanged(PxrVstStatus state){
        Debug.Log("NIGHT_XR VST display="+state);
    }
#endif
    readonly List<XRHandSubsystem> hands=new List<XRHandSubsystem>();
    XRHandSubsystem source;
#if !TABLE_SOLO
    bool mr=true;
#endif
    bool locating,placed,opposite;
    public void Seat(bool south){
        if(opposite==south)return;
        opposite=south;desk.Rotate(0,180,0,Space.Self);
    }
    float hold;
    void Start(){
        if(!XRSettings.isDeviceActive||initialized)return;
        initialized=true;
        var subsystems=new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);
        foreach(var sub in subsystems){
            sub.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
#if TABLE_SOLO
            if(sub.running)origin=sub;
#endif
        }
        var finish=cursors[0].GetComponent<Renderer>().sharedMaterial;
        for(int i=0;i<2;i++){
            gloves[i]=new SalonGlove(transform,i,finish);
            cursors[i].localScale=Vector3.one*.009f;
        }
        Apply();
    }
    void Apply(){
#if TABLE_SOLO
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=Color.clear;
#if TRIAL_OPENXR
        if(!PassthroughFeature.isExtensionEnable){
            checkVstAt=Time.unscaledTime+1f;
            Debug.LogWarning("NIGHT_XR OpenXR XR_FB_passthrough unavailable");
            return;
        }
        checkVstAt=-1;
        PassthroughFeature.EnableVideoSeeThrough=true;
        Debug.Log("NIGHT_XR OpenXR XR_FB_passthrough active, passthroughRequested="+PassthroughFeature.EnableVideoSeeThrough);
#else
        PXR_Manager.EnableVideoSeeThrough=true;
#if TRIAL_SPACEPRO
        SetSpaceProQuality();
#endif
#endif
#else
        PXR_Manager.EnableVideoSeeThrough=mr;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=mr?Color.clear:new Color(.02f,.03f,.04f,1);
        room.SetActive(!mr);
#endif
#if !TRIAL_OPENXR
        Debug.Log("NIGHT_XR display="+XRSettings.isDeviceActive+" passthroughRequested="+PXR_Manager.EnableVideoSeeThrough);
#endif
    }
    void OnApplicationPause(bool paused){if(paused)ClearInput();else if(XRSettings.isDeviceActive)Apply();}
#if !TABLE_SOLO
    public void Toggle(){mr=!mr;Apply();}
#endif
    public void Locate(){locating=!locating;calibrating=locating;hold=0;deadline=Time.unscaledTime+8;}
    // The player's distance to the near edge stays in real metres.
    public const float FrontEdge=.47f;
    public float HalfDepth{get{return FrontEdge*desk.lossyScale.z;}}
#if TABLE_SOLO
    // Anchor the near rail in physical metres. The headset and tracked
    // hands remain in tracking space and never inherit the table scale.
    public const float EdgeReach=.18f,EyeDrop=.44f;
    public bool TableReady{get{return placed;}}
    public bool ManualSeat{get{return manualSeat;}}
    XRInputSubsystem origin;
    bool manualSeat,wasFloor;
    float steadySeconds,trackedSeconds;
    int poseSamples;
    Vector3 poseStart,lookStart;
    void ResetPlacement(){
        poseSamples=0;trackedSeconds=steadySeconds=0;
    }
    public bool TryPlace(Vector3 head,Vector3 viewForward,bool tracked,bool floorOrigin,float dt){
        if(placed)return true;
        var flat=Vector3.ProjectOnPlane(viewForward,Vector3.up);
        if(!tracked||!(flat.sqrMagnitude>.0225f)||!(head.sqrMagnitude<float.PositiveInfinity)
            ||(floorOrigin&&head.y-transform.position.y<.35f)){
            ResetPlacement();
            return false;
        }
        var forward=flat.normalized;
        if(wasFloor!=floorOrigin){ResetPlacement();wasFloor=floorOrigin;}
        dt=Mathf.Clamp(dt,0,.05f);
        if(poseSamples==0||(poseStart-head).sqrMagnitude>.035f*.035f||
            Vector3.Dot(lookStart,forward)<.9962f){
            poseStart=head;lookStart=forward;steadySeconds=0;
        }else steadySeconds+=dt;
        trackedSeconds+=dt;
        poseSamples++;
        // Do not lock onto the runtime's first provisional pose. A moving
        // player can still enter without having to hold perfectly still.
        if(poseSamples<6||(steadySeconds<.25f&&trackedSeconds<1.25f))return false;
        var edge=head+forward*EdgeReach-Vector3.up*EyeDrop;
        desk.SetPositionAndRotation(edge+forward*HalfDepth,Quaternion.LookRotation(opposite?-forward:forward));
        placed=true;
        desk.gameObject.SetActive(true);
        var offset=desk.position-head;
        Debug.Log("NIGHT_XR table placed samples="+poseSamples+" floor="+floorOrigin+
            " near="+(Vector3.Dot(offset,forward)-HalfDepth).ToString("F3")+
            " below="+(-offset.y).ToString("F3")+" yawError="+
            Vector3.Angle(opposite?-desk.forward:desk.forward,forward).ToString("F2"));
        return true;
    }
    bool PlaceOnEntry(){
        var hmd=InputDevices.GetDeviceAtXRNode(XRNode.Head);
        bool tracked=XRSettings.isDeviceActive&&hmd.isValid&&
            (!hmd.TryGetFeatureValue(CommonUsages.isTracked,out bool validPose)||validPose);
        bool floor=origin!=null&&origin.running&&
            (origin.GetTrackingOriginMode()&TrackingOriginModeFlags.Floor)!=0;
        return TryPlace(eye.transform.position,eye.transform.forward,tracked,floor,Time.unscaledDeltaTime);
    }
    public void CheckSeatOnStart(){
        if(!placed||manualSeat||locating)return;
        // The player may have launched the app standing, then sat down.
        // Looking down at a side button alone should not turn the table.
        var head=eye.transform;
        var offset=desk.position-head.position;
        var horizontal=Vector3.ProjectOnPlane(offset,Vector3.up);
        var gaze=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(Mathf.Abs(offset.y+EyeDrop)>.17f||
            (horizontal-desk.forward*(HalfDepth+EdgeReach)).sqrMagnitude>.25f*.25f||
            (gaze.sqrMagnitude>.25f&&Vector3.Angle(gaze,desk.forward)>50f))
            Recover();
    }
#endif
    // A hand and controller can share one node during input switching.
    // Only accept tracked controllers with a pose, including on older runtimes
    // that do not expose isTracked. Reuse the buffer across both hands.
    readonly List<InputDevice> nodeDevices=new List<InputDevice>(4);
#if TRIAL_OPENXR
    float checkVstAt=-1;
#endif
#if TABLE_SOLO
    const string BrightnessKey="mr.desk.light";
    int brightnessStep=1;
    Light keyLight;
    public static void SetDeskLight(Light lamp,int level){
        // Keep ivory out of white clip in the native gamma renderer.
        float fill=level==0?.27f:level==1?.36f:.44f;
        RenderSettings.ambientLight=new Color(fill,fill+.017f,fill+.028f);
        lamp.intensity=level==0?.44f:level==1?.54f:.63f;
    }
    void Awake(){
        if(!Application.isPlaying)return;
        brightnessStep=Mathf.Clamp(PlayerPrefs.GetInt(BrightnessKey,1),0,2);
        ApplyBrightness();
#if TRIAL_SPACEPRO
        QualitySettings.shadowDistance=2.2f;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowResolution=ShadowResolution.High;
        QualitySettings.shadowCascades=1;
        QualitySettings.antiAliasing=4;
#else
        QualitySettings.shadowDistance=2.5f;
#endif
    }
    public string BrightnessLabel(int language){
        int k=brightnessStep;
        if(language==1)return k==0?"Dim":k==1?"Soft":"Bright";
        if(language==2)return k==0?"照明 弱":k==1?"照明 中":"照明 強";
        return k==0?"桌灯 暗":k==1?"桌灯 柔":"桌灯 亮";
    }
    public void CycleBrightness(){
        brightnessStep=(brightnessStep+1)%3;
        ApplyBrightness();
        if(!Application.isPlaying)return;
        PlayerPrefs.SetInt(BrightnessKey,brightnessStep);PlayerPrefs.Save();
    }
    void ApplyBrightness(){
        if(!keyLight)keyLight=desk.Find("Table light").GetComponent<Light>();
        SetDeskLight(keyLight,brightnessStep);
        if(Application.isPlaying)Debug.Log("NIGHT_XR desk lamp="+brightnessStep+" key="+keyLight.intensity+
            " shadowMap="+keyLight.shadowCustomResolution+" VST=system");
    }
#if TRIAL_SPACEPRO
    const float SpaceProScale=1.08f;
    XRDisplaySubsystem panel;
    int reportAfter;
    void SetSpaceProQuality(){
        var displays=new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        foreach(var d in displays){
            if(!d.running)continue;
            panel=d;
            if(Mathf.Abs(XRSettings.eyeTextureResolutionScale-SpaceProScale)>.001f)
                XRSettings.eyeTextureResolutionScale=SpaceProScale;
            QualitySettings.antiAliasing=4;
            d.SetMSAALevel(4);
            reportAfter=Time.frameCount+36;
            break;
        }
    }
    void ReportSpaceProQuality(){
        if(reportAfter==0||Time.frameCount<reportAfter||panel==null||!panel.running||panel.GetRenderPassCount()==0)return;
        panel.GetRenderPass(0,out var pass);
        var rt=pass.renderTargetDesc;
        Debug.Log("NIGHT_XR Space Pro render="+rt.width+"x"+rt.height+" scale="+XRSettings.eyeTextureResolutionScale+
            " qualityAA="+QualitySettings.antiAliasing+" passSamples="+rt.msaaSamples+" cameraAA="+eye.allowMSAA+
            " shadow="+QualitySettings.shadows+" handShadows="+gloves[0].CastsShadow+"/"+gloves[1].CastsShadow);
        reportAfter=0;
    }
#endif
    int frameCount;
    float frameStart;
    void LateUpdate(){
        if(!initialized||!Application.isFocused){frameCount=0;return;}
#if TRIAL_SPACEPRO
        ReportSpaceProQuality();
#endif
        float now=Time.realtimeSinceStartup;
        if(frameCount++==0)frameStart=now;
        if(now-frameStart<10f)return;
        Debug.Log("NIGHT_XR update fps="+((frameCount-1)/(now-frameStart)).ToString("F1")+
            " seconds="+(now-frameStart).ToString("F1"));
        frameCount=0;
    }
#endif
    bool ControllerPose(XRNode node,out InputDevice pad,out Vector3 position,out Quaternion rotation){
        InputDevices.GetDevicesAtXRNode(node,nodeDevices);
        pad=default;position=Vector3.zero;rotation=Quaternion.identity;
        foreach(var candidate in nodeDevices){
            if(!candidate.isValid||(candidate.characteristics&InputDeviceCharacteristics.HandTracking)!=0||
                (candidate.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)&&!tracked)||
                !candidate.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)||
                !candidate.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))continue;
            pad=candidate;position=p;rotation=q;
            if((candidate.characteristics&InputDeviceCharacteristics.Controller)!=0)break;
        }
        return pad.isValid;
    }
    public void Sample(){
        startKey=false;resetKey=false;calibrated=false;
        if(!initialized)Start();
        if(!initialized)return;
#if TRIAL_OPENXR
        if(checkVstAt>=0&&Time.unscaledTime>=checkVstAt&&XRSettings.isDeviceActive)Apply();
#endif
#if TABLE_SOLO
        if(!placed&&!PlaceOnEntry())return;
#else
        if(!placed&&eye.transform.position.sqrMagnitude>.01f){
            Vector3 forward=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.5f)return;
            desk.position=eye.transform.position+forward*(.13f+HalfDepth)-Vector3.up*.44f;
            desk.rotation=Quaternion.LookRotation(opposite?-forward:forward);placed=true;
            Debug.Log("NIGHT_XR table placed");
        }
#endif
        if(source==null||!source.running){
            SubsystemManager.GetSubsystems(hands);foreach(var h in hands)if(h.running)source=h;
        }
        for(int i=0;i<2;i++){
            bool wasHand=fingers[i];
            bool press=false,ok=false;action[i]=false;pinching[i]=fingers[i]=false;
            bool primary=false,secondary=false,trigger=false,grip=false;
            float squeeze=0;
            bool pad=ControllerPose(i==0?XRNode.LeftHand:XRNode.RightHand,out var device,out var pos,out var rotation);
            if(pad){
                float pressure;
                device.TryGetFeatureValue(CommonUsages.primaryButton,out primary);
                device.TryGetFeatureValue(CommonUsages.secondaryButton,out secondary);
                device.TryGetFeatureValue(CommonUsages.gripButton,out grip);
                device.TryGetFeatureValue(CommonUsages.triggerButton,out trigger);
                if(device.TryGetFeatureValue(CommonUsages.grip,out squeeze))grip|=squeeze>(down[i]?.35f:.65f);
                if(device.TryGetFeatureValue(CommonUsages.trigger,out pressure))trigger|=pressure>.65f;
            }
            startKey|=primary&&!lastPrimary[i];resetKey|=secondary&&!lastSecondary[i];
            triggerDown[i]=trigger&&!lastTrigger[i];
            lastTrigger[i]=trigger;lastPrimary[i]=primary;lastSecondary[i]=secondary;
            if(grip||trigger||primary||secondary)padMode[i]=true;
            else if(!down[i])padMode[i]=false;
            if(source!=null&&source.running&&!(padMode[i]&&pad)){
                var h=i==0?source.leftHand:source.rightHand;
                Pose thumb,index,palm;
                if(h.isTracked&&h.GetJoint(XRHandJointID.IndexTip).TryGetPose(out index)
                    &&h.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out thumb)
                    &&h.GetJoint(XRHandJointID.Palm).TryGetPose(out palm)){
                    ok=true;
                    // Centre the marker in the thumb-index web. Blend to the
                    // exact pads as they close, without moving the tracked hand.
                    float separation=Vector3.Distance(thumb.position,index.position);
                    float open=Mathf.InverseLerp(.027f,.096f,separation);
                    Vector3 between=Vector3.Lerp(thumb.position,index.position,.5f-.10f*open);
                    points[i]=transform.TransformPoint(Vector3.Lerp(between,palm.position,.22f*open));
                    angles[i]=transform.rotation*palm.rotation;
                    fingers[i]=true;
                    indexTips[i]=transform.TransformPoint(index.position);
                    thumbTips[i]=transform.TransformPoint(thumb.position);
                    palms[i]=transform.TransformPoint(palm.position);
                    gloves[i].Track(h,palm);
                    press=separation<(down[i]?.036f:.021f);
                    pinching[i]=press;
                    if(!seenHand[i]){seenHand[i]=true;Debug.Log("NIGHT_XR joints active hand "+i);}
                }
            }
            if(!ok&&pad){
                ok=true;angles[i]=transform.rotation*rotation;
                palms[i]=transform.TransformPoint(pos);
                curl[i]=Mathf.MoveTowards(curl[i],grip?1:Mathf.Clamp01(squeeze),Time.unscaledDeltaTime*13);
                points[i]=transform.TransformPoint(gloves[i].ControllerAtGrip(pos,rotation,curl[i],!grip));
                indexTips[i]=transform.TransformPoint(gloves[i].IndexTip);
                thumbTips[i]=transform.TransformPoint(gloves[i].ThumbTip);
                press=grip;action[i]=trigger;
                if(!seenPad[i]){seenPad[i]=true;Debug.Log("NIGHT_XR controller tracked "+i);}
            }
            // A lost optical pinch must not drop the tile at the controller's
            // unrelated position, or vice versa. Let grab logic see loss first.
            if(down[i]&&wasHand!=fingers[i])ok=false;
            if(!ok){gloves[i].Hide();press=action[i]=triggerDown[i]=false;}
            valid[i]=ok;
            cursors[i].gameObject.SetActive(ok);cursors[i].position=points[i];
            began[i]=press&&!down[i];ended[i]=!press&&down[i];down[i]=press;
        }
        UpdatePlacement(down[0]&&down[1],Time.unscaledDeltaTime);
    }
    public void UpdatePlacement(bool bothHeld,float elapsed){
        if(locating&&Time.unscaledTime>deadline){locating=false;hold=0;}
        if(locating){
            Vector3 side=Vector3.ProjectOnPlane(points[1]-points[0],Vector3.up);
            hold=bothHeld&&side.magnitude>.32f?hold+Mathf.Clamp(elapsed,0,.1f):0;
            if(hold>1.8f){
                var toward=Vector3.Cross(side.normalized,Vector3.up);
                desk.rotation=Quaternion.LookRotation(opposite?-toward:toward);
                desk.position=(points[0]+points[1])*.5f+toward*HalfDepth;
                locating=false;placed=true;calibrated=true;hold=0;
                Debug.Log("NIGHT_XR table repositioned by two hands");
#if TABLE_SOLO
                manualSeat=true;
#endif
            }
        }
        calibrating=locating;
    }
}
#endif
