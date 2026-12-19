#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using System.Collections.Generic;

// A staged call reserves indices, never tiles. The rules stay in the original
// response/discard phase until the last required piece is on the table.
public sealed class SoloMeld {
    SalonRules game;
    SalonWall wall;
    int[] hand,groups;
    int phase,options,left,from,last,drawn,riverCount,choice,redHand;
    readonly List<int> choices=new List<int>(5);
    readonly int[] faces=new int[4],indices=new int[4];
    const int Empty=-1,River=-2;

    public bool Pending {get{return game!=null;}}
    public int Operation {get;private set;}
    public int Source {get;private set;}
    public int RiverSlot {get;private set;}
    public int AddedGroup {get;private set;}
    public int Count {get;private set;}
    public bool CanCycle {get{return Pending&&choices.Count>1;}}
    public int ChoiceIndex {get{return choice;}}
    public int ChoiceCount {get{return choices.Count;}}
    public int ChoiceFace(int i){return i>=0&&i<choices.Count?choices[i]:-1;}
    public SoloMeld(){Cancel();}

    public int Face(int slot){return slot>=0&&slot<Count?faces[slot]:-1;}
    public bool Red(int slot){
        return Pending&&Placed(slot)&&(slot==RiverSlot?game.LastRed:game.HandRed(0,indices[slot]));
    }
    public bool Covered(int slot){
        return Source<0&&Count==4&&(slot==0||slot==3);
    }
    public bool Placed(int slot){return slot>=0&&slot<Count&&indices[slot]!=Empty;}
    public bool Used(int handIndex){
        if(handIndex<0)return false;
        for(int i=0;i<Count;i++)if(indices[i]==handIndex)return true;
        return false;
    }
    public bool RiverReady {get{
        if(RiverSlot<0||Placed(RiverSlot))return false;
        for(int i=0;i<Count;i++)if(i!=RiverSlot&&!Placed(i))return false;
        return true;
    }}
    public bool Ready {get{
        if(!Pending)return false;
        for(int i=0;i<Count;i++)if(!Placed(i))return false;
        return true;
    }}
    public void Cancel(){
        game=null;wall=null;hand=groups=null;
        Source=RiverSlot=AddedGroup=-1;
        Count=Operation=choice=riverCount=0;
        choices.Clear();
    }
    int Copies(int face){
        int n=0;
        foreach(int t in hand)if(t==face)n++;
        return n;
    }
    int Pung(int face){
        for(int i=0;i<groups.Length;i++)if(groups[i]==face+34)return i;
        return -1;
    }
    bool SelfKan(int face){
        if(face<0||face>=34||face/9==game.Missing[0]||game.Style==6&&face==33)return false;
        if(game.Ready[0]&&face!=game.KanFace)return false;
        return Pung(face)>=0 ? Copies(face)==1&&(game.Style!=2||face==drawn) : Copies(face)==4;
    }
    public bool Begin(SalonRules g,int op){
        if(Pending||g==null||g.Wall==null||g.Turn!=0||g.Won[0]||g.Dead[0]||g.Left<=0)return false;
        if((op!=SalonRules.Chi&&op!=SalonRules.Pon&&op!=SalonRules.Kan)||(g.Options&op)==0)return false;
        bool response=g.Phase==SalonRules.ResponsePhase;
        if(response){
            if(g.From<=0||g.From>=g.Seats||g.Last<0||g.Last>33||g.Ready[0])return false;
            var river=g.Rivers[g.From];
            if(river.Count==0||river[river.Count-1]!=g.Last)return false;
            if(op==SalonRules.Chi&&(g.From!=g.Seats-1||g.Style==1||g.Style==2||g.Style==6))return false;
            riverCount=river.Count;
        }else if(g.Phase!=SalonRules.DiscardPhase||op!=SalonRules.Kan)return false;

        game=g;wall=g.Wall;phase=g.Phase;options=g.Options;left=g.Left;
        from=g.From;last=g.Last;drawn=g.Drawn;
        hand=g.Hands[0].ToArray();
        redHand=0;
        for(int i=0;i<hand.Length;i++)if(g.HandRed(0,i))redHand|=1<<i;
        groups=new int[g.GroupCount(0)];
        for(int i=0;i<groups.Length;i++)groups[i]=g.GroupCode(0,i);
        Operation=op;
        if(response){
            Source=from;
            if(op==SalonRules.Chi){
                for(int n=last-2;n<=last;n++)if(g.CanChiAt(0,n))choices.Add(n);
            }else if(Copies(last)>=(op==SalonRules.Kan?3:2))choices.Add(last);
        }else{
            if(SelfKan(g.KanFace))choices.Add(g.KanFace);
            foreach(int t in hand)if(!choices.Contains(t)&&SelfKan(t))choices.Add(t);
        }
        if(choices.Count==0){Cancel();return false;}
        Layout();return true;
    }
    void Layout(){
        int face=choices[choice];
        AddedGroup=Source<0?Pung(face):-1;
        Count=AddedGroup>=0?1:Operation==SalonRules.Kan?4:3;
        // Display order is left-to-right. In three-player riichi West is
        // directly upstream of East, so its tile also goes on the left.
        RiverSlot=Source<0?-1:Source==game.Seats-1?0:Source==1?Count-1:1;
        for(int i=0;i<Count;i++){
            indices[i]=Empty;
            if(Operation!=SalonRules.Chi)faces[i]=face;
            else if(i==RiverSlot)faces[i]=last;
            else{
                if(face==last)face++;
                faces[i]=face++;
            }
        }
    }
    public void NextChoice(){
        if(!CanCycle)return;
        choice=(choice+1)%choices.Count;
        Layout();
    }
    public int SlotFor(int handIndex,int reserved=-1){
        if(!Pending||handIndex<0||handIndex>=hand.Length||Used(handIndex))return -1;
        for(int i=0;i<Count;i++)
            if(i!=reserved&&i!=RiverSlot&&!Placed(i)&&faces[i]==hand[handIndex])return i;
        return -1;
    }
    public bool PlaceHand(int handIndex,int slot=-1){
        if(slot<0)slot=SlotFor(handIndex);
        if(slot<0||slot>=Count||slot==RiverSlot||Placed(slot)||SlotFor(handIndex)<0||
            faces[slot]!=hand[handIndex]||!Unchanged())return false;
        indices[slot]=handIndex;return true;
    }
    public bool PlaceRiver(){
        if(!RiverReady||!Unchanged())return false;
        indices[RiverSlot]=River;return true;
    }
    bool Unchanged(){
        if(!Pending||game.Wall!=wall||game.Turn!=0||game.Phase!=phase||game.Options!=options||
           game.Left!=left||game.From!=from||game.Last!=last||game.Drawn!=drawn||
           game.Won[0]||game.Dead[0]||game.GroupCount(0)!=groups.Length)return false;
        var current=game.Hands[0];
        if(current.Count!=hand.Length)return false;
        for(int i=0;i<hand.Length;i++)if(hand[i]!=current[i]||game.HandRed(0,i)!=((redHand&(1<<i))!=0))return false;
        for(int i=0;i<groups.Length;i++)if(groups[i]!=game.GroupCode(0,i))return false;
        if(Source<0)return SelfKan(choices[choice]);
        var river=game.Rivers[Source];
        return !game.Ready[0]&&river.Count==riverCount&&river[riverCount-1]==last;
    }
    public bool Commit(){
        if(!Ready)return false;
        int mask=0;
        for(int i=0;i<Count;i++)if(indices[i]>=0)mask|=1<<indices[i];
        if(!Unchanged()||!game.ClaimSelected(Operation,choices[choice],mask)){Cancel();return false;}
        Cancel();return true;
    }
}
#endif
