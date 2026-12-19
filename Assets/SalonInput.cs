#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using UnityEngine;
public partial class NightTable {
#if !TABLE_SOLO
    Vector3 dragPosition;
#endif
    readonly bool[] downOnKey=new bool[2];
    readonly Vector3[] fingerPrev=new Vector3[2];
    readonly float[] pushStart={-10,-10};
    readonly float[] sweep={0,0};
    const int DiceKey=200,StartKey=201;
    bool CapturesInput{get{
#if TABLE_SOLO
        if(tableSettingsOpen)return true;
#else
        if(lounge)return true;
#endif
        return Classic||customPack;
    }}
    int FindControl(Vector3 p){
#if TABLE_SOLO
        if(tableSettingsOpen){
            for(int i=0;i<8;i++)if(HitKey(i,p))return i;
            return -1;
        }
        if(!IsMenu&&HitKey(TableSettingsKey,p))return TableSettingsKey;
        if(DealerBusy||Classic&&exitPending){
            // Keep the leave prompt reachable while the dealer owns the tiles.
            if(HitKey(5,p))return 5;
            if(!exitPending&&HitKey(SortKey,p))return SortKey;
            return exitPending&&HitKey(0,p)?0:-1;
        }
#endif
#if !TABLE_SOLO
        if(lounge){
            if(enterAddress)for(int k=0;k<digits.Length;k++){
                var gap=p-digits[k].localPosition;
                if(Mathf.Abs(gap.x)<.044f&&Mathf.Abs(gap.z)<.031f)return 240+k;
            }
            for(int i=0;i<roomRow.Length;i++)if(roomRow[i].gameObject.activeSelf&&Mathf.Abs(p.x)<.20f&&Mathf.Abs(p.z-roomRow[i].localPosition.z)<.028f)return 220+i;
        }else
#endif
        if(IsMenu&&!customPack&&selector.gameObject.activeSelf){
            for(int k=0;k<10;k++){
                var diff=p-choices[k].localPosition;
                if(Mathf.Abs(diff.x)<.043f&&Mathf.Abs(diff.z)<.032f)return 60+k;
            }
        }
        if(IsMenu&&customPack){
            for(int k=0;k<34;k++){
                var d=p-PackAt(k);
                if(Mathf.Abs(d.x)<.024f&&Mathf.Abs(d.z)<.034f)return 100+k;
            }
        }
        if(hub.gameObject.activeSelf&&(IsMenu&&!customPack||Classic)&&Mathf.Abs(p.x)<.043f){
            if(p.z<-.037f&&p.z>-.079f)return StartKey;
            if(Mathf.Abs(p.z)<=.037f)return DiceKey;
        }
        for(int i=0;i<8;i++)if(HitKey(i,p))return i;
        return -1;
    }
    bool HitKey(int i,Vector3 point){
        if(!keys[i].gameObject.activeSelf)return false;
        Vector3 gap=point-keys[i].localPosition;
        return Mathf.Abs(gap.x)<.042f*keys[i].localScale.x&&Mathf.Abs(gap.z)<.029f;
    }
    void Control(int id){
        if(id<0)return;
#if TABLE_SOLO
        if(tableSettingsOpen&&id>=8)return;
#endif
        lockInput=Time.unscaledTime+.32f;
#if !TABLE_SOLO
        if(id>=240){NumberKey(id-240);return;}
        if(id>=220){SelectRoom(id-220);return;}
#endif
        if(id<8){Press(45+id);return;}
        if(id==StartKey){
            if(IsMenu)StartChosen();
            else if(match.Phase==3)NextRound();
            else if(standing&&match.Turn==Me&&(match.Phase==1||match.Phase==2)&&!claimPanel&&!report)AskWin();
            return;
        }
        if(id==DiceKey){if(IsMenu)RollDice(true);return;}
        if(id<100){SetStyle(id-60);return;}
        int[] pack=decks[selectedStyle];int index=id-100;
        pack[index]=(pack[index]+4)%5;
        Play(0);Draw();
    }
    Quaternion desktopTwist=Quaternion.identity;
#if !TABLE_SOLO
    Quaternion dragRotation=Quaternion.identity,pickRotation,pickGrip;
    Vector3 discardPoint;
    bool takingDiscard,parked;
    Vector3 parkedAt;
#endif
    Transform drawProxy;
    Quaternion GripPose(int h){
#if TABLE_PICO
        return Quaternion.Inverse(rack.rotation)*tracking.angles[h];
#else
        return desktopTwist;
#endif
    }
#if !TABLE_SOLO
    void Pick(int h,Vector3 p,Quaternion q){
        desktopTwist=Quaternion.identity;
        pickRotation=dragRotation=q;pickGrip=GripPose(h);
        tileHand=h;dragPosition=p;
        Tap(rack.TransformPoint(p),4,.24f);
        LayoutHand();
        if(takingDiscard||networkGame&&service.ReturnSeat>=0)return;
        if(packet<0)readout.gameObject.SetActive(false);
    }
#endif
    bool CloseTo(Vector3 p,Vector3 t){return Mathf.Abs(p.y-t.y)<.082f&&Mathf.Abs(p.x-t.x)<.036f&&Mathf.Abs(p.z-t.z)<.038f;}
    bool BeginPalm(int h,Vector3 p,bool desktop){
#if TABLE_SOLO
        if(tableSettingsOpen||DealerBusy&&!CanArrangeHand||palms[h].active||
            (tileHand>=0&&(packet>=0||!standing)))return false;
#else
        if(tileHand>=0)return false;
#endif
        if(!readyRoll||exitPending||report||claimPanel||match.Won[Me]||match.Phase==3)return false;
#if !TABLE_SOLO
        if(networkGame&&service.Busy)return false;
#endif
        if(packet>=0){
            if(MyPacket)for(int i=0;i<match.Wall.Count(packet);i++){
                int idx=match.Wall.Address(packet,i);
                if(!CloseTo(p,StackAt(idx)))continue;
#if TABLE_SOLO
                PickSolo(h,p,StackPose(idx),-1);
#else
                wallMoving=true;Pick(h,p,StackPose(idx));
#endif
                return true;
            }
            return false;
        }
#if TABLE_SOLO
        if(meld.Pending)return !chooseChiPair&&PickMeld(h,p);
        if(standing&&match.NeedsExchange&&OverExchange(p))return PickExchange(h,p);
        if(CanReach&&CloseTo(p,wallPoint)){
            if(wallMoving)return false;
            drawMotion.Start(p,Time.unscaledTime);
            PickSolo(h,p,StackPose(match.Wall.Next),-1);return true;
#else
        if(networkGame&&service.CanCollect&&CloseTo(p,discardPoint)){
            takingDiscard=true;Pick(h,p,Facing(match.From)*Quaternion.Euler(90,0,0));return true;
        }
        if(CanReach&&CloseTo(p,parked?parkedAt:wallPoint)){
            parked=false;
            if(networkGame&&service.CanPreDraw&&!service.Lift())return false;
            wallMoving=true;Pick(h,p,StackPose(match.Wall.Next));return true;
#endif
        }
#if TABLE_SOLO
        int pick=NearestFreeTile(p.x);
#else
        int pick=physics.Nearest(p.x);
#endif
        if(pick<0)return false;
        bool onRail=Mathf.Abs(p.z-rail)<.046f&&p.y>=-.022f&&p.y<.105f;
        if(!standing){
            int e=p.x<0?1:2;
            if(!onRail||Mathf.Abs(p.x-physics.X[e==1?0:physics.Count-1])>.046f||endGrip[1-h]==e)return false;
            endGrip[h]=e;flipStart[h]=lastPoint[h]=p;desktopDrag=desktop;
            Tap(rack.TransformPoint(p),5,.19f);return true;
        }
        if(!onRail||Mathf.Abs(p.x-physics.X[pick])>.020f)return false;
#if TABLE_SOLO
        if(tileHand<0)physics.Contact(pick,physics.X[pick],.027f,0);
        PickSolo(h,p,palmTiles[pick].localRotation,pick);return true;
#else
        movingTile=pick;
        physics.Contact(pick,physics.X[pick],.027f,0);
        Pick(h,p,palmTiles[pick].localRotation);return true;
#endif
    }
    static Vector3 AbsAxis(Vector3 v){return new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));}
    void DragPalm(int h,Vector3 p){
        lastPoint[h]=p;
#if TABLE_SOLO
        if(palms[h].active)DragSolo(h,p);
#else
        if(tileHand!=h)return;
        var q=dragRotation=GripPose(h)*Quaternion.Inverse(pickGrip)*pickRotation;
        var ext=AbsAxis(q*Vector3.right)*.012f+AbsAxis(q*Vector3.up)*.01675f+AbsAxis(q*Vector3.forward)*.00838f;
        p.y=Mathf.Max(ext.y+.001f,p.y);
        dragPosition=p;
        if(packet>=0){PoseBunch();return;}
        if(!takingDiscard)
            dragPosition.x=physics.Contact(movingTile,p.x,p.y,p.z-rail,ext.x,ext.y,ext.z);
        var t=movingTile>=0?palmTiles[movingTile]:drawProxy;
        t.localPosition=dragPosition;t.localRotation=dragRotation;
        if(networkGame)SendHeld(takingDiscard?-3:movingTile);
#endif
    }
    bool DrawToRail(int dest,Vector3 p,float y){
#if !TABLE_SOLO
        if(networkGame){
            if(!service.Draw(dest))return false;
            arrival=dest;arrivalX=p.x;arrivalY=y;
            return true;
        }
#endif
        int last=physics.Count;
        if(!match.Draw())return false;
        if(dest!=last)match.Move(last,dest);
        physics.Insert(-1,dest,p.x,y);
        return true;
    }
    bool MoveOnRail(int i,int dest){
#if !TABLE_SOLO
        if(networkGame)return service.Move(i,dest);
#endif
        return match.Move(i,dest);
    }
    bool DiscardFromRail(int i){
#if !TABLE_SOLO
        if(networkGame)return service.Discard(i);
#endif
        return match.CanDiscard(i)&&match.Discard(i);
    }
    void ReleasePalm(int h,Vector3 p,bool lost){
        endGrip[h]=0;desktopDrag=false;
#if TABLE_SOLO
        var grip=palms[h];
        if(!grip.active)return;
        int i=grip.index;
        bool drawn=grip.wall;
        if(!lost&&Mathf.Abs(p.x-grip.sample.x)<.018f)p.x=grip.position.x;
        grip.active=false;
        if(previewPalm==h){
            HidePreview();
            if(tileHand>=0)ShowPreview(tileHand);
        }
#else
        if(tileHand!=h)return;
        tileHand=-1;
        int i=movingTile;movingTile=-1;
        bool drawn=wallMoving;wallMoving=false;
        bool claim=takingDiscard;takingDiscard=false;
        if(networkGame)SendHeld(-2);
#endif
        bool over=!lost&&Mathf.Abs(p.x)<.25f&&Mathf.Abs(p.z-rail)<.069f&&p.y<.245f&&p.y>-.06f;
        if(packet>=0){
            if(over)PacketDone();else LayoutHand();return;
        }
#if TABLE_SOLO
        if(meld.Pending){ReleaseMeld(i,p,lost,grip.slot);return;}
        if(match.NeedsExchange){DropExchange(i,p,lost);return;}
#endif
        int dest=physics.Destination(i,p.x);
        physics.CancelContact();
        float y=Mathf.Clamp(p.y-.024f,0,.20f);
#if TABLE_SOLO
        if(i>=0&&(grip.arrange||DealerBusy||over)){
            if(over&&MoveOnRail(i,dest)){
                physics.Insert(i,dest,p.x,y);
                RemapOtherPalm(i,dest);
                Tap(rack.TransformPoint(p),7,.37f);
            }
            RefreshPlayerRail();
            readout.gameObject.SetActive(true);
            return;
        }
#endif
#if !TABLE_SOLO
        if(networkGame&&drawn&&!service.CanDraw){
            if(lost||service.ReturnSeat!=Me||CloseTo(p,wallPoint))service.PutBack();
            else{
                parked=true;
                parkedAt=new Vector3(Mathf.Clamp(p.x,-.23f,.23f),.045f,Mathf.Clamp(p.z,-.31f,.12f));
            }
        }else if(!lost&&claim){if(over&&service.Collect())Play(10);}
        else
#endif
        if(lost){LayoutHand();ClassicButtons();return;}
        else if(drawn){
#if TABLE_SOLO
            if(!over&&CanReach&&drawMotion.InRiver(p,wallPoint)&&match.Draw()){
                // Draw exactly once. If the rules disallow this discard,
                // the new tile must stay in the hand (not return to the wall).
                if(match.Discard(match.DrawnIndex)){
                    RememberDiscard(drawProxy);
                    Tap(rack.TransformPoint(p),11,.54f);
                    Debug.Log("MR_SOLO direct discard");
                }else{
                    physics.Append();Play(13);
                    match.Message=match.Style==2?"先打缺门，摸牌已上架":"此牌不能打，已上架";
                }
            }else
#endif
            if(over&&CanReach&&DrawToRail(dest,p,y)){
#if TABLE_SOLO
                RemapOtherPalm(-1,dest);
#endif
                Tap(rack.TransformPoint(p),8,.48f);
                Debug.Log("NIGHT_SALON wall to rack");
            }else Play(5);
        }else if(i>=0&&over){
            if(MoveOnRail(i,dest))physics.Insert(i,dest,p.x,y);
            Tap(rack.TransformPoint(p),7,.37f);
        }else if(i>=0&&p.z>-.198f&&p.z<.06f&&Mathf.Abs(p.x)<.215f&&p.y<.245f&&p.y>-.045f){
            if(match.Turn==Me&&DiscardFromRail(i)){
#if TABLE_SOLO
                RememberDiscard(palmTiles[i]);
                RemapOtherPalm(i,-1);
#endif
                physics.Remove(i);Tap(rack.TransformPoint(p),11,.54f);
                Debug.Log("NIGHT_SALON discard");
            }else{
                Play(13);match.Message=match.Turn!=Me?"等待对家":match.Phase==0?"请先摸牌":match.Style==2?"先打缺门":"此牌不能打";
            }
        }
#if !TABLE_SOLO
        if(networkGame){
            if(physics.Count!=match.Hands[Me].Count)physics.Reset(match.Hands[Me].Count);
            LayoutHand();ClassicButtons();
            return;
        }
#endif
        Changed();
    }
    void Finger(int h,Vector3 tipLocal,Vector3 prev){
#if TABLE_SOLO
        if(tableSettingsOpen||meld.Pending||match.NeedsExchange||palms[h].active||(DealerBusy&&!CanArrangeHand))return;
#else
        if(tileHand>=0)return;
#endif
        if(!readyRoll||!standing||report||claimPanel||exitPending||match.Won[Me])return;
        Vector3 diff=tipLocal-prev;
        if(diff.sqrMagnitude>.0016f||tipLocal.y<-.01f||tipLocal.y>.078f||Mathf.Abs(tipLocal.z-rail)>.053f)return;
#if TABLE_SOLO
        int i=NearestFreeTile(tipLocal.x);
#else
        int i=physics.Nearest(tipLocal.x);
#endif
        if(i<0||Mathf.Abs(physics.X[i]-tipLocal.x)>.018f)return;
        if(Mathf.Abs(diff.x)>.0006f&&tipLocal.y<.050f&&Mathf.Abs(tipLocal.z-rail)<.017f)
            physics.Push(i,diff.x*.82f);
        if(diff.y>.0003f&&prev.y<.026f+physics.Y[i]&&Mathf.Abs(tipLocal.z-rail)<.026f)
            physics.Lift(i,Mathf.Min(.056f,tipLocal.y-.008f));
#if TABLE_SOLO
        if(tileHand>=0||DealerBusy||match.Turn!=Me){sweep[h]=0;return;}
#endif
        if(Time.time-pushStart[h]>.50f||diff.z<-.002f){pushStart[h]=Time.time;sweep[h]=0;}
        if(tipLocal.y>.016f&&tipLocal.y<.062f&&diff.z>0)sweep[h]+=diff.z;
        if(sweep[h]>.046f&&tipLocal.z>rail+.020f){AskWin();sweep[h]=0;}
    }
    void TakeWater(int h,Vector3 local,Quaternion rotation){
        if(!WaterNow||toy.Intro||waterHand>=0||v[2]!=0||Time.time<splashUntil)return;
        waterHand=h;
        waterTwist=Quaternion.identity;
        Play(4);
    }
    void TowWater(int h,Vector3 local,Quaternion rotation,bool release){
        if(h!=waterHand)return;
        splash.SetPositionAndRotation(rack.TransformPoint(local),rotation*waterTwist);
        if(release)waterHand=-1;
    }
    void FireWater(int h){
        if(waterHand!=h||!WaterNow||toy.Intro||v[2]!=0)return;
        var p=splash.position;
        var away=desk.TransformPoint(0,.255f,.505f)-p;
        var here=eye.transform.position-p;
        float a=Vector3.Dot(away.normalized,splash.forward);
        float b=Vector3.Dot(here.normalized,splash.forward);
        if(Mathf.Max(a,b)<.56f){Play(5);return;}
        Command(a>b?8:7,false);
    }
    bool HasTile(int h){
#if TABLE_SOLO
        return palms[h].active;
#else
        return tileHand==h;
#endif
    }
#if TABLE_PICO
    bool NearSalon(int h){
        if(!tracking.valid[h]){
            if(HasTile(h)||endGrip[h]!=0)ReleasePalm(h,Vector3.zero,true);
            if(waterHand==h)waterHand=-1;pointKnown[h]=false;downOnKey[h]=false;
            return CapturesInput;
        }
#if TABLE_SOLO
        if(tracking.calibrating&&!tableSettingsOpen)return false;
        // A grip on either end of the rail must never click Cancel or Back.
        if(tableAligning&&(tracking.began[h]||tracking.pinching[h]||tracking.pinching[1-h]))return true;
#else
        if(tracking.calibrating)return false;
#endif
        Vector3 world=tracking.points[h];
        Vector3 p=rack.InverseTransformPoint(world);
        var finger=rack.InverseTransformPoint(tracking.indexTips[h]);
        if((Classic||IsMenu)&&hover[h].gameObject.activeSelf)hover[h].gameObject.SetActive(false);
        bool begin=tracking.began[h],end=tracking.ended[h];
        var prev=fingerPrev[h];bool was=pointKnown[h];
        pointKnown[h]=true;fingerPrev[h]=finger;
        if(waterHand==h){
            TowWater(h,p,tracking.angles[h],end);
            if(tracking.triggerDown[h])FireWater(h);return true;
        }
        if(waterHand>=0&&tracking.fingers[h]&&begin&&Vector3.Distance(p,splash.localPosition)<.14f){
            FireWater(waterHand);return true;
        }
        if(held[h]>=0)return false;
        if(HasTile(h)||endGrip[h]!=0){
            DragPalm(h,p);
            if(end)ReleasePalm(h,p,false);
            return true;
        }
        bool keyMode=Classic||IsMenu;
#if TABLE_SOLO
        // The additional solo modes normally use NearInput for their props.
        // Their settings key shares the same fingertip/trigger path as Mahjong.
        keyMode|=tableSettingsOpen||HitKey(TableSettingsKey,finger)||HitKey(TableSettingsKey,p);
#endif
        if(!keyMode&&!WaterNow)return false;
        if(!keyMode&&WaterNow&&v[2]==0&&waterHand<0&&!toy.Intro&&begin&&Vector3.Distance(p,splash.localPosition+Vector3.up*.02f)<.098f){
            TakeWater(h,p,tracking.angles[h]);return true;
        }
        if(!keyMode)return false;
        if(begin&&Classic&&Time.unscaledTime>lockInput&&BeginPalm(h,p,false))return true;
        if(!tracking.fingers[h]&&tracking.triggerDown[h]&&p.y>-.015f&&p.y<.1f&&Time.unscaledTime>lockInput){
            int gold=FindControl(p);
            if(gold>=0&&held[1-h]<0&&tileHand<0){Control(gold);return true;}
        }
#if TABLE_SOLO
        // While holding controllers only the gold point + trigger can
        // activate settings. A curled glove finger is not a second pointer.
        if(!tracking.fingers[h]&&(tableSettingsOpen||!IsMenu&&
            (HitKey(TableSettingsKey,finger)||HitKey(TableSettingsKey,p))))return true;
#endif
        int id=FindControl(finger);
        bool wasTouch=downOnKey[h];
        if(id<0||finger.y>.073f)downOnKey[h]=false;
        if(id>=0){
            float top=id<8?.052f:id==DiceKey?.047f:.032f;
            bool touched=finger.y<=top&&finger.y>-.009f;
            if(touched)downOnKey[h]=true;
            bool tap=tracking.fingers[h]&&touched&&!wasTouch&&was&&prev.y>top&&prev.y-finger.y<.075f;
            if(Time.unscaledTime>lockInput&&(tap||((begin||tracking.triggerDown[h])&&finger.y<.092f&&finger.y>-.015f))){
                if(held[1-h]<0&&tileHand<0)Control(id);
            }
            return true;
        }
#if TABLE_SOLO
        if(tableSettingsOpen||!IsMenu&&HitKey(TableSettingsKey,p))return true;
#endif
        if(Classic&&was&&!tracking.pinching[h])Finger(h,finger,prev);
        if(IsMenu&&FindControl(p)>=0)return true;
        return CapturesInput;
    }
#else
    Vector3 RayAt(Ray r,float y){
        Vector3 a=rack.InverseTransformPoint(r.origin),b=rack.InverseTransformDirection(r.direction);
        return a+b*((y-a.y)/Mathf.Min(-.0001f,b.y));
    }
    bool DesktopSalon(Ray r){
        Vector3 point=RayAt(r,.025f);
        bool start=Input.GetMouseButtonDown(0),finish=Input.GetMouseButtonUp(0);
        if(waterHand==1){
            var pos=point+Vector3.up*.085f;
            var target=point.z<-.33f?eye.transform.position:desk.TransformPoint(0,.255f,.505f);
            TowWater(1,pos,Quaternion.LookRotation(target-rack.TransformPoint(pos)),finish);
            if(Input.GetMouseButtonDown(1))FireWater(1);
            return true;
        }
        if(held[1]>=0)return false;
        if(Classic&&(tileHand==1||desktopDrag)){
            Vector3 pos=point;
            if(!desktopDrag){
                pos.y=Mathf.Abs(pos.z-rail)<.032f&&!Input.GetKey(KeyCode.LeftShift)?.047f:.085f;
                if(Input.GetMouseButtonDown(1))desktopTwist=Quaternion.Euler(23,0,0)*Quaternion.Inverse(pickRotation);
                desktopTwist=Quaternion.Euler(15*Input.mouseScrollDelta.y,0,0)*desktopTwist;
            }
            DragPalm(1,pos);
            if(finish)ReleasePalm(1,pos,false);
            return true;
        }
        if(start&&WaterNow&&!toy.Intro&&v[2]==0){
            RaycastHit hitToy;
            if(splash.GetComponent<BoxCollider>().Raycast(r,out hitToy,3f)){
                TakeWater(1,point,rack.rotation);return true;
            }
        }
        if(!IsMenu&&!Classic)return false;
        if(!start)return CapturesInput;
        if(Time.unscaledTime<lockInput)return true;
        int id=FindControl(RayAt(r,point.z<-.38f?.031f:.015f));
        if(id>=0){Control(id);return true;}
        if(Classic)BeginPalm(1,point,true);
        return CapturesInput;
    }
#endif
}
#endif
