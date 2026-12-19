#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
public partial class NightTable {
    // Follow actual hand samples, not the contact solver's displaced tile.
    // A quick forward release may finish in the river under gravity. Simply
    // lowering the hand over the wall, or inserting into the rack, never does.
    sealed class DrawMotion {
        Vector3 previous,velocity;
        float stamp,back;
        public void Start(Vector3 p,float now){previous=p;velocity=Vector3.zero;stamp=now;back=p.z;}
        public void Track(Vector3 p,float now){
            float dt=now-stamp;
            var delta=p-previous;
            if(dt>.0005f&&dt<.09f&&delta.sqrMagnitude<.011f)
                velocity=Vector3.Lerp(velocity,delta/dt,1-Mathf.Exp(-dt*32));
            else velocity=Vector3.zero;
            previous=p;stamp=now;back=Mathf.Min(back,p.z);
        }
        public bool InRiver(Vector3 p,Vector3 origin){
            if(p.y<-.035f||p.y>.29f||Mathf.Abs(p.x)>.215f)return false;
            float travel=new Vector2(p.x-origin.x,p.z-origin.z).magnitude;
            if(travel>.052f&&p.z>-.198f&&p.z<.047f&&Mathf.Abs(p.x)<.193f)return true;
            if(p.z<-.303f||p.z>=-.198f||p.y<.042f||velocity.z<.46f||p.z-back<.049f)return false;
            float vy=Mathf.Clamp(velocity.y,-1,1);
            float dt=(vy+Mathf.Sqrt(vy*vy+19.62f*(p.y-.010f)))/9.81f;
            var landing=p+velocity*dt;
            return landing.z>-.198f&&landing.z<.05f&&Mathf.Abs(landing.x)<.192f;
        }
    }
    readonly DrawMotion drawMotion=new DrawMotion();
    readonly SoloMeld meld=new SoloMeld();
    public Transform[] northTrays;
    public Material[] cutInks;
    Mesh cutMesh;
    readonly System.Collections.Generic.List<Vector3> cutVerts=new System.Collections.Generic.List<Vector3>(1632);
    readonly System.Collections.Generic.List<int> drawnMarks=new System.Collections.Generic.List<int>(4080);
    readonly System.Collections.Generic.List<int> heldMarks=new System.Collections.Generic.List<int>(4080);
    void MarkCut(Vector3 pos,Quaternion rot,float size,bool sideways,bool drawn){
        // One small disk in the viewer's upper-left, including riichi tiles.
        // Batch the entire table into two submeshes instead of one draw per tile.
        int first=cutVerts.Count;
        var tris=drawn?drawnMarks:heldMarks;
        var center=pos+rot*new Vector3(-.0111f,sideways?-.0168f:.0168f,-.01168f)*size;
        for(int i=0;i<12;i++){
            float a=i*(Mathf.PI/6);
            cutVerts.Add(center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.00288f*size));
            if(i<2)continue;
            tris.Add(first);tris.Add(first+i);tris.Add(first+i-1);
        }
    }
    void ApplyCuts(){
        cutMesh.Clear();
        if(cutVerts.Count==0)return;
        cutMesh.SetVertices(cutVerts);cutMesh.subMeshCount=2;
        cutMesh.SetTriangles(drawnMarks,0);cutMesh.SetTriangles(heldMarks,1);
        cutMesh.RecalculateNormals();
    }
    readonly Transform[] meldOutlines=new Transform[4];
    readonly TextMesh[] meldCaptions=new TextMesh[4];
    Transform meldGuide,riverInHand;
    Mesh dashes;
    Vector3 meldOrigin;
    bool meldRiverHeld;
    void MakeTrialObjects(){
        meldGuide=ChildOf(rack,"Call");
        var ink=ChildOf(field,"River marks");
        cutMesh=new Mesh{name="Cuts"};cutMesh.MarkDynamic();
        ink.gameObject.AddComponent<MeshFilter>().sharedMesh=cutMesh;
        var renderer=ink.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=cutInks;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // One mesh per outline, shared by all slots. The rim is dashed so
        // the caller can still see the felt beneath each unfilled place.
        var vertices=new Vector3[64];var triangles=new int[96];
        int at=0;
        for(int edge=0;edge<4;edge++){
            bool wide=edge<2;float span=wide?.024f:.034f;
            var along=wide?Vector3.right:Vector3.forward;
            var across=wide?Vector3.forward:Vector3.right;
            var offset=across*(wide?.017f:.012f)*(edge%2==0?1:-1);
            int segments=wide?3:5;
            for(int i=0;i<segments;i++,at++){
                Vector3 c=offset+along*((i+.5f)/segments-.5f)*span;
                var a=along*(span*.34f/segments);var b=across*.00078f;
                vertices[at*4]=c-a-b;vertices[at*4+1]=c-a+b;
                vertices[at*4+2]=c+a+b;vertices[at*4+3]=c+a-b;
                int[] order=wide?new[]{0,1,2,2,3,0}:new[]{0,3,2,2,1,0};
                for(int j=0;j<6;j++)triangles[at*6+j]=at*4+order[j];
            }
        }
        dashes=new Mesh{name="Meld landing"};dashes.vertices=vertices;dashes.triangles=triangles;
        dashes.RecalculateNormals();dashes.RecalculateBounds();
        for(int i=0;i<4;i++){
            var outline=meldOutlines[i]=ChildOf(meldGuide,"Slot");
            outline.gameObject.AddComponent<MeshFilter>().sharedMesh=dashes;
            outline.gameObject.AddComponent<MeshRenderer>().sharedMaterial=edges[0].GetComponent<Renderer>().sharedMaterial;
            meldCaptions[i]=TrialText(meldGuide,.010f);
        }
        ResetMelds();
        MakeBook();
        MakeOpening();
    }
    Transform ChildOf(Transform parent,string title){
        var t=new GameObject(title).transform;t.SetParent(parent,false);return t;
    }
    TextMesh TrialText(Transform parent,float size){
        var t=Instantiate(callout,parent);t.gameObject.SetActive(true);
        t.transform.localRotation=Quaternion.Euler(90,0,0);
        t.transform.localScale=Vector3.one;t.characterSize=size/6.4f;t.text="";
        return t;
    }
    void ResetMelds(){
        meld.Cancel();meldRiverHeld=false;riverInHand=null;
        if(cutMesh)cutMesh.Clear();
        if(meldGuide)meldGuide.gameObject.SetActive(false);
    }
    int MeldRow{get{return meld.AddedGroup>=0?meld.AddedGroup:match.GroupCount(Me);}}
    static int TileArt(int face,bool red){return red&&(face==4||face==13||face==22)?36+face/9:face;}
    const float MeldSize=.64f,MeldRise=.01465f;
    static Vector3 NorthAt(int i){return new Vector3(-.328f+i*.022f,.00965f,-.337f);}
    // All five possible Taiwanese sets fit on the felt between the rack and
    // the wall. The sideways tile's long edge is wider by 12.63 mm at 1:1.
    static Vector3 RowAt(int row,int slot,int count,int sideways){
        float x=.194f-row*.097f+(.032f*MeldSize+.001f)*(slot-(count-1)*.5f);
        if(sideways>=0&&slot!=sideways)x+=(slot<sideways?-1:1)*.00632f*MeldSize;
        return new Vector3(x,.0081f,-.282f);
    }
    Vector3 MeldTarget(int slot){
        if(meld.AddedGroup>=0){
            int side=ExposedSide(Me,MeldRow);
            return RowAt(MeldRow,side,3,side)+Vector3.up*MeldRise;
        }
        return RowAt(MeldRow,slot,meld.Count,meld.RiverSlot);
    }
    static Quaternion MeldPose(bool side,bool down){
        return Quaternion.Euler(0,side?90:0,0)*Quaternion.Euler(down?-90:90,0,0);
    }
    int ExposedSide(int p,int g){
        int from=match.GroupSource(p,g);
        if(from<0)return -1;
        int relative=(from-p+match.Seats)%match.Seats;
        return relative==1?(match.GroupKind(p,g)==3?3:2):relative==match.Seats-1?0:1;
    }
    int ExposedIndex(int p,int g,int slot){
        int start=0;
        for(int k=0;k<g;k++)start+=match.GroupCode(p,k)>=68?4:3;
        int side=ExposedSide(p,g),called=match.GroupCalled(p,g);
        if(side<0)return start+slot;
        if(slot==side)return start+called;
        int ordinal=slot>side?slot-1:slot;
        return start+ordinal+(ordinal>=called?1:0);
    }
    int ExposedArt(int p,int g,int slot){
        int id=ExposedIndex(p,g,slot);
        return TileArt(match.Melds[p][id],match.MeldRed(p,id));
    }
    void RenderExposed(int p){
        var r=Facing(p);
        for(int g=0;g<match.GroupCount(p);g++){
            int kind=match.GroupKind(p,g),side=ExposedSide(p,g),n=kind==3||kind==4?4:3;
            for(int s=0;s<n;s++){
                bool cover=kind==4&&(s==0||s==3);
                var pos=r*RowAt(g,s,n,side);
                var rotation=r*MeldPose(s==side,cover);
                AddFace(cover?31:ExposedArt(p,g,s),pos,rotation,MeldSize);
                if(kind==5&&s==side)AddFace(ExposedArt(p,g,3),pos+Vector3.up*MeldRise,rotation,MeldSize);
            }
        }
    }
    void RenderMelds(){
        meldGuide.gameObject.SetActive(meld.Pending&&!chooseChiPair);
        if(!meld.Pending||chooseChiPair)return;
        if(meldRiverHeld)riverInHand=AddFace(TileArt(match.Last,match.LastRed),dragPosition,dragRotation,.71f);
        for(int s=0;s<4;s++){
            bool show=s<meld.Count&&!meld.Placed(s);
            var rim=meldOutlines[s];var t=meldCaptions[s];
            rim.gameObject.SetActive(show);t.gameObject.SetActive(show);
            if(s>=meld.Count)continue;
            var pos=MeldTarget(s);bool side=s==meld.RiverSlot||meld.AddedGroup>=0;
            if(!show){AddFace(TileArt(meld.Face(s),meld.Red(s)),pos,MeldPose(side,meld.Covered(s)),MeldSize);continue;}
            rim.localPosition=pos-Vector3.up*.005f;
            rim.localScale=Vector3.one*.87f;
            rim.localRotation=Quaternion.Euler(0,side?90:0,0);
            rim.GetComponent<Renderer>().sharedMaterial=side?marker.GetChild(0).GetComponent<Renderer>().sharedMaterial:edges[0].GetComponent<Renderer>().sharedMaterial;
            t.transform.localPosition=rim.localPosition+Vector3.up*.010f;
            t.color=side?new Color(1,.76f,.35f):new Color(.78f,1,.86f);
            t.text=s==meld.RiverSlot?match.WindMark(meld.Source)+"家":SalonRules.Face(meld.Face(s));
        }
    }
    string MeldPrompt(){
        string type=meld.Operation==SalonRules.Chi?"吃":meld.Operation==SalonRules.Pon?"碰":meld.AddedGroup>=0?"加杠":meld.Source<0?"暗杠":"明杠";
        if(meld.Source<0)return type+" "+SalonRules.Face(meld.Face(0))+"    放入右侧虚线框";
        string name=match.WindMark(meld.Source)+"家 "+SalonRules.Face(match.Last);
        return meld.RiverReady?"拿取"+name+"    放到金框":type+" "+name+"    先放自己的牌";
    }
    bool PickMeld(int h,Vector3 p){
        if(meld.RiverReady){
            if(meldRiverHeld||!CloseTo(p,meldOrigin))return false;
            meldRiverHeld=true;PickSolo(h,p,RiverRotation(meld.Source,match.Rivers[meld.Source].Count-1),-1,meld.RiverSlot);
        }else{
            if(Mathf.Abs(p.z-rail)>.047f||p.y<-.014f||p.y>.115f)return false;
            int i=physics.Nearest(p.x);
            if(i<0||Mathf.Abs(physics.X[i]-p.x)>.022f||HeldPalmIndex(1-h)==i)return false;
            int slot=meld.SlotFor(i,palms[1-h].active?palms[1-h].slot:-1);
            if(slot<0)return false;
            PickSolo(h,p,palmTiles[i].localRotation,i,slot);
        }
        readout.gameObject.SetActive(true);return true;
    }
    void MoveMeld(TilePalm grip,Vector3 p,Quaternion q){
        int slot=grip.slot;
        if(slot<0)return;
        var dest=MeldTarget(slot);float f=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.076f,Vector3.Distance(p,dest)));
        grip.position=Vector3.Lerp(p,dest,f);
        grip.rotation=Quaternion.Slerp(q,MeldPose(meldRiverHeld||meld.AddedGroup>=0,meld.Covered(slot)),f);
        var t=meldRiverHeld?riverInHand:palmTiles[grip.index];
        t.localPosition=grip.position;t.localRotation=grip.rotation;
    }
    void ReleaseMeld(int index,Vector3 p,bool lost,int slot){
        bool fromRiver=meldRiverHeld;meldRiverHeld=false;
        var target=MeldTarget(Mathf.Max(slot,0));
        bool near=Mathf.Abs(p.x-target.x)<.057f&&Mathf.Abs(p.z-target.z)<.035f&&p.y>-.015f&&p.y<.145f;
        if(!lost&&slot>=0&&near&&(fromRiver?meld.PlaceRiver():meld.PlaceHand(index,slot))){
            Tap(rack.TransformPoint(target),8,.46f);
            if(meld.Ready){
                if(meld.Commit()){
                    Play(10);Changed();return;
                }
            }
        }
        LayoutHand();ClassicButtons();
    }
}
#endif
