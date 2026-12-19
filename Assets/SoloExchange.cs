#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
using System.Collections.Generic;

// Staging never removes a tile from the rules hand. The same three indices
// drive grip exclusion, the face-down display and the final rules command.
public sealed class SoloExchange {
    readonly int[] slots={-1,-1,-1};
    public int Count{get;private set;}
    public int Mask{get;private set;}
    public int Index(int slot){return slots[slot];}
    public int Slot(int index){
        if(index>=0)for(int i=0;i<3;i++)if(index==slots[i])return i;
        return -1;
    }
    public void Reset(){
        slots[0]=slots[1]=slots[2]=-1;
        Count=Mask=0;
    }
    public bool Place(List<int> hand,int index,int target){
        if(index<0||index>=hand.Count||hand[index]>=27||target<0||target>=3||Count>=3||Slot(index)>=0)return false;
        for(int i=0;i<3;i++)if(slots[i]>=0&&hand[slots[i]]/9!=hand[index]/9)return false;
        if(slots[target]>=0)target=slots[1]<0?1:slots[0]<0?0:2;
        slots[target]=index;
        Mask|=1<<index;Count++;
        return true;
    }
    public void Remove(int index){
        int slot=Slot(index);
        if(slot<0)return;
        slots[slot]=-1;
        Mask&=~(1<<index);Count--;
    }
}

public partial class NightTable {
    readonly SoloExchange exchange=new SoloExchange();
    readonly Transform[] exchangeRims=new Transform[3],suitMarks=new Transform[4],actionFaces=new Transform[6];
    Transform exchangeGuide;
    bool chooseChiPair;
    const float ExchangeZ=-.282f;

    Transform SmallFace(Transform parent,string name){
        var t=ChildOf(parent,name);
        t.gameObject.AddComponent<MeshFilter>();
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=pieces[0].GetComponent<MeshRenderer>().sharedMaterial;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    void MakeOpening(){
        exchangeGuide=ChildOf(field,"Exchange");
        for(int i=0;i<3;i++){
            var rim=exchangeRims[i]=ChildOf(exchangeGuide,"Slot");
            rim.gameObject.AddComponent<MeshFilter>().sharedMesh=dashes;
            rim.gameObject.AddComponent<MeshRenderer>().sharedMaterial=edges[0].GetComponent<Renderer>().sharedMaterial;
            rim.localPosition=ExchangeAt(i)-Vector3.up*.007f;
        }
        for(int i=0;i<4;i++){
            suitMarks[i]=SmallFace(field,"Void suit");
            suitMarks[i].localScale=Vector3.one*.79f;
        }
        for(int i=0;i<6;i++){
            actionFaces[i]=SmallFace(rack,"Action tile");
            actionFaces[i].localRotation=Quaternion.Euler(90,0,0);
            actionFaces[i].localScale=Vector3.one*.55f;
        }
        ClearOpening();
        ResetActionStrip();
    }
    void ClearOpening(){
        exchange.Reset();chooseChiPair=false;
        if(exchangeGuide)exchangeGuide.gameObject.SetActive(false);
        foreach(var suit in suitMarks)if(suit)suit.gameObject.SetActive(false);
        HidePreview();
    }
    void RevealSuits(){
        if(match.Style!=2||match.NeedsSuit||match.NeedsExchange)return;
        for(int p=0;p<match.Seats;p++){
            int suit=match.Missing[p];
            if(suit<0||suit>2)continue;
            var mark=suitMarks[p];
            mark.GetComponent<MeshFilter>().sharedMesh=faces[9*suit];
            mark.gameObject.SetActive(true);
        }
        TurnSuits();
    }
    void TurnSuits(){
        if(match.Style!=2||!suitMarks[0].gameObject.activeSelf)return;
        float angle=Time.time*42f;
        for(int p=0;p<match.Seats;p++){
            var r=Facing(p);
            suitMarks[p].localPosition=r*new Vector3(.273f,.055f+.004f*Mathf.Sin(Time.time*2.3f+p),rail);
            suitMarks[p].localRotation=r*Quaternion.Euler(0,angle,0)*Quaternion.Euler(24,0,0);
        }
    }
    static Vector3 ExchangeAt(int slot){return new Vector3((slot-1)*.033f,.0096f,ExchangeZ);}
    static bool OverExchange(Vector3 p){
        return Mathf.Abs(p.x)<.069f&&Mathf.Abs(p.z-ExchangeZ)<.028f&&p.y>-.034f&&p.y<.158f;
    }
    bool PickExchange(int h,Vector3 p){
        if(!OverExchange(p)||p.y>.100f)return false;
        int slot=Mathf.Clamp(Mathf.RoundToInt(p.x/.033f)+1,0,2);
        int i=exchange.Index(slot);
        if(i<0||GripForTile(i)!=null||Mathf.Abs(ExchangeAt(slot).x-p.x)>.020f)return false;
        PickSolo(h,p,palmTiles[i].localRotation,i);
        return true;
    }
    void DropExchange(int index,Vector3 p,bool lost){
        physics.CancelContact();
        bool invalid=false;
        if(!lost){
            if(exchange.Slot(index)>=0){
                if(Mathf.Abs(p.z-rail)<.027f&&Mathf.Abs(p.x)<.25f&&p.y<.19f&&p.y>-.035f){
                    exchange.Remove(index);Tap(rack.TransformPoint(p),7,.36f);
                }
            }else if(OverExchange(p)){
                int slot=Mathf.Clamp(Mathf.RoundToInt(p.x/.033f)+1,0,2);
                if(exchange.Place(match.Hands[0],index,slot))Tap(rack.TransformPoint(ExchangeAt(exchange.Slot(index))),8,.44f);
                else invalid=true;
            }
        }
        PoseHand();ClassicButtons();
        if(invalid)callout.text=exchange.Count==3?"已放三张 · 可拿回手牌":"请放同一花色的三张牌";
    }
    void OpeningKeys(){
        if(exchange.Count==0&&CanArrangeHand)MenuButton(SortKey,-.321f,"理牌");
        if(match.NeedsExchange){
            exchangeGuide.gameObject.SetActive(true);
            for(int j=0;j<3;j++)exchangeRims[j].gameObject.SetActive(exchange.Index(j)<0||GripForTile(exchange.Index(j))!=null);
            callout.text=exchange.Count==3?"确认换牌 · 可拿回手牌":"换三张 · 同花色扣入虚线框    "+exchange.Count+" / 3";
            if(exchange.Count==3)Key(0,"确认");
            if(exchange.Count>0)Key(1,"重选");
            PackActions();
            return;
        }
        string direction=match.ExchangeDirection==1?"已交下家":match.ExchangeDirection==2?"已交对家":match.ExchangeDirection==3?"已交上家":"";
        callout.text=(direction.Length==0?"":direction+"    ")+"定缺 · 选择不留的花色";
        for(int i=0;i<3;i++)Key(i,"缺"+"万筒条"[i]);
        PackActions(.082f);
        for(int i=0;i<3;i++){
            ActionFace(i,i,i*9,-.023f);
            labels[i].transform.localPosition+=Vector3.right*.011f;
            labels[i].transform.localScale=new Vector3(.60f,.92f,1);
        }
    }
    void OpeningAction(int k){
        if(tileHand>=0||!standing||!readyRoll||DealerBusy||tableSettingsOpen)return;
        if(match.NeedsExchange){
            if(k==1){exchange.Reset();PoseHand();ClassicButtons();return;}
            if(k!=0||exchange.Count!=3||!match.ExchangeThree(exchange.Mask))return;
            exchange.Reset();physics.Reset(match.Hands[0].Count);
            Debug.Log("MR_SOLO exchanged three");
        }else if(!match.NeedsSuit||!match.ChooseSuit(k))return;
        Play(8);Changed();RevealSuits();
    }

    // Keys are 82 mm wide. Shrink their hit regions by the same ratio and
    // centre only the visible actions. Leave, sort and settings stay fixed.
    void ResetActionStrip(){
        foreach(var icon in actionFaces)if(icon)icon.gameObject.SetActive(false);
        if(exchangeGuide)exchangeGuide.gameObject.SetActive(false);
        for(int i=0;i<5;i++){
            float x=(i-2.5f)*.087f;
            keys[i].localPosition=new Vector3(x,.025f,-.423f);
            labels[i].transform.localPosition=new Vector3(x,.033f,-.423f);
            keys[i].localScale=labels[i].transform.localScale=Vector3.one;
        }
    }
    void PackActions(float pitch=.066f){
        int n=0;
        for(int i=0;i<5;i++)if(keys[i].gameObject.activeSelf)n++;
        float width=(pitch-.005f)/.082f,x=(1-n)*pitch*.5f;
        for(int i=0;i<5;i++)if(keys[i].gameObject.activeSelf){
            keys[i].localPosition=new Vector3(x,.025f,-.423f);
            keys[i].localScale=new Vector3(width,1,1);
            labels[i].transform.localPosition=new Vector3(x,.033f,-.423f);
            labels[i].transform.localScale=new Vector3(width,.97f,1);
            x+=pitch;
        }
    }
    void ActionFace(int index,int key,int value,float offset){
        var icon=actionFaces[index];
        icon.gameObject.SetActive(true);
        icon.GetComponent<MeshFilter>().sharedMesh=faces[value];
        icon.localPosition=keys[key].localPosition+new Vector3(offset,.013f,0);
    }
    void PairKeys(){
        Key(0,"取消");
        int count=meld.ChoiceCount;
        for(int i=0;i<count;i++)Key(i+1," ");
        PackActions();
        for(int i=0;i<count;i++){
            int start=meld.ChoiceFace(i),index=0;
            for(int face=start;face<start+3;face++){
                if(face==match.Last)continue;
                bool red=false,normal=false;
                for(int t=0;t<match.Hands[0].Count;t++)if(match.Hands[0][t]==face){
                    if(match.HandRed(0,t))red=true;else normal=true;
                }
                ActionFace(2*i+index,i+1,TileArt(face,red&&!normal),index==0?-.011f:.011f);
                index++;
            }
        }
        callout.text="吃 · 选择要用的两张牌";
    }
    void ChooseMeld(int k){
        if(tileHand>=0)return;
        if(k==0){chooseChiPair=false;meld.Cancel();}
        else if(chooseChiPair){
            if(k<1||k>meld.ChoiceCount)return;
            for(int i=0;i<meld.ChoiceCount&&meld.ChoiceIndex!=k-1;i++)meld.NextChoice();
            chooseChiPair=false;
        }else if(k==1&&meld.CanCycle){
            if(meld.Operation==SalonRules.Chi){
                // Returning to the selector must release previously staged tiles.
                meld.NextChoice();chooseChiPair=true;
            }else meld.NextChoice();
        }
        LayoutHand();ClassicButtons();
    }
}
#endif
