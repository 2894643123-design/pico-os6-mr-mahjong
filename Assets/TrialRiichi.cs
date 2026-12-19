#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;

public partial class NightTable {
    void TrialRiichi(){
        TrialLobby();
        var random=Random.state;
        const int p=1,slot=2;
        for(int style=0;style<2;style++){
            // South has a legal declaration discard which East can pon.
            // Preload two ordinary discards to test a nonzero river index.
            Control(60+style);
            var g=new SalonRules();
            TrialCheck(g.Start(style,style==0?37609:18675)&&g.RiichiDiscard[p]==-1,"riichi reset "+style);
            g.Turn=p;g.Rivers[p].AddRange(new[]{27,33});
            TrialCheck(g.Draw()&&g.Claim(SalonRules.Riichi)&&g.RiichiDiscard[p]==-1,"pending riichi");
            TrialCheck(g.Discard(style==0?4:0)&&g.Phase==SalonRules.ResponsePhase&&
                (g.Options&SalonRules.Pon)!=0&&g.Ready[p]&&g.RiichiDiscard[p]==slot,"declaration marked");
            int face=g.Last;
            BeginBoard(g);TrialRaise();TrialStand();
            var sideways=RiverRotation(p,slot);
            var upright=Facing(p)*Quaternion.Euler(90,0,0);
            var position=RiverAt(p,slot,slot+1);
            TrialCheck(RiverSide(p,slot)&&!RiverSide(p,slot-1)&&!RiverSide(p,slot+1)&&!RiverSide(0,slot)&&
                Mathf.Abs(Quaternion.Angle(upright,sideways)-90)<.1f&&
                Vector3.Dot(sideways*Vector3.forward,upright*Vector3.forward)>.999f,
                "only South's declaration rotates in the felt plane");
            TrialCheck(Vector3.Distance(lastRiverTile[p].localPosition,position)<.0001f&&
                Quaternion.Angle(lastRiverTile[p].localRotation,sideways)<.1f&&
                lastRiverTile[p].GetComponent<MeshFilter>().sharedMesh==faces[TileArt(face,g.RiverRed(p,slot))],
                "visible riichi tile matches declaration");
            if(style==0)TrialShot("RiichiSide",position,27);

            int pon=System.Array.IndexOf(playOps,SalonRules.Pon);
            TrialCheck(pon>=0,"pon button for declaration");Control(pon);
            TrialCheck(meld.Pending&&Vector3.Distance(meldOrigin,position)<.0001f,"pon origin follows sideways tile");
            for(int i=0;i<g.Hands[0].Count;i++)if(meld.SlotFor(i)>=0)TrialPlace(i);
            TrialPlace(-1);
            TrialCheck(!meld.Pending&&g.GroupCode(0,0)==34+face&&g.Rivers[p].Count==slot&&
                g.Ready[p]&&g.RiichiDiscard[p]==slot&&Quaternion.Angle(lastRiverTile[p].localRotation,upright)<.1f,
                "pon leaves the prior tile upright and reserves the vacated slot");
            int discard=g.Suggest();
            TrialCheck(discard>=0&&BeginPalm(1,palmTiles[discard].localPosition,false),"post-pon discard");
            var riverPoint=new Vector3(0,.07f,-.13f);
            DragPalm(1,riverPoint);ReleasePalm(1,riverPoint,false);
            TrialCheck(g.Turn==p&&g.Phase==SalonRules.DrawPhase,"South draws again");
            int replacement=g.Preview;
            turnAt=Time.time-1;HandTick();
            for(int i=0;i<17&&DealerBusy;i++)TickDealer(.045f);
            TrialCheck(dealerCaption==g.WindMark(p)+"家摸切","no second riichi announcement");
            FastDealer();
            TrialCheck(replacement!=face&&g.Rivers[p].Count==slot+1&&g.Rivers[p][slot]==replacement&&
                g.RiichiDiscard[p]==slot&&g.Scores[p]==-1000&&g.Pot==1000&&RiverSide(p,slot)&&
                Vector3.Distance(lastRiverTile[p].localPosition,position)<.0001f&&
                Quaternion.Angle(lastRiverTile[p].localRotation,sideways)<.1f&&
                lastRiverTile[p].GetComponent<MeshFilter>().sharedMesh==faces[TileArt(replacement,g.RiverRed(p,slot))],
                "next discard replaces the called declaration without paying twice");
            TrialLeave();
        }
        Control(60);TrialLobby();
        var local=new SalonRules();
        TrialCheck(local.Start(0,100),"local riichi deal");
        local.Hands[0].Clear();
        local.Hands[0].AddRange(new[]{9,10,11,12,13,14,18,19,20,24,25,26,27});
        local.Rivers[0].AddRange(new[]{1,32,local.Preview,30});
        local.OnReactions=()=>true; // Keep the staged row visible for the spacing check.
        TrialCheck(local.Draw()&&local.Claim(SalonRules.Riichi)&&local.Discard(local.DrawnIndex),"local declaration");
        TrialCheck(local.RiichiDiscard[0]==4&&local.Rivers[0].Count==5&&local.Rivers[0][2]==local.Last,"index, not face");
        local.Rivers[0].AddRange(new[]{local.Last,31});
        BeginBoard(local);TrialRaise();TrialStand();
        TrialCheck(RiverSide(0,4)&&!RiverSide(0,2)&&!RiverSide(0,5)&&
            RiverAt(0,5,7).x-RiverAt(0,4,7).x>.025f&&RiverAt(0,4,7).x-RiverAt(0,3,7).x>.025f&&
            RiverAt(0,6,7)==new Vector3(-2.5f*RiverPitch(7),.00095f+.01116f*RiverScale(7),-.127f),"same-face neighbours and next row");
        TrialShot("Riichi",new Vector3(0,.016f,-.135f),20);
        TrialLeave();
        TrialRiichiCalled();
        Random.state=random;
        Debug.Log("MR_SOLO riichi declaration, pon and sideways replacement passed in 4P and 3P");
    }
    void TrialRiichiCalled(){
        // Complete, unmodified four-player deal. West takes East's white
        // dragon. East's next discard is 4m. Use the actual human input
        // path for declaring, discarding, then throwing straight from the wall.
        var g=new SalonRules();
        TrialCheck(g.Start(0,172579),"local riichi called deal");
        BeginBoard(g);TrialRaise();TrialStand();
        var right=new Vector3(.194f,.06f,rail);
        var river=new Vector3(0,.06f,-.13f);
        TrialCheck(BeginPalm(1,wallPoint,false),"pick riichi draw");
        DragPalm(1,right);ReleasePalm(1,right,false);
        int button=System.Array.IndexOf(playOps,SalonRules.Riichi);
        TrialCheck(button>=0,"riichi button");Control(button);
        int index=g.Suggest();
        TrialCheck(g.Declaring&&index==10&&g.Hands[0][index]==31&&
            BeginPalm(1,palmTiles[index].localPosition,false),"declare white dragon");
        DragPalm(1,river);ReleasePalm(1,river,false);
        TrialCheck(DealerBusy&&g.Ready[0]&&g.Rivers[0].Count==0&&g.GroupCount(2)==1&&
            g.RiichiDiscard[0]==0&&lastRiverTile[0]&&
            Quaternion.Angle(lastRiverTile[0].localRotation,RiverRotation(0,0))<.1f,
            "West takes sideways declaration");
        TrialShot("RiichiTaken",new Vector3(0,.014f,-.078f),21);
        var white=lastRiverTile[0];
        CheckRailOrder(13);
        for(int i=0;i<13;i++)TrialCheck(palmTiles[i]!=white,"called tile detached from hand");
        FastDealer();
        for(int i=0;i<10&&g.Turn!=0&&g.Phase!=SalonRules.EndPhase;i++){
            turnAt=Time.time-1;HandTick();FastDealer();
        }
        TrialCheck(CanReach&&g.Preview==3&&g.Rivers[0].Count==0,"replacement draw after West call");
        TrialCheck(BeginPalm(1,wallPoint,false),"grip new draw");
        DragPalm(1,river);ReleasePalm(1,river,false);
        TrialCheck(g.Rivers[0].Count==1&&g.Rivers[0][0]==3&&g.Pot==1000&&g.Scores[0]==-1000&&
            lastRiverTile[0].GetComponent<MeshFilter>().sharedMesh==faces[3]&&
            Quaternion.Angle(lastRiverTile[0].localRotation,Quaternion.Euler(0,90,0)*Quaternion.Euler(90,0,0))<.1f,
            "local 4m horizontal after white dragon is taken");
        TrialShot("RiichiReplacement",new Vector3(0,.014f,-.078f),21);
        TrialLeave();
        Debug.Log("MR_SOLO West took player's riichi white dragon, next 4m sideways, one deposit passed");
    }
}
#endif
