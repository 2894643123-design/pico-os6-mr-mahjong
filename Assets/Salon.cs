#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using UnityEngine;
using System.Collections.Generic;
public partial class NightTable {
    public Transform splash,selector,hub,dome,readout,marker,sheet;
    public TextMesh startLabel,dropLabel,callout,sheetTitle,sheetNote,sheetScore;
    public Transform[] dice,choices,edges;
    public TextMesh[] choiceLabels;
    public Material trim,highlight,inset;
    SalonToy toy;
    SalonGuest guest;
    SalonSpray spray;
    SalonRules match=new SalonRules();
    int selectedStyle=0;
    bool customPack,exitPending,claimPanel,report;
    int[][] decks=new int[7][];
    float dieTime=-10f,dealTime,lockInput,turnAt,seatTime;
    int dieSeed;
    Quaternion[] roll=new Quaternion[2];
    Transform field;
    List<Transform> tiles=new List<Transform>();
    int used;
    readonly Transform[] palmTiles=new Transform[18];
    readonly Transform[] gates=new Transform[8];
    readonly Vector3[] gateHome=new Vector3[8];
    readonly int[] playOps=new int[6];
    readonly SalonRail physics=new SalonRail();
    bool standing,readyRoll;
    float flip;
    int waterHand=-1;
#if !TABLE_SOLO
    int tileHand=-1,movingTile=-1;
    bool wallMoving;
#endif
    float splashUntil;
    Quaternion waterTwist;
    readonly int[] endGrip={0,0};
    readonly Vector3[] flipStart=new Vector3[2];
    readonly Vector3[] lastPoint=new Vector3[2];
    readonly bool[] pointKnown=new bool[2];
    Vector3 wallPoint;
    bool desktopDrag;

    bool Classic{get{return mode==4;}}
    bool SoloWater{get{return mode==1&&rules.Solo==9;}}
    bool Plain{get{return mode==1&&rules.Solo==7;}}
    bool WaterNow{get{return mode==1&&v[1]==5&&!Plain;}}
    bool IsMenu{get{return mode==0;}}
#if TABLE_SOLO
    const int Me=0;
    bool quitPending;
    bool lounge{get{return quitPending||school||settingsOpen||presetScreen!=0;}}
    bool CanReach{get{return Classic&&!tableSettingsOpen&&readyRoll&&standing&&packet<0&&!DealerBusy&&!exitPending&&!report&&!claimPanel&&!meld.Pending&&!match.NeedsExchange&&!match.NeedsSuit&&match.Wall.Next>=0&&match.Turn==0&&match.Phase==0;}}
    void MenuButton(int k,float x,string label,float z=-.423f){
        keys[k].localPosition=new Vector3(x,.025f,z);
        labels[k].transform.localPosition=new Vector3(x,.033f,z);
        Key(k,label);
    }
    void SoloMenu(){
        if(presetScreen!=0){PresetMenu();return;}
        if(settingsOpen){SettingsMenu();return;}
        if(school){SchoolMenu();return;}
        if(quitPending){
            status.text="退出游戏？";
            MenuButton(0,-.06f,"取消");
            MenuButton(5,.06f,"确认退出");
            return;
        }
        MenuButton(1,-.321f,language==0?"设置":language==1?"Settings":"設定");
        MenuButton(0,-.2175f,"开始人机");
        MenuButton(6,-.1305f,selectedStyle<7?PresetWord("自定义","Custom","カスタム"):"");
        MenuButton(3,-.0435f,selectedStyle<2?lengthNames[gameLength]:selectedStyle==3?(fourPort?"四口机":"八口机"):"");
        MenuButton(2,.0435f,selectedStyle<7?(hardBots?"困难":"简单"):"");
        MenuButton(7,.1305f,"定位");
        MenuButton(4,.327f,"教学");
        MenuButton(5,.2175f,"退出游戏");
    }
    void SoloAction(int k){
        if(presetScreen!=0){PresetAction(k);return;}
        if(settingsOpen){SettingsAction(k);return;}
        if(school){SchoolAction(k);return;}
        if(quitPending){
            if(k==0){quitPending=false;Draw();}
            else if(k==5){Debug.Log("MR_SOLO quit");Application.Quit();}
            return;
        }
        if(k==5){
            if(tracking.calibrating)tracking.Locate();
            quitPending=true;Draw();return;
        }
        if(k==7){
            tracking.Locate();
            Hint(tracking.calibrating?"双手握住桌边两秒 · 再碰取消":"已取消定位");
            return;
        }
        if(k==1){
            if(tracking.calibrating)tracking.Locate();
            settingsOpen=true;Draw();return;
        }
        if(k==4){SchoolAction(-1);return;}
        if(k==2&&selectedStyle<7){hardBots=!hardBots;Draw();}
        if(k==3&&selectedStyle<2){gameLength=(gameLength+1)%3;Draw();}
        if(k==0)StartChosen();
        if(k==3&&selectedStyle==3){fourPort=!fourPort;Draw();}
        if(k==6&&selectedStyle<7)OpenPreset();
    }
#else
    bool CanReach{get{return Classic&&readyRoll&&standing&&packet<0&&!report&&!claimPanel&&match.Wall.Next>=0&&(networkGame?(service.CanDraw||service.CanPreDraw||service.PreSeat==Me):match.Turn==0&&match.Phase==0);}}
#endif
    void SyncFont(Font font){
        if(callout&&font==callout.font)
            callout.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=font.material.mainTexture;
#if TABLE_SOLO
        if(ink&&font==callout.font)ink.mainTexture=font.material.mainTexture;
#endif
    }
    void InitSalon(){
#if TABLE_SOLO
        LoadTableAudio();
#endif
        Font.textureRebuilt+=SyncFont;
        SyncFont(callout.font);
        for(int i=0;i<7;i++)decks[i]=SalonRules.DefaultCopies(i);
        toy=new SalonToy(desk,splash,trim,dropLabel);
        guest=SalonGuest.Create(desk,trim);
        spray=SalonSpray.Create(desk,trim);
        field=new GameObject("Mahjong").transform;field.SetParent(rack,false);
#if TABLE_SOLO
        MakeTrialObjects();
        SetBoard(false);
        foreach(var target in targets)target.gameObject.SetActive(false);
        foreach(var glow in hover)glow.gameObject.SetActive(false);
#endif
        for(int k=0;k<8;k++){
            gates[k]=desk.Find((k<4?"inner":"outer")+(k%4));gateHome[k]=gates[k].localPosition;
        }
        RollDice(false);
    }
    void ClearSalonGrip(){
        bool snap=wallMoving||tileHand>=0;
#if TABLE_SOLO
        ClearTileGrips();
        meldRiverHeld=false;
        if(bookOpen)CloseBook();
#endif
#if !TABLE_SOLO
        if(networkGame&&wallMoving)service.PutBack();
        if(networkGame&&tileHand>=0)SendHeld(-2);
        takingDiscard=false;
#endif
        physics.CancelContact();
#if !TABLE_SOLO
        tileHand=-1;movingTile=-1;wallMoving=false;
#endif
        waterHand=-1;endGrip[0]=endGrip[1]=0;desktopDrag=false;
        pointKnown[0]=pointKnown[1]=false;downOnKey[0]=downOnKey[1]=false;
        lockInput=Time.unscaledTime+.3f;
        if(snap&&Classic&&field!=null){LayoutHand();ClassicButtons();}
#if TABLE_PICO
        if(hover!=null)foreach(var glow in hover)if(glow)glow.gameObject.SetActive(false);
#endif
    }
    void CloseSalon(){
#if TABLE_SOLO
        EndTableSettings();
        quitPending=false;
        settingsOpen=school=false;SetLesson(-1);
        if(scalePanel)scalePanel.gameObject.SetActive(false);
        ResetDealer();
        ResetMelds();
        ClearOpening();
        CloseBook();
        ResetSoloKeys();
#endif
        ClearSalonGrip();held[0]=held[1]=-1;
        broken=lit=-1;inMouth=spent=demoScan=false;
        foreach(var target in targets)target.gameObject.SetActive(false);
        for(int i=34;i<45;i++){
            var prop=Piece(i);prop.localPosition=homes[i];prop.localRotation=angles[i];
        }
        customPack=report=claimPanel=exitPending=false;
        for(int i=0;i<2;i++){sweep[i]=0;pushStart[i]=-10;use[i]=lastUse[i]=false;}
        packet=-1;readyRoll=standing=false;flip=0;noticeUntil=0;
        toy.Hide();spray.Clear();splashUntil=-1;
        SetBoard(false);hub.localPosition=Vector3.zero;
        for(int i=0;i<8;i++)gates[i].localPosition=gateHome[i];
        #if TABLE_DESKTOP
        eye.transform.position=desk.TransformPoint(0,.71f,-.708f);
        eye.transform.LookAt(desk.TransformPoint(0,0,-.107f));eye.fieldOfView=48;
        #endif
    }
    void SetBoard(bool on){
        field.gameObject.SetActive(on);
        marker.gameObject.SetActive(false);jumpMark.gameObject.SetActive(false);pointsBar.gameObject.SetActive(false);
        foreach(var e in edges)e.gameObject.SetActive(false);
        sheet.gameObject.SetActive(false);readout.gameObject.SetActive(false);
    }
    void SetStyle(int k){
        if(k<0||k>9||!IsMenu||lounge)return;
        if(selectedStyle==k)return;
        selectedStyle=k;customPack=false;Play(0);Draw();
    }
    int DeckCount(){
        int count=0;
        if(selectedStyle<7)foreach(int j in decks[selectedStyle])count+=j;
        return count;
    }
    void StartChosen(){
        if(!IsMenu||customPack||lounge)return;
#if TABLE_SOLO
        tracking.CheckSeatOnStart();
#endif
        if(selectedStyle>=7){OpenMode(1);return;}
        StartHand();
    }
    void StartHand(){
#if TABLE_SOLO
        DealSeries(false);
#else
        var next=new SalonRules();
        if(!next.Start(selectedStyle,Random.Range(1,int.MaxValue),decks[selectedStyle])){
            status.text=next.Message;Play(13);return;
        }
        BeginBoard(next);
#endif
    }
    void BeginBoard(SalonRules next){
        CloseSalon();
        match=next;mode=4;seat=0;inMouth=spent=demoScan=false;
        v=new int[204];ClearSelection();
#if TABLE_SOLO
        packet=match.Style==3&&fourPort?0:-1;
        if(packet>=0)match.Draw();
#else
        lan.Dispose();
        packet=networkGame?match.DealPacket:match.Style==3&&fourPort?0:-1;
        flight=-1;
        if(packet>=0&&!networkGame)match.Draw();
#endif
        showFu=false;scoreSeat=-1;secondRoll=false;
        seatTime=Time.time;dealTime=Time.time+(packet>=0?1.95f:1.16f);turnAt=dealTime+.8f;
        RollDice(true);Play(16);SetBoard(true);
        physics.Reset(match.Size);
        lastReportedWinner=-1;laidDown=false;handReveal=1;
        Draw();LayoutHand();
#if TABLE_SOLO
        StartDealer();
#endif
        Debug.Log("NIGHT_SALON begin "+selectedStyle+" seats="+match.Seats+" deck="+match.Total);
    }
    void RollDice(bool animate){
        dieSeed=0;
        for(int i=0;i<2;i++){
            int n=Classic?match.Wall.Dice[(secondRoll?2:0)+i]-1:Random.Range(0,6);
            dieSeed+=n+1;
            roll[i]=Quaternion.Euler(n==0?0:n==1?-90:n==2?90:n==5?180:0,0,n==3?-90:n==4?90:0);
            if(!animate)dice[i].localRotation=roll[i];
        }
        if(animate){dieTime=Time.time;Play(15);}
    }
    void SeatTrays(bool active){
        for(int i=0;i<rack.childCount;i++){
            Transform obj=rack.GetChild(i);
            if(obj.name=="Tray")obj.gameObject.SetActive(active);
            if(obj.name=="Plate")obj.gameObject.SetActive(!Classic);
        }
        if(!active){
            flame.gameObject.SetActive(false);ember.gameObject.SetActive(false);
            foreach(var fragment in shards)fragment.gameObject.SetActive(false);
            foreach(var t in props)t.gameObject.SetActive(false);
            foreach(var s in stock)s.text="";
            oracle.gameObject.SetActive(false);
        }
    }
    void SalonDraw(){
        banner.gameObject.SetActive(false);
        selector.gameObject.SetActive(IsMenu&&!customPack&&!lounge);
#if !TABLE_SOLO
        ShowComms();
#endif
        guest.gameObject.SetActive(mode==1);
        hub.gameObject.SetActive((Classic&&!claimPanel&&!report)||(IsMenu&&!customPack&&!lounge));
        dome.gameObject.SetActive(!Classic&&!IsMenu&&v[1]<2);
        bool tray=v[1]!=0&&!IsMenu&&!Classic&&!Plain;
        SeatTrays(tray);
        if(!Classic){
            sheet.gameObject.SetActive(false);
            readout.gameObject.SetActive(false);
        }
        if(Classic||lounge||customPack||SoloWater||WaterNow){
            foreach(var t in showcase)t.gameObject.SetActive(false);
            foreach(var t in curtain)t.gameObject.SetActive(false);
            foreach(var t in locked)t.gameObject.SetActive(false);
            foreach(var t in pieces)t.gameObject.SetActive(false);
            foreach(var t in river)t.gameObject.SetActive(false);
            frame.gameObject.SetActive(Classic);
        }
        if(Classic){
            heading.text=status.text=other.text=tip.text="";
            ClassicButtons();return;
        }
        if(IsMenu){
#if !TABLE_SOLO
            if(lounge){RoomButtons();return;}
#endif
            startLabel.text="人机";
            for(int i=0;i<winds.Length;i++)winds[i].text="南西北"[i].ToString();
            for(int i=0;i<10;i++){
                bool on=i==selectedStyle;
                choices[i].GetComponent<Renderer>().sharedMaterials=new[]{on?highlight:inset,on?highlight:inset,trim};
                choiceLabels[i].color=on?new Color(.8f,1,.88f):new Color(1,.88f,.63f);
            }
            heading.text=Application.productName;other.text="";
            if(customPack){
#if TABLE_SOLO
                ResetSoloKeys();
#endif
                status.text=choiceLabels[selectedStyle].text+"    "+DeckCount()+" 张";
                for(int i=0;i<8;i++)Key(i,"");
                Key(0,"完成");Key(1,"还原");Key(5,"取消");PackLayout();return;
            }
            status.text=choiceLabels[selectedStyle].text+(selectedStyle<7?"    "+DeckCount()+" 张":"");
#if TABLE_SOLO
            SoloMenu();
#else
            Key(0,"人机");Key(5,selectedStyle<7?"配牌":"");
            if(selectedStyle!=8){for(int i=1;i<=4;i++)Key(i,"");}
            else other.text="桌号   "+code;
            if(SalonNet.Available(selectedStyle)){Key(1,"P2P");Key(2,"服务器");}
            if(selectedStyle==3)Key(3,fourPort?"四口机":"八口机");
            #if TABLE_PICO
            Key(6,"透视");Key(7,"定位");
            keys[7].localPosition=new Vector3(.136f,.026f,-.342f);
            labels[7].transform.localPosition=new Vector3(.136f,.033f,-.342f);
            #endif
#endif
        }
#if TABLE_SOLO
        if(!IsMenu)TableSettingsButton();
        if(ChoosingTiles)MenuButton(SortKey,-.321f,"理牌");
#endif
        if(Plain){
            heading.text="十七步";foreach(var c in chips)c.gameObject.SetActive(false);
            if(v[1]==7){
                status.text=v[15]<0?"流局":v[15]==0?"你荣和了":"对家荣和";
                other.text=v[15]>=0?NameOf(v[12])+"    "+v[36]+" 番":"";
            }
        }
        if(SoloWater||WaterNow){
            if(SoloWater)heading.text="水轮对决       "+v[4]+"   /   "+v[5];
            if(toy.Intro){heading.text="";Key(3,"");Key(4,"");}
            if(WaterNow){
                status.text=toy.Intro?"":v[2]==0?"你的回合":"对家回合";
                other.text="";
                Key(0,"");Key(1,"");
                if(Time.time>noticeUntil)tip.text="";
                if(toy.Intro)tip.text="记住红蓝数量";
            }
            stock[0].text="窥镜×"+v[178];stock[1].text="啤酒×"+v[179];
            if(SoloWater)foreach(int i in waterOnlyOmit)stock[i].text="";
        }
        #if TABLE_DESKTOP
        if(SoloWater||WaterNow){
            eye.transform.position=desk.TransformPoint(0,.715f,-.843f);
            eye.transform.rotation=desk.rotation*Quaternion.Euler(34,0,0);
            eye.fieldOfView=59;
        }
        #endif
    }
    static readonly int[] waterOnlyOmit={6,7,8};
    int[] draftCopies;
    void EditDeck(){
        customPack=true;draftCopies=(int[])decks[selectedStyle].Clone();
        SetBoard(true);held[0]=held[1]=-1;inMouth=spent=false;Draw();
    }
    void SalonKey(int k){
        if(IsMenu){
#if TABLE_SOLO
            if(!customPack){SoloAction(k);return;}
#else
            if(lounge){RoomKey(k);return;}
            if(!customPack&&(k==1||k==2)&&SalonNet.Available(selectedStyle)){EnterRooms(k==2);return;}
            if(!customPack&&k==3&&selectedStyle==3){fourPort=!fourPort;Draw();return;}
            if(k==5&&!customPack&&selectedStyle<7){
                EditDeck();return;
            }
#endif
            if(customPack){
                if(k==1){decks[selectedStyle]=SalonRules.DefaultCopies(selectedStyle);Draw();return;}
                if(k==5)decks[selectedStyle]=draftCopies;
                customPack=false;SetBoard(false);Draw();return;
            }
            if(k==0)StartChosen();
            return;
        }
        if(!Classic)return;
#if !TABLE_SOLO
        if(k==6||k==7){VoiceKey(k);return;}
#endif
        if(k==5){
            if(!exitPending&&match.Phase!=3){exitPending=true;ClassicButtons();return;}
            OpenMode(0);return;
        }
        if(exitPending){exitPending=false;ClassicButtons();return;}
#if TABLE_SOLO
        if(meld.Pending){ChooseMeld(k);return;}
        if(match.NeedsExchange||match.NeedsSuit){OpeningAction(k);return;}
#endif
        if(report){
#if TABLE_SOLO
            if(k==3&&scorePages>1){scorePage=(scorePage+1)%scorePages;ClassicButtons();return;}
#endif
            if(k==1){showFu=!showFu;ClassicButtons();return;}
            if(k==2){scoreSeat=NextWinner(scoreSeat);showFu=false;ClassicButtons();return;}
            if(match.Phase==3){if(k==0)NextRound();return;}
            report=false;turnAt=Time.time+.5f;ClassicButtons();return;
        }
        if(claimPanel){
            claimPanel=false;
            if(k==0){
#if !TABLE_SOLO
                if(networkGame){service.Declare();ClassicButtons();return;}
#endif
                if(match.Declare()){
                    report=true;Play(14);Changed();
                    Debug.Log("NIGHT_SALON declare "+match.Breakdown);
                }
            }else ClassicButtons();
            return;
        }
        if(k>=playOps.Length)return;
        int op=playOps[k];
        if(op==1){AskWin();return;}
        if(op>=100){
            match.ChooseSuit(op-100);
#if TABLE_SOLO
            RevealSuits();
#endif
            ClassicButtons();return;
        }
#if TABLE_SOLO
        if(op==SalonRules.Chi||op==SalonRules.Pon||op==SalonRules.Kan){
            if(meld.Begin(match,op)){
                chooseChiPair=op==SalonRules.Chi&&meld.CanCycle;
                LayoutHand();ClassicButtons();Play(10);
            }
            return;
        }
#endif
#if !TABLE_SOLO
        if(networkGame){if(op!=0)service.Claim(op);return;}
#endif
        if(op!=0&&match.Claim(op)){Play(10);Changed();}
    }
    readonly TextMesh[] quantities=new TextMesh[34];
    static Vector3 PackAt(int i){return new Vector3(((i<27?i%9:i-26)-4)*.052f,.016f,-.118f-(i/9)*.075f);}
    Transform AddFace(int face,Vector3 pos,Quaternion rot,float size){
        Transform t;
        if(used==tiles.Count){
            t=new GameObject("Bone").transform;t.SetParent(field,false);tiles.Add(t);
            t.gameObject.AddComponent<MeshFilter>();
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pieces[0].GetComponent<MeshRenderer>().sharedMaterial;
        }else t=tiles[used];
        used++;
        t.gameObject.SetActive(true);
        t.localPosition=pos;t.localRotation=rot;t.localScale=Vector3.one*size;
        t.GetComponent<MeshFilter>().sharedMesh=faces[face];
        return t;
    }
    void EndLayout(){
        for(int i=used;i<tiles.Count;i++)tiles[i].gameObject.SetActive(false);
    }
    void PackLayout(){
        used=0;
        for(int i=0;i<34;i++){
            int num=decks[selectedStyle][i];
            var pos=PackAt(i);
            AddFace(i,pos,Quaternion.Euler(78,0,0),num==0?.57f:.88f);
            if(!quantities[i])quantities[i]=Instantiate(callout,field);
            var label=quantities[i];label.gameObject.SetActive(true);
            label.transform.localPosition=pos+new Vector3(0,-.011f,-.031f);
            label.transform.localRotation=Quaternion.Euler(90,0,0);
            label.text="×"+num;
            label.color=num==0?Color.gray:new Color(.84f,1,.88f);
        }
        EndLayout();
    }
    void WaterEvent(int[] next){
        int ph=next[1];int action=next[24];
        if(ph==5&&(v[1]!=5||next[3]!=v[3])){
            toy.Show(next[20],next[21]);botAt=Time.time+4.4f;waterHand=-1;
        }
        if(v[1]==5&&next[0]!=v[0]){
            if(action==7||action==8){
                bool far=next[45]==1;
                spray.Splash(desk.InverseTransformPoint(splash.TransformPoint(0,.04f,.084f)),
                    far?new Vector3(0,.255f,.505f):new Vector3(0,.07f,-.345f),next[44]==1);
                splashUntil=Time.time+.85f;Play(15);waterHand=-1;
            }
            if(action>=10&&v[2]==1)guest.Reach(new Vector3(-.21f,.05f,.25f));
            botAt=Time.time+1.53f;
        }
        if(ph!=5){toy.Hide();waterHand=-1;}
    }
    void SalonTick(){
#if TABLE_SOLO
        if(tableSettingsOpen)return;
        if(school){if(lessonId>=0)ShowLesson(Time.unscaledTime-lessonStart);return;}
#endif
#if !TABLE_SOLO
        NetworkTick();
#endif
        if(Classic&&packet>=0&&!secondRoll&&Time.time-seatTime>.85f){secondRoll=true;RollDice(true);}
        if(Time.time-dieTime<.73f){
            float f=Mathf.Clamp01((Time.time-dieTime)/.70f);
            for(int i=0;i<2;i++){
                dice[i].localPosition=new Vector3((i-.5f)*.030f,.020f+.017f*Mathf.Abs(Mathf.Sin(f*10))*(1-f),0);
                dice[i].localRotation=Quaternion.Euler((1-f)*720,(1-f)*360,(i*2-1)*(1-f)*360)*roll[i];
            }
        }
        if(WaterNow){
            if(v[2]!=0)waterHand=-1;
            toy.Tick(v[20],v[2]!=0,waterHand>=0);
            if(!toy.Intro&&status.text==""){noticeUntil=0;Draw();}
            if(v[2]==1&&botAt-Time.time<.48f&&botAt-Time.time>.35f)guest.Reach(new Vector3(.14f,.08f,.29f));
        }
        if(Classic)HandTick();
    }
}
#endif
