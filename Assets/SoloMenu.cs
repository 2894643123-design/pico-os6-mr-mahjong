#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
public partial class NightTable {
    bool school,hardBots;
    int schoolGroup=-1,gameLength;
    float lessonStart;
    static readonly string[] lengthNames={"一局战","东风战","半庄战"};
    static readonly string[] departments={"上手操作","基础牌型","听牌练习","进阶规则","特殊牌型"};
    static readonly string[] lessons={"桌面定位","翻起手牌","摸牌出牌","顺刻雀头","国标起和","门清鸣牌","立直宝牌","七对子","国士无双","十三不靠",
        "暗杠","场风自风","两面搭","嵌张搭","边张搭","复合听牌","风牌计翻","三面五面"};
    static readonly int[][] units={
        new[]{0,1,2},new[]{3,10,11},new[]{12,13,14,15,17},new[]{4,5,6,16},new[]{7,8,9}
    };
    Material[] schoolNormal,schoolSelected;
    void ColorLessonKeys(int selected){
        if(schoolNormal==null){
            schoolNormal=keys[1].GetComponent<Renderer>().sharedMaterials;
            schoolSelected=keys[0].GetComponent<Renderer>().sharedMaterials;
        }
        for(int i=0;i<5;i++){
            keys[i].GetComponent<Renderer>().sharedMaterials=i==selected?schoolSelected:schoolNormal;
            labels[i].color=i==selected?new Color(.58f,1,.85f):new Color(1,.88f,.63f);
        }
    }
    void ResetSoloKeys(){
        ResetActionStrip();
        for(int i=0;i<6;i++)MenuButton(i,(i-2.5f)*.087f,"");
        MenuButton(6,-.32f,"");MenuButton(7,.32f,"");
    }
    void SchoolMenu(){
        heading.text=other.text=tip.text=status.text="";
        book.gameObject.SetActive(false);standDock.gameObject.SetActive(false);
        hub.gameObject.SetActive(false);
        startLabel.text="";
        ResetSoloKeys();
        if(schoolGroup<0){
            heading.text="教学";status.text="选择课程";
            for(int i=0;i<departments.Length;i++)MenuButton(i,(i-2.5f)*.087f,departments[i]);
            MenuButton(5,.2175f,"返回");
        }else{
            var row=units[schoolGroup];int n=row.Length;
            float spacing=n==5?.087f:.101f;
            for(int i=0;i<n;i++){
                MenuButton(i,(i-n*.5f)*spacing,lessons[row[i]]);
            }
            MenuButton(5,n*spacing*.5f,"课程");
        }
        ColorLessonKeys(schoolGroup<0?-1:System.Array.IndexOf(units[schoolGroup],lessonId));
    }
    void SchoolAction(int k){
        if(k<0){school=true;schoolGroup=-1;}
        else if(k==5){
            SetLesson(-1);
            if(schoolGroup<0)school=false;
            schoolGroup=-1;
        }else if(k<departments.Length){
            if(schoolGroup<0){schoolGroup=k;k=0;}
            if(k>=units[schoolGroup].Length)return;
            SetLesson(units[schoolGroup][k]);
            lessonStart=Time.unscaledTime;
        }
        ResetSoloKeys();
        if(!school){
            ColorLessonKeys(0);
            labels[0].color=new Color(1,.88f,.63f);
        }
        nextButton=lockInput=Time.unscaledTime+.28f;
        Draw();
    }

    // Players keep their physical seats. Wind, dealer, payments and scores
    // rotate logically, so a new hand never turns the table in the room.
    int StartingPoints{get{return match.Style==1?35000:25000;}}
    bool RepeatDealer{get{return match.Won[match.Dealer]||match.DealerTenpai||match.Dead[0];}}
    int Leader(){
        int best=0;
        for(int p=1;p<match.Seats;p++)if(match.Scores[p]>match.Scores[best])best=p;
        return best;
    }
    bool LastHand{
        get{
            if(!match.Series)return true;
            for(int p=0;p<match.Seats;p++)if(StartingPoints+match.Scores[p]<0)return true;
            bool final=match.Round+1==gameLength&&match.Dealer==match.Seats-1;
            return final&&(!RepeatDealer||(!match.Dead[0]&&Leader()==match.Dealer));
        }
    }
    string RoundTitle(){
        return "东南"[match.Round].ToString()+"一二三四"[match.Dealer]+"局"+(match.Honba>0?" "+match.Honba+"本场":"");
    }
    void NextRound(){DealSeries(match.Series&&!LastHand);}
    void DealSeries(bool carry){
        var next=new SalonRules{ManualOpening=true,RuleOptions=soloOptions[selectedStyle],HardBots=hardBots,Series=selectedStyle<2&&gameLength!=0};
        if(carry){
            next.Dealer=match.Dealer;next.Round=match.Round;
            if(!RepeatDealer&&++next.Dealer==match.Seats){next.Dealer=0;next.Round++;}
            next.Honba=match.Dead[0]?match.Honba:RepeatDealer||match.Winner<0?match.Honba+1:0;
        }
        if(!next.Start(selectedStyle,Random.Range(1,int.MaxValue),decks[selectedStyle])){
            status.text=next.Message;Play(13);return;
        }
        if(carry){next.Pot=match.Pot;System.Array.Copy(match.Scores,next.Scores,4);}
        next.MarkStartingScores();
        dealerSpeed=(next.RuleOptions&1024)!=0?1.65f:1;
        BeginBoard(next);
    }
    void SeriesResult(){
        if(!match.Series||match.Phase!=3)return;
        if(LastHand&&match.Pot>0){match.Scores[Leader()]+=match.Pot;match.Pot=0;}
    }
    string ScoreSummary(){
        if(!match.Series||match.Phase!=3)return "";
        if(!LastHand)return RoundTitle()+(RepeatDealer?"   连庄":"   下一局");
        int place=1;
        for(int p=1;p<match.Seats;p++)if(match.Scores[p]>match.Scores[0])place++;
        return lengthNames[gameLength]+"结束    你是第"+place+"名";
    }
}
#endif
