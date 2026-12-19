#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
// Single-hand house tables. No frame timer, Unity or platform dependency.
// Rule IDs and face IDs are stable: 1m-9m, 1p-9p, 1s-9s, E S W N white green red.
#if !TABLE_VRC
using System;
using System.Collections.Generic;

public sealed partial class SalonRules {
    public Func<bool> OnReactions;
    public static readonly string[] Names={"日麻","三麻","川麻","国标","台麻","广东","红中"};
    public const int Win=1, Pon=2, Kan=4, Chi=8, Pass=16, Riichi=32, Kita=64;
    public const int DrawPhase=0, DiscardPhase=1, ResponsePhase=2, EndPhase=3;
    public int Style,Seats,Size,Turn,Phase=EndPhase,Left,Total,Last=-1,From=-1,Drawn=-1,Options,Indicator=-1;
    public int Winner=-1, Fan, Fu, Pot;
    public string Message="",Result="",Breakdown="";
    public bool[] Dead=new bool[4];
    public int[] Indicators={-1,-1,-1,-1,-1};
    public int[] WinTile={-1,-1,-1,-1};
    public bool[] SelfDraw=new bool[4];
    public string[] WinNotes={"","","",""};
    public int[] WinFan=new int[4],WinFu=new int[4];
    public string[] WinDetails={"","","",""},FuDetails={"","","",""};
    public SalonWall Wall;
    public int Preview {get{return Phase==DrawPhase&&Left>0&&Wall!=null?Wall.Preview:-1;}}
    public List<int>[] Hands, Rivers, Melds;
    public int[] Scores, Missing, Norths;
    public bool[] Ready, Won;
    public bool Declaring;
    public bool CanChooseSuit { get {
#if TABLE_SOLO
        if(ManualOpening)return NeedsSuit;
#endif
        return Style==2 && Turn==0 && Phase==DrawPhase && From<0 && !supplement;
    } }
    public int[] Copies {get; private set;}
    public int DrawnIndex {get; private set;}
    public int ChiStart {get; private set;}
    public int KanFace {get; private set;}
    public bool IsRiichi { get {return Style==0 || Style==1;} }
    public static string Face(int t) {
        if(t<0||t>33)return "";
        return t<27 ? (1+t%9).ToString()+"万筒条"[t/9] : "东南西北白发中"[t-27].ToString();
    }
#if TABLE_SOLO
    // Same preset bits as the VRChat table. Keep public faces in 0..33.
    // 0..2 red fives, 3 open tanyao, 4 ura, 5 kan dora, 6 exchange,
    // 7 optional chow outside riichi, 8 suppress ippatsu.
    public int RuleOptions=255;
    public bool ManualOpening;
    public bool NeedsExchange {get; private set;}
    public bool NeedsSuit {get; private set;}
    public int ExchangeDirection {get; private set;}
    public readonly int[] UraIndicators={-1,-1,-1,-1,-1};
    public int RedIndicators {get; private set;}
    public int RedUra {get; private set;}
    public bool LastRed {get; private set;}
    readonly int[] startingScores=new int[4],scoreDelta=new int[4];
    public void MarkStartingScores(){Array.Copy(Scores,startingScores,4);}
    public int[] ScoreDelta {get{
        for(int i=0;i<4;i++)scoreDelta[i]=Scores[i]-startingScores[i];
        return scoreDelta;
    }}
    readonly int[] redHands=new int[4],redMelds=new int[4];
    readonly ulong[] redRivers=new ulong[4],drawnRivers=new ulong[4];
    readonly bool[] redWins=new bool[4];
    bool[] redWall;
    readonly int[,] sourceSeat=new int[4,5],calledIndex=new int[4,5],groupKind=new int[4,5];
    int selectedMask;
    public bool HandRed(int p,int i){return i>=0&&i<Hands[p].Count&&(redHands[p]&(1<<i))!=0;}
    public bool MeldRed(int p,int i){return i>=0&&i<Melds[p].Count&&(redMelds[p]&(1<<i))!=0;}
    public bool RiverRed(int p,int i){return i>=0&&i<Rivers[p].Count&&(redRivers[p]&(1UL<<i))!=0;}
    public bool RiverDrawn(int p,int i){return i>=0&&i<Rivers[p].Count&&(drawnRivers[p]&(1UL<<i))!=0;}
    public bool WinRed(int p){return redWins[p];}
    public bool WallRed(int addr){return addr>=0&&redWall!=null&&addr<redWall.Length&&redWall[addr];}
    public int GroupSource(int p,int g){return sourceSeat[p,g];}
    public int GroupCalled(int p,int g){return calledIndex[p,g];}
    public int GroupKind(int p,int g){return groupKind[p,g];}
    static int RemoveBit(int bits,int i){
        int low=(1<<i)-1;
        return (bits&low)|((bits>>1)&~low);
    }
    static int InsertBit(int bits,int i,bool red){
        int low=(1<<i)-1;
        return (bits&low)|((bits&~low)<<1)|(red?1<<i:0);
    }
    int RemoveHeld(int p,int i){
        int t=Hands[p][i];Hands[p].RemoveAt(i);
        redHands[p]=RemoveBit(redHands[p],i);
        if(p==0)selectedMask=RemoveBit(selectedMask,i);
        return t;
    }
    bool TakeFace(int p,int face){
        int index=Hands[p].IndexOf(face);
        if(p==0&&selectedMask!=0){
            while(index>=0&&(selectedMask&(1<<index))==0)index=Hands[p].IndexOf(face,index+1);
        }
        bool red=HandRed(p,index);RemoveHeld(p,index);
        return red;
    }
    public void SortHand(int p,int count){
        var h=Hands[p];
        // Stable insertion sort keeps the red copy on the same physical tile.
        for(int i=1;i<count;i++){
            int j=i;
            while(j>0&&h[j-1]>h[i])j--;
            if(j==i)continue;
            bool red=HandRed(p,i);int t=RemoveHeld(p,i);
            h.Insert(j,t);redHands[p]=InsertBit(redHands[p],j,red);
            if(Turn==p&&DrawnIndex>=j&&DrawnIndex<=i)DrawnIndex=DrawnIndex==i?j:DrawnIndex+1;
        }
    }
    void Expose(int p,int i,int t,bool red){
        Melds[p].Insert(i,t);redMelds[p]=InsertBit(redMelds[p],i,red);
    }
    void MarkRiver(int p,bool red,bool drawn=false){
        LastRed=red;
        ulong bit=1UL<<Rivers[p].Count;
        redRivers[p]=red?redRivers[p]|bit:redRivers[p]&~bit;
        drawnRivers[p]=drawn?drawnRivers[p]|bit:drawnRivers[p]&~bit;
    }
    static int BitsSet(int mask){
        int n=0;while(mask!=0){mask&=mask-1;n++;}return n;
    }
    public int Dealer,Round,Honba,LastDiscardIndex=-1;
    // When a call takes the last discard, the next discard fills that
    // same slot, including when more than one is taken in succession.
    public readonly int[] RiichiDiscard={-1,-1,-1,-1};
    public bool Series,DealerTenpai;
    public int SeatWind(int p){return (p+Seats-Dealer)%Seats;}
    public char WindMark(int p){return "东南西北"[SeatWind(p)];}
    string Wind(int p){return WindMark(p)+"家";}
#else
    const int RuleOptions=248;
    static string Wind(int p) {return "东南西北"[p].ToString()+"家";}
#endif
    public static int[] DefaultCopies(int style){
        var d=new int[34];
        for(int t=0;t<34;t++){
            if(style==1 && t>=1 && t<=7)continue;
            if(style==2 && t>=27)continue;
            if(style==6 && t>=27 && t!=33)continue;
            d[t]=4;
        }
        return d;
    }
    static List<int>[] Lists(){
        var a=new List<int>[4];
        for(int i=0;i<4;i++)a[i]=new List<int>(32);
        return a;
    }

    int[] wall;
    int active, nextBot, nextAction, kanCount, claims;
    readonly int[,] kongLedger=new int[4,4];
    readonly int[] pendingKong=new int[4];
    int kongOwner=-1;
    bool multi,called,robbing;
    bool[] doubleRiichi;
    bool supplement,afterSupplement;
    List<int>[] groups;
    bool[] temporary, oneShot;
    bool[,] thrown;
    bool[] riichiFaces;
    int passedFan;
    int forbidden=-1,opposite=-1;
    // groups: sequences 0..26, triplets +34, exposed kongs +68, concealed kongs +102.
    public bool Start(int style,int seed,int[] copies=null) {
        if(style<0 || style>=Names.Length)return false;
        if(copies==null)copies=DefaultCopies(style);
        if(copies.Length!=34)return false;
        int count=0;
        for(int i=0;i<34;i++){if(copies[i]<0||copies[i]>4)return false;count+=copies[i];}
        int n=style==1?3:4, sz=style==4?16:13, dead=style<2?14:0;
        if(count<=n*sz+dead) {Message="牌数不足，至少 "+(n*sz+dead+1)+" 张";return false;}
#if TABLE_SOLO
        LastDiscardIndex=-1;DealerTenpai=false;
        if(style>1||!Series){Dealer=Round=Honba=0;Series=false;}
#endif
        Copies=(int[])copies.Clone();
        Style=style; active=Seats=n;Size=sz;Total=count;
        wall=new int[count]; int at=0;
        for(int i=0;i<34;i++)for(int j=0;j<copies[i];j++)wall[at++]=i;
#if TABLE_SOLO
        redWall=new bool[count];
        selectedMask=RedUra=RedIndicators=0;
        NeedsExchange=NeedsSuit=LastRed=false;ExchangeDirection=0;
        DrawnIndex=-1;
        for(int i=0;i<5;i++)UraIndicators[i]=-1;
        for(int p=0;p<4;p++){
            redHands[p]=redMelds[p]=startingScores[p]=0;
            redRivers[p]=drawnRivers[p]=0;redWins[p]=false;
            for(int g=0;g<5;g++){
                sourceSeat[p,g]=calledIndex[p,g]=-1;groupKind[p,g]=0;
            }
        }
        // Designate one physical copy before the shuffle. No extra random
        // draws: a replay with red fives off has the same wall and dice.
        if(IsRiichi)for(int i=0;i<count;i++){
            int t=wall[i];
            if(t<27&&t%9==4&&(i==0||wall[i-1]!=t)&&(RuleOptions&(1<<(t/9)))!=0)redWall[i]=true;
        }
#endif
        var rng=new Random(seed);
        for(int i=count-1;i>0;i--){
            int j=rng.Next(i+1),t=wall[i];wall[i]=wall[j];wall[j]=t;
#if TABLE_SOLO
            bool red=redWall[i];redWall[i]=redWall[j];redWall[j]=red;
#endif
        }
        int[] dice={rng.Next(1,7),rng.Next(1,7),rng.Next(1,7),rng.Next(1,7)};
        Wall=new SalonWall(style,wall,dice,Indicators,n*sz);
        Indicator=IsRiichi?wall[Wall.IndicatorAddress(0)]:-1;
        Indicators[0]=Indicator;
#if TABLE_SOLO
        if(IsRiichi&&WallRed(Wall.IndicatorAddress(0)))RedIndicators=1;
#endif
        for(int i=1;i<5;i++)Indicators[i]=-1;
        Left=count-dead-n*sz;
        Hands=Lists();Rivers=Lists();Melds=Lists();groups=Lists();
        Scores=new int[4];Missing=new int[]{-1,-1,-1,-1};Norths=new int[4];
        Ready=new bool[4];Won=new bool[4];temporary=new bool[4];oneShot=new bool[4];
        thrown=new bool[4,34];riichiFaces=new bool[34];
        // Use the same packets as the physical deal. East's extra tile stays
        // available as the initial draw until the hand is brought to the rail.
        for(int packet=0;packet<Wall.PacketCount;packet++){
            int p=Wall.Seat(packet);
#if TABLE_SOLO
            p=(p+Dealer)%n;
#endif
            for(int k=0;k<Wall.Count(packet)&&Hands[p].Count<sz;k++){
#if TABLE_SOLO
                if(WallRed(Wall.Address(packet,k)))redHands[p]|=1<<Hands[p].Count;
#endif
                Hands[p].Add(Wall.DealtFace(packet,k));
            }
        }
        for(int p=0;p<n;p++) {
#if TABLE_SOLO
            SortHand(p,Hands[p].Count);
            if(style==2&&ManualOpening)continue;
#else
            Hands[p].Sort();
#endif
            if(style==2)Missing[p]=LeastSuit(p,0);
        }
        From=Last=Winner=Drawn=DrawnIndex=KanFace=ChiStart=-1;
        Options=Turn=Phase=Fan=Fu=Pot=kanCount=0;passedFan=forbidden=opposite=-1;
        Declaring=supplement=afterSupplement=false;Result=Breakdown="";
        Dead=new bool[4];penaltyCache=null;
        doubleRiichi=new bool[4];multi=called=robbing=false;claims=0;kongOwner=-1;
        Array.Clear(kongLedger,0,16);Array.Clear(pendingKong,0,4);
        for(int i=0;i<4;i++){
#if TABLE_SOLO
            RiichiDiscard[i]=-1;
#endif
            WinTile[i]=-1;SelfDraw[i]=false;WinNotes[i]=WinDetails[i]=FuDetails[i]="";
            WinFan[i]=WinFu[i]=0;
        }
        Message=Missing[0]>=0 ? "缺"+"万筒条"[Missing[0]]+" · 摸牌" : "请摸牌";
#if TABLE_SOLO
        Turn=Dealer;
        if(Dealer!=0)Message="东家先摸";
        if(style==2&&ManualOpening){
            NeedsExchange=(RuleOptions&64)!=0;
            // An edited deck can contain honors and leave a seat with no
            // legal exchange. Skip the exchange for everyone in that case.
            for(int p=0;p<4;p++)if(LeastSuit(p,3)<0)NeedsExchange=false;
            NeedsSuit=!NeedsExchange;
            if(NeedsExchange)ExchangeDirection=rng.Next(1,4);
            Message=NeedsExchange?"换三张":"定缺";
        }
#endif
        return true;
    }
    int LeastSuit(int p,int minimum){
        int[] counts=new int[3];
        foreach(int t in Hands[p])if(t<27)counts[t/9]++;
        int best=-1;
        for(int s=0;s<3;s++)if(counts[s]>=minimum&&(best<0||counts[s]<counts[best]))best=s;
        return best;
    }
#if TABLE_SOLO
    public bool ExchangeThree(int mask){
        if(!NeedsExchange||Phase!=DrawPhase||Turn!=0||mask<=0||mask>>Hands[0].Count!=0||BitsSet(mask)!=3)return false;
        int suit=-1;
        for(int i=0;i<Hands[0].Count;i++)if((mask&(1<<i))!=0){
            int t=Hands[0][i];
            if(t>=27||(suit>=0&&t/9!=suit))return false;
            suit=t/9;
        }
        // Commit all four sets before transferring anything. Bots cannot
        // base their choice on what another seat is about to send.
        int[] slots=new int[12],tiles=new int[12];
        for(int p=0;p<4;p++){
            int n=0,s=LeastSuit(p,3);
            for(int i=0;i<Hands[p].Count&&n<3;i++){
                int tile=Hands[p][i];
                if(p==0?(mask&(1<<i))==0:tile>=27||tile/9!=s)continue;
                slots[3*p+n]=i;tiles[3*p+n]=tile;n++;
            }
            if(n!=3)return false;
        }
        for(int p=0;p<4;p++){
            int dest=(p+ExchangeDirection)%4;
            for(int i=0;i<3;i++)Hands[dest][slots[3*dest+i]]=tiles[3*p+i];
            SortHand(dest,Hands[dest].Count);
        }
        NeedsExchange=false;NeedsSuit=true;Message="定缺";return true;
    }
#endif
    public bool ChooseSuit(int suit) {
        if(!CanChooseSuit || suit<0||suit>2)return false;
#if TABLE_SOLO
        if(ManualOpening){
            for(int p=1;p<Seats;p++)Missing[p]=LeastSuit(p,0);
            NeedsSuit=false;
        }
#endif
        Missing[0]=suit;
        Message="缺"+"万筒条"[suit]+" · 摸牌";return true;
    }
    public bool Move(int from,int to){
        if(Phase==EndPhase||Won[0]||from<0||to<0||from>=Hands[0].Count||to>=Hands[0].Count)return false;
#if TABLE_SOLO
        redHands[0]=InsertBit(RemoveBit(redHands[0],from),to,HandRed(0,from));
#endif
        var h=Hands[0];int a=h[from];h.RemoveAt(from);h.Insert(to,a);
        if(Turn==0&&DrawnIndex>=0){
            if(DrawnIndex==from)DrawnIndex=to;
            else if(from<DrawnIndex&&to>=DrawnIndex)DrawnIndex--;
            else if(from>DrawnIndex&&to<=DrawnIndex)DrawnIndex++;
        }
        return true;
    }
    public bool Draw() {
        if(Phase!=DrawPhase||Left<=0||Won[Turn])return false;
        int p=Turn;
#if TABLE_SOLO
        if(NeedsExchange||NeedsSuit)return false;
        bool red=WallRed(Wall.Next);
#endif
        int tile=Wall.Draw();
        if(tile<0)return false;
        DrawnIndex=Hands[p].Count;
#if TABLE_SOLO
        if(red)redHands[p]|=1<<DrawnIndex;
        else redHands[p]&=~(1<<DrawnIndex);
#endif
        Drawn=tile;Left--;Hands[p].Add(Drawn);
        if(!Ready[p])temporary[p]=false;
        if(p==0)passedFan=-1;
        Phase=DiscardPhase;afterSupplement=supplement;supplement=false;
        Options=0;penaltyCache=null;
        if(Dead[p]){Message="停和 · 请出牌";return true;}
        if(Evaluate(p,-1,true,false)>0)Options|=Win;
        KanFace=-1;
        if(Left>0&& !Ready[p]) {
            if(kanCount<4)foreach(int t in Hands[p]) {
                if(t/9==Missing[p]||(Style==6&&t==33))continue;
                if(Count(p,t)==4||(groups[p].Contains(34+t)&&(Style!=2||Drawn==t))){KanFace=t;Options|=Kan;break;}
            }
        }
        if(Left>0&&Ready[p]&&kanCount<4&&Count(p,Drawn)==4&&SafeKan(p,Drawn)){
            KanFace=Drawn;Options|=Kan;
        }
        if(Left>0&&Style==1&&(Ready[p]?Drawn==30:Hands[p].Contains(30)))Options|=Kita;
#if TABLE_SOLO
        if(!Series||Scores[p]+(Style==1?35000:25000)>=1000)
#endif
        if(IsRiichi && Closed(p) && !Ready[p] && Left>=4 && HasRiichi(p))Options|=Riichi;
        Message=p==0 ? ((Options&Win)!=0?"可以自摸":Ready[0]?"立直 · 摸切":"请出牌") : Wind(p)+"摸牌";
        return true;
    }
    int Count(int p,int t){
        int n=0;foreach(int k in Hands[p])if(k==t)n++;return n;
    }
    bool Closed(int p){
        foreach(int g in groups[p])if(g<102)return false;
        return true;
    }
    long WaitMask(int p){
        long mask=0;
        for(int t=0;t<34;t++)
            if(Copies[t]>0&&Evaluate(p,t,false,true)>0)mask|=1L<<t;
        return mask;
    }
    bool SafeKan(int p,int face){
        if(face!=Drawn||Count(p,face)!=4)return false;
        var h=Hands[p];
        int[] backup=h.ToArray();
        h.RemoveAt(DrawnIndex);long before=WaitMask(p);
        h.Remove(face);h.Remove(face);h.Remove(face);
        groups[p].Add(face+102);
        for(int i=0;i<4;i++)Melds[p].Add(face);
        long after=WaitMask(p);
        groups[p].RemoveAt(groups[p].Count-1);Melds[p].RemoveRange(Melds[p].Count-4,4);
        h.Clear();h.AddRange(backup);
        return before!=0&&before==after;
    }
    bool HasMissing(int p){
        if(Missing[p]<0)return false;
        foreach(int t in Hands[p])if(t/9==Missing[p])return true;
        return false;
    }
    public bool CanDiscard(int index){
        if(Phase!=DiscardPhase || index<0 || index>=Hands[Turn].Count)return false;
        if(Ready[Turn])return index==DrawnIndex;
        int t=Hands[Turn][index];
        if(t==forbidden||t==opposite)return false;
        if(Declaring)return riichiFaces[t];
        return t/9==Missing[Turn]||!HasMissing(Turn);
    }
    public bool Discard(int index){
        if(!CanDiscard(index))return false;
#if TABLE_SOLO
        LastDiscardIndex=index;
        MarkRiver(Turn,HandRed(Turn,index),index==DrawnIndex);
#endif
        int p=Turn;var h=Hands[p];
        Last=h[index];From=p;Drawn=DrawnIndex=KanFace=ChiStart=forbidden=opposite=-1;
#if TABLE_SOLO
        RemoveHeld(p,index);
        if(p!=0&&OnReactions==null)SortHand(p,h.Count);
#else
        h.RemoveAt(index);if(p!=0&&OnReactions==null)h.Sort();
#endif
        RevealPending();
        Rivers[p].Add(Last);thrown[p,Last]=true;
        oneShot[p]=false;
        if(Declaring) {
#if TABLE_SOLO
            RiichiDiscard[p]=Rivers[p].Count-1;
#endif
            Ready[p]=true;Declaring=false;oneShot[p]=true;
            doubleRiichi[p]=!called&&Rivers[p].Count==1;
            Scores[p]-=1000;Pot+=1000;
        }
        Message=Wind(p)+(oneShot[p]?"立直 ":"打 ")+Face(Last);
        Options=0;afterSupplement=false;penaltyCache=null;
        Reactions();
        return true;
    }
    int Next(int p){
        do{p=(p+1)%Seats;}while(Won[p]);return p;
    }
    bool CanRon(int p){
        if(Dead[p]||(Style==6&&!robbing)||temporary[p])return false;
        if(Evaluate(p,Last,false,false)<=0){
            if(IsRiichi && Evaluate(p,Last,false,true)>0)temporary[p]=true;
            return false;
        }
        if(Style==2&&p==0&&highFan<=passedFan)return false;
        if(IsRiichi){
            for(int t=0;t<34;t++)if(thrown[p,t]&&Evaluate(p,t,false,true)>0)return false;
        }
        return true;
    }
    void Reactions(){
        if(OnReactions!=null&&OnReactions())return;
        nextBot=-1;nextAction=claims=0;
        int human=0;
        for(int k=1;k<Seats;k++) {
            int p=(From+k)%Seats;
            if(Won[p]||!CanRon(p))continue;
            claims|=1<<p;
            if(!IsRiichi&&Style!=2)break;
        }
        if((claims&1)!=0)human=Win;
        if((claims&~1)!=0){
            if(human==0){ResolveWins();return;}
        }else if(Left>0&&!robbing) {
            for(int k=1;k<Seats;k++){
                int p=(From+k)%Seats;
                if(Won[p]||Dead[p]||Ready[p]||Missing[p]==Last/9||(Style==6&&Last==33))continue;
                int c=Count(p,Last);
                int opts=(c>=2&&(!IsRiichi||c!=Hands[p].Count)?Pon:0)|(c>=3&&kanCount<4?Kan:0);
                if(k==1&&Style!=1&&Style!=2&&Style!=6&&Last<27&&(IsRiichi||(RuleOptions&128)!=0)) {
                    int start=FindChi(p);
                    if(start>=0){opts|=Chi;if(p==0)ChiStart=start;}
                }
                if(p==0)human|=opts;
                else if(opts!=0&&(nextAction==0||nextAction==Chi)) {
                    int action=BotCall(p,opts);
                    if(action>0) { nextBot=p;nextAction=action; }
                }
            }
            // A pung/kong beats a chow, irrespective of seat order.
            if(nextAction==Pon||nextAction==Kan) human&=~Chi;
        }
        if(human!=0) {
            Turn=0;Phase=ResponsePhase;Options=human|Pass;
            Message=Wind(From)+(robbing?"加杠 ":"打 ")+Face(Last);
            return;
        }
        ResolveBot();
    }
    void ResolveWins(){
        // Keep the first seat after the discard as the primary winner for
        // reveal and riichi deposits. All accepted winners share the discard.
        int primary=-1,f=0,u=0;
        multi=true;
        for(int k=1;k<Seats;k++){
            int p=(From+k)%Seats;
            if((claims&(1<<p))==0)continue;
            FinishWin(p,false);
            if(primary<0){primary=p;f=Fan;u=Fu;}
        }
        multi=robbing=false;claims=0;
        Winner=primary;Fan=f;Fu=u;
        if(Style==2&&active>1)Advance(From);
        else {Message=Result;Phase=EndPhase;}
    }
    void ResolveBot(){
        claims&=~1;
        if(claims!=0)ResolveWins();
        else if(robbing){
            robbing=false;
            int p=From,g=groups[p].IndexOf(Last+34);
            Rivers[p].RemoveAt(Rivers[p].Count-1);
            groups[p][g]=Last+68;
            int at=0;
            for(int i=0;i<g;i++)at+=groups[p][i]>=68?4:3;
#if TABLE_SOLO
            Expose(p,at+3,Last,LastRed);groupKind[p,g]=5;
#else
            Melds[p].Insert(at,Last);
#endif
            AddKan(p,1,-1);Message=Wind(p)+"加杠 "+Face(Last);
            NeedSupplement(p);
        }
        else if(nextBot<0)Advance(From);
        else Take(nextBot,nextAction,FindChi(nextBot));
    }
    void Advance(int p){
        kongOwner=-1;
        Options=0;Declaring=false;Drawn=DrawnIndex=-1;
        if(Left==0||active<=1){
            Phase=EndPhase;
            if(Winner<0)Result="流局";
            if(Left==0&&active>1)SettleDraw();
            Message=Result;
            return;
        }
        Turn=Next(p);Phase=DrawPhase;
        if(Turn==0)Message="请摸牌";
    }
    void Transfer(int from,int to,int amount){
        Scores[from]-=amount;Scores[to]+=amount;
    }
    // Concealed kan reveals immediately. Added/open kan reveals after the
    // discard, or immediately before a consecutive kan.
    void RevealPending(){
        if(IsRiichi&&(RuleOptions&32)!=0&&kanCount>0&&Indicators[kanCount]<0){
            Indicators[kanCount]=wall[Wall.IndicatorAddress(kanCount)];
#if TABLE_SOLO
            if(WallRed(Wall.IndicatorAddress(kanCount)))RedIndicators|=1<<kanCount;
#endif
        }
    }
    void AddKan(int p,int price,int source){
        kanCount++;
        if(price==2&&source<0)RevealPending();
        if(Style!=2)return;
        Array.Clear(pendingKong,0,4);
        kongOwner=p;
        for(int i=0;i<Seats;i++)if(p!=i&&!Won[i]){
            int amount=source==i?2:price;
            Transfer(i,p,amount);
            kongLedger[p,i]+=amount;pendingKong[i]=amount;
        }
    }
    void SettleDraw(){
        if(IsRiichi){
            int n=0;var waiting=new bool[4];
            for(int p=0;p<Seats;p++)if(Waiting(p)){waiting[p]=true;n++;}
            int exchange=(Seats-1)*1000;
            if(n>0&&n<Seats){
                for(int p=0;p<Seats;p++)Scores[p]+=waiting[p]?exchange/n:-exchange/(Seats-n);
                Breakdown=n+" 家听牌 · 未听罚符 "+exchange;
            }else Breakdown=n>0?"全员听牌":"全员未听";
            // A standalone hand has no following hand to inherit a deposit.
#if TABLE_SOLO
            DealerTenpai=waiting[Dealer];
            if(Series)return;
#endif
            if(Pot>0)for(int p=0;p<Seats;p++)if(Ready[p]){Scores[p]+=1000;Pot-=1000;}
        }
        if(Style!=2)return;
        var value=new int[4];
        int refunded=0,charged=0;
        for(int p=0;p<Seats;p++)if(!Won[p]&&!Dead[p]){
            for(int t=0;t<34;t++)if(Copies[t]>0&&Evaluate(p,t,false,false)>0)
                value[p]=Math.Max(value[p],1<<Math.Min(highFan,5));
        }
        for(int p=0;p<Seats;p++)if(!Won[p]&&value[p]==0){
            for(int i=0;i<Seats;i++) {
                int refund=kongLedger[p,i];refunded+=refund;
                Transfer(p,i,refund);
                if(value[i]>0){Transfer(p,i,value[i]);charged+=value[i];}
            }
        }
        if(charged+refunded>0)Breakdown+=(Breakdown.Length>0?"  ":"")+"查叫 "+charged+" · 退税 "+refunded;
    }
    int FindChi(int p){
        if(Last>=27)return -1;
        for(int t=Math.Max(Last-2,Last/9*9);t<=Last&&t%9<=6;t++)
            if(CanChiAt(p,t))return t;
        return -1;
    }
#if TABLE_SOLO
    public int GroupCount(int seat){return groups[seat].Count;}
    public int GroupCode(int seat,int index){return groups[seat][index];}
    readonly int[] visibleTiles=new int[34];
    bool previewing;
    int previewDiscard;
    // Private, hypothetical next wait. Output is indexed by face, 0 if not a
    // wait; low 3 bits = unseen count, then 8 wait, 16 furiten, 32 no yaku,
    // 64 under MCR minimum, 128 tsumo only. Never inspect the live wall,
    // concealed opponents' hands or hidden ura when computing these flags.
    public int WaitPreview(int discardIndex,int[] output){
        if(output==null||output.Length<34)return 0;
        Array.Clear(output,0,34);
        if(Turn!=0||Won[0]||Dead[0]||NeedsSuit||NeedsExchange||discardIndex< -1)return 0;
        var h=Hands[0];
        if(discardIndex<0?Phase!=DrawPhase:!CanDiscard(discardIndex))return 0;
        if(h.Count+groups[0].Count*3-(discardIndex>=0?1:0)!=Size)return 0;
        Array.Clear(visibleTiles,0,34);
        foreach(int t in h)visibleTiles[t]++;
        for(int s=0;s<Seats;s++){
            foreach(int t in Rivers[s])visibleTiles[t]++;
            foreach(int t in Melds[s])visibleTiles[t]++;
            visibleTiles[30]+=Norths[s];
        }
        foreach(int t in Indicators)if(t>=0)visibleTiles[t]++;
        int originalDrawn=Drawn,originalIndex=DrawnIndex;
        bool supplementWin=afterSupplement;
        previewDiscard=discardIndex>=0?h[discardIndex]:-1;
        if(discardIndex>=0)h.RemoveAt(discardIndex);
        previewing=true;afterSupplement=false;
        bool furiten=temporary[0];
        int count=0;
        try{
            for(int t=0;t<34;t++){
                if(Copies[t]==0||Evaluate(0,t,false,true)==0)continue;
                int flags=8;
                if(IsRiichi&&(thrown[0,t]||previewDiscard==t))furiten=true;
                if(Style==6)flags|=128;
                else if((IsRiichi||Style==3)&&!Declaring&&Evaluate(0,t,false,false)==0){
                    flags|=IsRiichi?32:64;
                    // Self-draw can supply the missing yaku or fan.
                    Drawn=t;DrawnIndex=h.Count;h.Add(t);
                    if(Evaluate(0,-1,true,false)>0)flags|=128;
                    h.RemoveAt(DrawnIndex);
                }
                output[t]=flags|Math.Max(0,Copies[t]-visibleTiles[t]);
                count++;
            }
            // Discarding any waiting face blocks ron on the entire shape,
            // even if another player has already called that discard.
            if(IsRiichi&&furiten)for(int t=0;t<34;t++)if(output[t]!=0)
                output[t]|=(output[t]&32)==0?16|128:16;
        }finally{
            if(discardIndex>=0)h.Insert(discardIndex,previewDiscard);
            Drawn=originalDrawn;DrawnIndex=originalIndex;
            previewing=false;afterSupplement=supplementWin;
        }
        return count;
    }
    public bool ClaimSelected(int action,int face,int mask){
        if(Turn!=0||mask<=0||mask>>Hands[0].Count!=0||(Options&action)==0)return false;
        if(action!=Chi&&action!=Pon&&action!=Kan)return false;
        bool response=Phase==ResponsePhase;
        if(!response&&(action!=Kan||Phase!=DiscardPhase))return false;
        int need=action!=Kan?2:response?3:groups[0].Contains(face+34)?1:4;
        if(BitsSet(mask)!=need)return false;
        int seen=0;
        for(int i=0;i<Hands[0].Count;i++)if((mask&(1<<i))!=0){
            int t=Hands[0][i];
            if(action==Chi){
                if(t==Last||t<face||t>face+2||(seen&(1<<(t-face)))!=0)return false;
                seen|=1<<(t-face);
            }else if(t!=(response?Last:face))return false;
        }
        selectedMask=mask;
        bool ok=Claim(action,face);
        selectedMask=0;return ok;
    }
#endif
    internal bool CanChiAt(int p,int start) {
        if(start<0||start>Last||start+2<Last||start/9!=Last/9||start%9>6||Last>=27)return false;
        for(int a=start;a<=start+2;a++)if(a!=Last&&!Hands[p].Contains(a))return false;
        if(IsRiichi){
            int edge=OtherEnd(start);
            if(Hands[p].Count==2+Count(p,Last)+Count(p,edge))return false;
        }
        return true;
    }
    int OtherEnd(int start){
        if(start==Last&&start%9<6)return start+3;
        if(start+2==Last&&start%9>0)return start-1;
        return -1;
    }
    public bool Claim(int action){return Claim(action,action==Chi?ChiStart:KanFace);}
    public bool Claim(int action,int face){
        if((Options&action)==0 || (action&(action-1))!=0)return false;
        if(Phase==ResponsePhase){
            if(action==Win){ResolveWins();return true;}
            if(action==Chi&&!CanChiAt(0,face))return false;
            if((Options&Win)!=0 && IsRiichi)temporary[0]=true;
            if((Options&Win)!=0 && Style==2){
                Evaluate(0,Last,false,false);passedFan=highFan;
            }
            if(action==Pass){
                Options=0;ResolveBot();return true;
            }
            Take(0,action,face);return true;
        }
        if(Phase!=DiscardPhase)return false;
        int p=Turn;
        if(action==Riichi){
            Declaring=!Declaring;
            Message=Declaring?"打出听牌张":"请出牌";return true;
        }
        if(action==Win){FinishWin(p,true);return true;}
        if(action==Kita){
            RevealPending();
#if TABLE_SOLO
            RemoveHeld(p,Ready[p]?DrawnIndex:Hands[p].IndexOf(30));
#else
            Hands[p].Remove(30);
#endif
            Norths[p]++;Message=Wind(p)+"拔北";
        }
        else if(action==Kan){
            if(face<0||face>33||face/9==Missing[p]||(Style==6&&face==33))return false;
            if(Ready[p]&&face!=KanFace)return false;
            int g=groups[p].IndexOf(face+34);
            if(g>=0&&Hands[p].Contains(face)&&(Style!=2||face==Drawn)){
                RevealPending();
                // Stage the added tile publicly. Keep the original pung until
                // all robbing claims are resolved, then promote it atomically.
                Last=face;From=p;
#if TABLE_SOLO
                MarkRiver(p,TakeFace(p,face));
#else
                Hands[p].Remove(face);
#endif
                Rivers[p].Add(face);
                Options=0;penaltyCache=null;Declaring=afterSupplement=false;
                robbing=true;Drawn=DrawnIndex=KanFace=-1;
                Array.Clear(oneShot,0,4);Reactions();return true;
            }
            else if(Count(p,face)==4) {
                RevealPending();
#if TABLE_SOLO
                groupKind[p,groups[p].Count]=4;
#endif
                groups[p].Add(face+102);
#if TABLE_SOLO
                bool red=false;
                for(int i=0;i<4;i++)if(TakeFace(p,face))red=true;
                // Keep the red copy visible between the two covered ends.
                for(int i=0;i<4;i++)Expose(p,Melds[p].Count,face,red&&i==1);
#else
                for(int i=0;i<4;i++){Hands[p].Remove(face);Melds[p].Add(face);}
#endif
            }else return false;
            AddKan(p,2,-1);Message=Wind(p)+"杠 "+Face(face);
        }else return false;
        NeedSupplement(p);
        return true;
    }
    void NeedSupplement(int p){
        called=true;
        Wall.Supplement();
        Array.Clear(oneShot,0,4);
        Turn=p;Phase=DrawPhase;Options=0;Declaring=false;supplement=true;
        Drawn=DrawnIndex=KanFace=-1;
        if(p==0)Message+=" · 补牌";
    }
    void Take(int p,int action,int start){
        called=true;kongOwner=-1;
        if(IsRiichi&&action!=Kan){
            forbidden=Last;
            if(action==Chi)opposite=OtherEnd(start);
        }
        Array.Clear(oneShot,0,4);
        Rivers[From].RemoveAt(Rivers[From].Count-1);
#if TABLE_SOLO
        int g=groups[p].Count;
        groupKind[p,g]=action==Chi?1:action==Pon?2:3;
        sourceSeat[p,g]=From;calledIndex[p,g]=action==Chi?Last-start:0;
#endif
        groups[p].Add(action==Chi?start:(action==Kan?68:34)+Last);
        int len=action==Kan?4:3;
        bool fromRiver=false;
        for(int k=0;k<len;k++) {
            int t=action==Chi?start+k:Last;
#if TABLE_SOLO
            bool take=!fromRiver&&t==Last;
            if(take)fromRiver=true;
            Expose(p,Melds[p].Count,t,take?LastRed:TakeFace(p,t));
#else
            if(!fromRiver&&t==Last)fromRiver=true;
            else Hands[p].Remove(t);
            Melds[p].Add(t);
#endif
        }
        Message=Wind(p)+(action==Kan?"杠 ":action==Pon?"碰 ":"吃 ")+Face(Last);
        Turn=p;Options=0;Phase=DiscardPhase;Drawn=DrawnIndex=-1;penaltyCache=null;
        if(action==Kan){AddKan(p,1,From);NeedSupplement(p);}
        else if(p==0)Message+=" · 请出牌";
    }

    // False declarations must be confirmed by the caller. Claim(Win) is safe:
    // it never penalizes an invalid bit, a stale input or a click out of turn.
    string penaltyCache;
    int penaltyEach;
    bool Waiting(int p) {
        for(int t=0;t<34;t++)if(Copies[t]>0&&Evaluate(p,t,false,true)>0)return true;
        return false;
    }
    bool IsNearWin() {
        if(Phase==ResponsePhase)return Waiting(0);
        var h=Hands[0];
        int pos=DrawnIndex;
        if(pos<0)return false;
        int tile=h[pos];h.RemoveAt(pos);
        bool ok=Waiting(0);h.Insert(pos,tile);
        return ok;
    }
    public string PenaltyText {
        get {
            if(Turn!=0||Dead[0]||(Phase!=ResponsePhase&&Phase!=DiscardPhase)||(Options&Win)!=0)return "";
            if(penaltyCache!=null)return penaltyCache;
            bool near=IsNearWin();
            penaltyEach=IsRiichi?4000:Style==3?(near?10:20):Style==2?(near?2:4):4;
            string reason=IsRiichi||near?"错和":"诈和";
            if(IsRiichi&&Phase==ResponsePhase&&Evaluate(0,Last,false,false)>0)reason="振听";
            if(IsRiichi&&Phase==ResponsePhase&&Evaluate(0,Last,false,true)>0&&Evaluate(0,Last,false,false)==0)reason="无役";
            penaltyCache=reason+" -"+(penaltyEach*(Seats-1))+(Style==2||Style==3?" · 停和":" · 本局结束");
            return penaltyCache;
        }
    }
    public bool Declare(){
        if(Turn!=0||Dead[0]||(Phase!=ResponsePhase&&Phase!=DiscardPhase))return false;
        if((Options&Win)!=0)return Claim(Win);
        string note=PenaltyText;
        if(note.Length==0)return false;
        for(int p=1;p<Seats;p++){
            Scores[p]+=penaltyEach;Scores[0]-=penaltyEach;
        }
        Dead[0]=true;
        Declaring=false;Options=0;
        if(Style==2||Style==3){
            if(Phase==ResponsePhase)ResolveBot();
        }else{
            // Return the riichi bets when the hand is void.
            if(IsRiichi)for(int i=0;i<Seats;i++)if(Ready[i]){Scores[i]+=1000;Pot-=1000;}
            Phase=EndPhase;Result=note;
        }
        if(Phase!=EndPhase||Result==note)Message=note;
        Breakdown=note+" · 各付 "+penaltyEach;
        return true;
    }
    // The evaluator works on scratch counts and restores every branch. Wild tiles
    // are consumed at the missing position, including the low end of a run.
    readonly int[] hand=new int[34], total=new int[34], shape=new int[5];
    readonly int[] runs=new int[27], trips=new int[34];
    int evalSeat,winning,highFan,highFu,highValue;
    string highNote,detail,highFuNote;
    int Add(string label,int n){
        if(n>0)detail+=(detail.Length==0?"":" · ")+label+" "+n;
        return n;
    }
    bool self,shapeOnly;
    static bool Outer(int t){return t>=27||t%9==0||t%9==8;}
    bool HasRiichi(int p){
        var h=Hands[p];
        Array.Clear(riichiFaces,0,34);
        bool ok=false;
        long checkedFaces=0;
        for(int i=0;i<h.Count;i++){
            int t=h[i];long bit=1L<<t;
            if((checkedFaces&bit)!=0)continue;
            checkedFaces|=bit;
            h.RemoveAt(i);
            for(int a=0;a<34;a++)if(Copies[a]>0&&Evaluate(p,a,false,true)>0){
                riichiFaces[t]=ok=true;break;
            }
            h.Insert(i,t);
        }
        return ok;
    }
    // A knitted straight assigns 147 / 258 / 369 to three different suits.
    // With no calls, check the distinct-tile greater/lesser honors structures
    // too. All count mutations are restored before ordinary decomposition.
    static readonly int[] knit={0,1,2, 0,2,1, 1,0,2, 1,2,0, 2,0,1, 2,1,0};
    void Knitted(int open){
        for(int perm=0;perm<18;perm+=3){
            int singles=0,honors=0;
            for(int i=0;i<9;i++)if(hand[9*knit[perm+i%3]+i]>0)singles++;
            for(int t=27;t<34;t++)if(hand[t]>0)honors++;
            bool distinct=open==0&&singles+honors==14;
            if(!distinct&&singles!=9)continue;
            detail="";int fan=0;
            if(distinct){
                fan+=honors==7?Add("七星不靠",24):Add("全不靠",12);
                if(singles==9)fan+=Add("组合龙",12);
            }else{
                for(int i=0;i<9;i++)hand[9*knit[perm+i%3]+i]--;
                int g=-1,pair=-1;
                for(int t=0;t<34;t++)if(hand[t]>=2){
                    hand[t]-=2;
                    if(open==1){pair=t;g=groups[evalSeat][0];}
                    else {
                        int a=0;while(a<34&&hand[a]==0)a++;
                        if(a<34&&hand[a]==3){pair=t;g=a+34;}
                        if(a<27&&a%9<7&&hand[a+1]>0&&hand[a+2]>0){pair=t;g=a;}
                    }
                    hand[t]+=2;
                    if(pair>=0)break;
                }
                for(int i=0;i<9;i++)hand[9*knit[perm+i%3]+i]++;
                if(pair<0)continue;
                fan+=Add("组合龙",12);
                if(g<34&&pair<27)fan+=Add("平和",2);
                if(g>=34) {
                    int t=g%34;
                    if(t>=31)fan+=Add("箭刻",2);
                    if(t==27)fan+=Add("圈风刻",2);
                    if(t==27+evalSeat)fan+=Add("门风刻",2);
                    if(g>=68)fan+=g>=102?Add("暗杠",2):Add("明杠",1);
                }
                if(!self&&Closed(evalSeat))fan+=Add("门前清",2);
            }
            if(self&&Closed(evalSeat))fan+=Add("不求人",4);
            else if(self&&Left>0&&!afterSupplement)fan+=Add("自摸",1);
            if(robbing)fan+=Add("抢杠和",8);
            else if(self&&afterSupplement)fan+=Add("杠上开花",8);
            else if(Left==0)fan+=Add(self?"妙手回春":"海底捞月",8);
            if(fan+1>highValue){highFan=fan;highValue=fan+1;highNote=detail;}
        }
    }
    int Evaluate(int p,int extra,bool drawn,bool only) {
        if(HasMissing(p)|| (extra>=0&&extra/9==Missing[p]))return 0;
        if(Hands[p].Count+groups[p].Count*3+(extra>=0?1:0)!=Size+1)return 0;
        evalSeat=p;winning=drawn?Drawn:extra;self=drawn;shapeOnly=only;
        highFan=highFu=highValue=0;highNote=highFuNote="";
        Array.Clear(hand,0,34);
        foreach(int t in Hands[p])hand[t]++;
        if(extra>=0)hand[extra]++;
        Array.Copy(hand,total,34);
        foreach(int t in Melds[p])total[t]++;
        if(extra>=0&&total[extra]>Copies[extra])return 0;
        int wild=0;
        if(Style==6){wild=hand[33];hand[33]=0;}
        int open=groups[p].Count;
        if(Style==3&&!only){
#if TABLE_SOLO
            lastCopy=previewing?VisibleWinningCopies(false)+(previewDiscard==winning?1:0)==3:VisibleWinningCopies(extra>=0)==3;
#else
            lastCopy=VisibleWinningCopies(extra>=0)==3;
#endif
            uniqueWait=false;
            if(winning>=0){
                // A wait bonus is legal only if no alternative face completes
                // the hand. Test the shape, not whether it would reach 8 fan.
                int savedWin=winning;
                int index=drawn?DrawnIndex:-1;
                if(index>=0)Hands[p].RemoveAt(index);
                uniqueWait=true;
                for(int t=0;t<34;t++)if(t!=savedWin&&Copies[t]>0&&Evaluate(p,t,false,true)>0){
                    uniqueWait=false;break;
                }
                if(index>=0)Hands[p].Insert(index,savedWin);
                evalSeat=p;winning=savedWin;self=drawn;shapeOnly=false;
                highFan=highFu=highValue=0;highNote="";
                Array.Clear(hand,0,34);
                foreach(int t in Hands[p])hand[t]++;
                if(extra>=0)hand[extra]++;
                Array.Copy(hand,total,34);
                foreach(int t in Melds[p])total[t]++;
            }
        }
        if(Style==3&&open<=1)Knitted(open);
        if(open==0 && Size==13){
            int pairs=0,ends=0;
            for(int t=0;t<34;t++) {
                if(hand[t]>=2)pairs+=(hand[t]==4&&!IsRiichi?2:1);
                if(hand[t]>0&&Outer(t))ends++;
            }
            if(ends==13&&pairs==1&&Style!=2&&Style!=6) {
                highFan=Style==3?88:Style==5?10:13;
                highNote=IsRiichi?"国士无双":"十三幺";
                if(IsRiichi)highFuNote="役满不计符";
                highFu=0;highValue=IsRiichi?8000:highFan;
                return highValue;
            }
            if(pairs+wild>=7){
                if(only)return 1;
                Score(-1,true);
            }
        }
        if(wild==0){
            // At most one suit/honor can supply the eyes. Reject impossible splits
            // early when enumerating every wait for a riichi declaration.
            int eligible=-1;
            for(int i=0;i<34;){
                int first=i,n=0;
                int last=first<27?i+9:i+1;
                while(i<last)n+=hand[i++];
                if(n%3==1)return highValue;
                if(n%3==2){if(eligible>=0)return highValue;eligible=first;}
            }
            if(eligible<0)return highValue;
            for(int i=0;i<open;i++)shape[i]=groups[p][i];
            int stop=eligible<27?eligible+9:eligible+1;
            for(int i=eligible;i<stop;i++)if(hand[i]>=2){
                hand[i]-=2;
                Groups(open,0,i,0);
                hand[i]+=2;
                if(only&&highValue>0)break;
            }
        } else {
            for(int i=0;i<open;i++)shape[i]=groups[p][i];
            for(int i=0;i<34;i++){
                int used=Math.Min(2,hand[i]);
                if(used+wild<2 || (used==0&&i!=33))continue;
                hand[i]-=used;
                Groups(open,wild+used-2,i,0);
                hand[i]+=used;
                if(highValue>0)break;
            }
        }
        return highValue;
    }
    void Groups(int depth,int wild,int pair,int t){
        if(depth==Size/3){
            if(shapeOnly)highValue=1;
            else Score(pair,false);
            return;
        }
        while(t<34&&hand[t]==0)t++;
        if(t>=34){
            if(wild>=3){
                shape[depth]=34+33;
                Groups(depth+1,wild-3,pair,t);
            }
            return;
        }
        if(hand[t]+wild>=3) {
            int n=Math.Min(3,hand[t]);
            shape[depth]=34+t;
            hand[t]-=n;Groups(depth+1,wild+n-3,pair,t);hand[t]+=n;
            if((shapeOnly||Style==6)&&highValue>0)return;
        }
        if(t>=27)return;
        int begin=wild>0?Math.Max(t-2,t/9*9):t;
        for(int a=begin;a<=t&&a%9<=6;a++) {
            int x=hand[a]>0?1:0,y=hand[a+1]>0?1:0,z=hand[a+2]>0?1:0;
            int w=wild+x+y+z-3;
            if(w<0)continue;
            hand[a]-=x;hand[a+1]-=y;hand[a+2]-=z;
            shape[depth]=a;Groups(depth+1,w,pair,t);
            hand[a]+=x;hand[a+1]+=y;hand[a+2]+=z;
            if((shapeOnly||Style==6)&&highValue>0)return;
        }
    }
    int Dora(int tile){
        if(tile>=31)return tile==33?31:tile+1;
        if(tile>=27)return tile==30?27:tile+1;
        if(Style==1 && tile==0 && Copies[1]==0)return 8;
        return tile%9==8?tile-8:tile+1;
    }
    int CountDora(int p,bool under) {
        int n=0;
        for(int i=0;i<=kanCount;i++){
            if(Indicators[i]<0)continue;
            int d=Dora(under?wall[Wall.IndicatorAddress(i)+1]:Indicators[i]);
            n+=total[d]+(d==30?Norths[p]:0);
        }
        return n;
    }
    bool lastCopy,uniqueWait;
    int VisibleWinningCopies(bool fromRiver){
        int shown=0;
        for(int s=0;s<Seats;s++){
            foreach(int t in Rivers[s])if(t==winning)shown++;
            foreach(int t in Melds[s])if(t==winning)shown++;
        }
        return shown-(fromRiver?1:0);
    }
    // Material patterns shared by ordinary and seven-pair MCR hands.
    int McrTiles(bool seven,bool allSet,bool seq,bool flush,bool edge,bool honors,int suits){
        int lo=10,hi=0,fan=0;
        bool allEven=allSet,mirror=true,hasWind=false,hasDragon=false;
        for(int t=0;t<34;t++)if(total[t]>0) {
            int rank=t%9+1;
            if(t>=27){
                if(t<31)hasWind=true;else hasDragon=true;
                allEven=false;
                if(t!=31)mirror=false;
            } else {
                lo=Math.Min(lo,rank);hi=Math.Max(hi,rank);
                if(rank%2==1)allEven=false;
                if(t<9||(t<18?(rank==6||rank==7):(rank!=2&&rank!=4&&rank!=5&&rank!=6&&rank!=8&&rank!=9)))mirror=false;
            }
        }
        if(hasWind&&hasDragon&&suits==7)fan+=Add("五门齐",6);
        if(mirror)fan+=Add("推不倒",8);
        if(suits!=7&&!flush&&!mirror)fan+=Add("缺一门",1);
        if(allEven)fan+=Add("全双刻",24);
        if(hi<=3&&!honors)fan+=Add("全小",24);
        else if(lo>=7&&!honors)fan+=Add("全大",24);
        else if(lo>=4&&hi<=6&&!honors)fan+=Add("全中",24);
        else if(hi<=4&&!honors)fan+=Add("小于五",12);
        else if(lo>=6&&!honors)fan+=Add("大于五",12);
        else if(!edge&&!allEven)fan+=Add("断幺",2);
        else if(!honors&&!flush&&edge&&!seq)fan+=Add("无字",1);
        if(!seven&&allSet&&!allEven&&!OnlyOutside())fan+=Add("碰碰和",6);
        if(!robbing&&lastCopy)fan+=Add("和绝张",4);
        return fan;
    }
    bool OnlyOutside(){
        for(int i=0;i<27;i++)if(total[i]>0&&!Outer(i))return false;
        return true;
    }
    static int BaseValue(int han,int fu){
        if(han>=13)return 8000;
        if(han>=11)return 6000;
        if(han>=8)return 4000;
        if(han>=6)return 3000;
        if(han>=5)return 2000;
        return Math.Min(2000,fu<<(han+2));
    }
    void Score(int pair,bool seven){
        int p=evalSeat;
        detail="";
        if(Style==6){
            highFan=(total[33]==0?2:1)*(seven?2:1);highValue=highFan;
            highNote=(seven?"七对 ×2":robbing?"抢杠":"自摸")+(total[33]==0?" · 无红中 ×2":" · 红中 "+total[33]);
            return;
        }
        bool closed=Closed(p),honors=false,edge=false,onlyEdge=true,green=true;
        int suits=0,roots=0;
        for(int t=0;t<34;t++)if(total[t]>0) {
            if(t<27)suits|=1<<(t/9);
            else honors=true;
            if(Outer(t))edge=true;
            else onlyEdge=false;
            if(t!=19&&t!=20&&t!=21&&t!=23&&t!=25&&t!=32)green=false;
            if(total[t]==4)roots++;
        }
        bool flush=suits==1||suits==2||suits==4;
        bool gates=closed&&flush&&!honors&&groups[p].Count==0;
        if(gates){
            int first=suits==1?0:suits==2?9:18;
            for(int r=0;r<9;r++)if(total[first+r]<(r==0||r==8?3:1))gates=false;
        }
        Array.Clear(runs,0,27);Array.Clear(trips,0,34);
        int fan=0,fu=20,dragons=0,winds=0,hidden=0,kongs=0,sets=0,doubles=0,dragSeat=0;
#if TABLE_SOLO
        int roundWind=27+Round,seatWind=27+SeatWind(p);
#else
        int roundWind=27,seatWind=27+p;
#endif
        bool openWait=false,usesRun=false,gapWait=false,outside=!seven&&Outer(pair);
        string fuNote=IsRiichi?"底符 20":"";
        int open=groups[p].Count;
        if(!seven){
            for(int i=open;i<Size/3;i++) {
                int s=shape[i];if(s>=34 || winning<s || winning>s+2)continue;
                usesRun=true;
                if(winning==s+1)gapWait=true;
                if((s==winning&&s%9!=6)||(s+2==winning&&s%9!=0))openWait=true;
            }
            for(int i=0;i<Size/3;i++){
                int g=shape[i],t=g%34;
                if(g<34){
                    if(++runs[t]%2==0)doubles++;
                    if(t%9!=0&&t%9!=6)outside=false;
                }else{
                    trips[t]++;sets++;
                    if(!Outer(t))outside=false;
                    if(t>=31){dragons++;dragSeat++;}
                    if(t>=27&&t<31)winds++;
                    if(t==roundWind)dragSeat++;
                    if(t==seatWind)dragSeat++;
                    bool concealed=g>=102||(i>=open&&(self||t!=winning||usesRun||pair==winning));
                    if(concealed)hidden++;
                    if(g>=68)kongs++;
                    int setFu=(Outer(t)?4:2)*(concealed?2:1)*(g>=68?4:1);
                    fu+=setFu;
                    if(IsRiichi)fuNote+=" · "+Face(t)+(concealed?"暗":"明")+(g>=68?"杠 ":"刻 ")+setFu;
                }
            }
        }
        bool straight=false,sameRun=false,sameTrip=false;
        for(int s=0;s<27;s+=9)if(runs[s]*runs[s+3]*runs[s+6]>0)straight=true;
        for(int r=0;r<9;r++){
            if(runs[r]*runs[r+9]*runs[r+18]>0)sameRun=true;
            if(trips[r]*trips[r+9]*trips[r+18]>0)sameTrip=true;
        }
        bool smallDragons=dragons==2&&pair>=31;
        bool smallWinds=winds==3&&pair>=27&&pair<31;
        bool allSet=sets==Size/3,seq=!seven&&sets==0;
        if(IsRiichi){
            int bonus=(pair==roundWind?2:0)+(pair==seatWind?2:0)+(pair>=31?2:0);
            bool pinfu=seq&&closed&&openWait&&bonus==0;
            if(seven){fu=25;fuNote="七对子 25";}
            else {
                fu+=bonus;
                if(bonus>0)fuNote+=" · "+(bonus==4?"连风":pair>=31?"三元":pair==seatWind?"自风":"场风")+"雀头 "+bonus;
                if(!openWait&&(pair==winning||usesRun)){
                    fu+=2;
                    fuNote+=" · "+(pair==winning?"单骑":gapWait?"嵌张":"边张")+" 2";
                }
                if(!self&&closed){fu+=10;fuNote+=" · 门清荣和 10";}
                if(self&&!pinfu){fu+=2;fuNote+=" · 自摸 2";}
                if(self&&pinfu)fuNote="平和自摸 20";
                if(fu==20&&!pinfu){fu=30;fuNote+=" · 副露荣和补足 10";}
                int rounded=((fu+9)/10)*10;
                if(fu!=rounded)fuNote+=" · "+fu+" 进位至 "+rounded;
                fu=rounded;
            }
            if(gates||dragons==3||winds==4||smallWinds||hidden==4||kongs==4||
               suits==0||green||(onlyEdge&&!honors)) {
                fan=13;fu=0;fuNote="役满不计符";
                detail=gates?"九莲宝灯":dragons==3?"大三元":winds==4?"大四喜":smallWinds?"小四喜":hidden==4?"四暗刻":
                       kongs==4?"四杠子":suits==0?"字一色":green?"绿一色":"清老头";
            }else {
                if(Ready[p])fan+=Add(doubleRiichi[p]?"两立直":"立直",doubleRiichi[p]?2:1)+Add("一发",oneShot[p]&&(RuleOptions&256)==0?1:0);
                if(self&&closed)fan+=Add("门清自摸",1);
                if(robbing)fan+=Add("抢杠",1);
                if(self&&afterSupplement)fan+=Add("岭上开花",1);
                else if(Left==0)fan+=Add(self?"海底摸月":"河底捞鱼",1);
                if(seven)fan+=Add("七对子",2);
                if(pinfu)fan+=Add("平和",1);
                if(!edge&&(closed||(RuleOptions&8)!=0))fan+=Add("断幺九",1);
                if(dragSeat>0){
                    if(trips[roundWind]>0)fan+=Add("场风",1);
                    if(trips[seatWind]>0)fan+=Add("自风",1);
                    for(int i=31;i<=33;i++)if(trips[i]>0)fan+=Add("役牌"+Face(i),1);
                }
                if(flush)fan+=Add(honors?"混一色":"清一色",(honors?2:5)+(closed?1:0));
                if(onlyEdge)fan+=Add("混老头",2);
                else if(outside)fan+=Add(honors?"混全带幺九":"纯全带幺九",(honors?1:2)+(closed?1:0));
                if(allSet)fan+=Add("对对和",2);
                if(hidden>=3)fan+=Add("三暗刻",2);
                if(kongs==3)fan+=Add("三杠子",2);
                if(smallDragons)fan+=Add("小三元",2);
                if(straight)fan+=Add("一气通贯",closed?2:1);
                if(sameRun)fan+=Add("三色同顺",closed?2:1);
                if(sameTrip)fan+=Add("三色同刻",2);
                if(closed&&doubles>0)fan+=Add(doubles==1?"一杯口":"二杯口",doubles==1?1:3);
                if(fan==0)return; // Dora and extracted north never substitute for yaku.
#if TABLE_SOLO
                if(!previewing){
#endif
                fan+=Add("宝牌",CountDora(p,false))+Add("拔北",Norths[p]);
#if TABLE_SOLO
                fan+=Add("赤宝牌",BitsSet(redHands[p])+BitsSet(redMelds[p])+(!self&&winning==Last&&LastRed?1:0));
#endif
                if(Ready[p]&&(RuleOptions&16)!=0)fan+=Add("里宝牌",CountDora(p,true));
#if TABLE_SOLO
                }
#endif
            }
        }else if(Style==2){
            bool jiang=allSet;
            for(int t=0;t<34;t++)if(total[t]>0&&(t>=27||t%3!=1))jiang=false;
            if(seven)fan+=Add("七对",2);
            else if(jiang)fan+=Add("将对",3);
            else if(outside)fan+=Add("幺九牌",2);
            else if(allSet)fan+=Add("大对子",1);
            if(flush)fan+=Add("清一色",2);
            fan+=Add("根",roots);
            if(afterSupplement&&self)fan+=Add("杠上花",1);
            if(robbing)fan+=Add("抢杠",1);
            if(pair>=0&&open==4)fan+=Add("金钩钓",1);
            if(fan>5)detail+=" · 五番封顶";
        }else if(Style==3) {
            // Casual MCR subset. Minimum and the 8+fan settlement are enforced.
            bool terminalChows=pair>=0&&pair<27&&pair%9==4&&
                runs[0]+runs[9]+runs[18]==2&&runs[6]+runs[15]+runs[24]==2;
            int suitBase=pair/9*9;
            bool pairSuitOutside=terminalChows&&runs[suitBase]==0&&runs[suitBase+6]==0;
            bool mixedTerm=pairSuitOutside&&runs[(suitBase+9)%27]==1&&runs[(suitBase+18)%27]==1&&
                runs[(suitBase+9)%27+6]==1&&runs[(suitBase+18)%27+6]==1;
            if(gates||winds==4||dragons==3||green||kongs==4)
                fan=Add(gates?"九莲宝灯":winds==4?"大四喜":dragons==3?"大三元":green?"绿一色":"四杠",88);
            else if(terminalChows&&flush)fan=Add("一色双龙会",64);
            else if(smallWinds||smallDragons||suits==0||(!honors&&onlyEdge)||hidden==4)
                fan=Add(smallWinds?"小四喜":smallDragons?"小三元":suits==0?"字一色":hidden==4?"四暗刻":"清幺九",64);
            else if(seven){
                int consecutive=0;
                for(int t=0;t<27;t++){
                    if(t%9==0||total[t]!=2)consecutive=0;
                    if(total[t]==2&&++consecutive==7)break;
                }
                if(consecutive==7)fan+=Add("连七对",88);
                else {
                    fan+=Add("七对",24);
                    if(flush)fan+=Add(honors?"混一色":"清一色",honors?6:24);
                    fan+=McrTiles(true,false,false,flush,edge,honors,suits);
                    if(onlyEdge)fan+=Add("混幺九",32);
                    fan+=Add("四归一",roots*2);
                }
                if(self&&Left>0&&!afterSupplement)fan+=Add("自摸",1);
            }else {
                bool flowerDraw=self&&(afterSupplement||Left==0);
                if(closed)fan+=Add(self?"不求人":"门前清",self?4:2);
                else if(self&&!flowerDraw)fan+=Add("自摸",1);
                if(flush)fan+=Add(honors?"混一色":"清一色",honors?6:24);
                if(onlyEdge)fan+=Add("混幺九",32);
                else if(outside)fan+=Add("全带幺",4);
                bool fives=pair<27&&pair%9==4;
                int dark=0;
                for(int g=0;g<4;g++){
                    int t=shape[g]%34;
                    if(shape[g]>=102)dark++;
                    if(t>=27||(shape[g]>=34?t%9!=4:t%9<2||t%9>4))fives=false;
                }
                fan+=McrTiles(false,allSet,seq,flush,edge||fives,honors||fives,suits);
                if(fives)fan+=Add("全带五",16);
                if(mixedTerm)fan+=Add("三色双龙会",16);
                if(seq&&pair<27&&!mixedTerm)fan+=Add("平和",2);
                if(!self&&open==4&&dark==0)fan+=Add("全求人",6);
                else if(uniqueWait&&!openWait){
                    if(pair==winning)fan+=Add("单钓将",1);
                    else if(usesRun){
                        bool closedGap=winning<27&&winning%9>0&&runs[winning-1]>0;
                        fan+=Add(closedGap?"坎张":"边张",1);
                    }
                }
                if(hidden==3)fan+=Add("三暗刻",16);else if(hidden==2&&dark!=2)fan+=Add("双暗刻",2);
                if(winds==3)fan+=Add("三风刻",12);
                if(dragons==2)fan+=Add("双箭刻",6);else fan+=Add("箭刻",dragons*2);
                if(trips[seatWind]>0)fan+=Add("门风刻",2);
                if(trips[roundWind]>0)fan+=Add("圈风刻",2);
                if(!onlyEdge) {
                    int edgePungs=0;
                    for(int t=0;t<31;t++)if(trips[t]>0&&t!=seatWind&&t!=roundWind&&Outer(t))edgePungs++;
                    if(winds==3)edgePungs-=winds-trips[roundWind]-(seatWind==roundWind?0:trips[seatWind]);
                    if(edgePungs>0)fan+=Add("幺九刻",edgePungs);
                }
                if(sameRun)fan+=Add("三色三同顺",8);
                if(sameTrip)fan+=Add("三同刻",16);
                if(straight)fan+=Add("清龙",16);
                if(kongs==3)fan+=Add("三杠",32);
                else if(kongs>0) {
                    if(kongs==2)fan+=Add(dark==2?"双暗杠":dark==1?"明暗杠":"双明杠",dark==2?8:dark==1?6:4);
                    else fan+=Add(dark==1?"暗杠":"明杠",dark==1?2:1);
                }
                int twins=0,shift=0,partials=0,steppedPung=0;
                for(int s=0;s<27;s++) {
                    int a=s%9,b=(s+9)%27,c=(s+18)%27;
                    if(trips[s]>0&&a<=6){
                        if(trips[s+1]*trips[s+2]>0){
                            steppedPung=Math.Max(steppedPung,a<=5&&trips[s+3]>0?48:24);
                        }else if(trips[b+1]*trips[c+2]>0||trips[c+1]*trips[b+2]>0)steppedPung=Math.Max(steppedPung,8);
                    }
                    if(runs[s]==4)twins=48;
                    else if(runs[s]==3)twins=Math.Max(twins,24);
                    if(runs[s]==0)continue;
                    if(a<=4&&((runs[b+1]>0&&runs[c+2]>0)||(runs[c+1]>0&&runs[b+2]>0)))shift=Math.Max(shift,6);
                    if(a==0&&((runs[b+3]>0&&runs[c+6]>0)||(runs[c+3]>0&&runs[b+6]>0)))shift=Math.Max(shift,8);
                    if(a<=4&&runs[s+1]*runs[s+2]>0)shift=Math.Max(shift,a<=3&&runs[s+3]>0?32:16);
                    if(a<=2&&runs[s+2]*runs[s+4]>0)shift=Math.Max(shift,a==0&&runs[s+6]>0?32:16);
                    if(a<=3&&runs[s+3]>0)partials++;
                }
                if(twins<48)fan+=Add("四归一",(roots-kongs)*2);
                if(twins>0)fan+=Add(twins==48?"一色四同顺":"一色三同顺",twins);
                else fan+=Add("一般高",doubles);
                if(shift>0)fan+=Add(shift==32?"一色四步高":shift==16?"一色三步高":shift==8?"花龙":"三色三步高",shift);
                if(steppedPung>0)fan+=Add(steppedPung==48?"一色四节高":steppedPung==24?"一色三节高":"三色三节高",steppedPung);
                if(!straight&&partials>0&&shift<32)fan+=Add("连六",partials);
                if(!straight&&!mixedTerm&&shift<32)for(int s=0;s<27;s+=9)if(runs[s]*runs[s+6]>0)fan+=Add("老少副",1);
                if(!sameRun&&!mixedTerm)for(int a=0;a<=6;a++)if((runs[a]>0?1:0)+(runs[a+9]>0?1:0)+(runs[a+18]>0?1:0)>1)fan+=Add("喜相逢",1);
                if(!sameTrip)for(int a=0;a<=8;a++)if(trips[a]+trips[a+9]+trips[a+18]>1)fan+=Add("双同刻",2);
            }
            if(robbing)fan+=Add("抢杠和",8);
            else if(self&&afterSupplement)fan+=Add("杠上开花",8);
            else if(Left==0)fan+=Add(self?"妙手回春":"海底捞月",8);
            if(fan==0)fan=Add("无番和",8);
            if(fan<8)return;
        }else if(Style==4) {
            if(closed&&self)fan+=Add("门清一摸三",3);
            else if(closed||self)fan+=Add(closed?"门清":"自摸",1);
            if(flush)fan+=Add(honors?"混一色":"清一色",honors?4:8);
            if(allSet)fan+=Add("碰碰胡",4);
            if(suits==0)fan+=Add("字一色",8);
            if(dragons==3)fan+=Add("大三元",8);else if(smallDragons)fan+=Add("小三元",4);
            else fan+=Add("三元刻",dragons);
            if(winds==4)fan+=Add("大四喜",16);else if(smallWinds)fan+=Add("小四喜",8);
            else fan+=Add("风刻",dragSeat-dragons);
            if(hidden>=3)fan+=Add(hidden==5?"五暗刻":hidden==4?"四暗刻":"三暗刻",hidden==5?8:hidden==4?5:2);
            if(self&&(afterSupplement||Left==0))fan+=Add(afterSupplement?"杠上开花":"海底捞月",1);
            if(robbing)fan+=Add("抢杠",1);
        }else {
            if(seven)fan+=Add("七对",4);
            if(seq)fan+=Add("平胡",1);
            if(allSet)fan+=Add("对对胡",3);
            if(flush)fan+=Add(honors?"混一色":"清一色",honors?3:7);
            fan+=Add("番子",dragSeat)+Add("自摸",self?1:0)+Add("门清",closed?1:0);
            if(robbing)fan+=Add("抢杠",1);
            if(smallDragons)fan+=Add("小三元",3);
            if(winds==4||dragons==3||suits==0){
                detail=winds==4?"大四喜":dragons==3?"大三元":"字一色";fan=10;
            }
            if(fan>10)detail+=" · 十番封顶";
            fan=Math.Min(fan,10);
        }
        int value=IsRiichi?BaseValue(fan,fu):fan+1;
        if(value>highValue||(value==highValue&&fan>highFan)){
            highFan=fan;highFu=IsRiichi?fu:0;highValue=value;highNote=detail;
            highFuNote=fuNote;
        }
    }

    void FinishWin(int p,bool drawn){
        int value=Evaluate(p,drawn?-1:Last,drawn,false);
        int before=Scores[p];
        Fan=highFan;Fu=highFu;Winner=p;
        int forwarded=0;
        if(Style==2&&!drawn&&kongOwner==From){
            for(int i=0;i<Seats;i++){
                forwarded+=pendingKong[i];kongLedger[From,i]-=pendingKong[i];
            }
            Transfer(From,p,forwarded);kongOwner=-1;
        }
        for(int other=0;other<Seats;other++){
            if(p==other||Won[other])continue;
            int points=0;
            if(Style==3)points=8+((drawn||other==From)?Fan:0);
            else if(drawn||other==From) {
                if(IsRiichi){
#if TABLE_SOLO
                    int scale=drawn?(p==Dealer||other==Dealer?2:1):(p==Dealer?6:4);
                    points=(value*scale+99)/100*100+Honba*(drawn?100:300);
#else
                    int scale=drawn?(p==0||other==0?2:1):(p==0?6:4);
                    points=(value*scale+99)/100*100;
#endif
                }else if(Style==2)points=1<<Math.Min(Fan,5);
                else if(Style==4)points=1+Fan+(p==0||other==0?1:0);
                else if(Style==5)points=1<<Fan;
                else points=2*Fan;
            }
            Scores[p]+=points;Scores[other]-=points;
        }
        Scores[p]+=Pot;Pot=0;
        Options=0;Declaring=false;Won[p]=true;active--;
        string unit=IsRiichi?"翻":Style==4?"台":"番";
        string pointsText=Style==6?"":Fan+unit;
        string summary=Wind(p)+(drawn?"自摸 ":"荣和 ")+pointsText+" +"+(Scores[p]-before);
        string score=Style==6?"每家 "+(2*Fan):pointsText+(Fu>0?" "+Fu+"符":"");
        WinFan[p]=Fan;WinFu[p]=Fu;
        WinDetails[p]=highNote.Length>0?highNote:Style==5?"鸡胡":Style==4?"底胡":"平胡";
        FuDetails[p]=IsRiichi?highFuNote:"";
        string line=WinDetails[p]+" · "+score;
        if(forwarded>0)line+=" · 呼叫转移 "+forwarded;
        WinTile[p]=drawn?Drawn:Last;SelfDraw[p]=drawn;WinNotes[p]=line;
#if TABLE_SOLO
        redWins[p]=drawn?HandRed(p,DrawnIndex):LastRed;
        if(IsRiichi&&Ready[p]&&(RuleOptions&16)!=0){
            for(int i=0;i<Indicators.Length;i++)if(Indicators[i]>=0){
                int address=Wall.IndicatorAddress(i)+1;
                UraIndicators[i]=wall[address];
                if(WallRed(address))RedUra|=1<<i;
            }
        }
#endif
        Breakdown=Breakdown.Length>0?Breakdown+"  "+Wind(p)+" "+line:line;
        Result=Result.Length>0?Result+"  "+summary:summary;
        Message=summary;
        if(multi)return;
        if(Style==2&&active>1)Advance(drawn?p:From);
        else {Message=Result;Phase=EndPhase;}
    }

#if TABLE_SOLO
    public bool HardBots;

    // Each set bit is one attainable (completed groups, incomplete groups)
    // decomposition. Nine slots per completed group fit even a 17-tile hand.
    // Keep decompositions with a reserved pair separate from those without.
    struct BotShape {
        public ulong free,eyes;
        public void Include(BotShape part,int shift){
            free|=part.free<<shift;eyes|=part.eyes<<shift;
        }
        public BotShape Join(BotShape right){
            BotShape result=new BotShape();
            int offset=0;
            while((right.free|right.eyes)!=0){
                if((right.free&1)!=0)result.Include(this,offset);
                if((right.eyes&1)!=0)result.eyes|=free<<offset;
                offset++;right.free>>=1;right.eyes>>=1;
            }
            return result;
        }
        public int Distance(int needed){
            int best=2*needed;
            for(int m=0;m<=needed;m++){
                int left=needed-m;
                for(int pairs=0;pairs<=1;pairs++){
                    int bits=(int)(((pairs==0?free:eyes)>>(9*m))&511);
                    if(bits==0)continue;
                    int t=left;
                    while(t>0&&(bits>>t)==0)t--;
                    best=Math.Min(best,2*left-t-pairs);
                }
            }
            return best;
        }
    }
    // Base-5 ranks reuse suit decompositions across every candidate and draw.
    // The cache only stores shapes, never players, tiles in the wall or scores.
    readonly Dictionary<int,BotShape> botShapes=new Dictionary<int,BotShape>(512);
    readonly int[] botHand=new int[34],botSeen=new int[34],botSuit=new int[4],botDistance=new int[34];
    static readonly int[] botPlace={1,5,25,125,625,3125,15625,78125,390625};
    BotShape SuitShape(int code,bool runs){
        if(code==0)return new BotShape{free=1};
        while(code%5==0)code/=5;
        int key=runs?code:-code;
        BotShape result;
        if(botShapes.TryGetValue(key,out result))return result;
        result=SuitShape(code-1,runs); // isolate the first tile
        if(code%5>=2){
            BotShape pair=SuitShape(code-2,runs);
            result.eyes|=pair.free;
            result.Include(pair,1);
            if(code%5>=3)result.Include(SuitShape(code-3,runs),9);
        }
        if(runs){
            bool next=code/5%5!=0,gap=code/25%5!=0;
            if(next)result.Include(SuitShape(code-6,true),1);
            if(gap)result.Include(SuitShape(code-26,true),1);
            if(next&&gap)result.Include(SuitShape(code-31,true),9);
        }
        botShapes[key]=result;
        return result;
    }
    void BotTile(int tile,int delta){
        botHand[tile]+=delta;
        if(Style!=6||tile!=33)botSuit[tile/9]+=delta*botPlace[tile%9];
    }
    void BotView(int p){
        if(botShapes.Count>4096)botShapes.Clear();
        Array.Clear(botHand,0,34);Array.Clear(botSuit,0,4);Array.Clear(botSeen,0,34);
        foreach(int t in Hands[p])BotTile(t,1);
        for(int i=0;i<Seats;i++){
            foreach(int t in Rivers[i])botSeen[t]++;
            foreach(int t in Melds[i])botSeen[t]++;
            botSeen[30]+=Norths[i];
        }
        foreach(int t in Indicators)if(t>=0)botSeen[t]++;
    }
    int BotShanten(int open){
        BotShape shape=SuitShape(botSuit[0],true);
        for(int i=1;i<4;i++)if(botSuit[i]!=0)shape=shape.Join(SuitShape(botSuit[i],i<3));
        int distance=shape.Distance(Size/3-open);
        int wild=Style==6?botHand[33]:0;
        if(open==0&&Size==13){
            int pairs=0,distinct=0,ends=0,duplicate=0;
            for(int i=0;i<34;i++){
                int count=botHand[i];
                if(count==0||(i==33&&Style==6))continue;
                distinct++;pairs+=IsRiichi?Math.Min(1,count/2):count/2;
                if(Outer(i)){ends++;if(count>=2)duplicate=1;}
            }
            distance=Math.Min(distance,6-pairs+(IsRiichi?Math.Max(0,7-distinct):0));
            if(Style!=2&&Style!=6)distance=Math.Min(distance,13-ends-duplicate);
        }
        return Math.Max(-1,distance-wild);
    }
    int BotRisk(int p,int tile){
        int risk=0;
        for(int q=0;q<Seats;q++){
            if(q==p||Won[q]||Dead[q])continue;
            if(IsRiichi&&Ready[q]){
                if(thrown[q,tile]||Rivers[q].Contains(tile))continue;
                int danger=tile>=27?Math.Max(1,7-2*botSeen[tile]):Outer(tile)?6:10;
                if(tile<27&&((tile%9<3&&thrown[q,tile+3])||(tile%9>5&&thrown[q,tile-3])))danger-=3;
                risk+=danger;
            }else if(Style!=6&&Melds[q].Count>=9&&botSeen[tile]==0)risk+=2;
        }
        return risk;
    }
    int HardDiscard(){
        int p=Turn,open=groups[p].Count;
        var h=Hands[p];
        BotView(p);
        int closest=99,best=-1,bestScore=int.MinValue;
        for(int t=0;t<34;t++)botDistance[t]=-1;
        for(int i=0;i<h.Count;i++){
            int t=h[i];
            if(botDistance[t]>=0||!CanDiscard(i))continue;
            BotTile(t,-1);
            botDistance[t]=Math.Max(0,BotShanten(open));
            closest=Math.Min(closest,botDistance[t]);
            BotTile(t,1);
        }
        for(int i=0;i<h.Count;i++){
            int t=h[i],distance=botDistance[t];
            if(distance<0)continue;
            botDistance[t]=-1; // equal faces are one decision
            int live=0;
            if(distance==closest){
                BotTile(t,-1);
                for(int candidate=0;candidate<34;candidate++){
                    int unseen=Copies[candidate]-botHand[candidate]-botSeen[candidate];
                    if(unseen<=0||candidate==t||candidate/9==Missing[p])continue;
                    BotTile(candidate,1);
                    if(BotShanten(open)<distance)live+=unseen;
                    BotTile(candidate,-1);
                }
                BotTile(t,1);
            }
            // Prioritize progress and live outs. Far from tenpai under a
            // riichi threat, sacrificing a step for a safe discard is viable.
            int score=live*8-distance*1100-BotRisk(p,t)*(closest>=2?200:closest==1?40:6);
            if(Style==6&&t==33)score-=600;
            if(IsRiichi)foreach(int ind in Indicators)if(ind>=0&&Dora(ind)==t)score-=20;
            if(!Outer(t))score-=Math.Min(t%9,8-t%9);
            if(score>bestScore){bestScore=score;best=i;}
        }
        return best;
    }
    bool HardCall(int p,int action,bool valuable){
        BotView(p);
        int open=groups[p].Count,before=BotShanten(open),after=99;
        int start=action==Chi?FindChi(p):-1;
        if(action==Chi){
            if(start<0)return false;
            for(int t=start;t<=start+2;t++)if(t!=Last)BotTile(t,-1);
        }else BotTile(Last,action==Kan?-3:-2);
        if(action==Kan)after=BotShanten(open+1);
        else for(int t=0;t<34;t++){
            if(botHand[t]==0||(IsRiichi&&(t==Last||(action==Chi&&t==OtherEnd(start)))))continue;
            if(HasMissing(p)&&t/9!=Missing[p])continue;
            BotTile(t,-1);after=Math.Min(after,BotShanten(open+1));BotTile(t,1);
        }
        return after<before||(after==before&&(valuable||action==Kan));
    }
#endif
    int BotCall(int p,int options){
#if TABLE_SOLO
        if(HardBots){
            bool value=Last>=31||Last==27+Round||Last==27+SeatWind(p);
            if((options&Kan)!=0&&(!IsRiichi||!Closed(p)||value)&&HardCall(p,Kan,value))return Kan;
            bool canOpen=(!IsRiichi&&Style!=3)||!Closed(p);
            if((options&Pon)!=0&&(value||canOpen)&&HardCall(p,Pon,value))return Pon;
            if((options&Chi)!=0&&canOpen&&HardCall(p,Chi,false))return Chi;
            return 0;
        }
#endif
        if((options&Kan)!=0)return Kan;
#if TABLE_SOLO
        bool useful=Last>=31||Last==27+Round||Last==27+SeatWind(p);
#else
        bool useful=Last>=31||Last==27||Last==27+p;
#endif
        if((options&Pon)!=0){
            if(useful||!IsRiichi&&Style!=3||!Closed(p))return Pon;
        }
        if((options&Chi)!=0 && (!IsRiichi&&Style!=3||!Closed(p)))return Chi;
        return 0;
    }
    public int Suggest(){
        if(Phase!=DiscardPhase)return -1;
        var h=Hands[Turn];int best=-1,lowest=int.MaxValue;
        if(Ready[Turn])return DrawnIndex;
#if TABLE_SOLO
        if(HardBots&&Turn!=0)return PreferDrawn(HardDiscard());
#endif
        // Preserve complete blocks, pairs and two-sided shapes. Draw/response
        // decisions never inspect another player’s concealed tiles or the wall.
        int[] c=new int[34],seen=new int[34];
        foreach(int t in h)c[t]++;
        for(int i=0;i<Seats;i++){
            foreach(int t in Rivers[i])seen[t]++;
            foreach(int t in Melds[i])seen[t]++;
        }
        for(int i=0;i<h.Count;i++)if(CanDiscard(i)){
            int a=h[i];
            int v=c[a]>=3?42:c[a]==2?15:0;
            if(Style==6&&a==33)v+=100;
            if(a>=27){
                if(a>=31||a==27||a==27+Turn)v+=3;
                if(seen[a]+c[a]>=Copies[a]&&c[a]<3)v-=12;
            } else {
                int r=a%9;
                v+=Math.Min(r,8-r);
                if(r>0&&c[a-1]>0)v+=8;
                if(r<8&&c[a+1]>0)v+=8;
                if(r>1&&c[a-2]>0)v+=4;
                if(r<7&&c[a+2]>0)v+=4;
                for(int t=Math.Max(a-r,a-2);t<=a&&t%9<=6;t++)
                    if(c[t]*c[t+1]*c[t+2]>0){v+=19;break;}
            }
            if(c[a]==4)v-=26;
            if(IsRiichi&&a==Dora(Indicator))v+=5;
            if(v<lowest){lowest=v;best=i;}
        }
#if TABLE_SOLO
        if(Turn!=0)return PreferDrawn(best);
#endif
        return best;
    }
#if TABLE_SOLO
    int PreferDrawn(int index){
        if(index<0)return index;
        var h=Hands[Turn];
        if(DrawnIndex>=0&&h[index]==Drawn&&CanDiscard(DrawnIndex)&&!HandRed(Turn,DrawnIndex))return DrawnIndex;
        if(HandRed(Turn,index))for(int i=0;i<h.Count;i++)
            if(h[i]==h[index]&&!HandRed(Turn,i)&&CanDiscard(i))return i;
        return index;
    }
#endif
    public bool StepBot(){
        if(Turn==0 || Phase==EndPhase || Phase==ResponsePhase)return false;
        if(Phase==DrawPhase)return Draw();
        if((Options&Win)!=0)return Claim(Win);
        if((Options&Kita)!=0)return Claim(Kita);
        if((Options&Kan)!=0)return Claim(Kan);
        if((Options&Riichi)!=0&&!Declaring)Claim(Riichi);
        return Discard(Suggest());
    }
}
#endif

