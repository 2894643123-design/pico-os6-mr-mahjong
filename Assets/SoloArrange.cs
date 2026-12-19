#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    const int SortKey=6;
    bool CanArrangeHand {get{
        return Classic&&!tableSettingsOpen&&standing&&readyRoll&&packet<0&&(!DealerBusy||dealerEnd==DealerEnd.Action)
            &&!match.Won[Me]&&match.Phase!=SalonRules.EndPhase&&!meld.Pending
            &&!exitPending&&!report&&!claimPanel&&physics.Count==match.Hands[Me].Count;
    }}
    bool ChoosingTiles {get{
        return mode==1&&!tableSettingsOpen&&!SoloWater&&v[1]==1&&CanTake()&&n>1;
    }}

    // Only update our rail. Rebuilding the pooled world here would take the
    // other seat's animated tile away from its hand midway through a move.
    void RefreshPlayerRail(){
        var handFaces=match.Hands[Me];
        for(int i=0;i<handFaces.Count;i++)
            palmTiles[i].GetComponent<MeshFilter>().sharedMesh=faces[TileArt(handFaces[i],match.HandRed(Me,i))];
        PoseHand();
    }
    void SortPlayerHand(){
        if(bookOpen||tileHand>=0||wallMoving||endGrip[0]+endGrip[1]!=0||TilesMoving())return;
        if(ChoosingTiles){
            // Keep selections and the original rule IDs. The lock command
            // consumes these same indices, independent of their rail slots.
            int first=(13-n)/2;
            for(int i=0;i<34;i++){
                if(!Marked(i)||slots[i]<0)continue;
                int rank=0,face=v[50+i];
                for(int j=0;j<34;j++)
                    if(Marked(j)&&(v[50+j]<face||v[50+j]==face&&j<i))rank++;
                slots[i]=first+rank;
            }
        }else{
            if(!CanArrangeHand)return;
            var handFaces=match.Hands[Me];
            int count=handFaces.Count,sorted=count;
            bool draw=match.Turn==Me&&match.Phase==SalonRules.DiscardPhase&&match.DrawnIndex>=0;
            if(draw){
                sorted--;
                if(match.DrawnIndex!=sorted)match.Move(match.DrawnIndex,sorted);
            }
            match.SortHand(Me,sorted);
            physics.Reset(count);
            // A 16-tile Taiwanese hand has less room for the draw gap.
            if(draw)physics.Land(count-1,physics.X[count-1]+.011f,0);
            RefreshPlayerRail();
        }
        for(int h=0;h<2;h++){pointKnown[h]=false;sweep[h]=0;}
        nextButton=lockInput=Time.unscaledTime+.19f;
        Debug.Log("MR_SOLO sorted hand");
    }
}
#endif
