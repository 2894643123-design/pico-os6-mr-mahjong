#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    const float WindLessonLength=24f,WindScoreLength=20f;
    Transform windSchool,windDial,windPoints,windDealer;
    readonly Transform[] windSeats=new Transform[4],windSet=new Transform[3];
    readonly MeshFilter[] windFaces=new MeshFilter[3];
    TextMesh windHand,windRound,windSelf,windOwner,windTotal;
    readonly TextMesh[] windParts=new TextMesh[2];

    static readonly string[][] windTurns={
        new[]{"东一局","东二局","东三局","东四局","南一局"},
        new[]{"East 1","East 2","East 3","East 4","South 1"},
        new[]{"東一局","東二局","東三局","東四局","南一局"}
    };
    static readonly string[][] windRounds={
        new[]{"场风  东","场风  南"},new[]{"Round  East","Round  South"},
        new[]{"場風  東","場風  南"}
    };
    static readonly string[][] windPlayers={
        new[]{"你的自风  东","你的自风  南","你的自风  西","你的自风  北"},
        new[]{"Your seat  East","Your seat  South","Your seat  West","Your seat  North"},
        new[]{"自風  東","自風  南","自風  西","自風  北"}
    };
    static readonly string[][] windHints={
        new[]{
            "四人同在东场，场风都是东","你坐下方，庄家的自风是东",
            "换庄，东家移到右手边","你没换座，自风变成北",
            "东场继续，场风还是东","东风战只打东场",
            "半庄接着打南场","南一局，场风南、自风东"
        },
        new[]{
            "All four share the East round","You start as East, the dealer",
            "The deal passes to your right","You stay put. Your wind is North",
            "The round wind stays East","East-only ends after this round",
            "A hanchan continues into South","South round, your seat is East"
        },
        new[]{
            "東場では全員の場風が東","手前があなた。親の自風は東",
            "親が右隣に移ります","席はそのままで自風が北に",
            "東場の間は場風が東のまま","東風戦は東場で終了",
            "半荘戦なら南場へ","南一局。場風は南、自風は東"
        }
    };
    static readonly string[][] windScoreHints={
        new[]{
            "东场坐北，东刻是场风刻","场风刻加 1 翻",
            "同一局，换成三张北","北是自风，北刻加 1 翻",
            "再看东场坐东的例子","双东刻，场风和自风各 1 翻",
            "只有两张东，算雀头","双东雀头加 4 符，役牌 0 翻"
        },
        new[]{
            "East round, North seat","East triplet earns 1 han",
            "Now try a North triplet","North is your seat wind. 1 han",
            "East round and East seat","Double East earns 2 han",
            "Two East tiles form a pair","Double East pair adds 4 fu, 0 han"
        },
        new[]{
            "東場の北家で東を3枚","場風の刻子で1翻",
            "同じ局で北を3枚にすると","自風の刻子で1翻",
            "次は東場の親で東を3枚","ダブ東の刻子は場風と自風で2翻",
            "東が2枚なら雀頭です","ダブ東の雀頭は4符、役牌は0翻"
        }
    };
    static readonly string[][] windScoreValues={
        new[]{"场风 +1","自风 +1","1 翻","2 翻","0 翻  +4 符","庄"},
        new[]{"Round +1","Seat +1","1 han","2 han","0 han  +4 fu","Dealer"},
        new[]{"場風 +1","自風 +1","1翻","2翻","0翻  +4符","親"}
    };

    TextMesh WindText(Transform parent,float x,float y,float z,Color color){
        var label=TrialText(parent,.016f);
        label.transform.localPosition=new Vector3(x,y,z);
        label.color=color;
        return label;
    }
    void WindWrite(TextMesh label,string text,float height,float width){
        if(label.text==text)return;
        label.text=text;
        if(text.Length>0)FitTabletLine(label,height,width);
    }
    void MakeWindSchool(){
        windSchool=ChildOf(lessonRoot,"Seat winds");
        windSchool.localPosition=new Vector3(0,0,-.16f);
        var gold=marker.GetChild(0).GetComponent<Renderer>().sharedMaterial;
        var mintInk=new Color(.59f,1f,.84f);
        var goldInk=new Color(1,.83f,.49f);
        // Use the same shallow cylinder as the counter's red dot. A fixed
        // ellipse marks the four places. Only the wind tiles change seats.
        var disc=resultDot.GetComponent<MeshFilter>().sharedMesh;
        LessonMesh(windSchool,"Brass ring",disc,trim,new Vector3(0,.0035f,0),new Vector3(.463f,.001f,.253f));
        LessonMesh(windSchool,"Felt",disc,inset,new Vector3(0,.005f,0),new Vector3(.457f,.001f,.247f));
        for(int i=0;i<4;i++){
            var pos=WindOrbit(i);
            pos.y=.0075f;
            LessonMesh(windSchool,"Seat",disc,i==0?gold:trim,pos,new Vector3(.082f,.0015f,.082f));
            pos.y=.010f;
            LessonMesh(windSchool,"Seat well",disc,highlight,pos,new Vector3(.076f,.0014f,.076f));
            windSeats[i]=LessonTile(windSchool,27+i,pos,62,1.02f);
        }
        windDealer=ChildOf(windSchool,"Dealer button");
        LessonStrip(windDealer,highlight,0,0,0,.074f,.005f,.030f);
        LessonStrip(windDealer,gold,0,.003f,-.014f,.071f,.001f,.0015f);
        windOwner=WindText(windDealer,0,.004f,.0005f,goldInk);
        windSelf=WindText(windSchool,0,.008f,-.183f,mintInk);
        windRound=WindText(windSchool,0,.010f,.057f,goldInk);
        windDial=ChildOf(windSchool,"Round number");
        windHand=WindText(windDial,0,.011f,-.004f,Color.white);
        LessonStrip(windDial,trim,0,.008f,-.050f,.114f,.001f,.0018f);
        windPoints=ChildOf(windSchool,"Wind yaku");
        for(int i=0;i<3;i++){
            windSet[i]=LessonTile(windPoints,27,Vector3.zero,63,.92f);
            windFaces[i]=windSet[i].GetComponent<MeshFilter>();
        }
        windParts[0]=WindText(windPoints,-.115f,.011f,0,goldInk);
        windParts[1]=WindText(windPoints,.115f,.011f,0,mintInk);
        windTotal=WindText(windPoints,0,.011f,-.058f,Color.white);
        windSchool.gameObject.SetActive(false);
    }
    static Vector3 WindOrbit(float quarter){
        float rad=quarter*(.5f*Mathf.PI);
        return new Vector3(.23f*Mathf.Sin(rad),.032f,-.125f*Mathf.Cos(rad));
    }
    void WindSeats(float steps,int round){
        // From the player's viewpoint South starts on the right. Advancing
        // the dealer one seat moves North into the player's fixed place.
        float lift=.033f*Mathf.Abs(Mathf.Sin(Mathf.PI*steps));
        for(int i=0;i<4;i++){
            var tile=windSeats[i];
            tile.localPosition=WindOrbit(steps+i)+Vector3.up*lift;
            tile.localRotation=Quaternion.Euler(62+lift*365,0,0);
        }
        int step=Mathf.RoundToInt(steps);
        int seat=(4-step%4)%4;
        // The brass dealer button travels just outside the orbit, offset
        // to one side to keep the bottom player's name visible.
        var p=WindOrbit(steps);
        float a=steps*(Mathf.PI*.5f);
        windDealer.localPosition=new Vector3(p.x+.089f*Mathf.Cos(a),.015f+lift,p.z+.086f*Mathf.Sin(a));
        WindWrite(windOwner,windScoreValues[language][5],.0155f,.068f);
        WindWrite(windSelf,windPlayers[language][seat],.022f,.209f);
        WindWrite(windRound,windRounds[language][round],.020f,.174f);
        WindWrite(windHand,windTurns[language][step],.036f,.196f);
    }
    string WindExample(float t,bool score){
        windDial.gameObject.SetActive(!score);
        windPoints.gameObject.SetActive(score);
        if(!score){
            t=Mathf.Repeat(t,WindLessonLength);
            // One full rotation, including East 3 and East 4: the South
            // round never starts immediately after the second deal.
            float turn=LessonEase(t,5.4f,6.8f)+LessonEase(t,10.8f,12f)+
                LessonEase(t,13.2f,14.4f)+LessonEase(t,17.9f,19.3f);
            WindSeats(turn,turn>=3.5f?1:0);
            int cue=t<2.8f?0:t<5.4f?1:t<7.6f?2:t<10.8f?3:t<14.4f?4:t<17.9f?5:t<20.5f?6:7;
            return windHints[language][cue];
        }
        t=Mathf.Repeat(t,WindScoreLength);
        int stage=Mathf.Min(3,(int)(t/5));
        float u=t-5*stage;
        WindSeats(1-LessonEase(t,10f,11.15f),0);
        int face=stage==1?30:27;
        bool pair=stage==3;
        int count=pair?2:3;
        float reveal=LessonEase(u,1.2f,2.05f)-LessonEase(u,4.53f,5);
        for(int i=0;i<3;i++){
            var tile=windSet[i];
            tile.gameObject.SetActive(i<count);
            if(i>=count)continue;
            if(windFaces[i].sharedMesh!=faces[face])windFaces[i].sharedMesh=faces[face];
            float enter=LessonEase(u,.09f+i*.29f,.78f+i*.29f);
            float exit=LessonEase(u,4.56f,5);
            float x=(i-(count-1)*.5f)*.033f;
            tile.localPosition=new Vector3(x,.026f+.027f*Mathf.Sin(enter*Mathf.PI),.04f*(1-enter));
            tile.localRotation=Quaternion.Euler(Mathf.Lerp(-90,63,enter),0,0);
            tile.localScale=Vector3.one*(.92f*enter*(1-exit));
        }
        var values=windScoreValues[language];
        WindWrite(windParts[0],!pair&&face==27?values[0]:"",.017f,.102f);
        WindWrite(windParts[1],!pair&&(stage==1||stage==2)?values[1]:"",.017f,.102f);
        WindWrite(windTotal,values[pair?4:stage==2?3:2],.024f,.165f);
        foreach(var label in windParts)label.transform.localScale=Vector3.one*reveal;
        windTotal.transform.localScale=Vector3.one*reveal;
        return windScoreHints[language][2*stage+(u<2.12f?0:1)];
    }
}
#endif
