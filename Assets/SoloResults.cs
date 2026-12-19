#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    // The original small confirmation card remains available for declare/cancel.
    Transform fullScore;
    TextMesh resultAmount,resultMethod,resultGain,upperTitle,lowerTitle;
    readonly TextMesh[] yakuText=new TextMesh[5],yakuValue=new TextMesh[5];
    readonly TextMesh[] seatBalance=new TextMesh[4],seatNet=new TextMesh[4];
    readonly Transform[] scoreSlots=new Transform[10],scoreRow=new Transform[4],scoreRules=new Transform[5];
    readonly MeshFilter[] scoreDora=new MeshFilter[10],winningHand=new MeshFilter[24];
    static readonly Color brassInk=new Color(1,.795f,.45f),negativeInk=new Color(1,.6f,.51f);
    int scorePage,scorePages,displaySeat=-1;
    bool displayFu;
    SalonRules displayHand;
    TextMesh ScoreText(Transform parent,float x,float z,Color color){
        var t=TrialText(parent,.014f);
        t.transform.localPosition=new Vector3(x,.004f,z);
        t.color=color;
        return t;
    }
    void SetScoreText(TextMesh t,string text,float size,float width){
        t.text=SoloGameText.Translate(text,language);
        FitTabletLine(t,size,width);
    }
    void MakeScoreSurface(){
        fullScore=ChildOf(sheet,"Score sheet");
        var background=TabletFinish(new Color(.036f,.103f,.11f));
        var panelMat=TabletFinish(new Color(.066f,.172f,.171f));
        var jade=TabletFinish(new Color(.084f,.238f,.209f));
        var rule=TabletFinish(new Color(.20f,.36f,.34f));
        var slots=TabletFinish(new Color(.54f,.61f,.55f));
        Surface(fullScore,"Lacquer",background,new Vector3(0,-.003f,0),.476f,.261f,.006f,.016f);
        Surface(fullScore,"Total",jade,new Vector3(-.153f,.001f,-.003f),.143f,.132f,.002f,.01f);
        Surface(fullScore,"Breakdown",panelMat,new Vector3(.076f,.001f,-.003f),.296f,.132f,.002f,.01f);
        resultAmount=ScoreText(fullScore,-.153f,.026f,brassInk);
        resultMethod=ScoreText(fullScore,-.153f,-.016f,whiteInk);
        resultGain=ScoreText(fullScore,-.153f,-.047f,seaInk);
        upperTitle=ScoreText(fullScore,.172f,.048f,brassInk);
        lowerTitle=ScoreText(fullScore,.172f,-.010f,brassInk);
        for(int i=0;i<10;i++){
            var at=new Vector3(.172f+(i%5-2)*.0185f,.004f,.023f-(i/5)*.058f);
            scoreSlots[i]=LessonMesh(fullScore,"Unused",dashes,slots,at,Vector3.one*.66f);
            scoreDora[i]=LessonTile(fullScore,0,at+Vector3.up*.006f,90,.475f).GetComponent<MeshFilter>();
        }
        for(int i=0;i<winningHand.Length;i++)winningHand[i]=LessonTile(fullScore,0,Vector3.zero,90,.65f).GetComponent<MeshFilter>();
        for(int i=0;i<5;i++){
            yakuText[i]=ScoreText(fullScore,-.061f,0,whiteInk);
            yakuText[i].anchor=TextAnchor.MiddleLeft;
            yakuValue[i]=ScoreText(fullScore,.111f,0,brassInk);
            yakuValue[i].anchor=TextAnchor.MiddleRight;
            scoreRules[i]=Surface(fullScore,"Line",rule,Vector3.zero,.172f,.00065f,.00025f,.00015f);
        }
        for(int i=0;i<4;i++){
            var seat=scoreRow[i]=ChildOf(fullScore,"Balance");
            Surface(seat,"Seat",panelMat,new Vector3(0,.001f,0),.107f,.041f,.002f,.006f);
            seatBalance[i]=ScoreText(seat,0,.0085f,whiteInk);seatNet[i]=ScoreText(seat,0,-.009f,seaInk);
        }
    }
    void ResetScoreSurface(){
        if(!fullScore||!fullScore.gameObject.activeSelf)return;
        fullScore.gameObject.SetActive(false);
        for(int i=0;i<sheet.childCount;i++)if(sheet.GetChild(i)!=fullScore)sheet.GetChild(i).gameObject.SetActive(true);
        sheet.localPosition=new Vector3(0,.104f,-.085f);
        sheet.localRotation=Quaternion.Euler(-24,0,0);
    }
    static string ScoreChange(int n){return n>0?"+"+n:n.ToString();}
    void PaintScoreSurface(){
        int p=scoreSeat;
        if(p<0||p>=match.Seats||!match.Won[p])return;
        if(!fullScore)MakeScoreSurface();
        for(int i=0;i<sheet.childCount;i++)sheet.GetChild(i).gameObject.SetActive(sheet.GetChild(i)==fullScore);
        sheet.localPosition=new Vector3(0,.165f,-.087f);sheet.localRotation=Quaternion.Euler(-35,0,0);
        if(displayHand!=match||displaySeat!=p||displayFu!=showFu){
            scorePage=0;displayHand=match;displaySeat=p;displayFu=showFu;
        }
        bool jp=match.IsRiichi;
        bool natural=jp&&match.WinFan[p]>=13&&match.WinFu[p]==0;
        string unit=match.Style==4?"台":jp?"翻":"番";
        string amount=match.WinFan[p]+" "+unit;
        if(jp&&match.WinFu[p]>0)amount+="  "+match.WinFu[p]+" 符";
        if(natural)amount="役满";
        else if(jp&&match.WinFan[p]>=13)amount="累计役满\n"+amount;
        SetScoreText(resultAmount,amount,amount.Contains("\n")?.019f:.024f,.129f);
        SetScoreText(resultMethod,match.WindMark(p)+(match.SelfDraw[p]?"  自摸":"  荣和"),.017f,.124f);
        int[] net=match.ScoreDelta;
        SetScoreText(resultGain,ScoreChange(net[p]),.018f,.122f);
        SetScoreText(upperTitle,jp?"宝牌":"",.014f,.091f);
        SetScoreText(lowerTitle,jp?"里宝牌":"",.014f,.091f);
        for(int i=0;i<10;i++){
            int j=i%5,face=i<5?match.Indicators[j]:match.Ready[p]?match.UraIndicators[j]:-1;
            bool reveal=jp&&face>=0;
            scoreSlots[i].gameObject.SetActive(jp&&!reveal);
            scoreDora[i].gameObject.SetActive(reveal);
            if(reveal)scoreDora[i].sharedMesh=faces[TileArt(face,((i<5?match.RedIndicators:match.RedUra)&(1<<j))!=0)];
        }
        int n=match.Hands[p].Count,m=match.Melds[p].Count;
        int extra=!match.SelfDraw[p]&&match.WinTile[p]>=0?1:0,total=n+m+extra;
        float pitch=Mathf.Min(.024f,.430f/Mathf.Max(1,total));
        for(int i=0;i<winningHand.Length;i++){
            var t=winningHand[i];t.gameObject.SetActive(i<total);
            if(i>=total)continue;
            int j=i-n-extra;
            int face=j>=0?match.Melds[p][j]:i<n?match.Hands[p][i]:match.WinTile[p];
            bool red=j>=0?match.MeldRed(p,j):i<n?match.HandRed(p,i):match.WinRed(p);
            t.sharedMesh=faces[TileArt(face,red)];
            t.transform.localScale=Vector3.one*pitch*28.8f;
            t.transform.localPosition=new Vector3((i-(total-1)*.5f)*pitch+(j>=0?.005f:0),.011f,.095f);
        }
        string breakdown=showFu?match.FuDetails[p]:match.WinDetails[p];
        string[] parts=(breakdown??"").Split('·');
        scorePages=(parts.Length+4)/5;
        if(scorePage>=scorePages)scorePage=0;
        if(scorePages>1)Key(3,(scorePage+1)+" / "+scorePages+" >");
        int count=Mathf.Min(5,parts.Length-5*scorePage);
        for(int i=0;i<5;i++){
            var a=yakuText[i];var b=yakuValue[i];
            a.text=b.text="";scoreRules[i].gameObject.SetActive(i+1<count);
            if(i>=count)continue;
            string line=parts[i+scorePage*5].Trim();
            int split=line.LastIndexOf(' ');
            bool points=split>0&&split+1<line.Length&&char.IsDigit(line[split+1])&&!line.Contains("进位");
            float z=-.003f+((count-1)*.5f-i)*.022f;
            float dx=jp?0:.051f;
            a.transform.localPosition=new Vector3(-.061f+dx,.004f,z);
            b.transform.localPosition=new Vector3(.111f+dx,.004f,z);
            scoreRules[i].localPosition=new Vector3(.025f+dx,.003f,z-.011f);
            SetScoreText(a,points?line.Substring(0,split):line,.0155f,points?.122f:.17f);
            SetScoreText(b,points?line.Substring(split+1)+" "+(showFu?"符":unit):"",.014f,.046f);
        }
        for(int i=0;i<4;i++){
            scoreRow[i].gameObject.SetActive(i<match.Seats);
            if(i>=match.Seats)continue;
            scoreRow[i].localPosition=new Vector3((i-(match.Seats-1)*.5f)*.114f,0,-.098f);
            seatBalance[i].color=i==p?brassInk:whiteInk;
            seatNet[i].color=net[i]<0?negativeInk:net[i]>0?seaInk:whiteInk;
            SetScoreText(seatBalance[i],match.WindMark(i)+"  "+(match.Scores[i]+(jp?StartingPoints:0)),.0125f,.097f);
            SetScoreText(seatNet[i],ScoreChange(net[i]),.015f,.097f);
        }
    }
}
#endif
