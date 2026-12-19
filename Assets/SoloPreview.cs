#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    // A local strip at the left end of the rail. Values are recomputed on a
    // grip change, not on every frame of wrist motion.
    readonly int[] waitValues=new int[34];
    readonly Transform[] waitFaces=new Transform[34];
    readonly TextMesh[] waitLabels=new TextMesh[34];
    Transform waitStrip,waitBack,waitRim,waitSlice,waitDiscard;
    TextMesh waitStripTitle;
    int previewPalm=-1,previewTile=-2,previewValue=-1;
    void MakePreview(){
        waitStrip=ChildOf(field,"Private waits");
        waitStrip.localPosition=new Vector3(-.253f,.116f,-.362f);
        waitStrip.localRotation=Quaternion.Euler(-44,-30,0);
        waitRim=Surface(waitStrip,"Rim",teal,Vector3.zero,.224f,.092f,.002f,.012f);
        waitBack=Surface(waitStrip,"Waits",night,Vector3.up*.001f,.224f,.092f,.0015f,.012f);
        waitSlice=Surface(waitStrip,"Discard",teal,Vector3.zero,.0014f,.092f,.0005f,.0006f);
        waitStripTitle=TrialText(waitStrip,.013f);
        waitStripTitle.color=seaInk;
        waitDiscard=SmallFace(waitStrip,"If discarded");
        waitDiscard.localRotation=Quaternion.Euler(90,0,0);
        waitDiscard.localScale=Vector3.one*.70f;
    }
    void HidePreview(){
        previewPalm=-1;previewTile=-2;previewValue=-1;
        if(waitStrip)waitStrip.gameObject.SetActive(false);
    }
    bool CanPreview(){
        return Classic&&tileHand>=0&&match.Turn==Me&&!DealerBusy&&!tableSettingsOpen&&!bookOpen&&
            packet<0&&standing&&!meld.Pending&&!claimPanel&&!exitPending&&!report&&!match.NeedsSuit&&
            !match.NeedsExchange&&(match.RuleOptions&512)==0&&!match.Won[Me]&&!match.Dead[Me]&&
            (match.Phase==SalonRules.DiscardPhase||match.Phase==SalonRules.DrawPhase);
    }
    void UpdatePreview(){
        if(!CanPreview()){if(previewPalm>=0)HidePreview();return;}
        int h=previewPalm>=0&&palms[previewPalm].active?previewPalm:tileHand;
        if(match.Phase==SalonRules.DrawPhase&&wallMoving)h=palms[0].active&&palms[0].wall?0:1;
        ShowPreview(h);
    }
    void ShowPreview(int h){
        if(!CanPreview())return;
        var grip=palms[h];int index=grip.index;
        if(!grip.active||grip.arrange||index>=match.Hands[Me].Count||
            (grip.wall?match.Phase!=SalonRules.DrawPhase:index<0||!match.CanDiscard(index))){
            HidePreview();return;
        }
        int tile=grip.wall?match.Preview:match.Hands[Me][index];
        if(tile<0){HidePreview();return;}
        if(previewPalm==h&&previewTile==index&&previewValue==tile)return;
        previewPalm=h;previewTile=index;previewValue=tile;
        int count=match.WaitPreview(index,waitValues);
        if(count==0){if(waitStrip)waitStrip.gameObject.SetActive(false);return;}
        if(grip.wall){
            // A loose wall tile has not joined Hands yet. The preview assumes
            // we throw that tile, including furiten across the entire wait.
            if((waitValues[tile]&7)>0)waitValues[tile]--;
            if(match.IsRiichi&&(waitValues[tile]&8)!=0){
                for(int t=0;t<34;t++)if((waitValues[t]&8)!=0)waitValues[t]|=(waitValues[t]&32)==0?144:16;
            }
            if(match.Style==2&&match.Missing[0]>=0&&tile/9!=match.Missing[0]){
                foreach(int face in match.Hands[0])if(face/9==match.Missing[0]){
                    if(waitStrip)waitStrip.gameObject.SetActive(false);return;
                }
            }
        }
        // In Sichuan play continues after a win. Those hands now face up.
        // A ron tile remains in the river and is already counted there.
        if(match.Style==2)for(int p=1;p<match.Seats;p++)if(match.Won[p]){
            foreach(int face in match.Hands[p])if((waitValues[face]&7)>0)waitValues[face]--;
        }
        if(!waitStrip)MakePreview();
        waitStrip.gameObject.SetActive(true);
        int columns=Mathf.Min(count,6),rows=(count+5)/6;
        const float pitch=.049f;
        bool extraLine=false;
        foreach(int value in waitValues)if((value&96)!=0&&(value&144)!=0)extraLine=true;
        float stride=extraLine?.086f:.075f;
        float w=.063f+pitch*columns,depth=.008f+stride*rows;
        float left=-.5f*pitch*columns;
        waitStrip.localScale=Vector3.one*(count<=2?.82f:count<=4?.71f:count<=12?.61f:.53f);
        waitRim.localScale=new Vector3((w+.004f)/.224f,1,(depth+.004f)/.092f);
        waitBack.localScale=new Vector3(w/.224f,1,depth/.092f);
        waitSlice.localPosition=new Vector3(left+.022f,.002f,0);
        waitSlice.localScale=new Vector3(1,1,(depth-.015f)/.092f);
        waitStripTitle.transform.localPosition=new Vector3(left-.004f,.003f,.020f);
        waitStripTitle.text=SoloGameText.Translate("打",language);
        FitTabletLine(waitStripTitle,.013f,.043f);
        waitDiscard.localPosition=new Vector3(left-.004f,.0105f,-.009f);
        bool red=grip.wall?match.WallRed(match.Wall.Next):match.HandRed(Me,index);
        waitDiscard.GetComponent<MeshFilter>().sharedMesh=faces[TileArt(tile,red)];
        int slot=0;
        for(int t=0;t<34;t++){
            int flags=waitValues[t];
            if((flags&8)==0)continue;
            if(!waitFaces[slot]){
                var tileView=waitFaces[slot]=SmallFace(waitStrip,"Wait");
                tileView.localRotation=Quaternion.Euler(90,0,0);
                tileView.localScale=Vector3.one*.75f;
                waitLabels[slot]=TrialText(waitStrip,.013f);
            }
            var face=waitFaces[slot];var label=waitLabels[slot];
            face.gameObject.SetActive(true);label.gameObject.SetActive(true);
            float x=left+.027f+pitch*(.5f+slot%6),z=stride*((rows-1)*.5f-slot/6);
            face.localPosition=new Vector3(x,.011f,z+stride*.5f-.0215f);
            face.GetComponent<MeshFilter>().sharedMesh=faces[t];
            int remain=flags&7;
            string status=(flags&16)!=0?"振听":"";
            if((flags&32)!=0)status+=(status==""?"":"\n")+"无役";
            if((flags&64)!=0)status="不足八番";
            if((flags&128)!=0&&(flags&16)==0)status+=(status==""?"":"\n")+"仅自摸";
            label.transform.localPosition=new Vector3(x,.003f,z-(status==""?.013f:extraLine?.018f:.019f));
            label.text="×"+remain+(status==""?"":"\n"+SoloGameText.Translate(status,language));
            label.color=remain==0?new Color(.70f,.73f,.75f):status==""?seaInk:new Color(1,.73f,.44f);
            FitTabletLine(label,.013f,.046f);
            slot++;
        }
        for(int i=slot;i<34&&waitFaces[i];i++){
            waitFaces[i].gameObject.SetActive(false);waitLabels[i].gameObject.SetActive(false);
        }
    }
}
#endif
