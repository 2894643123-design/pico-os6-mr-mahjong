#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
using UnityEngine;
#if TABLE_VRC
using UdonSharp;
using Inscription=UnityEngine.UI.Text;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDK3.Network;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class NightTable : UdonSharpBehaviour {
    public NightRules rules, inspector;
    public NightSeat[] boxes;
    [UdonSynced] public int[] publicBoard=new int[204];
    [UdonSynced] public int[] seats=new int[2];
    [UdonSynced] public int generation=1;
    private float askAt;
    private int gotEpoch;
    private VRCPlayerApi me;
    int MySeat(){
        if(!Utilities.IsValid(me))return -1;
        if(seats[0]==me.playerId)return 0;
        if(seats[1]==me.playerId)return 1;
        return -1;
    }
    [NetworkCallable]
    public void RequestMove(int gen,int rev,int op,int lo,int hi,bool force){
        if(!Networking.IsOwner(gameObject)||gen!=generation)return;
        VRCPlayerApi from=NetworkCalling.CallingPlayer;
        if(!Utilities.IsValid(from))return;
        int id=from.playerId,p=seats[0]==id?0:seats[1]==id?1:-1;
        if(op==90||op==91){
            int side=op-90;
            if(p>=0||seats[side]!=0)return;
            seats[side]=id; Networking.SetOwner(from,boxes[side].gameObject);
            if(seats[0]!=0&&seats[1]!=0)rules._Begin(Random.Range(1,99999999));
            Publish();return;
        }
        if(p<0)return;
        if(op==92){ClearSeat(p);return;}
        if(op==93){Private(p);return;}
        if(rules._Act(p,rev,op,lo,hi,force))Publish();else Private(p);
    }
    void Private(int side){
        if(seats[side]==0)return;
        VRCPlayerApi target=VRCPlayerApi.GetPlayerById(seats[side]);
        if(!Utilities.IsValid(target))return;
        if(target.isLocal){_Accept(generation,side,rules._View(side));return;}
        if(!Networking.IsOwner(target,boxes[side].gameObject)){
            Networking.SetOwner(target,boxes[side].gameObject);return;
        }
        boxes[side]._Deliver(generation,side,rules._View(side));
    }
    void Publish(){
        publicBoard=rules._View(-1);
        RequestSerialization();Private(0);Private(1);RefreshPublic();
    }
    public void _Accept(int gen,int side,int[] data){
        if(side!=MySeat()||gen!=generation||data.Length!=204||data[0]<publicBoard[0])return;
        if(gotEpoch==gen&&v[0]>data[0])return;
        gotEpoch=gen;seat=side;Receive(data);
    }
    void RefreshPublic(){
        seat=MySeat();
        if(seat<0||gotEpoch!=generation){v=publicBoard;ClearSelection();Draw();}
        if(seat>=0&&v[0]!=publicBoard[0])askAt=Time.time+.65f;
        Draw();
    }
    public override void OnDeserialization(){RefreshPublic();}
    public override bool OnOwnershipRequest(VRCPlayerApi requestingPlayer,VRCPlayerApi requestedOwner){return false;}
    public override void OnOwnershipTransferred(VRCPlayerApi next){
        if(next.isLocal){seats[0]=0;seats[1]=0;ClearSeat(0);}
    }
    void ClearSeat(int p){
        seats[p]=0;generation++;rules.s=new int[204];Publish();
    }
    public override void OnPlayerLeft(VRCPlayerApi player){
        if(!Networking.IsOwner(gameObject))return;
        if(seats[0]==player.playerId)ClearSeat(0);
        else if(seats[1]==player.playerId)ClearSeat(1);
    }
    void Command(int op,bool force){
        SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(RequestMove),generation,v[0],op,low,high,force);
    }
    public override void InputGrab(bool down,UdonInputEventArgs args){
        if(!isVR)return;
        int h=args.handType==HandType.LEFT?0:1;
        if(down)Grab(h,Nearest(h));else Drop(h);
    }
    public override void InputUse(bool down,UdonInputEventArgs args){
        if(!isVR)return;
        int h=args.handType==HandType.LEFT?0:1;
        if(down&&held[h]<0)Press(Nearest(h));use[h]=down;
    }
#else
public partial class NightTable : MonoBehaviour {
    NightRules rules=new NightRules(),inspector=new NightRules();
    NightBot bot=new NightBot();
#if TABLE_SOLO
    int mode;
#else
    NightLan lan=new NightLan();
    int mode,code=17;
#endif
    float botAt;
    void Command(int op,bool force){
        if(mode==1&&v[1]==5&&(toy.Intro||Time.time<splashUntil))return;
#if !TABLE_SOLO
        if(mode==3){lan.Act(v[0],op,low,high,force);return;}
        if(mode==2&&!lan.connected)return;
#endif
        if(rules._Act(0,v[0],op,low,high,force))Receive(rules._View(0));
        else Hint("当前不能这样操作");
    }
    void OpenMode(int m){
#if TABLE_SOLO
        if(m!=0&&m!=1)return;
        seat=0;
#else
        LeaveRoom();
        lan.Dispose();seat=m==3?1:0;
#endif
        CloseSalon();
        inMouth=false;spent=false;demoScan=false;mode=m;
#if TABLE_PICO
        ResetGrip();tracking.Seat(seat==1);
        Debug.Log("NIGHT_XR mode="+m+" seat="+seat);
#elif TABLE_DESKTOP
        desk.localRotation=Quaternion.Euler(0,180*seat,0);
#endif
        rules=new NightRules();ClearSelection();v=new int[204];
        if(m==1){rules.BeginSolo(selectedStyle>=7?selectedStyle:8,Random.Range(1,99999999));botAt=Time.time+.85f;Receive(rules._View(0));}
#if !TABLE_SOLO
        lan.rules=rules;
        if(m>=2){
            try{lan.Open(m==2,code,Time.realtimeSinceStartup);}
            catch(System.Exception){mode=0;Hint("端口被占用，请关闭另一张牌桌");}
        }
#endif
        Draw();
    }
    void OnDestroy(){
        Font.textureRebuilt-=SyncFont;
#if TABLE_SOLO
        if(tableSettingsOpen)Time.timeScale=tablePreviousScale;
        if(bookOpen)Time.timeScale=oldScale;
        DisposeTablet();
        DisposeLesson();
        DisposeDealer();
        if(dashes&&Application.isPlaying)Destroy(dashes);
        if(cutMesh&&Application.isPlaying)Destroy(cutMesh);
#endif
#if !TABLE_SOLO
        LeaveRoom();lan.Dispose();
#endif
        if(toy!=null)toy.Dispose();
    }
    void LocalTick(){
#if TABLE_SOLO
        if(tableSettingsOpen)return;
#endif
        if(mode==4)return;
#if !TABLE_SOLO
        if(mode>=2){
            bool before=lan.connected;
            lan.Pump(Time.realtimeSinceStartup,System.Net.IPAddress.Broadcast);
            if(before!=lan.connected)Draw();
            if(lan.connected){
                int[] data=mode==2?rules.s:lan.view;
                if(data!=null&&data[0]!=v[0])Receive(mode==2?rules._View(0):data);
            }else if(v[1]!=0){v=new int[204];ClearSelection();Draw();}
        }else
#endif
        if(mode==1&&Time.time>=botAt&&!toy.Intro&&Time.time>splashUntil){
            botAt=Time.time+(v[1]==5?1.55f:.85f);
            if(v[49]!=0){bot.Step(rules,1);Receive(rules._View(0));}
            else if(v[1]==7){if((v[23]&1)!=0){rules._Act(1,v[0],6,0,0,false);Receive(rules._View(0));}}
            else if(bot.Step(rules,1))Receive(rules._View(0));
        }
    }
#if TABLE_PICO
    public NightTracking tracking;
    public Transform[] hover;
    int[] hovering={-1,-1};
    bool[] poked=new bool[2];
    float nextButton;
    void ResetGrip(){
        for(int h=0;h<2;h++){
            held[h]=-1;use[h]=false;lastUse[h]=false;poked[h]=false;
            hovering[h]=-1;
            if(hover!=null&&hover[h]!=null)hover[h].gameObject.SetActive(false);
        }
        ClearSalonGrip();contact=0;prevDist=-1;scanFor=0;if(spent&&!inMouth){spent=false;Draw();}
    }
    void OnApplicationFocus(bool focus){if(!focus)ResetGrip();}
    void OnApplicationPause(bool pause){
        if(!pause)return;
        ResetGrip();
#if TABLE_SOLO
        if(tableSettingsOpen)CloseTableSettings();
        if(quitPending){quitPending=false;Draw();}
        if(IsMenu&&!customPack&&!lounge&&!tracking.ManualSeat)tracking.Recover();
#else
        if(voice!=null&&voice.Mic)voice.ToggleMic();
#endif
    }
    void NearInput(int h){
        hand[h]=tracking.points[h];rot[h]=tracking.angles[h];use[h]=tracking.action[h];
        bool valid=tracking.valid[h];
        if(!valid){
            if(held[h]==34&&Vector3.Distance(hand[h],Mouth())<.125f)Drop(h);
            if(held[h]==34&&spent){spent=false;Draw();}
            held[h]=-1;use[h]=false;poked[h]=false;
            hovering[h]=-1;hover[h].gameObject.SetActive(false);return;
        }
        int target=held[h]>=0?-1:Nearest(h);
        var p=rack.InverseTransformPoint(hand[h]);
        bool button=target>=45&&target<Box;
        var glint=hover[h];glint.gameObject.SetActive(target>=0);
        if(target>=0){
            Transform near=button?keys[target-45]:Piece(target);
            glint.position=near.position+rack.TransformVector(0,button?.009f:target==35?.11f:target==36?.049f:target<34?.025f:.026f,0);
            glint.rotation=rack.rotation;
            glint.localScale=new Vector3(button?.075f:target<34?.025f:.042f,.0025f,.005f);
            if(button)glint.position-=rack.TransformVector(0,0,.02f);
            if(target!=hovering[h]&&button)Debug.Log("NIGHT_XR near button "+(target-45));
        }
        hovering[h]=target;
        bool touch=mode!=0&&button&&p.y>.004f&&p.y<.044f&&held[1-h]<0&&!tracking.calibrating;
        if(!button||p.y>.065f)poked[h]=false;
        if(button&&(tracking.began[h]||tracking.triggerDown[h]||(touch&&!poked[h]))&&Time.unscaledTime>nextButton){
            nextButton=Time.unscaledTime+.38f;poked[h]=true;
            Grab(h,target);return;
        }
        if(!button&&!tracking.calibrating&&tracking.began[h])Grab(h,target);
        if(tracking.pinching[h]&&held[h]>=36&&held[h]<45)use[h]=held[h]==36||(held[h]!=37&&p.y>.12f);
        if(tracking.ended[h]){if(held[h]>=0)nextButton=Time.unscaledTime+.27f;Drop(h);}
    }
#endif
#endif
    public Transform desk,rack,frame,oracle,slide,lens,lensSpot,resultDot;
    public Transform[] guides,targets;
    public AudioSource[] taps;
    int soundIndex,pickSeries,landSeries;
    int[] slots=new int[34],order=new int[13];
    float[] fall=new float[34],impact=new float[34];
    bool[] falling=new bool[34],bounced=new bool[34];
    bool advice,demoScan;
    float lid,slideStart,scanFor;
    int sample=-1;
    const int Box=53,Lid=54;
    const float rail=-.337f;
    Quaternion[] offset=new Quaternion[2];
    public Transform[] pieces,river,locked,keys,props,chips,shards;
    public Mesh[] faces;
    public Transform[] showcase,curtain;
    public Transform banner;
    int[] itemIds={4,1,10,0,2,3,5,6,7,8,9};
    string[] help={"查看下一泡颜色","瓶底敲桌沿，跳过本次","本次伤害加一","流局时让对家停一回合","另一手拿火机，靠近烟头点燃","互换下一泡颜色","选一至三张余牌换牌","选一张配牌变万能牌","查看对家三张手牌","抵消一点伤害","按住使用键，火焰靠近烟头"};
    bool[] lastUse=new bool[2];
    string waitCache="";
    int waitRound=-1;
    
#if TABLE_VRC
    public Inscription heading,status,tip,other;
    public Inscription[] labels,stock;
    public Inscription seal;
#else
    public TextMesh heading,status,tip,other;
    public TextMesh[] labels,stock;
    public TextMesh seal;
#endif
    public Transform wick,ember,flame,basePoint;
    public AudioSource sound;
    public AudioClip[] clips;
    public Camera eye;
    private int[] v=new int[204];
    int seat=-1,low,high,n,confirm,selectedRound;
    bool isVR;
    int[] held={-1,-1};
    bool[] use=new bool[2];
    Vector3[] hand=new Vector3[2],homes=new Vector3[45];
    Quaternion[] rot=new Quaternion[2],angles=new Quaternion[45];
    float contact,broken=-1,lit=-1,noticeUntil,prevDist,pcAt;
    Vector3 lastBase,hit;
    string note="";
    int tool,replace;
    bool Overflow(){
        return seat>=0&&v[48+seat]>0;
    }
    void SelectReplacement(){
        for(int i=0;i<10;i++){
            replace=(replace+1)%10;
            if(v[178+10*seat+replace]>0)break;
        }
    }
    string[] tools={"窥镜","啤酒","断口锯","双环手铐","止痛烟","逆转器","换牌符","白鬼牌","照牌镜","护命牌","打火机"};
    void Start(){
        for(int i=0;i<13;i++)order[i]=i;
        for(int i=0;i<34;i++)slots[i]=-1;
        for(int i=0;i<45;i++){
            Transform tr=Piece(i);
            homes[i]=tr.localPosition;angles[i]=tr.localRotation;
        }
#if TABLE_VRC
        me=Networking.LocalPlayer;isVR=me.IsUserInVR();RefreshPublic();
#elif TABLE_PICO
        isVR=true;seat=0;
#else
        seat=0;
#endif
#if !TABLE_VRC
#if TABLE_SOLO
        if(Application.isPlaying){
            language=Mathf.Clamp(PlayerPrefs.GetInt("ui.language",0),0,2);
            SetTableSize(SavedTableSize(),false);
            if(tracking.enabled)tracking.Recover();
        }else SetTableSize(DefaultTable,false);
#endif
        InitSalon();
#if TABLE_DESKTOP
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-salon-proof")>=0)StartCoroutine(Exercise());
        if(System.Array.IndexOf(args,"-room-proof")>=0)StartCoroutine(RoomProof(args));
        if(System.Array.IndexOf(args,"-p2p-host-proof")>=0)StartCoroutine(DirectProof(true));
        if(System.Array.IndexOf(args,"-p2p-guest-proof")>=0)StartCoroutine(DirectProof(false));
#endif
#endif
        Draw();
    }
    void Receive(int[] data){
        int old=v[0];
#if !TABLE_VRC
        if(mode==1)WaterEvent(data);
#endif
        if(seat>=0&&data[6+seat]!=0&&v[6+seat]==0){
            int count=0;
            for(int j=0;j<34;j++)if(slots[j]>=0&&count<13)order[count++]=slots[j];
            if(count!=13)for(int j=0;j<13;j++)order[j]=j;
        }
        if(data[3]!=v[3]){lit=-1;demoScan=false;spent=false;inMouth=false;waitRound=-1;noticeUntil=0;Play(16);}
        if(data[1]!=v[1]||data[3]!=v[3]){held[0]=-1;held[1]=-1;contact=0;}
        if(data[3]!=selectedRound||data[1]!=v[1]||data[2]!=v[2]||
            (seat>=0&&(data[6+seat]!=v[6+seat]||data[8+seat]!=v[8+seat])))ClearSelection();
        selectedRound=data[3];v=data;inspector.s=data;
        if(data[0]!=old){
            int action=data[24];
            if(action==11){broken=Time.time;hit=basePoint.gameObject.activeInHierarchy?basePoint.position:desk.TransformPoint(0,.03f,.4f);Play(2);}
            else if(action==14){if(inMouth&&seat>=0&&data[2]==seat)spent=true;lit=Time.time;Play(3);}
            else if(action==1)Play(14);
            else if(action==2)Play(10+landSeries++%3);
            else if(action==4||action==7||action==8)Play(1);
            if(action==16&&data[2]==seat)ClearSelection();
            if(action==11)Hint(v[44]==1?"跳过红泡":"跳过蓝泡");
            else if(action==10&&seat>=0&&data[26+seat]>=0){Play(14);Hint("向右滑开");}
            else if(action>10&&action<=19)Hint(tools[action-10]+" 已生效");
        }
        Draw();
    }
    void ClearSelection(){
        low=0;high=0;n=0;confirm=0;tool=0;contact=0;advice=false;
        for(int j=0;j<34;j++){slots[j]=-1;falling[j]=false;}
        for(int h=0;h<2;h++)if(held[h]>=0&&held[h]<34)held[h]=-1;
    }
    void Tap(Vector3 at,int index,float level){
        AudioSource src=taps[soundIndex];soundIndex=(soundIndex+1)%6;
        src.transform.position=at;src.pitch=Random.Range(.95f,1.04f);
#if UNITY_EDITOR && TABLE_SOLO
        if(!Application.isPlaying)return; // Offline scene tests advance hundreds of moves in one frame.
#endif
        src.PlayOneShot(clips[index],level);
    }
    void Play(int i){
#if UNITY_EDITOR && TABLE_SOLO
        if(!Application.isPlaying)return;
#endif
        if(sound!=null&&clips.Length>i)sound.PlayOneShot(clips[i],i==0?.26f:i==16?.48f:.76f);
    }
    void Hint(string t){note=t;noticeUntil=Time.time+2.2f;tip.text=t;}
    Transform Piece(int i){if(i<34)return pieces[i];if(i==Box)return oracle;if(i==Lid)return slide;return props[i-34];}
    bool Marked(int i){return i<30?(low&(1<<i))!=0:(high&(1<<(i-30)))!=0;}
    string NameOf(int t){
        if(t<0)return "—";
        if(t==34)return "白鬼";
        if(t<27)return (1+t%9).ToString()+"万筒索".Substring(t/9,1);
        return "东南西北白发中".Substring(t-27,1);
    }
    void Tile(Transform t,int value){
        t.gameObject.SetActive(value>=0);
        if(value>=0)t.GetComponent<MeshFilter>().sharedMesh=faces[value];
    }
    void Key(int i,string caption){
        keys[i].gameObject.SetActive(caption!="");labels[i].text=caption;
    }
    int AvailableTool(int start){
        if(seat<0)return -1;
        for(int i=0;i<10;i++){
            int x=(start+i)%10;if(x==1||x==4||x==0)continue;
            if(v[178+10*seat+x]>0&&((v[1]==1&&x==7)||(v[1]==2&&(x==6||x==8))||
               (v[1]==5&&x!=6&&x!=7&&x!=8)))return x;
        }
        return -1;
    }
    void Draw(){
#if TABLE_SOLO
        if(tableSettingsOpen){TableSettingsRow();return;}
#endif
        int ph=v[1],p=seat<0?0:seat;
        bool active=ph!=0&&seat>=0;
        bool turn=v[2]==p;
        bool choose=active&&((ph==1&&v[6+p]==0)||(ph==2&&turn));
#if TABLE_VRC
        if(seat<0&&Utilities.IsValid(me)&&desk.InverseTransformPoint(me.GetPosition()).z>0)p=1;
#endif
        rack.localRotation=Quaternion.Euler(0,p*180,0);
        banner.gameObject.SetActive(ph==0);
        Vector3 tipPos=ph==0?new Vector3(0,.016f,-.165f):new Vector3(0,.004f,-.271f);
#if TABLE_VRC
        tip.transform.parent.localPosition=tipPos;
#else
        tip.transform.localPosition=tipPos;
#endif
        for(int i=0;i<13;i++)showcase[i].gameObject.SetActive(ph==0);
        for(int i=0;i<17;i++){
            bool small=v[7-p]==1;
            curtain[i].gameObject.SetActive(ph>0&&ph<4&&(!small||(i>=2&&i<=14)));
        }
        if(ph==0)waitRound=-1;
        frame.gameObject.SetActive(active);
        for(int j=0;j<34;j++)guides[j].gameObject.SetActive(advice&&choose&&ph==1&&!Marked(j)&&inspector.Bit(v[40+p],v[42+p],j));
        for(int i=0;i<34;i++){
            Tile(pieces[i],active?v[50+34*p+i]:-1);
            Tile(river[i],ph>0?v[144+i]:-1);
        }
        for(int i=0;i<26;i++){
            int slot=i/13==seat?order[i%13]:i%13;
            locked[i].localPosition=RailAt(slot);
            Tile(locked[i],ph>0?v[118+i]:-1);
        }
        for(int i=0;i<12;i++)chips[i].gameObject.SetActive(ph>0&&i%6<v[4+i/6]);
        for(int i=0;i<keys.Length;i++)Key(i,"");
        heading.text="";
        other.text="";
#if TABLE_SOLO
        status.text="";
#else
        status.text="双人对局";
#endif
        tip.text="";
        if(!active){
#if TABLE_VRC
            if(seat<0){
                Key(p,seats[p]==0?(p==0?"东 · 入座":"南 · 入座"):"");
                tip.text=ph==0?"靠近席签，握住入座":"观战中 · 牌河公开";
            }else{status.text="已入座 · 等候对手";Key(5,"离座");}
#elif !TABLE_SOLO
            if(mode==0){
                Key(0,"人机");Key(1,"开桌");Key(2,"入桌");Key(3,"桌号 −");Key(4,"桌号 +");
                status.text="同网对坐     /     桌号 "+code;
                tip.text="";
            }else{status.text=lan.label+"    /    "+code;Key(5,"返回");}
#if TABLE_PICO
            Key(6,"透视");if(mode==0)Key(7,"定位");
            if(mode==0){
                Key(0,"人机");Key(1,"双人开桌");Key(2,"加入对战");
                heading.text="";
                status.text="桌号  "+code;
                other.text="";
                tip.text="";
            }
#endif
#endif
        }else{
            heading.text=(p==0?"东":"南")+"    "+v[4+p]+" / 6     ·     第 "+v[3]+" 局     ·     对家 "+v[5-p]+" / 6";
            other.text=ph==2?"弃牌  "+v[8+p]+" / 17      对家  "+v[9-p]+" / 17":ph==5?"余  "+v[20]:"";
            Key(5,"离桌");
            if(ph==1){
                status.text=choose?"手牌   "+n+" / 13":"等候对家";
                if(choose){
                    Key(0,confirm==1?"确认未听":"确认听牌");Key(1,advice?"关提示":"提示");
                    if(n==0)tip.text="把牌放入架内";
                }
            }else if(ph==2){
                status.text=turn?"你的回合     已选 "+n+"    本轮 "+v[10]+" / 8":"等候对家弃牌";
                if(turn){Key(0,confirm==2?"确认振听":"打出");Key(1,v[10]>0?"结束本轮":"");Key(2,"清空");}
                if(waitRound!=v[3]){
                    waitRound=v[3];waitCache="";
                    if(v[38+p]==1)for(int t=0;t<34;t++)if(inspector._Check(p,t)>0)waitCache+=NameOf(t)+" ";
                }
                string waits=waitCache;
                tip.text=v[16+p]>0?"振听 · 本局不能荣和":waits==""?"未听牌":"听  "+waits;
            }else if(ph==3){
                status.text=turn?"可荣和    "+NameOf(v[12])+"    "+v[36]+" 番":"对家正在决断";
                if(turn){Key(0,"荣和");Key(1,confirm==5?"确认见逃":"见逃");}
            }else if(ph==4||ph==6||ph==7){
                if(ph==4)status.text=v[14]>0?"流局 · "+(turn?"你":"对家")+"先手":(v[15]==p?"你":"对家")+"荣和  "+NameOf(v[12])+"   "+v[36]+" 番";
                if(ph==6)status.text="本局结束    ·    "+(v[44]==1?"红":"蓝");
                if(ph==7)status.text=v[15]==p?"你赢了":"对家获胜";
                if((v[23]&(1<<p))==0)Key(0,ph==7?"再战":ph==6?"下一局":"确认");
                else tip.text="等待对家确认";
            }else if(ph==5){
                status.text=(turn?"你的回合":"对家回合")+"    /    "+v[13];
                if(turn){Key(0,"对家");Key(1,"自己");}
            }
            if(!isVR&&(choose||(turn&&ph==5))){
                tool=AvailableTool(tool<0?0:tool);
                if(tool>=0){Key(3,tools[tool]);Key(4,"换道具");}
            }
            if(Overflow()){
                if(v[178+10*p+replace]==0)SelectReplacement();
                for(int i=0;i<5;i++)Key(i,"");
                status.text="背包已满    新得 "+tools[(v[48+p]&15)-1];
                tip.text="替换 "+tools[replace]+"  或放弃新道具";
                Key(0,"替换");Key(1,"换一件");Key(2,"放弃新件");
            }else if(v[49-p]!=0&&ph>1){
                for(int i=0;i<5;i++)Key(i,"");
                status.text="等对家整理背包";
            }
            if(v[198+p*3]>=0)other.text+="    明 "+NameOf(v[198+p*3])+NameOf(v[199+p*3])+NameOf(v[200+p*3]);
        }
#if TABLE_VRC
        for(int i=0;i<rack.childCount;i++){
            Transform child=rack.GetChild(i);
            if(child.name=="Tray")child.gameObject.SetActive(active);
        }
        if(!active){
            held[0]=held[1]=-1;spent=inMouth=false;broken=lit=-1;
            for(int i=0;i<props.Length;i++)props[i].gameObject.SetActive(false);
            for(int i=0;i<stock.Length;i++)stock[i].text="";
            oracle.gameObject.SetActive(false);
        }
        if(active){
#else
        if(ph!=0&&!Plain){
#endif
        for(int i=0;i<props.Length;i++){
            int item=itemIds[i];
            bool show=active&&(item==10?v[182+10*p]>0:v[178+10*p+item]>0);
            if(i==0&&(Time.time-lit<.8f||inMouth||spent))show=true;
            if(i==1&&Time.time-broken<=.65f)show=false;
            props[i].gameObject.SetActive(show);
        }
        for(int i=0;i<10;i++){
            int qty=active?v[178+10*p+i]:0;
            stock[i].text=tools[i]+"×"+qty;
            stock[i].color=qty>0?new Color(.66f,1f,.81f):new Color(.52f,.57f,.57f);
        }
        oracle.gameObject.SetActive(active&&ph==5&&turn);
        int next=active&&ph==5&&turn?v[26+p]:-1;
        if(sample!=next||next<0){lid=0;slide.localPosition=Vector3.zero;}
        sample=next;
        UpdateSeal();
        }
        if(Time.time<noticeUntil)tip.text=note;
#if !TABLE_VRC
        SalonDraw();
#endif
    }
    void Press(int id){
        if(id<45||id>=45+keys.Length||!keys[id-45].gameObject.activeSelf)return;
        int k=id-45;Play(0);
#if TABLE_SOLO
        if(tableSettingsOpen||k==TableSettingsKey&&!IsMenu){TableSettingsAction(k);return;}
#endif
        noticeUntil=0;
#if TABLE_SOLO
        if(k==SortKey&&!IsMenu){SortPlayerHand();return;}
        if(mode==0||mode==4){SalonKey(k);return;}
#elif !TABLE_VRC
        if(mode==0&&(lounge||k==5||(selectedStyle<7&&k<5))){SalonKey(k);return;}
        if(mode==4){SalonKey(k);return;}
#endif
        if(k==5){
            if(v[1]!=0&&confirm!=92){confirm=92;Hint("再按一次离桌，结束本场");return;}
#if TABLE_VRC
            Command(92,false);
#else
            OpenMode(0);
#endif
            return;
        }
        if(v[1]==0){
#if TABLE_VRC
            if(k<2)Command(90+k,false);
#elif !TABLE_SOLO
            if(mode==0&&(customPack||k==0||k==5)){SalonKey(k);return;}
            if(k<=2)OpenMode(k+1);
            if(k==3||k==4){code=(code+(k==3?99:1))%100;Draw();}
#if TABLE_PICO
            if(k==6)tracking.Toggle();
            if(k==7){tracking.Locate();Hint(tracking.calibrating?"双手握住桌边两秒 · 再碰取消":"已取消定位");}
#endif
#endif
            return;
        }
        if(seat<0)return;
        if(Overflow()){
            if(k==1){SelectReplacement();Draw();}
            else if(k==0||k==2)Command(k==2?40:30+replace,false);
            return;
        }
        if(k==2){ClearSelection();Draw();return;}
        if(k==4){tool=AvailableTool(tool+1);Draw();return;}
        if(k==3&&tool>=0){Command(10+tool,false);return;}
        int ph=v[1];
        if(ph==1&&k==1){advice=!advice;confirm=0;Draw();return;}
        if((ph==1||ph==2)&&TilesMoving()){Hint("请先放好牌");return;}
        if(ph==1&&n!=13){Hint("需要正好 13 张牌");return;}
        if(ph==2&&k==1){if(n>0){Hint("先清空选择或打出");return;}Command(3,false);return;}
        if(ph==2&&n==0){Hint("把余牌放到牌河");return;}
        if(ph==3&&k==1&&confirm!=5){confirm=5;Draw();Hint("见逃后本局不能荣和");return;}
        if(ph==2&&confirm!=2&&inspector._Risk(seat,low,high)){confirm=2;Draw();Hint("含听张，继续将振听");return;}
        if(ph==1&&confirm!=1){
            int[] copy=new int[204];for(int j=0;j<204;j++)copy[j]=v[j];
            inspector.s=copy;bool ok=inspector._Lock(seat,low,high,false);inspector.s=v;
            if(!ok){confirm=1;Draw();Hint("未听牌，确认后本局不能荣和");return;}
        }
        int op=ph==1?1:ph==2?2:ph==3?4+k:ph==5?(k==0?8:7):6;
        Command(op,confirm==op);confirm=0;
    }
    Vector3 RiverPlace(int ix){
        return new Vector3((ix%6-2.5f)*.0225f,.009f,-.027f-(ix/6)*.033f);
    }
    Vector3 RailAt(int slot){return new Vector3((slot-6)*.030f,.0303f,rail);}
    bool TilesMoving(){
        if((held[0]>=0&&held[0]<34)||(held[1]>=0&&held[1]<34))return true;
        for(int j=0;j<34;j++)if(falling[j])return true;
        return false;
    }
    bool CanTake(){
        if(seat<0||Overflow())return false;
        if(v[1]==1)return v[6+seat]==0;
        return v[1]==2&&v[2]==seat&&v[49-seat]==0;
    }
    int Landing(int id,Vector3 p){
        if(p.y<-.038f||p.y>.175f||Mathf.Abs(p.x)>.213f||Mathf.Abs(p.z-rail)>.041f)return -1;
        int occupied=0;
        for(int j=0;j<34;j++)if(id!=j&&slots[j]>=0)occupied|=1<<slots[j];
        int best=-1;float closest=10;
        for(int s=0;s<13;s++){
            float d=Mathf.Abs((s-6)*.03f-p.x);
            if((occupied&(1<<s))==0&&d<closest){closest=d;best=s;}
        }
        return best;
    }
    bool OnRiver(Vector3 p){
        return Mathf.Abs(p.x)<.255f&&p.z>-.123f&&p.z<.018f&&p.y<.19f&&p.y>-.04f;
    }
    void PreviewSlot(int h){
        Transform marker=targets[h];int id=held[h];
        if(id<0||id>=34){if(marker.gameObject.activeSelf)marker.gameObject.SetActive(false);return;}
        Vector3 p=rack.InverseTransformPoint(hand[h]);
        int slot=v[1]==1?Landing(id,p):-1;
        bool riverZone=v[1]==2&&OnRiver(p);
        marker.gameObject.SetActive(slot>=0||riverZone);
        if(slot>=0)marker.localPosition=new Vector3((slot-6)*.03f,.013f,rail);
        if(riverZone)marker.localPosition=new Vector3(p.x,.012f,-.094f);
    }
    void ReleaseTile(int id,int h){
        if(!CanTake())return;
        Vector3 p=rack.InverseTransformPoint(hand[h]);
        if(v[1]==2){
            if(OnRiver(p)!=Marked(id)){
                if(!Marked(id)||p.z<-.13f)ToggleTile(id);
            }else if(!Marked(id))Hint("移到牌河再松手");
            return;
        }
        int dest=Landing(id,p);
        if(dest<0){
            if(Marked(id)&&p.z>-.283f){slots[id]=-1;ToggleTile(id);Tap(hand[h],15,.31f);}
            else if(!Marked(id))Hint(n>=13?"牌架已满":"在牌架上方松手");
            return;
        }
        slots[id]=dest;
        p.y=Mathf.Clamp(p.y,.039f,.175f);
        pieces[id].localPosition=p;
        falling[id]=true;bounced[id]=false;fall[id]=0;impact[id]=0;
        noticeUntil=0;confirm=0;
    }
    // One vertical degree of freedom after release. The channel guides lateral travel.
    void Settle(int id){
        Transform tr=pieces[id];Vector3 pos=tr.localPosition,to=RailAt(slots[id]);
        float dt=Mathf.Min(.034f,Time.deltaTime);
        fall[id]-=9.81f*dt;
        float ease=1-Mathf.Exp(-38*dt);
        pos.x=Mathf.Lerp(pos.x,to.x,ease);pos.z=Mathf.Lerp(pos.z,to.z,ease);
        pos.y+=fall[id]*dt;
        tr.localRotation=Quaternion.Slerp(tr.localRotation,Quaternion.Euler(37,0,0),ease);
        if(pos.y<=to.y){
            pos.y=to.y;
            if(!bounced[id]){
                bounced[id]=true;impact[id]=-fall[id];fall[id]*=-.14f;
                Tap(rack.TransformPoint(to),7+landSeries++%3,Mathf.Clamp(.27f+impact[id]*.23f,.28f,.65f));
            }else{
                fall[id]=0;
                if(Mathf.Abs(pos.x-to.x)<.002f&&Mathf.Abs(pos.z-to.z)<.002f){
                    falling[id]=false;pos=to;
                    if(!Marked(id))ToggleTile(id);
#if TABLE_PICO
                    Debug.Log("NIGHT_XR rack count="+n);
#endif
                }
            }
        }
        tr.localPosition=pos;
    }
    void ToggleTile(int i){
        if(!CanTake()||v[50+34*seat+i]<0)return;
        int cap=v[1]==1?13:Mathf.Min(8-v[10],17-v[8+seat]);
        if(!Marked(i)&&n>=cap){Hint("已到本轮选择上限");return;}
        n+=Marked(i)?-1:1;
        if(i<30)low^=1<<i;else high^=1<<(i-30);
        if(v[1]==2)Tap(pieces[i].position,10+landSeries++%3,.43f);
        confirm=0;noticeUntil=0;Draw();
    }
    int Nearest(int h){
        if(oracle.gameObject.activeSelf&&sample>=0&&held[1-h]!=Lid&&Vector3.Distance(hand[h],slide.TransformPoint(.03f,.02f,0))<.062f)return Lid;
        Vector3 local=rack.InverseTransformPoint(hand[h]);
        float best=1f;int pick=-1;
        for(int i=0;i<=Box;i++){
            bool key=i>=45&&i<Box;
            Transform t=key?keys[i-45]:Piece(i);
            if(!t.gameObject.activeSelf||held[1-h]==i)continue;
            if(i<34&&(falling[i]||!CanTake()))continue;
            float d;
            if(key){
                Vector3 delta=t.InverseTransformPoint(hand[h]);
                d=Mathf.Max(Mathf.Abs(delta.x)/.043f,Mathf.Max(Mathf.Abs(delta.z)/.03f,Mathf.Abs(delta.y)/.07f));
            }
            else if(i>=34&&i<45&&!(i==34&&inMouth)){
                // Test the pocket in seat space. An empty cell must not select its neighbour.
                Vector3 gap=local-t.localPosition;
                float dx=Mathf.Abs(gap.x),dy=Mathf.Abs(gap.y),dz=Mathf.Abs(gap.z);
                float width=i==35?.048f:i==36?.027f:i==34?.025f:.0298f;
                if(i==36&&gap.x<0)width=.040f;
                float depth=i==34?.053f:i==36?.034f:i==35?.047f:.045f;
                float height=i==35?.106f:i==36?.067f:.054f;
                d=Mathf.Max(dx/width,Mathf.Max(dy/height,dz/depth));
            }
            else d=Vector3.Distance(t.position,hand[h])/((i>=34?.057f:.042f)*rack.lossyScale.x);
            if(d<best){best=d;pick=i;}
        }
        return pick;
    }
    void Grab(int h,int id){
        if(held[h]>=0||id<0)return;
#if TABLE_PICO
        Debug.Log("NIGHT_XR pickup "+(id<34?"tile":id==Box?"oracle":id==Lid?"slide":id<45?"prop":"control")+" hand "+h);
#endif
        if(id>=45&&id<Box){Press(id);return;}
        if(held[1-h]==id||!Piece(id).gameObject.activeSelf)return;
        if(id<34&&(!CanTake()||falling[id]))return;
        if(id==Lid&&sample<0)return;
        if(id==34)inMouth=false;
        held[h]=id;offset[h]=Quaternion.Inverse(rot[h])*Piece(id).rotation;
        if(id==34&&!isVR)offset[h]=Quaternion.identity;
        if(id==Lid){slideStart=oracle.InverseTransformPoint(hand[h]).x-lid;return;}
        if(id==Box)return;
        if(id==35)prevDist=-1;
        if(id>=34){
            int slot=itemIds[id-34];if(id>=37)Hint(slot==0?"镜面对准匣印":help[slot]);
        }else{noticeUntil=0;tip.text="";}
        Tap(hand[h],id<34?4+pickSeries++%3:15,id<34?.16f:.22f);
    }
    void Drop(int h){
        int id=held[h];held[h]=-1;use[h]=false;
        if(id==34){
            if(Vector3.Distance(hand[h],Mouth())<.125f){
                inMouth=true;MouthPose();noticeUntil=0;tip.text="";
#if TABLE_PICO
                Debug.Log("NIGHT_XR mouth attached");
#endif
            }else if(spent){inMouth=false;spent=false;Draw();}
        }
        if(id==Lid){
            lid=lid>.028f?.063f:0;UpdateSeal();Play(13);noticeUntil=0;tip.text="";
            if(lid>0)demoEnd=Time.time+5;
        }
        if(id>=0&&id<34&&Piece(id).gameObject.activeSelf)ReleaseTile(id,h);
    }
    bool inMouth,spent;
    float demoEnd;
    Vector3 headPosition;
    Quaternion headRotation;
    void TrackHead(){
#if TABLE_VRC
        var pose=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        headPosition=pose.position;headRotation=pose.rotation;
#else
        headPosition=eye.transform.position;headRotation=eye.transform.rotation;
#endif
    }
    Vector3 Mouth(){
        return headPosition+headRotation*(isVR?new Vector3(.033f,-.068f,.101f):new Vector3(.042f,-.044f,.102f));
    }
    void MouthPose(){
        Transform body=props[0];body.position=Mouth();
        body.rotation=headRotation*Quaternion.Euler(-11,8,0);
    }
    void UpdateSeal(){
        slide.localPosition=new Vector3(lid,0,0);
        bool open=sample>=0&&lid>.048f;
        seal.text=!open?"":sample==1?"红":"蓝";
        resultDot.gameObject.SetActive(open);
        seal.color=new Color(.03f,.11f,.1f);
    }
    void LensUse(int h){
        if(sample>=0){Hint("向右滑开");return;}
        if(v[1]!=0&&(Overflow()||seat<0||v[1]!=5||v[2]!=seat||v[178+10*seat]<1||v[22]>=2)){
            Hint("当前不可用");return;
        }
        if(!oracle.gameObject.activeSelf||isVR&&held[1-h]!=Box||Vector3.Distance(lens.position,lensSpot.position)>.072f){
            Hint("拿起匣子，再对准圆印");return;
        }
        held[h]=-1;use[h]=false;scanFor=0;
        if(v[1]==0){demoScan=true;demoEnd=Time.time+15;Play(14);Draw();Hint("向右滑开");}
        else Command(10,false);
    }
    void MoveObjects(){
        TrackHead();
        if(inMouth)MouthPose();
        if(held[0]!=Box&&held[1]!=Box&&held[0]!=Lid&&held[1]!=Lid){
            oracle.localPosition=Vector3.Lerp(oracle.localPosition,new Vector3(.319f,.041f,-.421f),Time.deltaTime*20);
            oracle.localRotation=Quaternion.Slerp(oracle.localRotation,Quaternion.identity,Time.deltaTime*20);
        }
        for(int h=0;h<2;h++){
            int id=held[h];if(id<0||id==Lid)continue;
            Transform t=Piece(id);
            if(!t.gameObject.activeSelf){held[h]=-1;continue;}
            t.position=hand[h];t.rotation=rot[h]*offset[h];
            if(id>=34&&id<=44){
                int prop=itemIds[id-34];
                float size=rack.lossyScale.x;
                if(prop==1)t.position-=t.up*(.071f*size);
                if(prop==10)t.position-=t.up*(.013f*size);
                if(prop==0||prop==8||prop==2)t.position+=t.forward*((prop==2?.026f:.023f)*size);
                if(prop==6||prop==9)t.position+=t.forward*(.014f*size);
            }
            if(id<34||id==Box||id==37||id==34){
                t.rotation=rot[h]*offset[h];
                if(id<34){
                    var p=t.localPosition;
                    p.y=Mathf.Max(p.y,p.z<-.293f?.046f:.025f);t.localPosition=p;
                }
            }
        }
        for(int h=0;h<2;h++){
            PreviewSlot(h);
            if(held[h]==Lid){
                if(sample<0||!oracle.gameObject.activeSelf){held[h]=-1;continue;}
                lid=Mathf.Clamp(oracle.InverseTransformPoint(hand[h]).x-slideStart,0,.063f);
                UpdateSeal();
            }
        }
        if(demoScan&&Time.time>demoEnd&&held[0]!=Lid&&held[1]!=Lid){demoScan=false;Draw();}
#if TABLE_PICO
        int which=held[0]==37?0:held[1]==37?1:-1;
        if(which>=0&&tracking.pinching[which]&&held[1-which]==Box&&sample<0&&Vector3.Distance(lens.position,lensSpot.position)<.062f){
            scanFor+=Time.deltaTime;if(scanFor>.4f){scanFor=0;LensUse(which);}
        }else scanFor=0;
#endif
    }
    void Consume(int id){
        int op=id==34?14:11;
        if(Overflow()||(id==34&&(spent||Time.time-lit<.8f)))return;
        if(v[1]==0){
            if(id==35){hit=basePoint.position;broken=Time.time;Play(2);props[1].gameObject.SetActive(false);}
            else{if(inMouth)spent=true;lit=Time.time;Play(3);}
        }else if(seat>=0&&v[1]==5&&v[2]==seat&&v[22]<2){
            if(id==34&&(v[4+seat]>=6||v[34+seat]!=0)){Hint("生命已满或本局已经恢复");return;}
            Command(op,false);
        }else{Hint("仅限自己的轮盘回合，每次最多两件");return;}
        for(int h=0;h<2;h++)if(held[h]==id)held[h]=-1;
        contact=0;
    }
    void ActivateHeld(int h){
        int id=held[h];
        if(id<37||id>=45)return;
        if(id==37){LensUse(h);return;}
        int x=itemIds[id-34];
        if(v[1]==0){Hint(tools[x]+"   ·   "+help[x]);return;}
        if(Overflow()||seat<0||v[178+10*seat+x]<=0)return;
        if((x==7&&n!=1)||(x==6&&(n==0||n>3))){Hint(help[x]);return;}
        if((x==7?v[1]!=1:(x==6||x==8)?v[1]!=2:v[1]!=5)||(v[1]!=1&&v[2]!=seat)){Hint("当前阶段不能使用"+tools[x]);return;}
        Drop(h);Command(10+x,false);
    }
    void Animate(){
        MoveObjects();bool fire=false;
        for(int h=0;h<2;h++){
            if(use[h]&&!lastUse[h])ActivateHeld(h);
            lastUse[h]=use[h];
            int id=held[h];
            if(id==36&&use[h])fire=true;
        }
        for(int i=0;i<45;i++){
            if(i==held[0]||i==held[1])continue;
            Transform tr=Piece(i);if(!tr.gameObject.activeSelf)continue;
            if(i==34&&inMouth)continue;
            if(i<34&&falling[i]){Settle(i);continue;}
            Vector3 to=homes[i];Quaternion facing=angles[i];
            if(i<34&&Marked(i)){
                if(v[1]==1&&slots[i]>=0){to=RailAt(slots[i]);facing=Quaternion.Euler(37,0,0);}
                else{
                    int before=0;for(int j=0;j<i;j++)if(Marked(j))before++;
                    to=RiverPlace(v[8+seat]+before);facing=Quaternion.Euler(90,0,0);
                }
            }
            if(i<34)tr.localScale=Vector3.one*(Marked(i)&&v[1]==2?.67f:.8125f);
            tr.localPosition=Vector3.Lerp(tr.localPosition,to,Time.deltaTime*24);
            tr.localRotation=Quaternion.Slerp(tr.localRotation,facing,Time.deltaTime*24);
        }
        flame.gameObject.SetActive(fire);
        if(!spent&&fire&&(inMouth||held[0]==34||held[1]==34)&&Vector3.Distance(wick.position,ember.position)<.042f){
            contact+=Time.deltaTime;if(contact>.24f)Consume(34);
        }else contact=0;
        ember.gameObject.SetActive(spent||Time.time-lit<.78f);
        if(held[0]==35||held[1]==35){
            Vector3 b=basePoint.position,local=rack.InverseTransformPoint(b);
            float speed=(lastBase.y-b.y)/Mathf.Max(.001f,Time.deltaTime);
            if(prevDist>.028f&&local.y<=.028f&&local.y>-.11f&&speed>.48f&&
               Mathf.Abs(local.x)<.48f&&Mathf.Abs(local.z+.433f)<.057f)Consume(35);
            lastBase=b;prevDist=local.y;
        }
        float age=Time.time-broken;
        for(int j=0;j<shards.Length;j++){
            Transform chip=shards[j];
            chip.gameObject.SetActive(age<.64f);
            if(age<.64f){
                chip.position=hit+new Vector3(Mathf.Cos(j*2.4f)*age*.19f,Mathf.Max(-.045f,age*(.6f+j*.055f)-2.8f*age*age),Mathf.Sin(j*2.4f)*age*.16f);
                chip.Rotate(8,6,j);
            }
        }
        if(broken>=0&&age>.65f){broken=-1;Draw();}
        if(lit>=0&&Time.time-lit>.8f){lit=-1;Draw();}
        if(noticeUntil>0&&noticeUntil<=Time.time){noticeUntil=0;confirm=0;Draw();}
    }
    int PointerPick(Ray r){
        int found=-1;float best=3;
        for(int i=0;i<=Lid;i++){
            if(i==Lid&&sample<0)continue;
            if(i<34&&(!CanTake()||falling[i]))continue;
            Transform tr=i>=45&&i<Box?keys[i-45]:Piece(i);
            if(!tr.gameObject.activeInHierarchy)continue;
            RaycastHit touch;
            if(tr.GetComponent<BoxCollider>().Raycast(r,out touch,best)){best=touch.distance;found=i;}
        }
        return found;
    }
    void Desktop(){
        Ray r;
#if TABLE_VRC
        VRCPlayerApi.TrackingData head=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        r=new Ray(head.position,head.rotation*Vector3.forward);
#else
        r=eye.ScreenPointToRay(Input.mousePosition);
#endif
        TrackHead();
#if TABLE_DESKTOP
        if(DesktopSalon(r))return;
#endif
        int found=PointerPick(r);
        rot[1]=rack.rotation;
        hand[1]=r.GetPoint(.41f);
        int moving=held[1]>=0?held[1]:found;
        if(moving>=0&&(moving<34||moving==37||moving==Lid||moving==Box)){
            Vector3 from=rack.InverseTransformPoint(r.origin),dir=rack.InverseTransformDirection(r.direction);
            float plane=moving==37||moving==Lid?.063f:.026f;
            if(dir.y<-.01f)hand[1]=r.GetPoint(Mathf.Clamp((plane-from.y)/dir.y,.08f,3));
        }else {
            rot[1]=Quaternion.LookRotation(r.direction);
            if(held[1]>=37)rot[1]=rot[1]*Quaternion.Euler(-90,0,0);
        }
        if(Input.GetMouseButtonDown(0))Grab(1,found);
        if(Input.GetMouseButtonUp(0)){
            if(held[1]==37&&Vector3.Distance(hand[1],lensSpot.position)<.08f){
                props[3].position=hand[1];LensUse(1);
            }
            Drop(1);
        }
        if(Input.GetKeyDown(KeyCode.C)){
            if(inMouth){inMouth=false;spent=false;Draw();}
            else if(props[0].gameObject.activeSelf){if(held[1]==34)held[1]=-1;inMouth=true;MouthPose();}
        }
        if(inMouth&&Input.GetMouseButtonDown(1)&&held[1]<0&&props[2].gameObject.activeSelf)Consume(34);
        if(held[1]>=34&&held[1]<45&&Input.GetMouseButtonDown(1)){
            if(held[1]==35)Consume(35);
            else if(held[1]==34){held[0]=36;pcAt=Time.time;}
            else ActivateHeld(1);
        }
        if(held[0]==36){
            rot[0]=props[0].rotation;offset[0]=Quaternion.identity;hand[0]=ember.position-rot[0]*Vector3.up*.037f;use[0]=true;
            if(Time.time-pcAt>.65f||held[1]!=34)Drop(0);
        }
    }
#if TABLE_DESKTOP
    private bool proofHands;
    public void ProofReach(int index,int id,bool trigger){
        proofHands=true;
        rot[index]=Quaternion.identity;hand[index]=Piece(id).position;
        if(Nearest(index)!=id)throw new System.Exception("Reach missed "+id);
        Grab(index,id);use[index]=trigger;
        if(held[index]!=id)throw new System.Exception("Grip missed "+id);
    }
    public void ProofMove(int index,Vector3 point){hand[index]=rack.TransformPoint(point);}
    public void ProofDrop(int index){Drop(index);}
    public void ProofResume(){proofHands=false;}
    public int ProofPhase(){return v[1];}
    public bool ProofMouth(){return inMouth;}
    public int ProofCount(){return n;}
    public bool ProofReady(int id){return inspector.Bit(v[40],v[42],id);}
    public void ProofUse(int h,bool value){use[h]=value;}
    public int ProofDesktopPick(int k){
        Vector3 p=props[k].position;
        return PointerPick(eye.ScreenPointToRay(eye.WorldToScreenPoint(p)));
    }
    public int ProofPick(Vector3 local){
        Vector3 before=hand[0];hand[0]=rack.TransformPoint(local);
        int picked=Nearest(0);hand[0]=before;return picked;
    }
    public void ProofStock(bool opposite){
        proofHands=true;isVR=true;mode=1;seat=opposite?1:0;
        botAt=Time.time+10f;
        rules._Begin(24);
        for(int i=0;i<10;i++)rules.s[178+seat*10+i]=1+i%3;
        Receive(rules._View(seat));
    }
    public void ProofDemo(){
        isVR=true;mode=1;seat=0;rules._Begin(72);rules.s[1]=5;rules.s[2]=0;rules.s[178]=1;
        Receive(rules._View(0));
    }
    public void ProofInventory(){
        isVR=true;mode=1;seat=0;botAt=Time.time+10;
        rules._Begin(72);rules.s[1]=5;rules.s[2]=0;rules.s[4]=4;
        for(int i=0;i<10;i++)rules.s[178+i]=2;
        Receive(rules._View(0));
    }
    public void ProofLobby(){isVR=false;botAt=0;OpenMode(0);}
    public bool ProofMoved(int id){return slots[id]>=0;}
    public int ProofSpot(int id){return slots[id];}
    public int ProofRiver(){return v[8];}
#endif
    void Update(){
#if TABLE_VRC
        if(!Utilities.IsValid(me))return;
        if(seat<0&&(desk.InverseTransformPoint(me.GetPosition()).z>0)!=(Vector3.Dot(rack.forward,desk.forward)<0))Draw();
        if(seat>=0&&(gotEpoch!=generation||v[0]<publicBoard[0])&&Time.time>askAt){askAt=Time.time+1.5f;Command(93,false);}
        if(isVR){
            for(int h=0;h<2;h++){
                VRCPlayerApi.TrackingData pose=me.GetTrackingData(h==0?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand);
                rot[h]=pose.rotation;hand[h]=pose.position+pose.rotation*Vector3.forward*.035f;
            }
        }
#else
#if !TABLE_SOLO
        LocalTick();SalonTick();
#endif
#if TABLE_PICO
        if(isVR){
            tracking.Sample();
#if TABLE_SOLO
            if(tableSettingsOpen){TableSettingsTick();return;}
            if(!tracking.TableReady)return;
            if(ReadBook())return;
            LocalTick();SalonTick();
#endif
            if(tracking.resetKey){
#if TABLE_SOLO
                if(settingsOpen){SettingsAction(5);return;}
                if(school){SchoolAction(5);return;}
                if(quitPending){quitPending=false;Draw();return;}
#endif
                inMouth=false;spent=false;ResetGrip();Draw();tracking.Recover();Hint("已松手并重置桌位");return;
            }
            if(tracking.startKey&&(held[0]==34||held[1]==34)){
                int h=held[0]==34?0:1;
                TrackHead();hand[h]=Mouth();Drop(h);return;
            }
            if(tracking.startKey&&mode==0&&!customPack&&!lounge&&!tracking.calibrating){
                StartChosen();nextButton=Time.unscaledTime+.5f;return;
            }
            if(tracking.calibrated){ResetGrip();Hint("牌桌已定位");return;}
            if(tracking.calibrating){tip.text="双手握住桌边两秒 · B 键取消";noticeUntil=Time.time+.25f;note=tip.text;}
            for(int h=0;h<2;h++){
                if(!NearSalon(h))NearInput(h);
#if TABLE_SOLO
                if(tableSettingsOpen)return;
#endif
            }
        }
#endif
#endif
        #if TABLE_DESKTOP
        if(!proofHands)Desktop();
#else
        if(!isVR)Desktop();
#endif
        #if !TABLE_VRC
        if(CapturesInput)return;
        if(mode==0){
            if(noticeUntil>0&&noticeUntil<=Time.time){noticeUntil=0;Draw();}
            return;
        }
        #endif
        Animate();
    }
}
