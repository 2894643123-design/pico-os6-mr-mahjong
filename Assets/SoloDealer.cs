#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
using System.Collections.Generic;

public partial class NightTable {
    // Own the current tile transforms until the motion finishes. Rebuilding
    // the pool mid-flight would replace a drawn tile by a different object.
    readonly Transform[,] botTiles=new Transform[4,18];
    readonly int[,] botValues=new int[4,18];
    readonly Transform[] lastRiverTile=new Transform[4];
    readonly SalonGlove[] dealerHands=new SalonGlove[6];
    readonly int[] dealerGroups=new int[4];
    Transform nextDrawTile;
    IEnumerator<float> dealerAnimation;
    float dealerElapsed;
    string dealerCaption;
    [System.NonSerialized] public float dealerSpeed=1;
    public bool DealerBusy {get{return dealerAnimation!=null;}}
    enum DealerEnd {Shuffle,Arrange,Packet,Action}
    DealerEnd dealerEnd;

    void ResetDealer(){
        if(dealerAnimation!=null)dealerAnimation.Dispose();
        dealerAnimation=null;
        foreach(var hand in dealerHands)if(hand!=null)hand.Hide();
        System.Array.Clear(dealerGroups,0,4);
        RefreshDealerLayout();
    }
    void DisposeDealer(){
        ResetDealer();
        for(int i=0;i<dealerHands.Length;i++){
            if(dealerHands[i]!=null)dealerHands[i].Dispose();
            dealerHands[i]=null;
        }
    }
    void RefreshDealerLayout(){
        nextDrawTile=null;
        System.Array.Clear(botTiles,0,botTiles.Length);
        System.Array.Clear(lastRiverTile,0,4);
    }
    void RememberDiscard(Transform thrown){
        if(!AnyNewDealerGroup()||!thrown)return;
        // An immediate call animates the very same tile that just left the
        // player's rack. Detach it before the next hand pose is applied.
        int k=match.LastDiscardIndex;
        if(k>=0&&k<physics.Count&&palmTiles[k]==thrown)
            for(int i=k;i<physics.Count-1;i++)palmTiles[i]=palmTiles[i+1];
        int n=match.Rivers[Me].Count;
        thrown.localPosition=RiverAt(Me,n,n+1);
        thrown.localRotation=RiverRotation(Me,n);
        thrown.localScale=Vector3.one*RiverScale(n+1);
        lastRiverTile[Me]=thrown;
    }
    SalonGlove DealerHand(int p,int hand=1){
        int i=2*(p-1)+hand;
        if(dealerHands[i]==null)dealerHands[i]=new SalonGlove(field,hand,trim);
        return dealerHands[i];
    }
    void DealerControls(){
        if(tableSettingsOpen){TableSettingsRow();return;}
        ResetActionStrip();
        for(int i=0;i<8;i++)Key(i,"");
        TableSettingsButton();
        Key(5,exitPending?"确认离桌":"离桌");
        if(exitPending)Key(0,"取消");
        else if(CanArrangeHand)MenuButton(SortKey,-.321f,"理牌");
        marker.gameObject.SetActive(false);jumpMark.gameObject.SetActive(false);
        callout.text=exitPending?"离开本局？":dealerCaption;
        callout.characterSize=.0178f/6.4f;
        readout.gameObject.SetActive(true);
    }
    void PerformDealer(DealerEnd end,string caption,IEnumerator<float> movement){
        dealerElapsed=0;dealerEnd=end;dealerCaption=caption;dealerAnimation=movement;
        DealerControls();TickDealer(0);
    }
    void TickDealer(float dt){
        if(exitPending||tableSettingsOpen)return;
        if(dealerEnd==DealerEnd.Action&&CanArrangeHand){
            physics.Step(dt);
            flip=Mathf.MoveTowards(flip,1,dt*3.6f);
            PoseHand();
        }
        dealerElapsed+=Mathf.Min(dt,.05f)*Mathf.Clamp(dealerSpeed,.1f,32f);
        if(dealerAnimation.MoveNext())return;
        dealerAnimation.Dispose();dealerAnimation=null;
        foreach(var hand in dealerHands)if(hand!=null)hand.Hide();
        if(dealerEnd==DealerEnd.Shuffle){
            float duration=(packet>=0?1.95f:1.16f)/Mathf.Max(1,dealerSpeed);
            seatTime=Time.time;dealTime=seatTime+duration;turnAt=dealTime+.25f;
            secondRoll=false;RollDice(true);LayoutHand();ClassicButtons();
        }else if(dealerEnd==DealerEnd.Packet){
            PacketDone();
            if(packet<0)ArrangeDealerHands();
        }else if(dealerEnd==DealerEnd.Arrange){
            LayoutHand();ClassicButtons();
        }else{
            Changed();
            if(!DealerBusy&&match.Turn!=Me)turnAt=Time.time+.15f/Mathf.Max(1,dealerSpeed);
        }
    }
    static float EaseDealer(float t,float a,float b){
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    }
    static Vector3 CarryArc(Vector3 a,Vector3 b,float t,float h){
        return Vector3.Lerp(a,b,t)+Vector3.up*(4*t*(1-t)*h);
    }
    void StartDealer(){
        if(!Classic)return;
        // Hold the dice timer while the face-down tiles return to the machine.
        seatTime=Time.time+10;dieTime=-10;
        for(int i=0;i<(packet>=0?4:8);i++)gates[i].localPosition=gateHome[i]-Vector3.up*.04f;
        PerformDealer(DealerEnd.Shuffle,"洗牌",ShuffleDealer());
    }
    IEnumerator<float> ShuffleDealer(){
        // Two concentric lanes of face-down tiles swept into the centre.
        // Keep every other rendered tile below the felt until the gates rise.
        int n=Mathf.Min(used,42);
        for(int i=0;i<used;i++){
            tiles[i].gameObject.SetActive(i<n);
            if(i<n)tiles[i].GetComponent<MeshFilter>().sharedMesh=faces[31];
        }
        int click=0;
        while(true){
            float t=Mathf.Clamp01(dealerElapsed/1.68f);
            float sweep=EaseDealer(t,.08f,.74f);
            for(int i=0;i<n;i++){
                bool outer=i>=18;
                float a=(outer?(i-18)/24f:i/18f)*2*Mathf.PI;
                float sink=EaseDealer(t,outer?.75f:.60f,outer?.97f:.82f);
                float theta=a+sweep*(outer?1.43f:-1.67f);
                float radius=(outer?.221f:.159f)+Mathf.Sin(3*a+11*t)*.009f;
                var tile=tiles[i];
                tile.localPosition=new Vector3(Mathf.Sin(theta),0,Mathf.Cos(theta))*Mathf.Lerp(radius,.063f,sink)
                    +Vector3.up*(.009f-.078f*(1-EaseDealer(t,0,.11f))-.066f*EaseDealer(sink,.52f,.96f));
                tile.localRotation=Quaternion.Euler(0,theta*Mathf.Rad2Deg+22*Mathf.Sin(15*t+7*i),0)*Quaternion.Euler(-90,0,0);
            }
            for(int p=1;p<match.Seats;p++){
                float x=.11f*Mathf.Cos(8*t+.32f*p),z=-.19f-.038f*Mathf.Sin(8*t+.32f*p);
                float raised=1-EaseDealer(t,0,.15f)+EaseDealer(t,.68f,.97f);
                var r=Facing(p);
                var pt=r*new Vector3(x,.024f+raised*.095f,z-raised*.17f);
                DealerHand(p).Controller(pt,r*Quaternion.Euler(8,-15-20*Mathf.Sin(8*t),-6),.08f,false);
            }
            if(t>=.11f+click*.09f&&click<9){Tap(tiles[click*3].position,4+click%3,.18f);click++;}
            if(t>=1)break;
            yield return t;
        }
    }
    void ArrangeDealerHands(){
        PerformDealer(DealerEnd.Arrange,"理牌",StraightenDealer());
    }
    IEnumerator<float> StraightenDealer(){
        while(true){
            float t=Mathf.Clamp01(dealerElapsed/.81f);
            for(int p=1;p<match.Seats;p++){
                int n=match.Hands[p].Count;var r=Facing(p);
                float u=EaseDealer(t,.18f+.04f*p,.66f+.04f*p);
                float a=Mathf.Lerp(-90,16,u);
                float h=.006f+.016f*Mathf.Abs(Mathf.Cos(a*Mathf.Deg2Rad))+.008f*Mathf.Abs(Mathf.Sin(a*Mathf.Deg2Rad));
                float pitch=Mathf.Lerp(.026f,.025f,u);
                for(int i=0;i<n;i++){
                    var tile=botTiles[p,i];
                    tile.localPosition=r*new Vector3((i-(n-1)*.5f)*pitch,h,-.321f+.013f*Mathf.Sin(u*Mathf.PI));
                    tile.localRotation=r*Quaternion.Euler(a,0,0);
                }
                float grip=EaseDealer(t,0,.2f)*(1-EaseDealer(t,.79f,1));
                for(int k=0;k<2;k++){
                    float side=k==0?-1:1;
                    var pos=r*new Vector3(side*((n-1)*pitch*.5f+.008f+.046f*(1-grip)),
                        h+.008f+.061f*(1-grip),-.321f+.013f*Mathf.Sin(u*Mathf.PI)-.053f*(1-grip));
                    DealerHand(p,k).Demonstrate(pos,r*Quaternion.Euler(18,-side*21,-side*(8-14*u)),grip);
                }
            }
            if(t>=1)break;
            yield return t;
        }
        Play(8);
    }
    void TakeDealerPacket(int j){
        PerformDealer(DealerEnd.Packet,match.WindMark(match.Wall.Seat(j))+"家抓牌",DealerPacket(j));
    }
    IEnumerator<float> DealerPacket(int j){
        int p=match.Wall.Seat(j),n=match.Wall.Count(j);
        var r=Facing(p);
        var home=r*new Vector3(.09f,.105f,-.389f);
        while(true){
            float t=Mathf.Clamp01(dealerElapsed/.65f);
            float u=EaseDealer(t,.28f,.80f);
            for(int k=0;k<n;k++){
                int address=match.Wall.Address(j,k);
                bunch[k].localPosition=CarryArc(StackAt(address),PacketEnd(j,k),u,.10f);
                bunch[k].localRotation=Quaternion.Slerp(StackPose(address),r*Quaternion.Euler(-90,0,0),u);
            }
            var point=(bunch[0].localPosition+bunch[n-1].localPosition)*.5f;
            var grip=EaseDealer(t,.10f,.29f)*(1-EaseDealer(t,.80f,.93f));
            var reach=EaseDealer(t,0,.26f)*(1-EaseDealer(t,.83f,1));
            DealerHand(p).Demonstrate(CarryArc(home,point,reach,.045f),r*Quaternion.Euler(20,-8,-4),grip,false,n>1?.044f:.023f);
            if(t>=1)break;
            yield return t;
        }
    }
    Vector3 DealerRest(int p){
        return Facing(p)*new Vector3(.126f,.101f,-.387f);
    }
    // The contact point follows the same curve as the physical tile. A
    // second movement may keep the pinch closed across the entire flight.
    IEnumerable<float> CarryDealer(int p,Transform tile,Vector3 to,Quaternion end,float size,
        float duration,int show=-1,bool held=false,bool keep=false){
        var start=tile.localPosition;var pose=tile.localRotation;
        float scale=tile.localScale.x,begin=dealerElapsed;
        float reach=held?0:.29f,release=keep?1:.79f;
        var home=DealerRest(p);var r=Facing(p);var handModel=DealerHand(p);
        float height=Mathf.Clamp((to-start).magnitude*.31f,.050f,.127f);
        bool revealed=false,landed=false;
        while(true){
            float t=Mathf.Clamp01((dealerElapsed-begin)/duration);
            float u=EaseDealer(t,reach,release);
            float high=4*u*(1-u);
            var pt=CarryArc(start,to,u,height)+r*Vector3.right*(high*.015f);
            tile.localPosition=pt;
            tile.localRotation=Quaternion.Slerp(pose,end,u)*Quaternion.Euler(0,8*high,-9*high);
            tile.localScale=Vector3.one*Mathf.Lerp(scale,size,u);
            if(show>=0&&!revealed&&u>.31f){
                tile.GetComponent<MeshFilter>().sharedMesh=faces[show];revealed=true;
            }
            float stretch=(held?1:EaseDealer(t,0,reach))*(keep?1:1-EaseDealer(t,release,1));
            float closure=(held?1:EaseDealer(t,.18f,reach))*(keep?1:1-EaseDealer(t,release,.91f));
            var grip=CarryArc(home,pt+Vector3.up*.004f,stretch,.06f);
            handModel.Demonstrate(grip,r*Quaternion.Euler(15+11*high,-13+12*stretch,6*high),closure,false,size*.031f);
            if(!keep&&t>=release&&!landed){
                if(show>=0)DealerTap(tile.position,p);else Tap(tile.position,7,.36f);
                landed=true;
            }
            if(t>=1)break;
            yield return t;
        }
    }
    void DealerTurn(){
        int p=match.Turn;
        bool wasReady=match.Ready[p];
        int original=match.Hands[p].Count;
        bool draw=match.Phase==SalonRules.DrawPhase;
        if(draw&&!match.StepBot())return;
        int picked=match.DrawnIndex;
        int[] heldBefore=match.Hands[p].ToArray();
        int norths=match.Norths[p],groups=match.GroupCount(p);
        int northIndex=match.Ready[p]?picked:match.Hands[p].IndexOf(30);
        int kan=match.KanFace;
        int upgrade=-1;
        for(int g=0;g<groups;g++)if(kan>=0&&match.GroupCode(p,g)==kan+34)upgrade=g;
        if(!match.StepBot()){Changed();return;}
        int n=match.Hands[p].Count;
        bool north=match.Norths[p]!=norths;
        bool add=upgrade>=0&&match.GroupCode(p,upgrade)==kan+68;
        bool closed=match.GroupCount(p)>groups;
        bool discard=!north&&!add&&!closed&&n==heldBefore.Length-1&&match.From==p&&match.LastDiscardIndex>=0&&
            match.LastDiscardIndex<heldBefore.Length&&heldBefore[match.LastDiscardIndex]==match.Last;
        int which=north?northIndex:add?System.Array.IndexOf(heldBefore,kan):discard?match.LastDiscardIndex:-1;
        if(closed)dealerGroups[p]=match.GroupCount(p);
        var tile=draw?nextDrawTile:null;
        if(tile)botTiles[p,original]=tile;
        string label=match.WindMark(p)+"家";
        PerformDealer(DealerEnd.Action,label+(draw?"摸牌":"出牌"),
            DealerMove(p,heldBefore,tile,which,picked,closed?groups:add?upgrade:-1,north,discard,!wasReady&&match.Ready[p],label));
    }
    IEnumerator<float> DealerMove(int p,int[] hand,Transform fresh,int which,int picked,int group,bool north,bool discard,bool declared,string label){
        var r=Facing(p);
        bool cut=fresh&&which==picked&&discard;
        if(fresh){
            var end=r*new Vector3((hand.Length-2)*.0125f+.043f,cut?.083f:.021f,-.321f);
            Tap(fresh.position,5,.23f);
            foreach(float f in CarryDealer(p,fresh,end,r*Quaternion.Euler(16,0,0),.746f,.65f,-1,false,cut))yield return f;
        }
        if(group>=0){
            int code=match.GroupCode(p,group);
            bool add=match.GroupKind(p,group)==5;
            dealerCaption=callout.text=label+(add?"加杠":"暗杠");
            int slot=0;
            for(int i=0;i<hand.Length;i++)if(hand[i]==code%34){
                bool back=!add&&(slot==0||slot==3);
                int side=ExposedSide(p,group);
                var to=r*(add?RowAt(group,side,3,side)+Vector3.up*MeldRise:RowAt(group,slot,4,-1));
                foreach(float f in CarryDealer(p,botTiles[p,i],to,r*MeldPose(add,back),MeldSize,.39f,back?-1:ExposedArt(p,group,add?3:slot)))yield return f;
                if(add)break;
                slot++;
            }
        }else if(which>=0&&which<hand.Length&&botTiles[p,which]){
            int riverCount=match.Rivers[p].Count;
            // An immediate opponent call may already have removed the discard.
            if(!north&&AnyNewDealerGroup())riverCount++;
            riverCount=Mathf.Max(riverCount,1);
            var target=north?r*NorthAt(match.Norths[p]-1):RiverAt(p,riverCount-1,riverCount);
            var rotation=north?r*Quaternion.Euler(90,0,0):RiverRotation(p,riverCount-1);
            var thrown=botTiles[p,which];
            dealerCaption=callout.text=label+(north?"拔北":declared?"立直":cut?"摸切":"手切");
            foreach(float f in CarryDealer(p,thrown,target,rotation,north?.65f:RiverScale(riverCount),cut?.43f:.62f,TileArt(hand[which],!north&&match.LastRed),cut))yield return f;
            if(!north)lastRiverTile[p]=thrown;
            if(!cut&&fresh&&which!=picked){
                // Slide the neighbours to the new sort position before the
                // drawn copy enters, including duplicates and hand-edge cuts.
                int insert=which;
                if(!north){
                    insert=match.Hands[p].LastIndexOf(hand[picked]);
                    if(insert<0)insert=which;
                    if(insert!=which){
                        float begin=dealerElapsed;
                        while(true){
                            float t=EaseDealer(dealerElapsed-begin,0,.17f);
                            for(int k=Mathf.Min(insert,which);k<=Mathf.Max(insert,which);k++){
                                if(k==which)continue;
                                float x=(k-(hand.Length-2)*.5f+t*(insert<which?1:-1))*.025f;
                                botTiles[p,k].localPosition=r*new Vector3(x,.020f,-.321f);
                            }
                            if(t>=1)break;
                            yield return t;
                        }
                    }
                }
                var gap=r*new Vector3((insert-(hand.Length-2)*.5f)*.025f,.020f,-.321f);
                foreach(float f in CarryDealer(p,fresh,gap,r*Quaternion.Euler(16,0,0),.746f,.45f))yield return f;
            }
        }
    }
    bool AnyNewDealerGroup(){
        for(int p=1;p<match.Seats;p++)if(match.GroupCount(p)>dealerGroups[p])return true;
        return false;
    }
    bool StageAutoCall(){
        if(DealerBusy)return true;
        for(int p=1;p<match.Seats;p++){
            int g=dealerGroups[p];
            if(match.GroupCount(p)<=g)continue;
            dealerGroups[p]=match.GroupCount(p);
            int code=match.GroupCode(p,g);
            if(code>=102||match.From<0||match.From==p)continue;
            int count=code>=68?4:3;
            int slot=ExposedSide(p,g);
            PerformDealer(DealerEnd.Action,match.WindMark(p)+"家"+(code>=68?"杠":code>=34?"碰":"吃")+NameOf(match.Last),
                DealerCollect(p,g,count,slot));
            return true;
        }
        return false;
    }
    IEnumerator<float> DealerCollect(int p,int g,int count,int side){
        var r=Facing(p);int source=match.From;
        var river=lastRiverTile[source];
        if(!river){
            int n=match.Rivers[source].Count;
            river=AddFace(TileArt(match.Last,match.LastRed),RiverAt(source,n,n+1),RiverRotation(source,n),RiverScale(n+1));
        }
        int before=match.Hands[p].Count+count-1,removed=0;
        for(int i=0;i<count;i++){
            if(i==side)continue;
            int face=match.Melds[p][ExposedIndex(p,g,i)];
            for(int k=0;k<before;k++){
                if(botValues[p,k]!=face||(removed&(1<<k))!=0||!botTiles[p,k])continue;
                removed|=1<<k;
                foreach(float f in CarryDealer(p,botTiles[p,k],r*RowAt(g,i,count,side),r*MeldPose(false,false),MeldSize,.34f,ExposedArt(p,g,i)))yield return f;
                break;
            }
        }
        foreach(float f in CarryDealer(p,river,r*RowAt(g,side,count,side),r*MeldPose(true,false),MeldSize,.54f)){
            int dest=0;
            for(int k=0;k<before;k++)if((removed&(1<<k))==0&&botTiles[p,k]){
                float start=(k-(before-1)*.5f)*.025f;
                float end=(dest++-(match.Hands[p].Count-1)*.5f)*.025f;
                botTiles[p,k].localPosition=r*new Vector3(Mathf.SmoothStep(start,end,f),.020f,-.321f);
            }
            yield return f;
        }
        Play(10);
    }
}
#endif
