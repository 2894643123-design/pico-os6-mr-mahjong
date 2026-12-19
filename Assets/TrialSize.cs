#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;

public partial class NightTable {
    // Check the game's actual RGBA output, independently of the headset's
    // compositor. Read every visible pixel inside the projected playing area.
    void TrialTableOpacity(){
        const int w=960,h=720;
        var old=RenderTexture.active;
        var target=eye.targetTexture;var stereo=eye.stereoTargetEye;
        var head=eye.transform.position;var rotation=eye.transform.rotation;var fov=eye.fieldOfView;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,eye.allowMSAA?4:1);
        var resolved=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
        int samples=0,holes=0;
        try{
            eye.stereoTargetEye=StereoTargetEyeMask.None;eye.targetTexture=rt;eye.fieldOfView=80;
            for(int i=-4;i<=4;i++){
                eye.transform.position=rack.TransformPoint(i*.058f,.44f,-.61f);
                eye.transform.LookAt(rack.TransformPoint(-i*.015f,.02f,-.125f));
                eye.Render();Graphics.Blit(rt,resolved);RenderTexture.active=resolved;
                image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
                var pixels=image.GetPixels32();
                int clear=0;
                for(int j=0;j<pixels.Length;j++)if(pixels[j].a==0)clear++;
                TrialCheck(clear>w*h/20,"MR outside table is transparent");
                for(int y=0;y<h;y++){
                    // Intersect each scanline with the desk plane in local space.
                    var a=eye.ScreenPointToRay(new Vector3(.5f,y+.5f,0));
                    var b=eye.ScreenPointToRay(new Vector3(w-.5f,y+.5f,0));
                    if(a.direction.y>=-.001f||b.direction.y>=-.001f)continue;
                    var p=rack.InverseTransformPoint(a.GetPoint((rack.position.y-a.origin.y)/a.direction.y));
                    var q=rack.InverseTransformPoint(b.GetPoint((rack.position.y-b.origin.y)/b.direction.y));
                    var step=(q-p)/(w-1);
                    for(int x=0;x<w;x++,p+=step){
                        if(Mathf.Abs(p.x)>.36f||Mathf.Abs(p.z)>.36f)continue;
                        samples++;if(pixels[y*w+x].a<254)holes++;
                    }
                }
            }
        }finally{
            eye.targetTexture=target;eye.stereoTargetEye=stereo;eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(head,rotation);RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(resolved);DestroyImmediate(image);
        }
        Debug.Log("MR_SOLO alpha sweep 9 head positions pixels="+samples+" translucent="+holes);
        TrialCheck(samples>500000&&holes==0,"no see-through gaps inside MR playing surface");
    }
    void TrialInGameSettings(){
        var board=match;
        var before=board.Hands[0].ToArray();
        int left=board.Left,turn=board.Turn,phase=board.Phase,size=tablePercent;
        var origin=desk.position;var rotation=desk.rotation;
        var oldL=tracking.points[0];var oldR=tracking.points[1];
        float rate=Time.timeScale;
        var near=desk.TransformPoint(Vector3.back*NightTracking.FrontEdge);
        var dealer=dealerAnimation;float at=dealerElapsed;
        TrialKey(7,"设置");Control(7);
        TrialCheck(tableSettingsOpen&&Time.timeScale==0,"pause match for settings");
        TrialKey(3,"-");TrialKey(4,"+");TrialKey(5,"返回");
        Control(3);
        TrialCheck(tablePercent==size-5&&(near-desk.TransformPoint(Vector3.back*NightTracking.FrontEdge)).magnitude<.0001f,
            "live resizing keeps front edge");
        LateUpdate();
        if(dealer==null)TrialShot("InGameSettings",new Vector3(0,.024f,-.209f),74);
        Control(4);TrialCheck(tablePercent==size,"restore size in round");
        TrialCheck(!eye.allowHDR&&!eye.allowDynamicResolution&&eye.backgroundColor.a==0,"transparent MR rendering");
        var lamp=desk.Find("Table light").GetComponent<Light>();
#if TRIAL_SPACEPRO
        TrialCheck(eye.allowMSAA&&lamp.shadowCustomResolution==2048&&lamp.shadows!=LightShadows.None,"Space Pro quality");
        using(var glove=new SalonGlove(rack,0,tracking.cursors[0].GetComponent<Renderer>().sharedMaterial)){
            TrialCheck(glove.CastsShadow,"animated glove shadow caster");
            if(dealer==null){
                glove.Controller(new Vector3(-.135f,.093f,-.145f),Quaternion.Euler(15,18,12),.15f,true);
                TrialShot("SpacePro-HandShadow",new Vector3(-.072f,.012f,-.16f),55);
            }
        }
        Debug.Log("MR_SOLO Space Pro hand caster, AA camera and 2048 shadow map passed");
#else
        TrialCheck(!eye.allowMSAA,"baseline quality");
#endif
        if(dealer==null)TrialTableOpacity();
        for(int k=0;k<3;k++){
            float oldLight=lamp.intensity;string text=tracking.BrightnessLabel(0);
            TrialKey(1,text);Control(1);
            TrialCheck(tracking.BrightnessLabel(0)!=text&&lamp.intensity!=oldLight&&lamp.intensity<.7f,"lamp level cycle");
        }
        Control(0);TrialCheck(tracking.calibrating,"locate during game");
        TrialCheck(FindControl(new Vector3(.27f,.03f,-.423f))<0,"clear space for right hand placement");
        Control(0);TrialCheck(!tracking.calibrating&&tableSettingsOpen,"cancel placement");
        if(dealer!=null){
            TickDealer(.04f);
            TrialCheck(dealerAnimation==dealer&&dealerElapsed==at,"keep AI still during settings");
        }
        Control(5);
        TrialCheck(!tableSettingsOpen&&Time.timeScale==rate&&tracking.calibrating==false,"resume without placement");
        if(dealer==null){
            Control(7);Control(0);
            var edge=near+new Vector3(.17f,.03f,.12f);
            var side=Quaternion.Euler(0,28,0)*Vector3.right;
            tracking.points[0]=edge-side*.25f;tracking.points[1]=edge+side*.25f;
            for(int k=0;k<10;k++)tracking.UpdatePlacement(true,.1f);
            tracking.UpdatePlacement(false,.1f);
            for(int k=0;k<13;k++)tracking.UpdatePlacement(true,.1f);
            TrialCheck(tracking.calibrating&&(desk.position-origin).magnitude<.001f,"interrupted grip resets hold");
            for(int k=0;k<7;k++)tracking.UpdatePlacement(true,.1f);
            TrialCheck(tracking.calibrated&&!tracking.calibrating&&tracking.ManualSeat&&
                (desk.TransformPoint(Vector3.back*NightTracking.FrontEdge)-edge).magnitude<.0001f&&
                (desk.right-side).magnitude<.0001f,"reposition with paused clock");
            TableSettingsTick();
            TrialCheck(!tableSettingsOpen,"automatically resume on new placement");
            tracking.calibrated=false;tracking.points[0]=oldL;tracking.points[1]=oldR;
            desk.SetPositionAndRotation(origin,rotation);
        }
        TrialCheck(Time.timeScale==rate&&match==board&&match.Left==left&&match.Turn==turn&&match.Phase==phase&&
            board.Hands[0].Count==before.Length&&dealerAnimation==dealer,"same game after settings");
        for(int k=0;k<before.Length;k++)TrialCheck(board.Hands[0][k]==before[k],"keep dealt tiles");
        Debug.Log("MR_SOLO in-game size, desk light, reposition and resume passed AI="+(dealer!=null));
    }
    void TrialSize(){
        TrialLobby();
        TrialCheck(language==0&&selectedStyle==0&&tablePercent==85,"default Chinese four-player table");
        var random=Random.state;
        var origin=desk.position;var facing=desk.rotation;
        var player=eye.transform.position;var gaze=eye.transform.rotation;
        var stereo=eye.stereoTargetEye;float fov=eye.fieldOfView;
        var point=tracking.points[1];var tipAt=tracking.indexTips[1];var angle=tracking.angles[1];
        bool valid=tracking.valid[1],finger=tracking.fingers[1],pinching=tracking.pinching[1];
        bool began=tracking.began[1],ended=tracking.ended[1],trigger=tracking.triggerDown[1],action=tracking.action[1];
        bool known=pointKnown[1],keyDown=downOnKey[1];var previousTip=fingerPrev[1];
        float oldLock=bookLock,oldButton=nextButton,oldInput=lockInput;
        try{
            // A yawed table catches anchoring along world Z instead of the local near edge.
            desk.rotation=Quaternion.AngleAxis(37,Vector3.up)*facing;
            var yaw=desk.rotation;
            var edge=desk.TransformPoint(0,0,-NightTracking.FrontEdge);
            var head=edge-desk.forward*NightTracking.EdgeReach+Vector3.up*NightTracking.EyeDrop;
            eye.transform.SetPositionAndRotation(head,yaw*Quaternion.Euler(35,0,0));
            var look=eye.transform.rotation;
            void CheckSize(int expected){
                float scale=expected*.01f;
                TrialCheck(tablePercent==expected&&(desk.localScale-Vector3.one*scale).magnitude<.0001f&&
                    Mathf.Abs(tracking.HalfDepth-NightTracking.FrontEdge*scale)<.0001f,"physical size "+expected);
                TrialCheck((desk.TransformPoint(0,0,-NightTracking.FrontEdge)-edge).magnitude<.0001f&&
                    Quaternion.Angle(desk.rotation,yaw)<.1f&&(eye.transform.position-head).magnitude<.0001f&&
                    Quaternion.Angle(eye.transform.rotation,look)<.1f,"fixed near edge and headset "+expected);
                if(settingsOpen)TrialCheck(scalePanel.gameObject.activeInHierarchy&&sizeLabel.text=="牌桌大小"&&
                    sizeNumber.text==expected+"%"&&Mathf.Abs(scaleKnob.localPosition.x-.0176f*((expected-100)/5))<.0001f,
                    "settings display "+expected);
            }
            Control(1);LateUpdate();
            TrialCheck(settingsOpen&&!book.gameObject.activeSelf,"open size settings");
            TrialKey(3,"-");TrialKey(4,"+");TrialKey(6,"还原");TrialKey(5,"返回");
            CheckSize(85);TrialKey(7,"桌灯 柔");Control(7);TrialKey(7,"桌灯 亮");Control(7);TrialKey(7,"桌灯 暗");Control(7);
            tracking.valid[1]=tracking.fingers[1]=true;
            tracking.pinching[1]=tracking.began[1]=tracking.ended[1]=tracking.triggerDown[1]=false;
            lockInput=Time.unscaledTime-1;
            var key=keys[3].localPosition;
            key.y=.082f;tracking.indexTips[1]=rack.TransformPoint(key);
            tracking.points[1]=tracking.indexTips[1]+desk.right*.055f;
            NearSalon(1);CheckSize(85);
            key.y=.034f;tracking.indexTips[1]=rack.TransformPoint(key);
            NearSalon(1);CheckSize(80);
            NearSalon(1);CheckSize(80);
            tracking.valid[1]=tracking.fingers[1]=false;NearSalon(1);
            LateUpdate();
            TrialShot("Settings",new Vector3(0,.022f,-.215f),51);
            eye.transform.SetPositionAndRotation(head,look);
            eye.fieldOfView=fov;eye.stereoTargetEye=stereo;
            // Keep the virtual index finger away from all buttons. Only the
            // tracked controller's gold contact and a trigger edge may click.
            void TriggerSize(int button,int before,int after){
                tracking.valid[1]=true;tracking.fingers[1]=false;
                tracking.indexTips[1]=rack.TransformPoint(.4f,.2f,.3f);
                var buttonAt=keys[button].localPosition;
                lockInput=Time.unscaledTime-1;
                tracking.points[1]=rack.TransformPoint(buttonAt+Vector3.up*.14f);
                tracking.triggerDown[1]=tracking.action[1]=true;
                NearSalon(1);CheckSize(before);
                tracking.triggerDown[1]=tracking.action[1]=false;
                tracking.points[1]=rack.TransformPoint(buttonAt);
                NearSalon(1);CheckSize(before);
                tracking.triggerDown[1]=tracking.action[1]=true;
                NearSalon(1);CheckSize(after);
                tracking.triggerDown[1]=tracking.action[1]=tracking.valid[1]=false;
                NearSalon(1);
            }
            TriggerSize(4,80,85);TriggerSize(3,85,80);
            Control(3);CheckSize(75);
            Control(3);CheckSize(75);
            foreach(int percent in new[]{75,125}){
                if(percent==125){
                    for(int i=80;i<=125;i+=5){Control(4);CheckSize(i);}
                    Control(4);CheckSize(125);
                }
                Control(5);LateUpdate();TrialLobby();CheckSize(percent);
                TrialCheck(!scalePanel.gameObject.activeSelf&&book.gameObject.activeInHierarchy,"hide size settings");
                TrialSizedTablet();CheckSize(percent);
                TrialControllerScroll();CheckSize(percent);
                TrialSizedDraw();CheckSize(percent);
                TrialSizedDraw(true);CheckSize(percent);
                Control(1);CheckSize(percent);
            }
            Control(6);CheckSize(85);
            Control(5);LateUpdate();TrialLobby();
            TrialCheck((desk.position-origin).magnitude<.0001f&&language==0&&selectedStyle==0,"reset table and lobby");
        }finally{
            if(bookOpen)CloseBook();
            if(tablePercent!=85)SetTableSize(DefaultTable,false);
            desk.SetPositionAndRotation(origin,facing);
            eye.transform.SetPositionAndRotation(player,gaze);
            eye.fieldOfView=fov;eye.stereoTargetEye=stereo;
            tracking.valid[1]=valid;tracking.fingers[1]=finger;tracking.pinching[1]=pinching;
            tracking.began[1]=began;tracking.ended[1]=ended;tracking.triggerDown[1]=trigger;tracking.action[1]=action;
            pointKnown[1]=known;downOnKey[1]=keyDown;fingerPrev[1]=previousTip;
            tracking.points[1]=point;tracking.indexTips[1]=tipAt;tracking.angles[1]=angle;
            bookLock=oldLock;nextButton=oldButton;lockInput=oldInput;
            Random.state=random;
            DockTablet();
        }
        Debug.Log("MR_SOLO size 75-125%, fingertip, fixed edge, tablet grip and clipping, draw and discard passed");
        Debug.Log("MR_SOLO simulated controller near trigger size, tablet scroll, grip draw and discard at 75/125% passed");
    }

    void TrialControllerScroll(){
        int previousChapter=chapter,previousStyle=lastStyle;
        float previousOffset=offsets[3],previousLock=bookLock;
        bool wasArmed=armed[1];
        try{
            bookLock=-1;
            tracking.valid[1]=true;tracking.fingers[1]=false;
            tracking.indexTips[1]=book.TransformPoint(.30f,.15f,0);
            tracking.points[1]=book.TransformPoint(-.11f,.012f,FirstTab-3*TabStep);
            tracking.triggerDown[1]=tracking.action[1]=true;
            TrialCheck(ReadBook()&&chapter==3,"controller tablet chapter");
            PaintGuide(0);
            tracking.points[1]=book.TransformPoint(.06f,.012f,-.05f);
            tracking.triggerDown[1]=tracking.action[1]=false;
            ReadBook();TrialCheck(swiping<0,"controller hover cannot scroll");
            tracking.triggerDown[1]=tracking.action[1]=true;
            TrialCheck(ReadBook()&&swiping==1,"controller trigger starts scroll");
            tracking.triggerDown[1]=false;
            tracking.points[1]=book.TransformPoint(.06f,.012f,.03f);
            TrialCheck(ReadBook()&&Mathf.Abs(offsets[3]-.08f)<.001f,"controller trigger held scroll");
            tracking.action[1]=false;
            ReadBook();TrialCheck(swiping<0,"controller trigger ends scroll");
        }finally{
            tracking.valid[1]=tracking.triggerDown[1]=tracking.action[1]=false;
            offsets[3]=previousOffset;SelectGuide(previousChapter);lastStyle=previousStyle;
            armed[1]=wasArmed;bookLock=previousLock;touchDot.gameObject.SetActive(false);
        }
    }

    void TrialSizedTablet(){
        // Probe the actual text material in world coordinates on both sides
        // of the shader's +/-95 mm cutoffs, while held and while docked.
        void CheckClip(){
            var material=lines[0].GetComponent<Renderer>().sharedMaterial;
            TrialCheck(lines[0].gameObject.activeInHierarchy&&material==ink,"visible tablet text");
            var axis=material.GetVector("_Axis");
            foreach(float z in new[]{-.099f,-.091f,.091f,.099f}){
                var p=book.TransformPoint(.062f,.0094f,z);
                float projected=Vector4.Dot(axis,new Vector4(p.x,p.y,p.z,1));
                TrialCheck(Mathf.Abs(projected-z)<.0001f,"tablet clip coordinate "+z+" at "+tablePercent);
            }
        }
        float before=Time.timeScale;
        tracking.valid[1]=tracking.fingers[1]=tracking.began[1]=tracking.pinching[1]=true;
        tracking.angles[1]=rack.rotation;bookLock=-1;
        var rim=new Vector3(.15f,0,.018f);
        tracking.points[1]=book.TransformPoint(rim);
        TrialCheck(ReadBook()&&bookHand==1&&Time.timeScale==0,"scaled tablet pickup");
        tracking.began[1]=false;
        var turn=rack.rotation*Quaternion.Euler(-55,23,7);
        var target=rack.TransformPoint(.015f,.23f,-.26f);
        tracking.angles[1]=turn*Quaternion.Inverse(relativePose);
        tracking.points[1]=target+turn*rim*(tablePercent*.01f);
        ReadBook();
        TrialCheck((book.position-target).magnitude<.0001f&&Quaternion.Angle(book.rotation,turn)<.1f&&
            (book.TransformPoint(rim)-tracking.points[1]).magnitude<.0001f,"scaled grip stays under fingers");
        CheckClip();
        tracking.angles[1]=standDock.rotation*Quaternion.Inverse(relativePose);
        tracking.points[1]=standDock.TransformPoint(rim);
        tracking.pinching[1]=false;tracking.ended[1]=true;ReadBook();
        tracking.ended[1]=tracking.valid[1]=tracking.fingers[1]=false;
        TrialCheck(!bookOpen&&bookHand<0&&Time.timeScale==before&&book.position==standDock.position&&
            Quaternion.Angle(book.rotation,standDock.rotation)<.1f,"scaled tablet dock and resume");
        CheckClip();
    }

    void TrialSizedDraw(bool controller=false){
        // Avoid immediate calls that would remove the test discard from the river.
        int seed=1;
        for(;seed<=64;seed++){
            var probe=new SalonRules();
            if(probe.Start(0,seed)&&probe.Draw()&&probe.Discard(probe.DrawnIndex)&&
                probe.Rivers[0].Count==1&&probe.Phase==SalonRules.DrawPhase&&probe.Turn==1)break;
        }
        var g=new SalonRules();
        TrialCheck(seed<=64&&g.Start(0,seed),"scaled draw fixture");
        BeginBoard(g);TrialRaise();TrialStand();
        void GripAt(Vector3 world,bool begin,bool end){
            tracking.valid[1]=true;tracking.fingers[1]=!controller;
            tracking.began[1]=begin;tracking.ended[1]=end;tracking.pinching[1]=!controller&&!end;
            tracking.points[1]=world;
            tracking.indexTips[1]=controller?world+desk.forward*.06f:world;
            if(begin)lockInput=Time.unscaledTime-1;
            NearSalon(1);
        }
        int left=g.Left,face=g.Preview;
        GripAt(rack.TransformPoint(wallPoint),true,false);
        TrialCheck(tileHand==1&&wallMoving,"scaled wall grab");
        var mid=rack.TransformPoint(.13f,.126f,-.21f);
        GripAt(mid,false,false);
        TrialCheck((drawProxy.position-mid).magnitude<.0001f,"scaled wall tile follows hand");
        GripAt(rack.TransformPoint(.19f,.05f,rail),false,true);
        int i=g.DrawnIndex;
        TrialCheck(i>=0&&g.Drawn==face&&g.Left==left-1&&g.Hands[0].Count==14&&physics.Count==14&&
            tileHand<0&&!wallMoving,"scaled wall to rail");
        GripAt(palmTiles[i].position,true,false);
        TrialCheck(tileHand==1&&movingTile==i,"scaled rail grab");
        GripAt(rack.TransformPoint(0,.07f,-.13f),false,true);
        TrialCheck(g.Rivers[0].Count==1&&g.Rivers[0][0]==face&&g.Left==left-1&&g.Hands[0].Count==13&&
            physics.Count==13&&tileHand<0&&g.Turn==1,"scaled rail to river");
        tracking.ended[1]=tracking.valid[1]=tracking.fingers[1]=false;NearSalon(1);
        TrialLeave();
    }
}
#endif
