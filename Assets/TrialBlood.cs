#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;

public partial class NightTable {
    void TrialBlood(){
        TrialLobby();
        var oldRandom=Random.state;
        // East completes 456789m 123456s 77s with the first draw. The next
        // two discards are unclaimed. Exercise the actual blood-battle rule
        // transitions, including the winner flags and the active seat count.
        var g=new SalonRules();
        TrialCheck(g.Start(2,17892),"Sichuan self-draw deal");
        Control(62);BeginBoard(g);TrialRaise();TrialStand();
        TrialCheck(BeginPalm(1,wallPoint,false),"Sichuan pick winning tile");
        var railEnd=new Vector3(.19f,.06f,rail);
        DragPalm(1,railEnd);ReleasePalm(1,railEnd,false);
        TrialKey(0,"自摸");Control(0);
        TrialCheck(claimPanel,"confirm Sichuan tsumo");Control(0);
        TrialCheck(g.Won[0]&&g.Winner==0&&g.Turn==1&&g.Phase==SalonRules.DrawPhase&&report,
            "Sichuan winner can watch remaining seats");
        TrialKey(0,"继续");Control(0);
        int left=g.Left;
        turnAt=Time.time-1;HandTick();
        TrialCheck(DealerBusy&&g.Left==left-1&&g.Rivers[1].Count==1,"South playing after East won");
        TrialKey(5,"离桌");

        // Reproduce an index fingertip crossing the top plane in two samples.
        // Neither a pinch nor a trigger can open the prompt in this test.
        var key=keys[5].localPosition;
        tracking.valid[1]=tracking.fingers[1]=true;
        tracking.began[1]=tracking.ended[1]=tracking.pinching[1]=tracking.triggerDown[1]=false;
        lockInput=Time.unscaledTime-1;
        key.y=.082f;
        tracking.points[1]=tracking.indexTips[1]=rack.TransformPoint(key);
        NearSalon(1);
        TrialCheck(!exitPending,"no activation before contact");
        key.y=.034f;
        tracking.points[1]=tracking.indexTips[1]=rack.TransformPoint(key);
        NearSalon(1);
        tracking.valid[1]=tracking.fingers[1]=false;NearSalon(1);
        TrialCheck(exitPending&&DealerBusy,"fingertip opens leave prompt during South's turn");
        TrialKey(0,"取消");TrialKey(5,"确认离桌");
        var motion=dealerAnimation;
        float paused=dealerElapsed;
        for(int i=0;i<4;i++){TickDealer(.045f);HandTick();}
        TrialCheck(exitPending&&motion==dealerAnimation&&dealerElapsed==paused&&g.Left==left-1,
            "leave prompt pauses both dealer clocks");
        Control(0);TickDealer(.045f);
        TrialCheck(!exitPending&&motion==dealerAnimation&&dealerElapsed>paused,
            "cancel resumes the same animation");
        FastDealer();
        TrialCheck(g.Won[0]&&g.Turn==2&&!report&&g.Rivers[1].Count==1,"South finished once");

        turnAt=Time.time-1;HandTick();
        TrialCheck(DealerBusy&&dealerAnimation!=motion&&g.Left==left-2&&g.Rivers[2].Count==1,
            "West starts a new animation");
        TrialKey(5,"离桌");Control(5);
        TrialCheck(exitPending&&DealerBusy,"confirm while West is playing");
        TrialKey(5,"确认离桌");Control(5);
        for(int i=0;i<3;i++)SalonTick();
        TrialCheck(IsMenu&&!DealerBusy&&!exitPending&&!field.gameObject.activeSelf&&
            !readout.gameObject.activeSelf&&nextDrawTile==null&&g.Left==left-2,
            "leaving stops the dealer and clears the playfield");
        Control(60);TrialLobby();
        Random.state=oldRandom;
        Debug.Log("MR_SOLO Sichuan tsumo, fingertip leave, dealer pause, resume and exit passed");
    }
}
#endif
