#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;
public partial class NightTable {
    void CheckRailOrder(int sorted){
        TrialKey(6,"理牌");
        var before=new System.Collections.Generic.List<int>(match.Hands[0]);
        if(match.Turn==0&&match.DrawnIndex>=0)before.RemoveAt(match.DrawnIndex);
        TrialCheck(before.Count==sorted,"expected rack size");
        before.Sort();
        Control(6);
        for(int j=0;j<sorted;j++){
            TrialCheck(match.Hands[0][j]==before[j]&&palmTiles[j].GetComponent<MeshFilter>().sharedMesh==faces[TileArt(before[j],match.HandRed(0,j))],
                "rail sorted mesh "+selectedStyle+"/"+j);
            if(j>0)TrialCheck(physics.X[j]-physics.X[j-1]>.024f,"rail gap");
        }
    }
    void TrialTwoPalms(int seed){
        var g=new SalonRules();
        TrialCheck(g.Start(0,seed),"dual grip fixture");
        BeginBoard(g);TrialRaise();TrialStand();
        var hand=g.Hands[0];
        var oldL=tracking.angles[0];var oldR=tracking.angles[1];
        var up=new Vector3(0,.13f,rail);
        for(int k=0;k<2;k++){
            physics.Reset(hand.Count);PoseHand();lockInput=Time.unscaledTime-1;
            for(int h=0;h<2;h++){
                tracking.valid[h]=tracking.began[h]=true;
                tracking.ended[h]=false;
                tracking.fingers[h]=tracking.pinching[h]=k==0;
                tracking.angles[h]=rack.rotation;
                tracking.points[h]=tracking.indexTips[h]=palmTiles[3+6*h].position;
                NearSalon(h);
                tracking.began[h]=false;
            }
            TrialCheck(HeldPalmIndex(0)==3&&HeldPalmIndex(1)==9,"two simultaneous inputs "+k);
            for(int h=0;h<2;h++){
                tracking.points[h]=rack.TransformPoint(up+Vector3.right*(h==0?-.12f:.12f));
                NearSalon(h);
            }
            for(int h=0;h<2;h++){
                tracking.points[h]=rack.TransformPoint(h==0?-.01f:.01f,.027f,rail);
                NearSalon(h);
            }
            PoseHand();
            TrialCheck(physics.Engagement>.99f&&palmTiles[9].localPosition.x-palmTiles[3].localPosition.x>.024f,
                "two tiles push apart on rail "+k);
            for(int h=0;h<2;h++){
                tracking.valid[h]=tracking.fingers[h]=tracking.pinching[h]=false;
                NearSalon(h);
            }
            TrialCheck(tileHand<0&&hand.Count==13,"both lost grips return "+k);
        }
        physics.Reset(hand.Count);PoseHand();
        TrialCheck(BeginPalm(1,palmTiles[6].localPosition,false),"hold centre for free index push");
        DragPalm(1,up);
        var tip=new Vector3(physics.X[0],.027f,rail);
        Finger(0,tip-Vector3.right*.008f,tip);
        TrialCheck(physics.X[0]<tip.x-.004f&&HeldPalmIndex(1)==6,"free finger pushes during grab");
        ReleasePalm(1,up,true);
        Debug.Log("MR_SOLO simultaneous hands + controllers, contact gap, free index push passed");
        for(int first=0;first<2;first++){
            physics.Reset(hand.Count);PoseHand();
            int[] before=hand.ToArray();
            var a=palmTiles[2].localPosition;var b=palmTiles[10].localPosition;
            tracking.angles[0]=tracking.angles[1]=rack.rotation;
            TrialCheck(BeginPalm(0,a,false)&&!BeginPalm(1,a,false)&&BeginPalm(1,b,false),"different tiles only");
            TrialCheck(HeldPalmIndex(0)==2&&HeldPalmIndex(1)==10,"independent grip indices");
            var q0=palmTiles[2].localRotation;var q1=palmTiles[10].localRotation;
            var turnL=Quaternion.Euler(60,0,0);var turnR=Quaternion.Euler(0,-40,0);
            tracking.angles[0]=rack.rotation*turnL;tracking.angles[1]=rack.rotation*turnR;
            var left=up+Vector3.right*.205f;var right=up-Vector3.right*.205f;
            DragPalm(0,a+Vector3.up*.10f);DragPalm(1,b+Vector3.up*.10f);
            DragPalm(0,left);DragPalm(1,right);PoseHand();
            TrialCheck(Vector3.Distance(palmTiles[2].localPosition,left)<.002f&&
                Vector3.Distance(palmTiles[10].localPosition,right)<.002f&&
                Quaternion.Angle(palmTiles[2].localRotation,turnL*q0)<.2f&&
                Quaternion.Angle(palmTiles[10].localRotation,turnR*q1)<.2f,"dual grip pose and wrist twist");
            ReleasePalm(first,first==0?left:right,false);
            int other=HeldPalmIndex(1-first);
            TrialCheck(HeldPalmIndex(first)==-2&&other>=0&&hand[other]==before[first==0?10:2]&&
                Vector3.Distance(palmTiles[other].localPosition,first==0?right:left)<.002f,"other grip survives reorder "+first);
            ReleasePalm(1-first,first==0?right:left,false);
            TrialCheck(tileHand<0&&hand.Count==13&&physics.Count==13&&hand[0]==before[10]&&hand[12]==before[2],"cross insertion "+first);
            for(int j=0,k=1;j<before.Length;j++)if(j!=2&&j!=10)
                TrialCheck(hand[k++]==before[j],"untouched tiles stay ordered");
        }
        tracking.angles[0]=oldL;tracking.angles[1]=oldR;
        physics.Reset(hand.Count);PoseHand();
        int leftCount=g.Left,draw=g.Preview;
        TrialCheck(BeginPalm(1,wallPoint,false)&&!BeginPalm(0,wallPoint,false)&&
            BeginPalm(0,palmTiles[4].localPosition,false),"wall then hand, no double draw");
        var valid=tracking.valid[1];tracking.valid[1]=false;NearSalon(1);tracking.valid[1]=valid;
        TrialCheck(HeldPalmIndex(1)==-2&&HeldPalmIndex(0)==4&&g.Left==leftCount&&!wallMoving,"only lost hand releases");
        DragPalm(0,up);
        TrialCheck(BeginPalm(1,wallPoint,false)&&HeldPalmIndex(1)==-1,"hand then wall");
        var edge=new Vector3(-.20f,.06f,rail);
        DragPalm(1,edge);ReleasePalm(1,edge,false);
        TrialCheck(HeldPalmIndex(0)==5&&g.DrawnIndex==0&&hand[0]==draw&&hand.Count==14&&g.Left==leftCount-1,
            "left insertion remaps held tile");
        var river=new Vector3(0,.07f,-.13f);
        TrialCheck(BeginPalm(1,palmTiles[0].localPosition,false),"take inserted tile while holding hand");
        DragPalm(0,river+Vector3.right*.05f);DragPalm(1,river);
        ReleasePalm(1,river,false);ReleasePalm(0,river+Vector3.right*.05f,false);
        TrialCheck(g.Rivers[0].Count==1&&g.Rivers[0][0]==draw&&g.Turn==1&&hand.Count==13&&physics.Count==13&&
            HeldPalmIndex(0)==-2&&HeldPalmIndex(1)==-2,"two river releases commit once");
        turnAt=Time.time-1f;HandTick();
        TrialCheck(DealerBusy&&BeginPalm(0,palmTiles[1].localPosition,false)&&BeginPalm(1,palmTiles[9].localPosition,false),
            "two grips during AI animation");
        DragPalm(0,up);DragPalm(1,up+Vector3.right*.10f);TickDealer(.04f);
        TrialCheck(HeldPalmIndex(0)==1&&HeldPalmIndex(1)==9,"dealer preserves dual grip");
        ReleasePalm(0,river,false);ReleasePalm(1,river,false);
        TrialCheck(hand.Count==13&&g.Rivers[0].Count==1&&tileHand<0,"no two-hand discard out of turn");
        TrialLeave();
        Debug.Log("MR_SOLO dual grip, cross insert both orders, tracking loss, wall + rail, single discard and AI passed");
    }
    void TrialArrange(){
        TrialLobby();
        var oldRandom=Random.state;
        bool originalPort=fourPort;
        fourPort=false;
        for(int s=0;s<7;s++){
            Control(60+s);Control(0);TrialRaise();TrialStand();
            int count=physics.Count;
            TrialCheck(match.Move(0,count-1),"permute hand");
            physics.Push(0,-.008f);
            CheckRailOrder(count);
            TrialLeave();
        }
        fourPort=originalPort;
        for(int s=7;s<=8;s++){
            Control(60+s);Control(0);
            for(int i=0;i<4;i++){slots[i]=12-i;ToggleTile(i);}
            var mask=low;
            TrialKey(6,"理牌");Control(6);
            TrialCheck(n==4&&low==mask,"keep four selections");
            for(int i=0;i<4;i++)for(int j=0;j<i;j++)
                TrialCheck(slots[i]!=slots[j]&&(slots[i]-slots[j])*(v[50+i]-v[50+j])>=0,"selection sort");
            TrialLeave();
        }
        Control(60);
        var g=new SalonRules();
        int seed=1;
        for(;seed<=64;seed++){
            if(g.Start(0,seed)&&g.Draw()&&g.Discard(g.DrawnIndex)&&g.Turn==1&&g.Rivers[0].Count==1&&
               g.StepBot()&&g.StepBot()&&g.Phase==0&&g.Turn==2&&g.Rivers[1].Count==1)break;
        }
        TrialCheck(seed<=64&&g.Start(0,seed),"two clean discards");
        TrialTwoPalms(seed);
        BeginBoard(g);TrialRaise();TrialStand();
        TrialInGameSettings();
        var edge=new Vector3(-.19f,.06f,rail);
        var river=new Vector3(0,.07f,-.13f);
        TrialCheck(BeginPalm(1,wallPoint,false),"take draw to left edge");
        DragPalm(1,edge);ReleasePalm(1,edge,false);
        TrialCheck(g.DrawnIndex==0,"draw inserted on left");
        int drawn=g.Drawn;
        CheckRailOrder(13);
        TrialCheck(g.DrawnIndex==13&&g.Hands[0][13]==drawn&&physics.X[13]-physics.X[12]>.027f,"isolated draw");
        TrialCheck(BeginPalm(1,palmTiles[13].localPosition,false),"grip isolated draw");
        DragPalm(1,river);ReleasePalm(1,river,false);
        turnAt=Time.time-1;HandTick();
        TrialCheck(DealerBusy&&!CanReach&&g.Rivers[0].Count==1&&g.Rivers[0][0]==drawn,"bot active");
        TrialInGameSettings();
        TrialKey(5,"离桌");TrialKey(6,"理牌");
        float x=physics.X[0];
        var tip=new Vector3(x,.026f,rail);
        Finger(1,tip-Vector3.right*.008f,tip);
        TrialCheck(physics.X[0]<x-.004f,"finger push during AI turn");
        TickDealer(.04f);
        int face=g.Hands[0][0];
        var end=new Vector3(.19f,.047f,rail);
        TrialCheck(BeginPalm(1,palmTiles[0].localPosition,false)&&arrangingGrip,"pick during bot move");
        // Lift clear before changing slots. Sliding sideways at tile height
        // pushes the other tiles and cannot pass through them.
        DragPalm(1,new Vector3(physics.X[0],.112f,rail));
        DragPalm(1,end);TickDealer(.04f);ReleasePalm(1,end,false);
        TrialCheck(g.Hands[0][12]==face&&DealerBusy,"moved tile during AI animation");
        for(int i=0;i<8;i++)TickDealer(.045f);
        float time=dealerElapsed;
        CheckRailOrder(13);
        TrialCheck(DealerBusy&&dealerElapsed==time,"sort preserves dealer motion");
        TrialShot("Sorting",new Vector3(0,.042f,-.19f),73);
        TrialCheck(BeginPalm(1,palmTiles[1].localPosition,false)&&arrangingGrip,"hold across next turn");
        DragPalm(1,river);FastDealer();
        TrialCheck(tileHand==1&&movingTile==1&&g.Turn==2&&arrangingGrip,"held over transition");
        ReleasePalm(1,river,false);
        TrialCheck(tileHand<0&&!arrangingGrip&&g.Hands[0].Count==13&&g.Rivers[0].Count==1,"no out-of-turn discard");
        TrialLeave();
        Random.state=oldRandom;
        Debug.Log("MR_SOLO sorting, separate draw, opponent-turn push, insert, sorting and hold passed");
    }
}
#endif
