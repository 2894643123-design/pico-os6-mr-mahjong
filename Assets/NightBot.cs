#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
// Only consumes the same redacted view as a human guest.
public sealed class NightBot {
    readonly NightRules local = new NightRules();
    public bool Step(NightRules table,int p) {
        int[] v=table._View(p);local.s=v;
        int stage=v[1],lo=0,hi=0,op=0;
        if(v[48+p]>0)return table._Act(p,v[0],40,0,0,false);
        if(stage==1&&v[6+p]==0){op=1;lo=v[40+p];hi=v[42+p];}
        else if(stage==4||stage==6)op=6;
        else if(v[2]!=p)return false;
        else if(stage==3)op=4;
        else if(stage==2){
            if(v[10]>=3)op=3;
            else {
                int best=-999,idx=-1;
                for(int i=0;i<34;i++){
                    int t=v[50+34*p+i];if(t<0)continue;
                    int rank=local._Check(p,t)>0?-100:0;
                    if(t>=27||t%9==0||t%9==8)rank+=2;
                    for(int j=0;j<v[9-p];j++)if(v[144+(1-p)*17+j]==t)rank+=10;
                    if(rank>best){best=rank;idx=i;}
                }
                if(idx<0)return false;
                if(idx<30)lo=1<<idx;else hi=1<<(idx-30);
                op=2;
            }
        }else if(stage==5){
            int bag=178+10*p;
            bool safe=v[26+p]==0||v[21]==0||(v[26+p]<0&&v[21]*2<v[20]);
            op=safe?7:8;
            if(v[22]<2){
                if(v[bag+4]>0&&v[4+p]<6&&v[34+p]==0)op=14;
                else if(v[bag]>0&&v[26+p]<0&&v[21]>0&&v[21]<v[20])op=10;
                else if(v[26+p]==0&&v[bag+5]>0)op=15;
                else if(!safe&&v[bag+2]>0&&v[30+p]==0)op=12;
                else if(v[14]==1&&v[bag+3]>0&&v[32+p]==0)op=13;
                else if(v[bag+9]>0&&v[28+p]==0)op=19;
            }
        }
        return op>0&&table._Act(p,v[0],op,lo,hi,true);
    }
}
