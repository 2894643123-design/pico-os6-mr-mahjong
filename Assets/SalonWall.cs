#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using System;

// A physical address is assigned at the break and never moves. The draw head
// and the replacement tail advance independently. Remote clients can build
// the same geometry from four dice without knowing the wall or its seed.
public sealed class SalonWall {
    public readonly int[] Dice;
    public readonly int Total, Seats, DeadSize;
    public int Head {get;private set;}
    public int Supplements {get;private set;}
    public bool Replacing {get;private set;}
    public int PacketCount {get{return 4*Seats;}}
    readonly int[] sides,columns,widths=new int[4],deck;
    readonly int singleton,firstPair,rinshan;
    readonly bool sixteen;
    int[] indicators;
    // Remote four-port tables restore only the local seat's deal. The live
    // deck remains null so this cannot be used to inspect or advance the wall.
    int[] localDeal;
    int preview=-1;

    public SalonWall(int style,int total,int[] dice){
        if(dice==null||dice.Length!=4||total<1||total>136)throw new ArgumentException("wall");
        for(int i=0;i<4;i++)if(dice[i]<1||dice[i]>6)throw new ArgumentOutOfRangeException("dice");
        Total=total;Seats=style==1?3:4;DeadSize=style<2?14:0;
        sixteen=style==4;rinshan=style==1?8:4;
        Dice=(int[])dice.Clone();
        int sum=Dice[0]+Dice[1];
        int side=(sum-1)%Seats;
        if(style==3)sum+=Dice[2]+Dice[3];
        // Count from the seated player's right. At a corner the next wall
        // clockwise belongs to the previous seat in turn order.
        int stacks=(total+1)/2;
        for(int p=0;p<Seats;p++)widths[p]=stacks/Seats+(p<stacks%Seats?1:0);
        sides=new int[stacks];columns=new int[stacks];
        int col=sum;
        for(int j=0;j<stacks;j++){
            while(col>=widths[side]){
                col-=widths[side];side=(side+Seats-1)%Seats;
            }
            sides[j]=side;columns[j]=col++;
        }
        // With custom odd packs place the single at the first dealt position
        // in riichi (keeps every dead-wall pair intact), otherwise at the tail
        // (keeps the opening four-tile packets and jump intact).
        singleton=(total&1)==0?-1:DeadSize!=0?0:total-1;
        firstPair=singleton==0?1:0;
    }
    internal SalonWall(int style,int[] shuffled,int[] dice,int[] revealed,int dealt)
        : this(style,shuffled.Length,dice){
        deck=shuffled;indicators=revealed;Head=dealt;
    }
    // A network view has no deck. Reveal only what the host explicitly sends.
    public void Restore(int head,int supplements,int[] revealed,bool replacing,int nextFace){
        if(deck!=null||head<0||supplements<0||head+supplements+DeadSize>Total)
            throw new InvalidOperationException("wall snapshot");
        Head=head;Supplements=supplements;indicators=revealed;
        Replacing=replacing;preview=nextFace;
    }
    public int Side(int idx){return sides[(idx+firstPair)/2];}
    public int Column(int idx){return columns[(idx+firstPair)/2];}
    public int Width(int side){return widths[side];}
    public bool Upper(int idx){return idx!=singleton&&((idx-firstPair)&1)==0;}

    // Reverse the stack order at the tail, preserving top-before-bottom.
    int Mate(int idx){return idx==singleton?idx:Upper(idx)?idx+1:idx-1;}
    public int Tail(int ordinal){return Mate(Total-1-ordinal);}
    public bool Visible(int idx){
        if(idx<Head||idx>=Total||Head+Supplements>=Total)return false;
        return Mate(idx)<Total-Supplements;
    }
    public bool IsDead(int idx){
        return DeadSize!=0&&idx>=Total-DeadSize-Supplements&&Visible(idx);
    }
    public bool Loose(int idx){return DeadSize!=0&&idx==Tail(0)&&Visible(idx);}
    public int IndicatorAddress(int number){return Tail(rinshan+2*number);}
    public int Face(int idx){
        if(DeadSize==0||indicators==null||!Visible(idx)||!Upper(idx))return -1;
        int number=(Total-idx-rinshan-2)/2;
        return number>=0&&number<indicators.Length&&idx==IndicatorAddress(number)?indicators[number]:-1;
    }
    public int Next {
        get {
            if(Head+Supplements+DeadSize>=Total)return -1;
            // With no dead wall the last single can be approached from either
            // side. Its partner may already have been consumed from the other.
            if(Replacing)return Math.Max(Head,Tail(Supplements));
            return Visible(Head)?Head:Head+1;
        }
    }
    public int Preview {
        get {int i=Next;return i<0?-1:deck==null?preview:deck[i];}
    }
    internal void Supplement(){Replacing=true;}
    internal int Draw(){
        if(deck==null)return -1; // Peers submit requests to the authoritative host.
        int tile=Preview;
        if(tile<0)return -1;
        if(Replacing)Supplements++;else Head++;
        Replacing=false;
        return tile;
    }
    public int Seat(int packet){return packet%Seats;}
    public int Count(int packet){
        if(sixteen||packet<3*Seats)return 4;
        return packet==3*Seats?2:1;
    }
    public int Address(int packet,int index){
        if(sixteen||packet<3*Seats)return packet*4+index;
        // East takes both upper tiles with one intervening stack. The other
        // players take the three tiles between those two in wall order.
        return 12*Seats+Seat(packet)+index*Seats;
    }
    internal void RestoreDealt(int packet,int index,int face){
        if(deck!=null||packet<0||packet>=PacketCount||index<0||index>=Count(packet)||face<0||face>33)
            throw new InvalidOperationException("deal snapshot");
        if(localDeal==null){
            localDeal=new int[Total];
            for(int i=0;i<localDeal.Length;i++)localDeal[i]=-1;
        }
        localDeal[Address(packet,index)]=face;
    }
    public int DealtFace(int packet,int index){
        if(packet<0||packet>=PacketCount||index<0||index>=Count(packet))return -1;
        int[] d=deck??localDeal;
        return d==null?-1:d[Address(packet,index)];
    }
}
#endif
