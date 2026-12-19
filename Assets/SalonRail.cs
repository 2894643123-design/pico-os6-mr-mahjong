#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using System;

// Centres in metres, indexed in the same order as the player's hand.
// Positions persist after release. There are no springs toward slot centres.
public sealed class SalonRail {
    const int Capacity=17;
    const float Limit=.209f,Pitch=.026f,Gap=.0245f;
    const double Tick=1.0/240.0;
    public readonly float[] X=new float[Capacity],Y=new float[Capacity];
    public int Count{get;private set;}
    readonly float[] speed=new float[Capacity],rise=new float[Capacity],travel=new float[Capacity];
    readonly bool[] driven=new bool[Capacity];
    readonly double[] mean=new double[Capacity],momentum=new double[Capacity];
    readonly int[] mass=new int[Capacity];
    // Keep the lifted tile's index stable until the rules actually commit a
    // move. While held, the remaining neighbours form a contiguous chain.
    const int Idle=-2,Pair=-3;
    int pairA,pairB,slotA,slotB,leftHandTile;
    readonly float[] before=new float[Capacity];
    int source=Idle,seam;
    float lastRequest;
    public float Engagement{get;private set;}
    double elapsed,inputWindow;
    static float Bound(float value,float lo,float hi){return Math.Max(lo,Math.Min(hi,value));}
    bool Valid(int i){return i>=0&&i<Count;}
    static bool Finite(float x){return !float.IsInfinity(x)&&!float.IsNaN(x);}
    void Zero(int i){
        X[i]=Y[i]=speed[i]=rise[i]=travel[i]=0;
        driven[i]=false;
    }
    void Copy(int from,int to){
        X[to]=X[from];Y[to]=Y[from];
        speed[to]=speed[from];rise[to]=rise[from];
        travel[to]=travel[from];driven[to]=driven[from];
    }
    public void Reset(int count){
        CancelContact();
        Count=Math.Min(Capacity,Math.Max(0,count));elapsed=inputWindow=0;
        for(int i=0;i<Capacity;i++){
            Zero(i);
            if(i<Count)X[i]=(i-(Count-1)*.5f)*Pitch;
        }
    }
    public int Nearest(float x){
        if(Count==0||!Finite(x))return -1;
        int chosen=0;
        for(int j=1;j<Count;j++){
            if(2*x<X[j-1]+X[j])break;
            chosen=j;
        }
        return chosen;
    }
    public void Append(){
        CancelContact();
        if(Count==Capacity)return;
        int i=Count++;
        Land(i,i==0?0:X[i-1]+Pitch,.022f);
    }
    public void Remove(int index){
        CancelContact();
        if(!Valid(index))return;
        for(int i=index;i<Count-1;i++)Copy(i+1,i);
        Zero(--Count);
    }
    public void Insert(int from,int to,float x,float height){
        CancelContact();
        if(!Finite(x)||!Finite(height))return;
        if(from==-1){
            if(Count==Capacity)return;
            from=Count++;
        }else if(!Valid(from))return;
        to=Math.Max(0,Math.Min(to,Count-1));
        if(from<to)for(int i=from;i<to;i++)Copy(i+1,i);
        else for(int i=from;i>to;i--)Copy(i-1,i);
        Land(to,x,height);
    }
    public void Land(int index,float x,float height){
        CancelContact();
        if(!Valid(index)||!Finite(x)||!Finite(height))return;
        Zero(index);
        Y[index]=Bound(height,0,.4f);
        Place(index,x,false);
    }
    public void Lift(int i,float y){
        if(!Valid(i)||!Finite(y)||y<Y[i])return;
        Y[i]=Bound(y,0,.4f);rise[i]=0;
    }
    // A direct manipulation displaces only contacts between this tile and a
    // stop. No inertia is injected by dealing, insertion or rearranging.
    void Slide(int i,float value,bool push){
        if(push){
            driven[i]=true;travel[i]+=value-X[i];
        }else{
            driven[i]=false;travel[i]=speed[i]=0;
        }
        X[i]=value;
    }
    void Place(int i,float x,bool push){
        x=Bound(x,-Limit+i*Gap,Limit-(Count-1-i)*Gap);
        Slide(i,x,push);
        for(int j=i-1;j>=0;j--){
            float target=x-(i-j)*Gap;
            if(X[j]<=target)break;
            Slide(j,Math.Max(-Limit,target),push);
        }
        for(int j=i+1;j<Count;j++){
            float target=x+(j-i)*Gap;
            if(X[j]>=target)break;
            Slide(j,Math.Min(Limit,target),push);
        }
    }
    public void Push(int i,float dx){
        if(source==Idle&&Valid(i)&&Finite(dx))Place(i,X[i]+dx,true);
    }
    static int At(int rank,int skip){return skip>=0&&rank>=skip?rank+1:rank;}
    int Split(int skip,float x){
        int n=Count-(skip>=0?1:0);
        int at=0;
        while(at<n&&x>X[At(at,skip)])at++;
        return at;
    }
    // The returned index is in the hand AFTER removing the held tile.
    // Pass -1 as the source for a draw. A direct drop without a drag sample
    // still picks a seam, including either end of the row.
    public int Destination(int from,float x){
        if(!Finite(x)||(!Valid(from)&&from!=-1)||from==-1&&Count==Capacity)return -1;
        if(source==Pair&&(from==pairA||from==pairB)){
            int slot=from==pairA?slotA:slotB;
            if(slot>=0){
                // The other lifted tile is still in the rules hand. Leave
                // its placeholder in the list until that wrist lets go.
                int other=from==pairA?pairB:pairA;
                if(other>=0&&other-(from>=0&&from<other?1:0)<slot)slot++;
                return slot;
            }
        }
        if(source==from&&Math.Abs(x-lastRequest)<.018f)return seam;
        return Split(from,x);
    }
    public void CancelContact(){
        if(source==Idle)return;
        for(int i=0;i<Count;i++)X[i]=before[i];
        source=Idle;Engagement=0;
    }
    // A seam counts only the tiles still resting on the rail. Lock it until
    // the hand clears the row, even when the two wrists trade places.
    float PairTouch(int a,int b,float x,float y,float dz,float w,float h,float d,ref int slot){
        float clear=Math.Max(Math.Abs(dz)-.0145f-d,Math.Abs(x)-Limit-.01225f-w);
        float vertical=float.MaxValue;
        int split=0;
        for(int i=0;i<Count;i++){
            if(i==a||i==b)continue;
            if(x>X[i])split++;
            if(Math.Abs(x-X[i])<=w+.040f)
                vertical=Math.Min(vertical,Math.Abs(y-(.0265f+Y[i])));
        }
        if(vertical==float.MaxValue)vertical=Math.Abs(y-.0265f);
        clear=Math.Max(clear,vertical-.019f-h);
        float t=Bound(1-clear/.015f,0,1);
        if(t==0)slot=-1;
        else if(slot<0)slot=split;
        return t*t*(3-2*t);
    }
    static float Constrain(float original,int rank,int slot,float x,float extra){
        return rank<slot?Math.Min(original,x-(slot-rank)*Gap-extra):
                         Math.Max(original,x+(rank-slot+1)*Gap+extra);
    }
    public void ContactPair(int fromA,float xA,float yA,float dzA,float wA,float hA,float dA,
                            int fromB,float xB,float yB,float dzB,float wB,float hB,float dB,
                            out float centreA,out float centreB){
        centreA=Finite(xA)?xA:0;centreB=Finite(xB)?xB:0;
        if(fromA==fromB||(!Valid(fromA)&&fromA!=-1)||(!Valid(fromB)&&fromB!=-1)
           ||Count==Capacity&&(fromA<0||fromB<0)
           ||!Finite(xA)||!Finite(yA)||!Finite(dzA)||!Finite(wA)||!Finite(hA)||!Finite(dA)
           ||!Finite(xB)||!Finite(yB)||!Finite(dzB)||!Finite(wB)||!Finite(hB)||!Finite(dB)){
            CancelContact();return;
        }
        if(source==Pair&&pairA==fromB&&pairB==fromA){
            int swap=slotA;slotA=slotB;slotB=swap;
            pairA=fromA;pairB=fromB;
        }
        if(source!=Pair||pairA!=fromA||pairB!=fromB){
            // The previous seam was counted with the other tile still present.
            slotA=source==fromA?seam-(fromB>=0&&fromB<At(seam,fromA)?1:0):-1;
            slotB=source==fromB?seam-(fromA>=0&&fromA<At(seam,fromB)?1:0):-1;
            CancelContact();
            pairA=fromA;pairB=fromB;source=Pair;
            for(int i=0;i<Count;i++){
                before[i]=X[i];speed[i]=travel[i]=0;driven[i]=false;
            }
        }
        bool locked=slotA>=0&&slotB>=0;
        float a=PairTouch(fromA,fromB,xA,yA,dzA,wA,hA,dA,ref slotA);
        float b=PairTouch(fromA,fromB,xB,yB,dzB,wB,hB,dB,ref slotB);
        Engagement=Math.Max(a,b);
        int n=Count-(fromA>=0?1:0)-(fromB>=0?1:0);
        float wa=Math.Max(wA-.012f,0),wb=Math.Max(wB-.012f,0);
        // Reserve space for the rotated corners, within the two end stops.
        float free=Limit-.5f*(n+1)*Gap;
        if(wa+wb>free){float scale=free/(wa+wb);wa*=scale;wb*=scale;}
        float xa=Bound(xA,-Limit+slotA*Gap+wa,Limit-(n-slotA)*Gap-wa);
        float xb=Bound(xB,-Limit+slotB*Gap+wb,Limit-(n-slotB)*Gap-wb);
        float bothA=xa,bothB=xb;
        if(a>0&&b>0){
            if(!locked)leftHandTile=(slotA<slotB||slotA==slotB&&xA<=xB)?fromA:fromB;
            bool left=leftHandTile==fromA;
            float separation=(Math.Abs(slotA-slotB)+1)*Gap+wa+wb;
            if((left?xb-xa:xa-xb)<separation){
                // Share the correction between both hands, then stop the pair
                // together if the packed chain has reached a rail end.
                float low=-Limit+Math.Min(slotA,slotB)*Gap+(left?wa:wb);
                float high=Limit-(n-Math.Max(slotA,slotB))*Gap-(left?wb:wa)-separation;
                float start=Bound((xA+xB-separation)*.5f,low,high);
                bothA=left?start:start+separation;bothB=left?start+separation:start;
            }
        }
        centreA=xA+a*(xa-xA+b*(bothA-xa));
        centreB=xB+b*(xb-xB+a*(bothB-xb));
        if(a==0&&b==0){CancelContact();return;}
        // Blend four feasible layouts (neither, A only, B only, both) so an
        // approaching hand cannot undo full contact on the opposite side.
        for(int i=0,j=0;i<Count;i++){
            if(i==fromA||i==fromB)continue;
            float p=before[i];
            float onlyA=Constrain(p,j,slotA,xa,wa),onlyB=Constrain(p,j,slotB,xb,wb);
            float both=Constrain(Constrain(p,j,slotA,bothA,wa),j,slotB,bothB,wb);
            X[i]=(1-b)*(p+a*(onlyA-p))+b*(onlyB+a*(both-onlyB));
            j++;
        }
    }
    // heldY is the tile centre above the table, dz is distance from the
    // rail centreline. Pass projected half-extents for a rotated tile.
    public float Contact(int from,float x,float heldY,float dz,
                         float halfWidth=.012f,float halfHeight=.019f,float halfDepth=.0145f){
        if(!Finite(x)||!Finite(heldY)||!Finite(dz)||!Finite(halfWidth)||!Finite(halfHeight)||!Finite(halfDepth)
           ||(!Valid(from)&&from!=-1)||from==-1&&Count==Capacity){
            CancelContact();
            return Finite(x)?x:0;
        }
        if(source!=from)CancelContact();
        int n=Count-(from>=0?1:0);
        const float lead=.015f;
        float clear=Math.Max(Math.Abs(dz)-.0145f-halfDepth,Math.Abs(x)-Limit-.01225f-halfWidth);
        // Contact ramps continuously as the edge approaches the tile tops
        // or front faces, reaching full separation before actual overlap.
        float vertical=float.MaxValue;
        for(int i=0;i<Count;i++){
            if(i==from||Math.Abs(x-X[i])>halfWidth+.040f)continue;
            vertical=Math.Min(vertical,Math.Abs(heldY-(.0265f+Y[i])));
        }
        if(vertical==float.MaxValue)vertical=Math.Abs(heldY-.0265f);
        clear=Math.Max(clear,vertical-.019f-halfHeight);
        if(clear>=lead){
            CancelContact();
            return x;
        }
        if(source==Idle){
            source=from;seam=Split(from,x);
            for(int i=0;i<Count;i++){
                before[i]=X[i];speed[i]=travel[i]=0;driven[i]=false;
            }
        }
        // Never let the held body tunnel through a neighbour on a lateral
        // sweep. It can enter a different seam once lifted clear of the row.
        lastRequest=x;
        float t=Bound(1-clear/lead,0,1);
        Engagement=t=t*t*(3-2*t);
        float extra=Bound(halfWidth-.012f,0,Limit-.5f*n*Gap);
        float centre=Bound(x,-Limit+seam*Gap+extra,Limit-(n-seam)*Gap-extra);
        for(int j=0;j<n;j++){
            int i=At(j,from);
            float edge=j<seam?centre-(seam-j)*Gap-extra:centre+(j-seam+1)*Gap+extra;
            float displacement=edge-before[i];
            X[i]=before[i]+t*(j<seam?Math.Min(displacement,0):Math.Max(displacement,0));
        }
        return x+(centre-x)*t;
    }
    public void Step(float dt){
        if(!Finite(dt)||dt<=0)return;
        double interval=Math.Min(.5f,dt);
        elapsed+=interval;inputWindow+=interval;
        if(elapsed<Tick)return;
        // The hand has already applied its displacement. Estimate release speed
        // in metres/second and don't integrate that displacement a second time.
        float blend=1f-(float)Math.Exp(-inputWindow/.023);
        for(int i=0;i<Count;i++)if(driven[i]){
            float current=Bound((float)(travel[i]/inputWindow),-.39f,.39f);
            speed[i]+=(current-speed[i])*blend;
        }
        inputWindow=0;
        while(elapsed>=Tick){Solve();elapsed-=Tick;}
        for(int i=0;i<Count;i++){driven[i]=false;travel[i]=0;}
    }
    void Solve(){
        const float h=(float)Tick;
        int groups=0;
        for(int i=0;i<Count;i++){
            if(Y[i]>0||rise[i]>0){
                Y[i]+=(rise[i]-4.905f*h)*h;rise[i]-=9.81f*h;
                if(Y[i]<=0){
                    Y[i]=0;
                    rise[i]=rise[i]<-.60f?-rise[i]*.232f:0;
                }
            }
            if(source!=Idle)continue;
            float vx=speed[i];
            if(!driven[i]){
                float drag=h*(1.24f+Math.Abs(vx)*2.8f);
                vx-=Bound(vx,-drag,drag);
            }
            // Remove each tile's width. In this space every stop is shared
            // and an overlap is just an out-of-order pair of centres. Merge
            // neighbouring blocks until the entire stack is ordered.
            int g=groups++;
            mean[g]=X[i]-i*(double)Gap+(driven[i]?0:vx*Tick);
            mass[g]=1;momentum[g]=vx;
            while(g>0&&mean[g]<mean[g-1]){
                int a=g-1;
                mean[a]=(mean[a]*mass[a]+mean[g]*mass[g])/(mass[a]+mass[g]);
                mass[a]+=mass[g];momentum[a]+=momentum[g];
                g--;groups--;
            }
        }
        double high=Limit-(Count-1)*(double)Gap;
        int tile=0;
        for(int g=0;g<groups;g++){
            double p=Math.Max(-Limit,Math.Min(high,mean[g]));
            float vx=(float)(momentum[g]/mass[g]);
            if((p<=-Limit&&vx<0)||(p>=high&&vx>0))vx=0;
            for(int j=0;j<mass[g];j++,tile++){
                X[tile]=(float)(p+tile*(double)Gap);speed[tile]=vx;
            }
        }
    }
}
#endif
