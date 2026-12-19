#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
// Same state machine runs on the world owner, the LAN host, and in headless tests.
#if TABLE_TEST
public class NightRules {
#elif TABLE_VRC
using UdonSharp;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class NightRules : UdonSharpBehaviour {
#else
public class NightRules {
#endif
    // phase: 0 lobby, 1 draft, 2 discard, 3 ron, 4 reveal, 5 fate, 6 round break, 7 match end.
    // 0 revision,1 phase,2 actor,3 round,4-5 hp,6-7 locks,8-9 rivers,10 turn count,
    // 11 first finished,12 last tile,13 damage,14 draw,15 winner,16-17 furiten,
    // 18-19 turns,20 count,21 live,22 tools,23 ack mask,24 event,25 tile tool,
    // 26-27 private glimpse,28-29 guard,30-31 bonus,32-33 skip,34-35 heal,
    // 36 fan,37 interrupted,38-39 ready,40-41 hint lo,42-43 hint hi,44 result,45 target.
    // 50-117 pool,118-143 hands,144-177 rivers,178-197 item counts,198-203 exposed.
    public int[] s = new int[204];
    private int[] wall = new int[136], fate = new int[256], counts = new int[35];
    private int[] pattern = new int[4];
    private int wallTop, seed, bestFan, bestRewards;
#if !TABLE_VRC
    // Select solo variants without changing either network protocol.
    public int Solo;
    public void BeginSolo(int variant,int entropy){
        Solo=variant;
        _Begin(entropy);
    }
    void BubbleRound(){
        for(int i=6;i<204;i++)s[i]=0;
        for(int i=50;i<178;i++)s[i]=-1;
        for(int i=198;i<204;i++)s[i]=-1;
        s[3]++;s[1]=5;s[2]=(s[3]-1)%2;s[15]=-1;s[13]=1;s[14]=1;s[26]=s[27]=s[44]=-1;
        s[20]=6;s[21]=2+Rand(3);
        for(int i=0;i<6;i++)fate[i]=i<s[21]?1:0;
        Shuffle(fate,0,6);
        for(int p=0;p<2;p++){
            Give(p,0);Give(p,1);Give(p,4);
            int omit=Rand(4);
            for(int i=0;i<4;i++)if(i!=omit)Give(p,i==0?2:i==1?3:i==2?5:9);
        }
    }
#endif
    public void _Begin(int entropy) {
        int rev=s[0]+1;
        s=new int[204]; s[0]=rev; s[4]=6;s[5]=6;
        seed=(entropy & 0x3fffffff)+1;
        _Deal();
    }
    private int Rand(int n) {
        seed=(seed*1664525+1013904223)&0x7fffffff;
        return (seed>>6)%n;
    }
    private void Shuffle(int[] deck,int from,int len) {
        for(int i=len-1;i>0;i--) {
            int j=from+Rand(i+1),x=deck[from+i];deck[from+i]=deck[j];deck[j]=x;
        }
    }
    private void _Deal() {
#if !TABLE_VRC
        if(Solo==9){BubbleRound();return;}
#endif
        for(int i=6;i<40;i++)if(i!=20&&i!=21)s[i]=0;
        s[1]=1;s[3]++;s[2]=(s[3]-1)%2;s[11]=-1;s[12]=-1;s[15]=-1;
        s[26]=-1;s[27]=-1;s[13]=1;s[44]=-1;s[46]=0;s[47]=0;
        for(int i=50;i<178;i++)s[i]=-1;
        for(int i=198;i<204;i++)s[i]=-1;
        for(int i=0;i<136;i++)wall[i]=i/4;
        Shuffle(wall,0,136);wallTop=136;
        // Six distinct pairs plus a singleton guarantee a legal starter on both sides.
        for(int p=0;p<2;p++){
            int off=50+p*34;
            int[] names=new int[34];
            int n=0;
            for(int t=0;t<34;t++){
                int left=0;
                for(int j=0;j<wallTop;j++)if(wall[j]==t)left++;
                if(left>=2)names[n++]=t;
            }
            Shuffle(names,0,n);
            for(int j=0;j<13;j++){
                int t=names[j/2];s[off+j]=t;
                for(int k=0;k<wallTop;k++)if(wall[k]==t){wall[k]=wall[--wallTop];break;}
            }
        }
        for(int p=0;p<2;p++){
            int off=50+p*34;
            for(int j=13;j<34;j++)s[off+j]=wall[--wallTop];
            int bits=0,hi=0;
            for(int i=0;i<34;i++){
                if(i<13)bits |= 1<<i;
                int k=i;
                while(k>0&&s[off+k-1]>s[off+k]){
                    int a=s[off+k];s[off+k]=s[off+k-1];s[off+k-1]=a;
                    bool l=Bit(bits,hi,k-1),r=Bit(bits,hi,k);
                    if(l!=r){
                        if(k>=30)hi^=1<<(k-30);else bits^=1<<k;
                        if(k>30)hi^=1<<(k-31);else bits^=1<<(k-1);
                    }
                    k--;
                }
            }
            s[40+p]=bits;s[42+p]=hi;
        }
        int start=s[20],live=2,blank=3;
        if(start==0&&s[3]>1){int set=Rand(4);live=set==2?3:2;blank=set==0?1:set==3?3:2;}
        if(start>0){live=Rand(2)+1;blank=3-live;}
        if(start+live+blank>fate.Length){int[] expanded=new int[fate.Length+256];for(int i=0;i<start;i++)expanded[i]=fate[i];fate=expanded;}
        for(int i=0;i<live+blank;i++)fate[start+i]=i<live?1:0;
        Shuffle(fate,start,live+blank);s[20]+=live+blank;s[21]+=live;
    }
    public bool Bit(int lo,int hi,int i){return i<30?(lo&(1<<i))!=0:(hi&(1<<(i-30)))!=0;}
    private int Selected(int p,int lo,int hi) {
        if(lo<0||lo>=1073741824||hi<0||hi>15)return -1;
        int n=0;
        for(int i=0;i<34;i++)if(Bit(lo,hi,i)){
            if(s[50+34*p+i]<0)return -1;
            n++;
        }
        return n;
    }
    // Count decompositions with a bounded, iterative search. Each triplet/sequence choice
    // starts on the lowest remaining tile; the pair is selected first.
    private int[] scratch=new int[34];
    private bool Complete(int tile,bool score,int p){
        if(tile<0||tile>34||counts[34]+(tile==34?1:0)>1)return false;
        if(counts[34]==0&&tile!=34)return FixedHand(tile,score,p);
        bool any=false;
        for(int sub=0;sub<34;sub++){
            if(counts[sub]>=4)continue;
            if(tile!=34)counts[sub]++;
            bool valid=FixedHand(tile==34?sub:tile,score,p);
            if(tile!=34)counts[sub]--;
            if(valid){any=true;if(!score)break;}
        }
        return any;
    }
    private bool FixedHand(int tile,bool score,int p){
        if(tile<0||tile>=34||counts[tile]>=4)return false;
        counts[tile]++;
        bool ok=false;
        int pairs=0,orphans=0;
        for(int i=0;i<34;i++){
            if(counts[i]==2)pairs++;
            if(counts[i]>0&&Outer(i))orphans++;
        }
        if(orphans==13&&pairs==1){ok=true;if(score){bestFan=13;bestRewards=128;}}
        if(pairs==7){ok=true;if(score)Rate(-1,true,p,tile);}
        if(!ok||score){
            for(int pair=0;pair<34;pair++){
                if(counts[pair]<2)continue;
                for(int j=0;j<34;j++)scratch[j]=counts[j];
                scratch[pair]-=2;
                int depth=0,pos=0;
                bool back=false;
                while(depth>=0){
                    if(depth==4){ok=true;if(!score)break;Rate(pair,false,p,tile);back=true;}
                    if(!back){
                        while(pos<34&&scratch[pos]==0)pos++;
                        if(pos<34&&scratch[pos]>=3){
                            scratch[pos]-=3;pattern[depth++]=pos+34;continue;
                        }
                        if(pos<27&&pos%9<=6&&scratch[pos+1]>0&&scratch[pos+2]>0){
                            scratch[pos]--;scratch[pos+1]--;scratch[pos+2]--;pattern[depth++]=pos;continue;
                        }
                        back=true;
                    }
                    depth--;
                    if(depth<0)break;
                    int group=pattern[depth];pos=group%34;
                    if(group>=34){
                        scratch[pos]+=3;
                        if(pos<27&&pos%9<=6&&scratch[pos+1]>0&&scratch[pos+2]>0){
                            scratch[pos]--;scratch[pos+1]--;scratch[pos+2]--;pattern[depth++]=pos;back=false;
                        }
                    }else{scratch[pos]++;scratch[pos+1]++;scratch[pos+2]++;}
                }
                if(ok&&!score)break;
            }
        }
        counts[tile]--;
        return ok;
    }
    private bool Outer(int t){return t>=27||t%9==0||t%9==8;}
    private void Rate(int pair,bool seven,int p,int tile){
        int fan=1,rewards=0,suits=0,trip=0,dragons=0,winds=0,seq=0,identical=0;
        bool honor=false,edge=false,allOuter=true,ends=true,green=true,openWait=false;
        for(int i=0;i<34;i++)if(counts[i]>0){
            if(i>=27)honor=true;else suits|=1<<(i/9);
            if(Outer(i))edge=true;else allOuter=false;
            if(i>=27)ends=false;
            if(i!=19&&i!=20&&i!=21&&i!=23&&i!=25&&i!=32)green=false;
        }
        if(!edge)fan++;
        if(suits==1||suits==2||suits==4){fan+=honor?3:6;rewards|=honor?512:128;}
        if(allOuter&&honor){fan+=2;rewards|=4;}
        if(seven){fan+=2;rewards|=8;}
        else{
            bool outside=Outer(pair);
            for(int j=0;j<4;j++){
                int g=pattern[j],t=g%34;
                if(g>=34){
                    trip++;
                    if(t>=31){dragons++;fan++;}
                    if(t>=27&&t<=30)winds++;
                    
                    if(!Outer(t))outside=false;
                }else{
                    seq|=1<<t;
                    if(t%9!=0&&t%9!=6)outside=false;
                    if((tile==t&&t%9!=6)||(tile==t+2&&t%9!=0))openWait=true;
                    int before=0;
                    for(int k=0;k<j;k++)if(pattern[k]==g)before++;
                    if(before%2==1)identical++;
                }
            }
            if(trip==0&&pair<31&&openWait)fan++;
            if(trip==4){fan+=2;rewards|=4;}
            if(trip>=3&&(trip==4||counts[tile]<3||openWait||pair==tile))fan+=2;
            if(identical>0)fan+=identical==2?3:1;
            if(outside&&trip<4){fan+=honor?2:3;rewards|=512;}
            if(dragons==2&&pair>=31)fan+=2;
            for(int r=0;r<9;r++){
                int mask=262657<<r;
                if((seq&mask)==mask||(counts[r]>=3&&counts[r+9]>=3&&counts[r+18]>=3)){
                    fan+=2;rewards|=32;break;
                }
            }
            for(int suit=0;suit<3;suit++)if(((seq>>(suit*9))&73)==73){fan+=2;rewards|=32;}
            if(dragons==3||winds==4||(winds==3&&pair>=27&&pair<=30)||(trip==4&&pair==tile))fan=13;
        }
        if(suits==0||green||(allOuter&&ends)){fan=13;if(suits==0)rewards|=128;}
        if(fan<13){
            if(s[18+1-p]==0&&s[37]==0)fan++;
            if(s[8]+s[9]==34)fan++;
        }
        if(fan>bestFan){bestFan=fan;bestRewards=rewards;}
    }
    private void HandCounts(int p) {
        for(int i=0;i<35;i++)counts[i]=0;
        for(int i=0;i<13;i++){int t=s[118+p*13+i];if(t>=0)counts[t]++;}
    }
    public int _Check(int p,int tile) {
        HandCounts(p);bestFan=0;bestRewards=0;
        Complete(tile,true,p);return bestFan;
    }
    private int Bag(int p,int item){return 178+10*p+item;}
    private void Give(int p,int item){
        int n=0;
        for(int i=0;i<10;i++)n+=s[Bag(p,i)];
        if(n<8)s[Bag(p,item)]++;
        else s[48+p]=(s[48+p]<<4)|(item+1);
    }
    private void DraftRewards(int p){
        int pairs=0,winds=0;bool hasSet=false,run=false;
        for(int i=0;i<34;i++){
            if(counts[i]>=2)pairs++;
            if(counts[i]>=3)hasSet=true;
            if(i>=27&&i<=30&&counts[i]>0)winds++;
            if(i<27&&(i%9==0||i%9==6)&&counts[i]*counts[i+1]*counts[i+2]>0)run=true;
        }
        if(hasSet)Give(p,0);if(run)Give(p,1);if(pairs>=3)Give(p,4);if(winds>=2)Give(p,6);
        if(counts[31]*counts[32]*counts[33]>0)Give(p,8);
    }
    public bool _Lock(int p,int lo,int hi,bool force){
        if(s[1]!=1||s[6+p]!=0||Selected(p,lo,hi)!=13)return false;
        for(int i=0;i<35;i++)counts[i]=0;
        for(int i=0;i<34;i++)if(Bit(lo,hi,i))counts[s[50+p*34+i]]++;
        int ready=0;
        for(int i=0;i<34;i++)if(Complete(i,false,p)){ready=1;break;}
        if(ready==0&&!force)return false;
        int n=0;
        for(int i=0;i<34;i++)if(Bit(lo,hi,i)){
            s[118+p*13+n++]=s[50+p*34+i];s[50+p*34+i]=-1;
        }
        s[38+p]=ready;
#if !TABLE_VRC
        if(Solo!=7)
#endif
        DraftRewards(p);s[6+p]=1;
        if(s[6]+s[7]==2)s[1]=2;
        return true;
    }
    public bool _Risk(int p,int lo,int hi){
        if(s[16+p]!=0||s[38+p]==0)return false;
        HandCounts(p);
        for(int i=0;i<34;i++)if(Bit(lo,hi,i)&&Complete(s[50+p*34+i],false,p))return true;
        return false;
    }
    private void EndTurn(int p){
        s[18+p]++;s[10]=0;s[25]=0;
        if(s[8]+s[9]==34){
            s[14]=1;s[1]=4;s[2]=s[11];s[23]=0;s[13]=1;
        }else s[2]=s[8+1-p]<17?1-p:p;
    }
    private bool Discard(int p,int lo,int hi,bool force){
        int n=Selected(p,lo,hi);
        if(n<1||s[10]+n>8||s[8+p]+n>17||(!force&&_Risk(p,lo,hi)))return false;
        for(int i=0;i<34;i++)if(Bit(lo,hi,i)){
            int t=s[50+p*34+i];s[50+p*34+i]=-1;
            s[144+17*p+s[8+p]]=t;s[8+p]++;s[10]++;s[12]=t;
            if(s[8+p]==17&&s[11]<0)s[11]=p;
            if(s[16+p]==0&&s[38+p]>0){HandCounts(p);if(Complete(t,false,p))s[16+p]=1;}
            if(s[16+1-p]==0&&s[38+1-p]>0&&_Check(1-p,t)>0){
                s[1]=3;s[2]=1-p;s[36]=bestFan;return true;
            }
        }
        if(s[10]==8||s[8+p]==17)EndTurn(p);
        return true;
    }
    private void Advance(){
        s[21]-=fate[0];s[20]--;s[26]=-1;s[27]=-1;
        for(int j=0;j<s[20];j++)fate[j]=fate[j+1];
    }
    private bool Use(int p,int item,int lo,int hi){
        if(item<0||item>9||s[Bag(p,item)]<1)return false;
        if(item==7){
            if(s[1]!=1||s[6+p]>0||Selected(p,lo,hi)!=1||s[46+p]>0)return false;
            int at=0;while(!Bit(lo,hi,at))at++;
            int value=s[50+p*34+at];
            wall[wallTop++]=value;Shuffle(wall,0,wallTop);
            s[50+p*34+at]=34;s[46+p]=1;
        }else if(item==6||item==8){
            if(s[1]!=2||s[25]>0)return false;
            if(item==6){
                int n=Selected(p,lo,hi);if(n<1||n>3||wallTop<n)return false;
                int[] old=new int[3];int size=0;
                for(int i=0;i<34;i++)if(Bit(lo,hi,i)){
                    int k=Rand(wallTop),at=50+p*34+i;
                    old[size++]=s[at];s[at]=wall[k];wall[k]=wall[--wallTop];
                }
                for(int j=0;j<size;j++)if(old[j]!=34)wall[wallTop++]=old[j];
            }else{
                int start=Rand(13);
                for(int i=0;i<3;i++)s[198+p*3+i]=s[118+13*(1-p)+(start+i)%13];
            }
            s[25]=1;s[37]=1;
        }else{
            if(s[1]!=5||s[22]>=2||s[20]<1)return false;
            if(item==0){if(s[26+p]!=-1)return false;s[26+p]=fate[0];}
            if(item==1){s[44]=fate[0];Advance();if(s[20]==0)s[1]=6;}
            if(item==2){if(s[30+p]>0)return false;s[30+p]=1;}
            if(item==3){if(s[14]==0||s[32+p]>0)return false;s[32+p]=1;}
            if(item==4){if(s[4+p]>=6||s[34+p]>0)return false;s[4+p]++;s[34+p]=1;}
            if(item==5){fate[0]=1-fate[0];s[21]+=fate[0]*2-1;s[26]=-1;s[27]=-1;}
            if(item==9){if(s[28+p]>0)return false;s[28+p]=1;}
            s[22]++;
        }
        s[Bag(p,item)]--;return true;
    }
    private void Resolve(int p,int target){
        int v=fate[0];s[44]=v;s[45]=target;Advance();
        if(v==1){
            int lost=s[13]+s[30+p]-s[28+target];s[28+target]=0;
            s[4+target]-=lost;
            if(s[4+target]<=0){s[4+target]=0;s[15]=1-target;s[1]=7;}
        }
        s[30+p]=0;s[22]=0;
        if(s[1]==7)return;
        if(s[20]==0){s[1]=6;return;}
        if(v==0&&p==target)return;
        if(s[14]==0){s[1]=6;return;}
        if(s[32+p]>0)s[32+p]=0;else s[2]=1-p;
    }
    // Op codes: 1 lock, 2 discard, 3 pass turn, 4 ron, 5 decline, 6 ack,
    // 7 self, 8 opponent, 10..19 contract items. Revision rejects late or repeated input.
    public bool _Act(int p,int revision,int op,int lo,int hi,bool force){
        if(p<0||p>1||revision!=s[0]||s[1]==0)return false;
        int ph=s[1];
        if(s[48+p]!=0){
            if(op<30||op>40)return false;
            int replace=op-30;
            if(replace<10){
                if(s[Bag(p,replace)]<=0)return false;
                s[Bag(p,replace)]--;s[Bag(p,(s[48+p]&15)-1)]++;
            }
            s[48+p]>>=4;s[24]=30;s[0]++;return true;
        }
        if((ph==2||ph==3||ph==4)&&s[49-p]!=0)return false;
        if(ph!=1&&ph!=4&&ph!=6&&ph!=7&&s[2]!=p)return false;
        if(op==1){if(!_Lock(p,lo,hi,force))return false;}
        else if(op==2&&ph==2){if(!Discard(p,lo,hi,force))return false;}
        else if(op==3&&ph==2&&s[10]>0)EndTurn(p);
        else if(op==4&&ph==3){
            int fan=_Check(p,s[12]);if(fan==0)return false;
            s[15]=p;s[36]=fan;s[13]=fan>=13?4:fan>=6?3:fan>=3?2:1;
#if !TABLE_VRC
            if(Solo!=7)
#endif
            for(int j=0;j<10;j++)if((bestRewards&(1<<j))!=0)Give(p,j);
            s[1]=4;s[23]=0;
        }else if(op==5&&ph==3){
            s[16+p]=1;s[2]=1-p;s[1]=2;s[36]=0;
            if(s[10]==8||s[8+1-p]==17)EndTurn(1-p);
        }else if(op==6&&(ph==4||ph==6||ph==7)){
            int bit=1<<p;if((s[23]&bit)!=0)return false;s[23]|=bit;
            if(s[23]==3){
                s[23]=0;
                if(ph==4)s[1]=5;else if(ph==6)_Deal();else _Begin(Rand(1000000));
            }
        }else if(ph==5&&(op==7||op==8))Resolve(p,op==7?p:1-p);
        else if(op>=10&&op<20){if(!Use(p,op-10,lo,hi))return false;}
        else return false;
#if !TABLE_VRC
        if(Solo==7&&s[1]==4){
            s[1]=7;
            for(int i=178;i<198;i++)s[i]=0;
        }
#endif
        s[24]=op;s[0]++;return true;
    }
    public int[] _View(int p){
        int[] view=new int[204];
        for(int i=0;i<204;i++)view[i]=s[i];
        for(int side=0;side<2;side++)if(p!=side){
            view[48+side]=s[48+side]==0?0:-1;view[26+side]=-1;view[40+side]=0;view[42+side]=0;view[38+side]=0;
            for(int i=0;i<34;i++)view[50+side*34+i]=-1;
            if(s[1]<4||(s[14]==0&&s[15]!=side))
                for(int i=0;i<13;i++)view[118+side*13+i]=-1;
            for(int i=0;i<3;i++)view[198+side*3+i]=-1;
            for(int i=0;i<10;i++)view[178+side*10+i]=0;
        }
        return view;
    }
}
