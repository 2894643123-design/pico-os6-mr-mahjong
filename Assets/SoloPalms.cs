#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    // Both grips reference the live rules hand. Index is independent of the
    // mesh pool, which can be rebuilt while the other wrist is still moving.
    sealed class TilePalm {
        public bool active,wall,arrange;
        public int index,slot;
        public Vector3 sample,position,extent;
        public Quaternion rotation,offset;
    }
    readonly TilePalm[] palms={new TilePalm(),new TilePalm()};
    int tileHand=>palms[0].active?0:palms[1].active?1:-1;
    int movingTile=>tileHand<0?-1:palms[tileHand].index;
    int HeldPalmIndex(int h)=>palms[h].active?palms[h].index:-2;
    bool wallMoving=>(palms[0].active&&palms[0].wall)||(palms[1].active&&palms[1].wall);
    bool arrangingGrip=>tileHand>=0&&(!palms[0].active||palms[0].arrange)&&(!palms[1].active||palms[1].arrange);
    // Only the active draw, packet or river claim needs an extra mesh.
    TilePalm LooseTile=>HeldPalmIndex(0)==-1?palms[0]:palms[1];
    Vector3 dragPosition=>LooseTile.position;
    Quaternion dragRotation=>LooseTile.rotation;
    TilePalm GripForTile(int i)=>HeldPalmIndex(0)==i?palms[0]:HeldPalmIndex(1)==i?palms[1]:null;
    int NearestFreeTile(float x){
        if(tileHand<0&&!match.NeedsExchange)return physics.Nearest(x);
        // The slot of a lifted tile can overlap the new position of a
        // neighbour. Hit-test only physical tiles that are still on the rail.
        int closest=-1;
        float distance=float.MaxValue;
        for(int i=0;i<physics.Count;i++){
            float gap=Mathf.Abs(x-physics.X[i]);
            if(gap>=distance||GripForTile(i)!=null||exchange.Slot(i)>=0)continue;
            closest=i;distance=gap;
        }
        return closest;
    }
    void ClearTileGrips(){
        palms[0].active=palms[1].active=false;
        HidePreview();
        physics.CancelContact();
    }
    void PickSolo(int h,Vector3 p,Quaternion q,int index,int slot=-1){
        var grip=palms[h];
        grip.active=true;grip.index=index;grip.slot=slot;
        grip.wall=index<0&&slot<0;
        grip.arrange=index>=0&&slot<0&&(DealerBusy||match.Turn!=Me);
        grip.position=grip.sample=p;
        grip.rotation=q;grip.offset=Quaternion.Inverse(GripPose(h))*q;
        grip.extent=TileExtent(q);
        sweep[h]=0;
        if(palms[1-h].active)Debug.Log("MR_SOLO dual grip "+(slot>=0?"meld":wallMoving?"wall + rail":"rail + rail"));
        Tap(rack.TransformPoint(p),4,.24f);
        if(grip.wall||meldRiverHeld)LayoutHand();
        else PoseHand();
        if(!grip.arrange&&packet<0&&!meld.Pending&&!match.NeedsExchange&&!match.NeedsSuit)readout.gameObject.SetActive(false);
        if(match.NeedsExchange&&exchange.Slot(index)>=0)exchangeRims[exchange.Slot(index)].gameObject.SetActive(true);
        ShowPreview(h);
    }
    static Vector3 TileExtent(Quaternion q){
        return AbsAxis(q*Vector3.right)*.012f+AbsAxis(q*Vector3.up)*.01675f+AbsAxis(q*Vector3.forward)*.00838f;
    }
    void DragSolo(int h,Vector3 p){
        var grip=palms[h];
        var q=GripPose(h)*grip.offset;
        var ext=grip.extent=TileExtent(q);
        p.y=Mathf.Max(ext.y+.001f,p.y);
        grip.sample=grip.position=p;grip.rotation=q;
        if(packet>=0){PoseBunch();return;}
        if(meld.Pending){MoveMeld(grip,p,q);return;}
        if(grip.wall)drawMotion.Track(p,Time.unscaledTime);
        if(palms[1-h].active){
            var a=palms[0];var b=palms[1];
            physics.ContactPair(a.index,a.sample.x,a.sample.y,a.sample.z-rail,a.extent.x,a.extent.y,a.extent.z,
                                b.index,b.sample.x,b.sample.y,b.sample.z-rail,b.extent.x,b.extent.y,b.extent.z,
                                out a.position.x,out b.position.x);
            PoseGrip(palms[1-h]);
        }else grip.position.x=physics.Contact(grip.index,p.x,p.y,p.z-rail,ext.x,ext.y,ext.z);
        PoseGrip(grip);
    }
    void PoseGrip(TilePalm grip){
        var t=grip.wall?drawProxy:palmTiles[grip.index];
        t.localPosition=grip.position;t.localRotation=grip.rotation;
    }
    // Apply the same remove-then-insert permutation as SalonRules.Move.
    // A draw has no previous index, a discard has no destination. Never
    // search by face: the hand may contain four identical copies.
    void RemapOtherPalm(int from,int dest){
        if(tileHand<0)return;
        var other=palms[tileHand];
        if(other.index<0)return;
        if(from>=0&&other.index>from)other.index--;
        if(dest>=0&&other.index>=dest)other.index++;
        if(dest<0)other.arrange=true;
    }
    void ReconcileTileGrips(){
        if(!CanArrangeHand){ClearTileGrips();return;}
        for(int h=0;h<2;h++){
            var grip=palms[h];
            if(!grip.active)continue;
            if(grip.wall){
                if(!CanReach)grip.active=false;
            }else if(grip.index<0||grip.index>=physics.Count)grip.active=false;
            else if(match.Turn!=Me)grip.arrange=true;
        }
        if(tileHand<0)physics.CancelContact();
    }
}
#endif
