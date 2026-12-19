#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;

// Copied only into the single-player project. Run on a freshly reopened
// scene, in the same assembly as NightTable, without entering Play Mode.
public partial class NightTable {
    static void TrialCheck(bool ok,string step){
        if(!ok)throw new System.InvalidOperationException("MR_SOLO failed: "+step);
    }
    void TrialKey(int id,string text){
        var t=keys[id];
        TrialCheck(t.gameObject.activeInHierarchy&&labels[id].text==text&&
            FindControl(t.localPosition)==id&&FindControl(labels[id].transform.localPosition)==id,
            "button "+id+" expected "+text+", got "+labels[id].text);
    }
    void TrialLobby(){
        TrialCheck(IsMenu&&!customPack&&!quitPending&&selector.gameObject.activeInHierarchy&&
            hub.gameObject.activeInHierarchy&&heading.text==Application.productName&&other.text=="",
            "lobby after "+selectedStyle);
        TrialCheck(!guest.gameObject.activeSelf&&!splash.gameObject.activeSelf&&!sheet.gameObject.activeSelf,
            "game elements leaked into lobby");
        foreach(var t in props)TrialCheck(!t.gameObject.activeInHierarchy,"visible prop in lobby");
        TrialKey(0,"开始人机");TrialKey(5,"退出游戏");TrialKey(7,"定位");
        if(selectedStyle<7)TrialKey(6,"自定义");
        if(selectedStyle==3)TrialKey(3,fourPort?"四口机":"八口机");
        for(int i=0;i<keys.Length;i++){
            bool visible=i==0||i==1||i==5||i==7||i==4||((i==2||i==6)&&selectedStyle<7)||(i==3&&(selectedStyle==3||selectedStyle<2));
            TrialCheck(keys[i].gameObject.activeSelf==visible,"unexpected lobby key "+i);
        }
        for(int i=0;i<10;i++)
            TrialCheck(choices[i].gameObject.activeInHierarchy&&FindControl(choices[i].localPosition)==60+i,
                "selector "+i);
    }
    void TrialLeave(){
        TrialKey(5,"离桌");Control(5);
        if(Classic){
            TrialCheck(exitPending,"leave confirmation");
            TrialKey(0,"取消");TrialKey(5,"确认离桌");Control(0);
            TrialCheck(Classic&&!exitPending,"cancel leave");
            Control(5);TrialCheck(exitPending,"repeat leave confirmation");
        }else TrialCheck(mode==1&&confirm==92,"leave solo game");
        Control(5);TrialLobby();
    }
    void FastDealer(){
        for(int i=0;i<350&&DealerBusy;i++)TickDealer(.045f);
        TrialCheck(!DealerBusy,"dealer animation finished");
    }
    void TrialRaise(){
        FastDealer();
        // Advance animation deadlines instead of waiting for an editor frame.
        seatTime=Time.time-3f;dealTime=Time.time-1f;
        SalonTick();FastDealer();
        TrialCheck(readyRoll&&Classic&&!standing&&field.gameObject.activeInHierarchy,"raise "+selectedStyle);
    }
    void TrialStand(){
        var a=new Vector3(physics.X[0],.025f,rail);
        var b=new Vector3(physics.X[physics.Count-1],.025f,rail);
        var up=new Vector3(0,.06f,.06f);
        TrialCheck(BeginPalm(0,a,false)&&BeginPalm(1,b,false),"take both rail ends");
        DragPalm(0,a+up);DragPalm(1,b+up);
        TrialCheck(FlipAmount(0)>.99f&&FlipAmount(1)>.99f,"two-hand flip gesture");
        // No deltaTime in edit mode. Finish the interpolated pose, then let
        // the game's regular tick evaluate the gesture and enable interaction.
        flip=1;HandTick();
        ReleasePalm(0,a+up,false);ReleasePalm(1,b+up,false);
        TrialCheck(standing&&tileHand<0,"stand hand");
    }
    void TrialPacketDeal(){
        var w=match.Wall;
        TrialCheck(secondRoll&&packet==0&&wallCount==136&&dieSeed==w.Dice[2]+w.Dice[3],"four-port dice");
        var drop=new Vector3(.01f,.06f,rail);
        var riverPoint=new Vector3(0,.07f,-.13f);
        for(int p=0;p<=12;p+=4){
            int count=p==12?2:4;
            TrialCheck(MyPacket&&packet==p&&w.Count(p)==count&&marker.gameObject.activeSelf&&
                jumpMark.gameObject.activeSelf==(p==12)&&wallCount==136-p*4,"packet guide "+p);
            var start=StackAt(w.Address(p,0));
            if(p==12)TrialCheck(w.Address(p,0)==48&&w.Address(p,1)==52,"east jump addresses");
            TrialCheck(BeginPalm(1,start,false),"pick packet "+p);
            DragPalm(1,riverPoint);
            for(int i=0;i<count;i++)TrialCheck(bunch[i].gameObject.activeInHierarchy&&
                bunch[i].GetComponent<MeshFilter>().sharedMesh==faces[w.DealtFace(p,i)],"packet face "+p+"/"+i);
            ReleasePalm(1,riverPoint,false);
            TrialCheck(packet==p&&wallCount==136-p*4&&match.Rivers[0].Count==0&&!wallMoving&&tileHand<0,
                "packet released in river must return "+p);
            TrialCheck(BeginPalm(1,start,false),"recover packet "+p);
            DragPalm(1,drop);ReleasePalm(1,drop,true);
            TrialCheck(packet==p&&wallCount==136-p*4&&marker.gameObject.activeSelf,"lost packet "+p);
            TrialCheck(BeginPalm(1,start,false),"retake packet "+p);
            DragPalm(1,drop);ReleasePalm(1,drop,false);
            TrialCheck(packet==p+1,"place packet "+p);
            for(int j=0;j<3;j++){packetAt=Time.time-1f;HandTick();FastDealer();}
        }
        TrialCheck(packet==-1&&w.Next==53&&wallCount==83&&match.Left==83&&physics.Count==14&&
            match.Hands[0].Count==14&&match.Drawn==w.DealtFace(12,1)&&match.Phase==SalonRules.DiscardPhase,
            "dealer receives 4+4+4+2 exactly once");
        Debug.Log("MR_SOLO four-port groups, cancelled drops and jump passed");
    }
    void TrialDraw(){
        TrialStand();
        var drop=new Vector3(.19f,.06f,rail);
        var riverPoint=new Vector3(0,.07f,-.13f);
        int left=match.Left,head=match.Wall.Next,face=match.Preview;
        TrialCheck(CanReach&&BeginPalm(1,wallPoint,false),"pick first draw");
        DragPalm(1,riverPoint);ReleasePalm(1,riverPoint,true);
        TrialCheck(CanReach&&match.Left==left&&match.Wall.Next==head&&match.Preview==face&&
            match.Hands[0].Count==13&&match.Rivers[0].Count==0&&tileHand<0&&!wallMoving,"lost draw");
        TrialCheck(BeginPalm(1,wallPoint,false),"retake draw");
        DragPalm(1,drop);ReleasePalm(1,drop,false);
        TrialCheck(match.Phase==SalonRules.DiscardPhase&&match.Left==left-1&&match.Drawn==face&&
            match.Hands[0].Count==14&&physics.Count==14&&match.Rivers[0].Count==0,"draw to rail");
        int drawnIndex=match.DrawnIndex;
        TrialCheck(drawnIndex>=0&&BeginPalm(1,palmTiles[drawnIndex].localPosition,false)&&movingTile==drawnIndex,
            "pick from rail");
        DragPalm(1,riverPoint);
        tracking.valid[1]=false;NearSalon(1);
        TrialCheck(tileHand<0&&match.Hands[0].Count==14&&match.Rivers[0].Count==0&&
            match.Phase==SalonRules.DiscardPhase,"lost tracking after rail pickup");

        // Use a legal seed with no immediate AI claim. Otherwise a successful
        // discard can vanish from the river in the same frame as a pung/chow.
        int seed=1;
        for(;seed<=64;seed++){
            var probe=new SalonRules();
            if(probe.Start(0,seed)&&probe.Draw()&&probe.Discard(probe.DrawnIndex)&&
                probe.Rivers[0].Count==1&&probe.Phase==SalonRules.DrawPhase&&probe.Turn==1)break;
        }
        var next=new SalonRules();
        TrialCheck(seed<=64&&next.Start(0,seed),"unclaimed riichi opening");
        BeginBoard(next);TrialRaise();TrialStand();
        face=match.Preview;left=match.Left;head=match.Wall.Next;
        int[] before=match.Hands[0].ToArray();
        TrialCheck(BeginPalm(1,wallPoint,false)&&wallMoving&&movingTile<0,"take directly from wall");
        DragPalm(1,riverPoint);ReleasePalm(1,riverPoint,false);
        TrialCheck(match.Left==left-1&&match.Wall.Next==head+1&&match.Rivers[0].Count==1&&
            match.Rivers[0][0]==face&&physics.Count==13&&match.Hands[0].Count==13&&match.Turn==1&&
            !wallMoving&&tileHand<0,"direct wall to river");
        for(int i=0;i<before.Length;i++)TrialCheck(match.Hands[0][i]==before[i],"unchanged rail "+i);
        turnAt=Time.time-1f;HandTick();
        TrialCheck(DealerBusy&&match.Left==left-2,"south bot draws");
        for(int i=0;i<11;i++)TickDealer(.044f);
        TrialShot("Dealer",new Vector3(.085f,.03f,-.11f),65);
        FastDealer();
        TrialCheck(match.Hands[1].Count==13&&match.LastDiscardIndex>=0,"south bot discards");
        Debug.Log("MR_SOLO tracking loss, rail, direct discard and AI draw passed");
    }
    void TrialPlace(int index){
        bool fromRiver=index<0;
        int slot=fromRiver?meld.RiverSlot:meld.SlotFor(index);
        TrialCheck(slot>=0&&BeginPalm(1,fromRiver?meldOrigin:palmTiles[index].localPosition,false),
            "take meld piece "+index);
        var target=MeldTarget(slot);
        var grip=target+new Vector3(.007f,.009f,0);
        DragPalm(1,grip);
        var tile=fromRiver?riverInHand:palmTiles[index];
        TrialCheck(Vector3.Distance(tile.localPosition,target)<.0001f,"meld snap "+index);
        ReleasePalm(1,grip,false);
    }
    void TrialCalls(){
        foreach(int op in new[]{SalonRules.Chi,SalonRules.Pon,SalonRules.Kan}){
            var g=new SalonRules();
            TrialCheck(g.Start(0,251),"call fixture");
            int side=op==SalonRules.Chi?3:op==SalonRules.Pon?2:1;
            g.From=side;g.Last=4;g.Rivers[side].Add(4);g.Turn=0;
            g.Phase=SalonRules.ResponsePhase;g.Options=op|SalonRules.Pass;
            g.Hands[0].Clear();
            g.Hands[0].AddRange(new[]{2,3,4,4,4,5,6,8,10,11,12,17,20});
            BeginBoard(g);TrialRaise();TrialStand();
            int button=System.Array.IndexOf(playOps,op);
            TrialCheck(button>=0,"missing call "+op);
            Control(button);
            if(op==SalonRules.Chi){
                TrialCheck(chooseChiPair&&meld.ChoiceCount==3&&!meldGuide.gameObject.activeSelf&&
                    !BeginPalm(1,palmTiles[0].localPosition,false),"choose before staging a chow");
                for(int i=0;i<3;i++){
                    TrialKey(i+1," ");
                    TrialCheck(FindControl(actionFaces[i*2].localPosition)==i+1&&
                        FindControl(actionFaces[i*2+1].localPosition)==i+1,"chow icon hotspots");
                }
                TrialShot("ChooseChow",new Vector3(0,.02f,-.337f),43);
                Control(1);
            }
            TrialCheck(meld.Pending&&meldGuide.gameObject.activeSelf&&!meld.RiverReady&&
                !BeginPalm(1,meldOrigin,false),"must place own tiles first");
            TrialPlace(op==SalonRules.Chi?0:2);
            if(op==SalonRules.Chi)TrialShot("Meld",new Vector3(.125f,0,-.245f),44);
            TrialCheck(meld.Pending&&match.Hands[0].Count==13,"staged call");
            Control(0);
            TrialCheck(!meld.Pending&&!meldGuide.gameObject.activeSelf&&g.Hands[0].Count==13&&
                g.Rivers[side].Count==1&&g.GroupCount(0)==0,"cancel staged call");
            Control(button);
            if(op==SalonRules.Chi){
                TrialCheck(chooseChiPair&&meld.CanCycle,"chi group selector");
                Control(3);
                TrialCheck(meld.Face(1)==5&&meld.Face(2)==6&&!chooseChiPair,"third chow");
                Control(1);TrialCheck(chooseChiPair,"change group");
                Control(2);
                TrialCheck(meld.Face(1)==3&&meld.Face(2)==5,"alternate chi group");
            }
            int a=op==SalonRules.Chi?1:2,b=op==SalonRules.Chi?5:3;
            TrialCheck(BeginPalm(0,palmTiles[a].localPosition,false)&&
                BeginPalm(1,palmTiles[b].localPosition,false),"dual call pickup "+op);
            var pa=MeldTarget(palms[0].slot);var pb=MeldTarget(palms[1].slot);
            TrialCheck((pa-pb).magnitude>.02f,"distinct call slots "+op);
            DragPalm(0,pa);DragPalm(1,pb);
            ReleasePalm(1,pb,false);
            TrialCheck(meld.Used(b)&&!meld.Used(a)&&HeldPalmIndex(0)==a,"release second meld tile first");
            ReleasePalm(0,pa,false);
            for(int i=0;i<13;i++)if(meld.SlotFor(i)>=0)TrialPlace(i);
            TrialCheck(meld.RiverReady&&marker.gameObject.activeSelf&&g.Rivers[side].Count==1,"river pickup ready");
            int sideways=meld.RiverSlot;
            TrialPlace(-1);
            TrialCheck(!meld.Pending&&g.Rivers[side].Count==0&&g.GroupCount(0)==1&&
                g.GroupCode(0,0)==(op==SalonRules.Chi?3:op==SalonRules.Pon?38:72)&&
                ExposedSide(0,0)==sideways&&physics.Count==(op==SalonRules.Kan?10:11),"commit call "+op);
            if(op==SalonRules.Kan){
                int left=g.Left;
                TrialCheck(g.Wall.Replacing&&CanReach&&BeginPalm(1,wallPoint,false),"replacement draw");
                var drop=new Vector3(.18f,.06f,rail);
                DragPalm(1,drop);ReleasePalm(1,drop,false);
                TrialCheck(!g.Wall.Replacing&&g.Wall.Supplements==1&&g.Left==left-1&&
                    physics.Count==11&&g.Phase==SalonRules.DiscardPhase,"replacement lands");
            }
        }
        Debug.Log("MR_SOLO chi, pon, kan, snap, cancel and replacement passed");
    }
    void TrialExchange(){
        TrialStand();
        TrialCheck(match.ManualOpening&&match.NeedsExchange&&exchangeGuide.gameObject.activeInHierarchy&&
            !CanReach&&!marker.gameObject.activeSelf&&!BeginPalm(1,wallPoint,false),"exchange before drawing");
        int[] trio=new int[3];int n=0,different=-1;
        for(int suit=0;suit<3&&n<3;suit++){
            n=0;
            for(int i=0;i<13;i++)if(match.Hands[0][i]/9==suit&&n<3)trio[n++]=i;
        }
        TrialCheck(n==3,"three matching exchange tiles");
        for(int i=0;i<13;i++)
            if(match.Hands[0][i]/9!=match.Hands[0][trio[0]]/9){different=i;break;}
        int a=trio[0],b=trio[1];
        TrialCheck(BeginPalm(0,palmTiles[a].localPosition,false)&&!BeginPalm(1,palmTiles[a].localPosition,false)&&
            BeginPalm(1,palmTiles[b].localPosition,false),"two different exchange grips");
        DragPalm(0,ExchangeAt(0));DragPalm(1,ExchangeAt(1));ReleasePalm(1,ExchangeAt(1),false);
        TrialCheck(HeldPalmIndex(0)==a&&exchange.Count==1&&exchange.Index(1)==b,"second hand places first");
        ReleasePalm(0,ExchangeAt(0),false);
        TrialCheck(exchange.Count==2&&exchange.Index(0)==a&&!keys[0].gameObject.activeSelf,"confirm disabled");
        TrialCheck(BeginPalm(0,ExchangeAt(0),false),"take back from exchange");
        var rackPos=new Vector3(physics.X[a],.04f,rail);
        DragPalm(0,rackPos);ReleasePalm(0,rackPos,false);
        TrialCheck(exchange.Count==1&&exchange.Index(0)<0,"cancel an exchange tile");
        if(different>=0){
            TrialCheck(BeginPalm(0,palmTiles[different].localPosition,false),"try other suit");
            DragPalm(0,ExchangeAt(2));ReleasePalm(0,ExchangeAt(2),false);
            TrialCheck(exchange.Count==1,"reject mixed suits");
        }
        TrialKey(1,"重选");Control(1);
        TrialCheck(exchange.Count==0,"empty exchange");
        for(int i=0;i<3;i++){
            TrialCheck(BeginPalm(0,palmTiles[trio[i]].localPosition,false),"exchange pick");
            DragPalm(0,ExchangeAt(i));ReleasePalm(0,ExchangeAt(i),false);
            TrialCheck(exchange.Index(i)==trio[i]&&
                Vector3.Dot(palmTiles[trio[i]].localRotation*Vector3.back,Vector3.down)>.99f,"face down exchange");
            if(i==1)TrialShot("Exchange",new Vector3(0,.02f,-.312f),47);
        }
        TrialKey(0,"确认");Control(0);
        TrialCheck(!match.NeedsExchange&&exchange.Count==0&&!exchangeGuide.gameObject.activeSelf&&
            match.NeedsSuit&&!CanReach&&match.Hands[0].Count==13,"suit choice after exchange");
        for(int i=0;i<4;i++)TrialCheck(match.Missing[i]<0&&!suitMarks[i].gameObject.activeSelf,"suits hidden");
        for(int i=0;i<3;i++){
            TrialKey(i,"缺"+"万筒条"[i]);
            TrialCheck(FindControl(actionFaces[i].localPosition)==i,"suit hotspot "+i);
        }
        TrialShot("ChooseSuit",new Vector3(0,.02f,-.337f),43);
        Control(2);
        TrialCheck(!match.NeedsSuit&&match.Missing[0]==2&&CanReach,"chosen suit unlocks draw");
        for(int i=0;i<4;i++)TrialCheck(suitMarks[i].gameObject.activeInHierarchy&&match.Missing[i]>=0&&
            suitMarks[i].GetComponent<MeshFilter>().sharedMesh==faces[9*match.Missing[i]],"revealed suit "+i);
        TrialShot("VoidSuits",Vector3.zero,77);
        Debug.Log("MR_SOLO manual exchange, two grips, undo and four void suits passed");
    }
    void TrialWaitStrip(){
        var g=new SalonRules{RuleOptions=248};
        TrialCheck(g.Start(0,52),"wait fixture");
        g.Hands[0].Clear();
        g.Hands[0].AddRange(new[]{0,1,2,9,10,11,18,19,20,27,27,23,24});
        BeginBoard(g);TrialRaise();TrialStand();
        TrialCheck(BeginPalm(1,wallPoint,false),"preview pickup");
        TrialCheck(waitStrip&&waitStrip.gameObject.activeInHierarchy&&previewPalm==1&&
            (waitValues[22]&8)!=0&&(waitValues[25]&8)!=0,"two-sided wait from wall");
        ReleasePalm(1,wallPoint,true);
        TrialCheck(!waitStrip.gameObject.activeSelf,"tracking loss closes wait preview");
        TrialCheck(BeginPalm(1,wallPoint,false),"rack preview draw");
        var end=new Vector3(.18f,.07f,rail);
        DragPalm(1,end);ReleasePalm(1,end,false);
        int i=g.DrawnIndex;
        TrialCheck(i>=0&&BeginPalm(1,palmTiles[i].localPosition,false)&&previewTile==i&&
            waitStrip.gameObject.activeInHierarchy,"hypothetical discard preview");
        TrialShot("WaitStrip",new Vector3(-.130f,.073f,-.336f),49);
        ReleasePalm(1,end,true);
        g.RuleOptions|=512;
        TrialCheck(BeginPalm(1,palmTiles[i].localPosition,false)&&!waitStrip.gameObject.activeSelf,"no-hints preset");
        ReleasePalm(1,end,true);
        Debug.Log("MR_SOLO waits on draw and discard, loss and preset passed");
    }
    void TrialThrow(){
        var origin=new Vector3(0,.03f,-.231f);
        var toss=new Vector3(0,.09f,-.225f);
        drawMotion.Start(new Vector3(0,.09f,-.30f),0);
        for(int i=1;i<=5;i++)drawMotion.Track(new Vector3(0,.09f,-.30f+.015f*i),.015f*i);
        TrialCheck(drawMotion.InRiver(toss,origin),"short forward toss");
        drawMotion.Start(toss,0);drawMotion.Track(toss,.02f);
        TrialCheck(!drawMotion.InRiver(toss,origin),"stationary release over wall");
        var g=new SalonRules();
        TrialCheck(g.Start(2,251),"Sichuan fixture");
        int face=g.Preview;
        int suit=(face/9+1)%3;
        TrialCheck(g.ChooseSuit(suit)&&g.Hands[0].Exists(t=>t/9==suit),"choose missing suit");
        BeginBoard(g);TrialRaise();TrialStand();
        int left=g.Left;
        TrialCheck(BeginPalm(1,wallPoint,false),"Sichuan draw");
        var p=new Vector3(0,.07f,-.13f);
        DragPalm(1,p);ReleasePalm(1,p,false);
        TrialCheck(g.Left==left-1&&g.Drawn==face&&g.Phase==SalonRules.DiscardPhase&&
            g.Hands[0].Count==14&&physics.Count==14&&g.Rivers[0].Count==0&&!g.CanDiscard(g.DrawnIndex),
            "forbidden direct discard stays on rail");
        Debug.Log("MR_SOLO forward toss and Sichuan restricted discard passed");
    }
    void TrialDetailedScore(){
        var g=new SalonRules();
        TrialCheck(g.Start(0,81734),"score fixture");
        BeginBoard(g);TrialRaise();
        g.Phase=3;g.Won[0]=g.SelfDraw[0]=g.Ready[0]=true;g.Winner=0;
        g.Hands[0].Clear();g.Hands[0].AddRange(new[]{0,0,1,1,2,2,3,3,4,4,6,6,8,8});
        var fixtureRed=(int[])typeof(SalonRules).GetField("redHands",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(g);
        fixtureRed[0]=1<<8;
        g.WinFan[0]=16;g.WinFu[0]=25;g.WinTile[0]=8;
        g.WinDetails[0]="立直 1 · 一发 1 · 门清自摸 1 · 七对子 2 · 清一色 6 · 宝牌 2 · 赤宝牌 1 · 里宝牌 2";
        g.FuDetails[0]="七对子 25";g.Indicators[0]=0;g.UraIndicators[0]=5;
        for(int p=0;p<4;p++)g.Scores[p]=p==0?48000:-16000;
        scoreSeat=0;report=true;showFu=false;ClassicButtons();
        TrialCheck(fullScore.gameObject.activeInHierarchy&&scorePages==2&&scorePage==0&&
            yakuText[1].text=="一发"&&resultAmount.text.Contains("累计役满"),"counted yakuman");
        TrialCheck(winningHand[8].sharedMesh==faces[36]&&winningHand[9].sharedMesh==faces[4],"red five in results");
        for(int i=0;i<10;i++)
            TrialCheck(scoreSlots[i].gameObject.activeSelf==(i%5!=0)&&scoreDora[i].gameObject.activeSelf==(i%5==0),"indicator slot "+i);
        TrialShot("Result1",new Vector3(0,.16f,-.09f),37);
        Control(3);TrialCheck(scorePage==1&&yakuText[2].text=="里宝牌"&&yakuText[3].text=="","counted second page");
        TrialShot("Result2",new Vector3(0,.16f,-.09f),37);
        Control(1);TrialCheck(showFu&&scorePage==0&&scorePages==1,"fu after second page");
        Control(5);TrialLobby();
        Debug.Log("MR_SOLO counted yakuman, ten indicator slots and paging passed");
    }
    public void TrialSmoke(){
        TrialCheck(!Application.isPlaying&&tracking&&eye&&eye.clearFlags==CameraClearFlags.SolidColor&&
            eye.backgroundColor.a==0&&!rack.Find("Rooms"),"MR-only editor scene");
        var previous=Random.state;
        try{
            Random.InitState(18031);
            tracking.angles[0]=tracking.angles[1]=Quaternion.identity;
            Start();TrialLobby();TrialReading();TrialSchool();TrialSeries();TrialLanguages();
            TrialBlood();TrialSize();TrialPlacement();TrialArrange();TrialRiichi();
            TrialCheck(callCue&&felt[0]&&felt[1]&&felt[2],"audio assets");
            TrialDetailedScore();
            Control(5);
            TrialCheck(quitPending&&!selector.gameObject.activeSelf&&!hub.gameObject.activeSelf&&
                FindControl(choices[0].localPosition)<0,"exit dialog captures input");
            TrialKey(5,"确认退出");TrialKey(0,"取消");
            Control(StartKey);TrialCheck(IsMenu&&quitPending,"start blocked during quit");
            Control(0);TrialLobby();
            Control(6);TrialCheck(presetScreen==1&&PresetValue(PresetCode(255))==255,"rule options");
            for(int n=0;n<7*2048;n++)TrialCheck(PresetValue(PresetCode(n))==n,"preset roundtrip");
            TrialCheck(PresetValue("002554")==-1&&PresetValue("999999")==-1,"reject invalid presets");
            Control(2);Control(4);Control(3);TrialCheck(localRuleSlots[0]==255,"save slot");
            Control(6);
            string valid=PresetCode(255);
            for(int j=0;j<6;j++)for(int n=0;n<valid[j]-'0';n++)Control(j);
            Control(7);TrialCheck(ruleDraft==255&&presetScreen==1,"import and apply");
            Control(4);Control(4);TrialCheck(ruleDraft==254&&presetScreen==1,"load saved rules");
            Control(2);
            Control(0);TrialCheck(customPack&&DeckCount()==136&&soloOptions[0]==255,"edit deck");
            Control(133);TrialCheck(DeckCount()==135,"change copies");
            Control(5);TrialCheck(DeckCount()==136,"cancel deck");TrialLobby();
            Debug.Log("MR_SOLO lobby, exit confirmation and deck passed");
            for(int s=0;s<10;s++){
                Control(60+s);TrialCheck(selectedStyle==s,"select "+s);TrialLobby();
                if(s==3){
                    Control(3);TrialCheck(!fourPort,"switch to eight-port");
                    Control(3);TrialCheck(fourPort,"switch to four-port");
                }
                Control(s==1?StartKey:0);
                if(s<7){
                    TrialCheck(Classic&&seat==0&&match.Style==s&&match.Seats==(s==1?3:4)&&
                        !selector.gameObject.activeSelf,"start classic "+s);
                    TrialRaise();
                    if(s==3)TrialPacketDeal();
                    else TrialCheck(packet<0&&match.Hands[0].Count==(s==4?16:13)&&
                        physics.Count==match.Hands[0].Count,"initial hand "+s);
                    if(s==0){TrialDraw();TrialCalls();TrialWaitStrip();}
                    if(s==2){TrialExchange();TrialThrow();}
                }else{
                    TrialCheck(mode==1&&seat==0&&rules.Solo==s&&guest.gameObject.activeSelf&&
                        v[1]==(s==9?5:1),"start solo "+s);
                    if(s!=9){
                        botAt=Time.time-1f;LocalTick();
                        TrialCheck(v[7]==1&&v[6]==0,"opponent locks hand "+s);
                    }else TrialCheck(WaterNow&&splash.gameObject.activeSelf,"single-player water game");
                }
                TrialKey(7,"设置");Control(7);
                TrialCheck(tableSettingsOpen&&Time.timeScale==0,"settings in mode "+s);
                Control(5);
                TrialCheck(!tableSettingsOpen&&!IsMenu&&Time.timeScale>0,"resume mode "+s);
                TrialLeave();
                Debug.Log("MR_SOLO start and leave passed "+s+" "+choiceLabels[s].text);
            }
        }finally{
            Font.textureRebuilt-=SyncFont;
            Random.state=previous;
        }
    }
}
#endif
