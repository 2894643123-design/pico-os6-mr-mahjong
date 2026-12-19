#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using UnityEngine;
public partial class NightTable {
    float handReveal=1;
    static Quaternion Side(int i){return Quaternion.Euler(0,-90*i,0);}
    static Vector3 RiverSlot(int index,int count){
        int row=Mathf.Min(index/6,2);
        int col=index-row*6;
#if TABLE_SOLO
        return new Vector3((col-2.5f)*RiverPitch(count),.00095f+.01116f*RiverScale(count),-.095f-row*.032f);
#else
        float pitch=count<=22?.0215f:Mathf.Min(.0215f,.155f/(count-14.5f));
        return new Vector3((col-2.5f)*pitch,.009f,-.095f-row*.032f);
#endif
    }
#if TABLE_SOLO
    bool RiverSide(int p,int i){return match.IsRiichi&&i>=0&&match.RiichiDiscard[p]==i;}
    Quaternion RiverRotation(int p,int i){
        return Facing(p)*Quaternion.Euler(0,RiverSide(p,i)?90:0,0)*Quaternion.Euler(90,0,0);
    }
    static float RiverPitch(int n){return n<=20?.0215f:Mathf.Min(.0215f,.132f/(n-14.5f));}
    static float RiverScale(int n){return RiverPitch(n)*(.642f/.0215f);}
    Vector3 RiverAt(int p,int i,int n){
        Vector3 at=RiverSlot(i,n);
        int side=match.RiichiDiscard[p];
        if(match.IsRiichi&&side>=0&&side<=i&&Mathf.Min(side/6,2)==Mathf.Min(i/6,2)){
            // Allow for the longer edge, keeping the first six slots in
            // each row and extending the third row as usual.
            at.x+=(i==side?.5f:1f)*.014f*RiverScale(n);
        }
        return Facing(p)*at;
    }
    int UraIndex(int index){
        if(!match.IsRiichi||match.UraIndicators[0]<0)return -1;
        for(int k=0;k<5;k++)if(match.UraIndicators[k]>=0){
            int a=match.Wall.IndicatorAddress(k);
            if(index==a||index==a+1)return k;
        }
        return -1;
    }
    float StackPitch(int side){return Mathf.Min(.0236f,.423f/match.Wall.Width(side));}
    float StackSize(int index){return .715f*(StackPitch(match.Wall.Side(index))/.0236f);}
#endif
    public Transform jumpMark,pointsBar;
    public Transform[] stakes;
    public TextMesh[] balances,winds;
    bool secondRoll,fourPort=true,showFu;
    int packet=-1,scoreSeat=-1;
#if !TABLE_SOLO
    int flight=-1;
    readonly Transform[] passing=new Transform[4];
#endif
    float packetAt;
    readonly Transform[] bunch=new Transform[4];
    readonly Vector3[] goals=new Vector3[180];
    int wallCount;
    Quaternion Facing(int p){return Side((p-Me+4)%4);}
    Vector3 StackAt(int index){
        var w=match.Wall;
        int s=w.Side(index);
#if TABLE_SOLO
        bool loose=packet<0&&w.Loose(index);
        int slot=loose?0:index;
        s=w.Side(slot);
        float x=((w.Width(s)-1)*.5f-w.Column(slot))*StackPitch(s);
        s=(s+match.Dealer)%match.Seats;
        // Keep the dora on its original stack after a riichi win. Slide
        // its lower tile inward. At a corner the two newly exposed rows
        // must be shorter than the two original walls to avoid crossing.
        bool pair=UraIndex(index)>=0;
        if(pair&&!w.Upper(index))return Facing(s)*new Vector3(.84f*x,.00752f,-.193f);
        float half=.01116f*StackSize(slot);
        return Facing(s)*new Vector3(x,.00095f+half+(w.Upper(index)&&!loose&&!pair?half*2+.00035f:0),-.231f);
#else
        float x=((w.Width(s)-1)*.5f-w.Column(index))*.0236f;
        bool loose=w.Loose(index);
        if(loose)x-=.0236f;
        return Facing(s)*new Vector3(x,.0086f+(w.Upper(index)&&!loose?.0168f:0),-.231f);
#endif
    }
    Quaternion StackPose(int i){
#if TABLE_SOLO
        int side=match.Wall.Side(packet<0&&match.Wall.Loose(i)?0:i);
        return Facing((side+match.Dealer)%match.Seats)*Quaternion.Euler(match.Wall.Face(i)>=0||UraIndex(i)>=0?90:-90,0,0);
#else
        return Facing(match.Wall.Side(i))*Quaternion.Euler(match.Wall.Face(i)>=0?90:-90,0,0);
#endif
    }
    bool MyPacket{get{return packet>=0&&match.Wall.Seat(packet)==Me;}}
    bool[] taken=new bool[136];
    void LayoutHand(){
        if(!Classic)return;
#if TABLE_SOLO
        if(DealerBusy)return;
        RefreshDealerLayout();
        cutVerts.Clear();drawnMarks.Clear();heldMarks.Clear();
#endif
        used=0;
        foreach(var t in quantities)if(t)t.gameObject.SetActive(false);
        var w=match.Wall;
        int target=packet>=0?w.Address(packet,0):w.Next;
        if(target>=0)wallPoint=StackAt(target);
        bool hideNext=wallMoving;
        bool autoDeal=!MyPacket;
#if !TABLE_SOLO
        hideNext|=parked;
        bool hideCall=takingDiscard;
        autoDeal&=!networkGame;
        if(networkGame)for(int p=0;p<match.Seats;p++)if(p!=Me){
            hideNext|=service.Holds[p].Index==-1;hideCall|=service.Holds[p].Index==-3;
        }
#endif
        if(packet>=0){
            System.Array.Clear(taken,0,taken.Length);
            for(int j=0;j<=packet;j++)
                if(j<packet||wallMoving||autoDeal)
                    for(int k=0;k<w.Count(j);k++)taken[w.Address(j,k)]=true;
        }
        for(int i=0;i<match.Total;i++){
            if(packet>=0?taken[i]:(!w.Visible(i)||(i==target&&hideNext)))continue;
            int face=w.Face(i);
#if TABLE_SOLO
            int pair=UraIndex(i);
            bool under=pair>=0&&!w.Upper(i);
            if(under)face=match.UraIndicators[pair];
            float size=StackSize(packet<0&&w.Loose(i)?0:i);
            AddFace(face<0?31:TileArt(face,match.WallRed(i)),StackAt(i),StackPose(i),under?size*.825f:size);
            if(i==target)nextDrawTile=tiles[used-1];
#else
            AddFace(face<0?31:face,StackAt(i),StackPose(i),.715f);
#endif
        }
        wallCount=used;
        pointsBar.gameObject.SetActive(match.IsRiichi);
        for(int j=0;j<4;j++){
            int p=(j+Me)%4;
#if TABLE_SOLO
            char wind=p<match.Seats?match.WindMark(p):' ';
            northTrays[j].gameObject.SetActive(match.Style==1&&p<match.Seats);
#else
            char wind="东南西北"[p];
#endif
            if(j>0)winds[j-1].text=p<match.Seats?wind.ToString():"";
            balances[j].transform.parent.gameObject.SetActive(p<match.Seats);
            stakes[j].gameObject.SetActive(p<match.Seats&&match.Ready[p]&&match.Pot>0);
            balances[j].text=p<match.Seats?wind+"   "+((match.Style==1?35000:25000)+match.Scores[p]):"";
        }
        if(packet>=0){
            for(int j=0;j<=packet;j++){
                int p=w.Seat(j);
                if(j==packet&&!autoDeal&&!wallMoving)break;
                for(int k=0;k<w.Count(j);k++){
                    int idx=w.Address(j,k);
                    int art=p==Me?w.DealtFace(j,k):31;
#if TABLE_SOLO
                    art=TileArt(art,match.WallRed(idx));
#endif
                    var t=AddFace(art,StackAt(idx),StackPose(idx),.75f);
                    if(j==packet)bunch[k]=t;
#if !TABLE_SOLO
                    else if(j==flight)passing[k]=t;
#endif
                    else {t.localPosition=PacketEnd(j,k);t.localRotation=Facing(p)*Quaternion.Euler(-90,0,0);}
                }
            }
            if(wallMoving)PoseBunch();
        }else for(int p=0;p<match.Seats;p++){
            var r=Facing(p);
            int count=match.Hands[p].Count;
            bool reveal=match.Won[p]||match.Phase==3;
            bool extra=match.Won[p]&&!match.SelfDraw[p]&&match.WinTile[p]>=0;
            for(int i=0;i<count+(extra?1:0);i++){
#if !TABLE_SOLO
                if(p!=Me&&networkGame&&service.Holds[p].Index==i&&!reveal)continue;
#endif
                int name=i<count?match.Hands[p][i]:match.WinTile[p];
                int art=name;
#if TABLE_SOLO
                art=TileArt(name,i<count?match.HandRed(p,i):match.WinRed(p));
#endif
                if(p==Me&&i<count){
                    palmTiles[i]=AddFace(art,Vector3.zero,Quaternion.identity,.75f);
                    continue;
                }
                float x=(i-(count-1)*.5f)*.025f+(i>=count?.006f:0);
                if(p==Me&&i==count&&count>0)x=physics.X[count-1]+.031f;
                var pos=r*new Vector3(x,reveal?(p==Me?.0164f:.0093f):.020f,p==Me?rail:-.321f);
                AddFace(reveal?art:31,pos,r*Quaternion.Euler(reveal?90:16,0,0),.746f);
#if TABLE_SOLO
                if(p!=Me&&i<count){
                    botTiles[p,i]=tiles[used-1];
                    botValues[p,i]=name;
                }
#endif
            }
            int n=match.Rivers[p].Count;
            for(int i=0;i<n;i++){
#if TABLE_SOLO
                var at=RiverAt(p,i,n);
                if(meld.Pending&&p==meld.Source&&i==n-1){
                    meldOrigin=at;
                    if(meldRiverHeld)continue;
                }
                var rotation=RiverRotation(p,i);
                AddFace(TileArt(match.Rivers[p][i],match.RiverRed(p,i)),at,rotation,RiverScale(n));
                MarkCut(at,rotation,RiverScale(n),RiverSide(p,i),match.RiverDrawn(p,i));
                if(i==n-1)lastRiverTile[p]=tiles[used-1];
#else
                var at=r*RiverSlot(i,n);
                if(p==match.From&&i==n-1){
                    discardPoint=at;
                    if(hideCall)continue;
                }
                float scale=n<=22?.642f:Mathf.Min(.642f,.149f/((n-14.5f)*.032f));
                AddFace(match.Rivers[p][i],at,r*Quaternion.Euler(90,0,0),scale);
#endif
            }
#if TABLE_SOLO
            RenderExposed(p);
            if(p==Me)RenderMelds();
            for(int i=0;i<match.Norths[p];i++)
                AddFace(30,r*NorthAt(i),r*Quaternion.Euler(90,0,0),.65f);
#else
            int total=match.Melds[p].Count;
            for(int i=0;i<total;i++){
                var at=new Vector3(.216f-(total-1-i)*.022f,.009f,-.255f);
                AddFace(match.Melds[p][i],r*at,r*Quaternion.Euler(90,0,0),.66f);
            }
            for(int i=0;i<match.Norths[p];i++)
                AddFace(30,r*new Vector3(-.215f+i*.022f,.009f,-.255f),r*Quaternion.Euler(90,0,0),.65f);
            if(networkGame&&p!=Me&&service.Holds[p].Index!=-2&&match.Phase!=3)
                remoteTile[p]=AddFace(31,Vector3.zero,Quaternion.identity,.75f);
#endif
        }
        if(packet<0){
            PoseHand();
#if TABLE_SOLO
            if(wallMoving){
                int id=TileArt(match.Preview,match.WallRed(w.Next));
#else
            if(parked)AddFace(31,parkedAt,Quaternion.Euler(-90,0,0),.75f);
            if(wallMoving||takingDiscard){
                int id=takingDiscard?match.Last:match.Preview;
#endif
                drawProxy=AddFace(id<0?31:id,dragPosition,dragRotation,.75f);
            }
        }
#if TABLE_SOLO
        ApplyCuts();
#endif
        EndLayout();
        if(!readyRoll)for(int i=0;i<used;i++){goals[i]=tiles[i].localPosition;tiles[i].localPosition-=Vector3.up*.055f;}
        Guide();
    }
    Vector3 PacketEnd(int j,int k){
        int p=match.Wall.Seat(j);
        return Facing(p)*new Vector3((j/4*4+k-6.2f)*.026f,.0165f,p==Me?rail:-.321f);
    }
    void PoseBunch(){
        var w=match.Wall;
        for(int k=0;k<w.Count(packet);k++){
            var tr=bunch[k];
            tr.localPosition=dragPosition+dragRotation*new Vector3((k-(w.Count(packet)-1)*.5f)*.025f,0,0);
            tr.localRotation=dragRotation;
        }
    }
    void PacketDone(){
#if !TABLE_SOLO
        if(networkGame){service.Deal();LayoutHand();ClassicButtons();return;}
#endif
        packetAt=Time.time;
        if(++packet==match.Wall.PacketCount){packet=-1;physics.Reset(match.Hands[Me].Count);}
        Play(7);LayoutHand();ClassicButtons();
    }
    void Guide(){
        var target=wallPoint;
        bool active=readyRoll&&!report&&!claimPanel&&!exitPending;
#if TABLE_SOLO
        if(DealerBusy)active=false;
        if(meld.RiverReady)target=meldOrigin;
        active=active&&tileHand<0&&(CanReach||MyPacket||meld.RiverReady);
#else
        bool collect=networkGame&&service.CanCollect;
        bool returning=networkGame&&service.ReturnSeat==Me;
        if(collect)target=discardPoint;
        active=active&&!(networkGame&&service.Busy&&!returning)&&
            ((tileHand<0&&(CanReach||MyPacket||collect))||returning);
#endif
        marker.gameObject.SetActive(active);
        bool jump=active&&packet==12;
        jumpMark.gameObject.SetActive(jump);
        if(!active)return;
        var bob=Vector3.up*(.034f+.007f*Mathf.Sin(Time.time*3.6f));
        marker.localPosition=target+bob;
        marker.localRotation=Quaternion.Euler(36,Mathf.Sin(Time.time*2)*12,0);
        if(jump){
            jumpMark.localPosition=StackAt(match.Wall.Address(packet,1))+bob;
            jumpMark.localRotation=marker.localRotation;
        }
    }
    void PoseHand(){
        int count=match.Hands[Me].Count;
        bool revealed=match.Won[Me]||match.Phase==3;
        float incline=Mathf.Lerp(-90,23,flip);
        if(revealed)incline=Mathf.Lerp(23f,90,handReveal);
        float rad=Mathf.Deg2Rad*incline;
        // The long edge rolls on the support as the front is lifted.
        float height=.0078f+.01675f*Mathf.Abs(Mathf.Cos(rad))+.00838f*Mathf.Abs(Mathf.Sin(rad));
        // Roll across the felt on the long edge. Keep the row centred on
        // the rail at both ends of the motion, with a small forward stroke.
        float stroke=Mathf.Sin(flip*Mathf.PI);
        height+=.003f*stroke;
        for(int i=0;i<count;i++){
            Transform t=palmTiles[i];
#if TABLE_SOLO
            if(meld.Used(i)){t.gameObject.SetActive(false);continue;}
            var grip=GripForTile(i);
            if(grip!=null){
                t.localPosition=grip.position;t.localRotation=grip.rotation;continue;
            }
            if(match.NeedsExchange){
                int slot=exchange.Slot(i);
                if(slot>=0){t.localPosition=ExchangeAt(slot);t.localRotation=Quaternion.Euler(-90,0,0);continue;}
            }
#else
            if(i==movingTile&&tileHand>=0){
                t.localPosition=dragPosition;t.localRotation=dragRotation;continue;
            }
#endif
            t.localPosition=new Vector3(physics.X[i],height+physics.Y[i],rail+.009f*stroke);
            t.localRotation=Quaternion.Euler(incline,0,0);
        }
        for(int j=0;j<2;j++){
            edges[j].gameObject.SetActive(!standing&&readyRoll&&count>0);
            if(count>0){
                edges[j].localPosition=new Vector3(physics.X[j==0?0:count-1],.009f+(endGrip[0]==j+1||endGrip[1]==j+1?.005f:0),rail-.022f);
            }
        }
    }
    int lastReportedWinner=-1;
    bool laidDown;
    void Changed(){
#if TABLE_SOLO
        if(StageAutoCall())return;
        LocalCallCue();
#endif
        if(physics.Count!=match.Hands[Me].Count)physics.Reset(match.Hands[Me].Count);
        if(match.Winner!=lastReportedWinner){
            lastReportedWinner=match.Winner;
            if(match.Winner>=0){report=true;scoreSeat=match.Winner;showFu=false;}
        }
        if(match.Phase==3){standing=true;report=true;}
#if TABLE_SOLO
        SeriesResult();
#endif
        if(!laidDown&&(match.Won[Me]||match.Phase==3)){
            if(match.Won[Me])physics.Reset(match.Hands[Me].Count);
            laidDown=true;handReveal=0;
        }
        turnAt=Time.time+(match.Phase==0?.42f:.72f);
#if TABLE_SOLO
        ReconcileTileGrips();
#else
        physics.CancelContact();
        tileHand=movingTile=-1;wallMoving=false;
        takingDiscard=false;
        if(!networkGame)
#endif
            exitPending=false;
        lockInput=Time.unscaledTime+.23f;
        LayoutHand();ClassicButtons();
    }
    void HandTick(){
        float dt=Time.deltaTime;
#if TABLE_SOLO
        if(tableSettingsOpen)return;
        TurnSuits();
        UpdatePreview();
        if(DealerBusy){TickDealer(dt);return;}
#endif
        if(!readyRoll){
            float f=Mathf.Clamp01((Time.time-seatTime)/(dealTime-seatTime));
            hub.localPosition=Vector3.up*.028f*Mathf.Sin(Mathf.Min(f*2.5f,1)*Mathf.PI);
            for(int j=0;j<8;j++){
                if(packet>=0&&j>=4)continue;
                float slide=Mathf.SmoothStep(0,1,(f-(j<4?.30f:.48f))/.5f);
                gates[j].localPosition=gateHome[j]+Vector3.down*(1-slide)*.04f;
            }
            for(int j=0;j<used;j++){
                float k=Mathf.SmoothStep(0,1,(f-(j<wallCount?.30f:.48f))/.5f);
                tiles[j].localPosition=goals[j]-Vector3.up*.055f*(1-k);
            }
            if(Time.time>=dealTime){
                readyRoll=true;Play(7);LayoutHand();ClassicButtons();
#if TABLE_SOLO
                if(packet<0)ArrangeDealerHands();
#endif
            }
            return;
        }
        Guide();
        if(packet>=0){
            int flying=MyPacket?-1:packet;
#if !TABLE_SOLO
            var moving=bunch;
            if(networkGame){flying=flight;moving=passing;}
#endif
            if(flying>=0){
#if TABLE_SOLO
                TakeDealerPacket(flying);return;
#else
                float f=Mathf.Clamp01((Time.time-packetAt)*3.5f);
                for(int k=0;k<match.Wall.Count(flying);k++){
                    int address=match.Wall.Address(flying,k);
                    var piece=moving[k];
                    piece.localPosition=Vector3.Lerp(StackAt(address),PacketEnd(flying,k),Mathf.SmoothStep(0,1,f))+Vector3.up*.06f*Mathf.Sin(f*Mathf.PI);
                    piece.localRotation=Quaternion.Slerp(StackPose(address),Facing(match.Wall.Seat(flying))*Quaternion.Euler(-90,0,0),f);
                }
                if(f>=1){
                    if(networkGame){flight=-1;LayoutHand();return;}
                    PacketDone();
                }
#endif
            }
            return;
        }
        physics.Step(dt);
        if(standing)flip=Mathf.MoveTowards(flip,1,dt*3.6f);
        else {
            if(endGrip[0]+endGrip[1]!=3&&!desktopDrag)flip=Mathf.MoveTowards(flip,0,dt*4.5f);
            else {
                float a=desktopDrag?FlipAmount(1):Mathf.Min(FlipAmount(0),FlipAmount(1));
                flip=Mathf.MoveTowards(flip,a,dt*9f);
                if(flip>.77f){
                    standing=true;endGrip[0]=endGrip[1]=0;desktopDrag=false;
                    lockInput=Time.unscaledTime+.24f;Play(8);LayoutHand();ClassicButtons();
                    Debug.Log("NIGHT_SALON two edge flip");
                }
            }
        }
        handReveal=Mathf.MoveTowards(handReveal,1f,dt*3.8f);PoseHand();
#if !TABLE_SOLO
        if(networkGame)return;
#endif
        if(report||exitPending||!standing||claimPanel)return;
#if TABLE_SOLO
        if(tileHand>=0&&!arrangingGrip)return;
#else
        if(tileHand>=0)return;
#endif
        if(match.Turn!=0&&match.Phase!=3&&Time.time>=turnAt){
#if TABLE_SOLO
            DealerTurn();
#else
            if(match.StepBot()){
                Play(match.Phase==1?5:11);
                Changed();
            }
#endif
        }
    }
    float FlipAmount(int h){
        var v=lastPoint[h]-flipStart[h];
        float amount=(Mathf.Max(0,v.y)*.85f+Mathf.Max(0,v.z)*.78f)/.073f;
        if(!desktopDrag)amount=Mathf.Min(amount,Mathf.Min(v.y,v.z)/.018f);
        return Mathf.Clamp01(amount);
    }
    void AskWin(){
#if TABLE_SOLO
        if(meld.Pending||DealerBusy)return;
#endif
        if(packet>=0||match.Dead[Me]||exitPending||claimPanel||match.Turn!=Me||(match.Phase!=1&&match.Phase!=2)||tileHand>=0||report)return;
#if !TABLE_SOLO
        if(networkGame&&(service.Busy||service.BellSeat>=0))return;
#endif
        claimPanel=true;ClassicButtons();Play(13);lockInput=Time.unscaledTime+.35f;
    }
    string Gains(){
        string result="";
#if TABLE_SOLO
        for(int i=0;i<match.Seats;i++)result+=(i==0?"":"    ")+match.WindMark(i)+" "+
            (match.Series?(StartingPoints+match.Scores[i]).ToString():(match.Scores[i]>0?"+":"")+match.Scores[i]);
#else
        for(int i=0;i<match.Seats;i++)result+=(i==0?"":"     ")+"东南西北"[i]+" "+(match.Scores[i]>0?"+":"")+match.Scores[i];
#endif
        return result;
    }
    static string Split(string s,int max){
        if(string.IsNullOrEmpty(s))return "";
        string output="";
        while(s.Length>max){
            int split=s.LastIndexOf('·',max);if(split<max/2)split=max;
            output+=s.Substring(0,split).Trim()+"\n";s=s.Substring(split).TrimStart('·',' ');
        }
        return output+s;
    }
    int NextWinner(int start){
        for(int i=1;i<=match.Seats;i++){int p=(i+start)%match.Seats;if(match.Won[p])return p;}
        return -1;
    }
    string Items(int p){
        string detail=showFu?match.FuDetails[p]:match.WinDetails[p];
        string unit=showFu?"符":match.IsRiichi?"翻":"番";
        if(string.IsNullOrEmpty(detail))return match.WinNotes[p];
        string[] parts=detail.Split('·');
        for(int i=0;i<parts.Length;i++){
            string part=parts[i].Trim();
            if(part.Length>0&&char.IsDigit(part[part.Length-1])&&(match.IsRiichi||match.Style==3))part+=unit;
            parts[i]=part;
        }
        return Split(string.Join(" · ",parts),23);
    }
    void ClassicButtons(){
#if TABLE_SOLO
        ResetActionStrip();
        ResetScoreSurface();
        if(tableSettingsOpen){TableSettingsRow();return;}
#endif
        for(int i=0;i<8;i++)Key(i,"");
        for(int i=0;i<6;i++)playOps[i]=0;
#if TABLE_SOLO
        if(DealerBusy){DealerControls();return;}
        TableSettingsButton();
#endif
#if !TABLE_SOLO
        ShowComms();
#endif
        Key(5,exitPending?"确认离桌":"离桌");
        readout.gameObject.SetActive(true);
#if TABLE_SOLO
        // Separate the readout from the melds, rack and exchange guides.
        readout.localPosition=new Vector3(0,.028f,-.381f);
        readout.GetChild(0).localScale=new Vector3(.94f,.8f,.29f);
#else
        readout.localPosition=new Vector3(0,.012f,-.288f);
#endif
        sheet.gameObject.SetActive(report||claimPanel);
        hub.gameObject.SetActive(!report&&!claimPanel);
        Guide();
        string s=match.Message;
        if(!readyRoll)s=packet<0?"升牌":secondRoll?"二掷定墩":"首掷定方";
        else if(packet>=0)s=MyPacket?(packet==12?"跳牌   拿两张上牌":packet>12?"抓一张放上牌架":"抓四张放上牌架    "+(1+packet/4)+" / 3"):"东南西北"[match.Wall.Seat(packet)]+"家抓牌";
        else if(!standing){
#if TABLE_PICO
            s="双手捏住牌列两端，向前上方翻起";
#else
            s="按住两端任意一张，向前拖起整排";
#endif
        }
#if !TABLE_SOLO
        else if(networkGame&&service.BellSeat>=0){
            string action=service.BellAction==2?"碰":service.BellAction==4?"杠":"吃";
            s="东南西北"[service.BellSeat]+"家"+action+"  "+NameOf(match.Last)+"   ";
            s+=service.ReturnSeat>=0?(service.ReturnSeat==Me?"请把牌放回金标":"等待还牌"):service.CanCollect?"取牌放到牌架":"等待取牌";
        }else if(networkGame&&(service.CanPreDraw||service.PreSeat==Me))s="等待应答 · 可先拿牌";
#endif
        else if(match.Phase==0&&match.Turn==Me)s=match.CanChooseSuit&&match.Missing[0]>=0?"缺"+"万筒条"[match.Missing[0]]+"    摸金标处的牌":"摸金标处的牌";
        if(match.Dead[Me]&&s.Length>14)s="停和 · 陪打";
        startLabel.text=packet>=0?"配牌":"余 "+match.Left;
        if(exitPending){callout.text="离开本局？";Key(0,"取消");return;}
#if TABLE_SOLO
        if(standing&&readyRoll&&(match.NeedsExchange||match.NeedsSuit)){OpeningKeys();return;}
        if(meld.Pending){
            if(chooseChiPair){PairKeys();return;}
            Key(0,"取消");Key(1,meld.CanCycle?"换一组":"");
            PackActions();
            callout.characterSize=.0165f/6.4f;
            callout.text=MeldPrompt();
            return;
        }
#endif
        if(claimPanel||report){
            string replay="再来";
#if TABLE_SOLO
            string penalty=claimPanel?match.PenaltyText:"";
            if(match.Series)replay=LastHand?"再开一场":"下一局";
#else
            if(networkGame&&!service.Host)replay="";
            string penalty=claimPanel?(networkGame?service.PenaltyText:match.PenaltyText):"";
#endif
            sheetTitle.text=claimPanel?(penalty!=""?"确认报和？":match.Phase==2?"确认荣和":"确认自摸"):Split(match.Result!=""?match.Result:match.Message,27);
            sheetNote.text=claimPanel?(penalty!=""?penalty:match.Phase==2?"和  "+NameOf(match.Last):"和  "+NameOf(match.Drawn)):Split(match.Breakdown,29);
            if(report&&scoreSeat>=0&&match.Won[scoreSeat]){
                int p=scoreSeat;
                string amount=match.WinFan[p]+(match.IsRiichi?" 翻":" 番");
                if(match.IsRiichi&&match.WinFu[p]>0)amount+="   "+match.WinFu[p]+" 符";
                sheetTitle.text="东南西北"[p]+"家"+(match.SelfDraw[p]?"自摸":"荣和")+"   "+NameOf(match.WinTile[p])+"     "+amount;
#if TABLE_SOLO
                sheetTitle.text=match.WindMark(p)+sheetTitle.text.Substring(1);
#endif
                sheetNote.text=Items(p);
                if(!string.IsNullOrEmpty(match.FuDetails[p]))Key(1,showFu?"役种":"符明细");
                if(NextWinner(p)!=p)Key(2,"下一家");
            }
            int titles=sheetTitle.text.Split('\n').Length;
            sheetTitle.characterSize=(titles>1?.013f:sheetTitle.text.Length>17?.0165f:.024f)/6.4f;
            int lines=sheetNote.text.Split('\n').Length;
            sheetNote.characterSize=Mathf.Min(.015f,.051f/lines)/6.4f;
            sheetScore.text=Gains();
#if TABLE_SOLO
            if(report)PaintScoreSurface();
#endif
            callout.text=claimPanel?"":match.Phase==3?"本局结束":match.Message;
#if TABLE_SOLO
            if(report&&match.Series)callout.text=ScoreSummary();
#endif
            Key(0,claimPanel?"确认":match.Phase==3?replay:"继续");if(claimPanel)Key(1,"取消");
            return;
        }
#if !TABLE_SOLO
        if(parked)s="拿起放下的牌，放回金标";
#endif
#if TABLE_SOLO
        if(match.Series&&standing)s=RoundTitle()+"    "+s;
        if(CanArrangeHand)MenuButton(SortKey,-.321f,"理牌");
#endif
        callout.characterSize=(s.Length>20?.013f:.0178f)/6.4f;
        callout.text=s;
        if(!standing||match.Turn!=Me)return;
#if !TABLE_SOLO
        if(networkGame&&service.BellSeat>=0)return;
#endif
        if(match.CanChooseSuit){
            for(int j=0;j<3;j++){Key(j,"缺"+"万筒条"[j]);playOps[j]=100+j;}
#if TABLE_SOLO
            PackActions();
#endif
            return;
        }
        if(match.Phase==0)return;
        int at=0;
        if(!match.Dead[Me]){Key(at,(match.Options&1)!=0?(match.Phase==2?"荣和":"自摸"):"报和");playOps[at++]=1;}
        for(int bit=2;bit<=64;bit*=2){
            if((match.Options&bit)==0||at>=5)continue;
            Key(at,bit==2?"碰":bit==4?"杠":bit==8?"吃":bit==16?"过":bit==32?(match.Declaring?"取消立直":"立直"):"拔北");
            playOps[at++]=bit;
        }
#if TABLE_SOLO
        PackActions();
#endif
    }
}
#endif
