#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    // A route lists the groups BEFORE the draw. '?' reserves the exact spot
    // that the incoming tile occupies. Repeated draws may complete different
    // groups, so routes and the list of distinct winning tiles are separate.
    sealed class WaitRoute {
        public readonly int[] slots=new int[14],groups=new int[14];
        public readonly string[] explanation;
        public readonly int face,option;
        public WaitRoute(WaitStudy example,int suit,string definition,System.Collections.Generic.List<int> outs){
            string[] parts=definition.Split('|');
            face=StudyFace(parts[0][0],suit);
            if(!outs.Contains(face))outs.Add(face);
            option=outs.IndexOf(face);
            explanation=new[]{parts[2],parts[3],parts[4]};
            int next=example.fixedCount,group=(next+2)/3;
            for(int i=0;i<14;i++){
                slots[i]=i<next?i:-1;
                if(i<next)groups[i]=i/3;
            }
            foreach(char c in parts[1]){
                if(c==' '){group++;continue;}
                int src=13;
                if(c!='?'){
                    int tile=StudyFace(c,suit);
                    src=example.fixedCount;
                    while(src<13&&(slots[src]!=-1||example.hand[src]!=tile))src++;
                    if(src>=13)throw new System.InvalidOperationException("Invalid tile in "+definition);
                }
                if(slots[src]!=-1)throw new System.InvalidOperationException("Duplicate tile in "+definition);
                slots[src]=next++;groups[src]=group;
            }
            if(next!=14||group!=4)throw new System.InvalidOperationException("Incomplete hand "+definition);
        }
    }
    static int StudyFace(char c,int suit){return c=='W'?29:suit*9+c-'1';}
    sealed class WaitStudy {
        public readonly int[] hand=new int[13],waits,groups=new int[13];
        public readonly WaitRoute[] routes;
        public readonly string[] hints;
        public readonly int fixedCount;
        public readonly float duration;
        public WaitStudy(int[] fixedTiles,int suit,string shape,float seconds,string intro,params string[] ways){
            fixedCount=fixedTiles.Length;duration=seconds;hints=intro.Split('|');
            for(int i=0;i<13;i++){
                hand[i]=i<fixedCount?fixedTiles[i]:StudyFace(shape[i-fixedCount],suit);
                groups[i]=i<fixedCount?i/3:(fixedCount+2)/3;
            }
            var outs=new System.Collections.Generic.List<int>();
            routes=new WaitRoute[ways.Length];
            for(int i=0;i<ways.Length;i++)routes[i]=new WaitRoute(this,suit,ways[i],outs);
            waits=outs.ToArray();
        }
    }
    static readonly WaitStudy[] waitStudies={
        new WaitStudy(new[]{9,10,11, 23,24,25, 33,33,33, 28,28},0,"34",12,
            "三四万，两边都能接|3-4 characters can grow either way|三四萬は両側に伸ばせる",
            "2|?34|左接二万，组成二三四万|Add a 2 on the left to make 234|左に二萬を足して二三四萬",
            "5|34?|右接五万，组成三四五万|Add a 5 on the right to make 345|右に五萬を足して三四五萬"),
        new WaitStudy(new[]{0,1,2, 12,12,12, 15,16,17, 32,32},2,"67",12,
            "六七条，五条或八条都能接|6-7 bamboo takes a 5 or 8|六七索は五索と八索の両面待ち",
            "5|?67|左接五条，组成五六七条|Add a 5 on the left to make 567|左に五索を足して五六七索",
            "8|67?|右接八条，组成六七八条|Add an 8 on the right to make 678|右に八索を足して六七八索"),
        new WaitStudy(new[]{1,2,3, 18,19,20, 27,27,27, 31,31},1,"57",9,
            "五七筒中间缺一张，只听六筒|Only a 6 fills the gap in 5-7 dots|五七筒の間は六筒だけ",
            "6|5?7|六筒填进中间，嵌张成顺|6 fills the gap to make 567|六筒で嵌張が順子になる"),
        new WaitStudy(new[]{9,9,9, 15,16,17, 20,21,22, 29,29},0,"24",9,
            "二四万隔一张，只听三万|Only 3 fills the gap in 2-4|二四萬の嵌張待ちは三萬だけ",
            "3|2?4|三万填进中间，嵌张成顺|3 fills the gap to make 234|三萬で嵌張が順子になる"),
        new WaitStudy(new[]{5,6,7, 11,12,13, 32,32,32, 27,27},2,"12",9,
            "一二条，左边没有零，只能接三条|1-2 bamboo has no zero. Only 3 fits|一二索の辺張待ちは三索だけ",
            "3|12?|补上三条，边张成顺|Add a 3 to complete the run|三索を足すと順子になる"),
        new WaitStudy(new[]{1,1,1, 3,4,5, 18,19,20, 30,30},1,"89",9,
            "八九筒，右边没有十，只能接七筒|8-9 dots has no ten. Only 7 fits|八九筒の辺張待ちは七筒だけ",
            "7|?89|补上七筒，边张成顺|Add a 7 to complete the run|七筒を足すと順子になる"),
        new WaitStudy(new[]{10,11,12, 22,23,24, 31,31,31},0,"1234",18,
            "一二三四万，四个面子够了，还缺雀头|1234 can make a run but needs a pair|一二三四萬。面子は足りて雀頭がない",
            "1|?1 234|先取二三四，剩一万单钓一万|Set 234 aside. Pair the lone 1|二三四を抜くと一萬の単騎待ち",
            "4|123 4?|换成一二三，剩四万单钓四万|Set 123 aside. Pair the lone 4|一二三を抜くと四萬の単騎待ち"),
        new WaitStudy(new[]{9,10,11, 24,25,26},0,"23444WW",34,
            "四万拆成对子或刻子，听张会变|Try using the 4s as a pair or a triplet|四萬を対子と刻子に分けて考える",
            "1|?23 444 WW|四万作刻，西作雀头，二三听一四|Keep 444 and WW. 23 waits on 1 or 4|四萬を刻子、西を雀頭。二三で一・四萬",
            "4|23? 444 WW|两面进四万，二三补成二三四|A 4 also completes the run with 23|両面の四萬で二三四が完成",
            "4|234 44? WW|拆出二三四，四四和西西对倒|Set 234 aside. Both 44 and WW can grow|二三四を抜いて四萬と西の双碰待ち",
            "W|234 44 WW?|西成刻，四万这对就做雀头|West makes a triplet. Keep 44 as the pair|西が刻子になると四萬が雀頭"),
        new WaitStudy(new[]{0,1,2, 18,18,18, 29,29},1,"23456",22,
            "雀头已定，五连张还差两个顺子|Pair fixed. Split this run into two|雀頭は確定。五連形を二つの順子に",
            "1|?23 456|取四五六，剩二三听一四|Keep 456. The 23 waits on 1 or 4|四五六を抜くと二三の一・四筒待ち",
            "4|234 ?56|取二三四，剩五六听四七|Keep 234. The 56 waits on 4 or 7|二三四を抜くと五六の四・七筒待ち",
            "7|234 56?|四筒只算一次，合听一、四、七筒|Count 4 once. Waits are 1, 4 and 7|四筒は一度だけ数え、一・四・七筒待ち"),
        new WaitStudy(new[]{9,10,11, 33,33,33},2,"2223456",38,
            "二条能作刻子，也能拆成对子|Keep the 2s as a triplet or a pair|二索の刻子を対子にほぐせる",
            "1|22 ?23 456|二条作雀头，取四五六，二三听一四|Pair 22. Keep 456. 23 takes 1 or 4|二索が雀頭。四五六を抜き一・四索待ち",
            "4|22 234 ?56|二条作雀头，取二三四，五六听四七|Pair 22. Keep 234. 56 takes 4 or 7|二索が雀頭。二三四を抜き四・七索待ち",
            "7|22 234 56?|雀头不变，五六接七条也成顺|Keep the pair. 56 also takes a 7|雀頭はそのまま、五六に七索も入る",
            "3|222 3? 456|二条作刻，取四五六，单钓三条|Keep 222 and 456. Pair the lone 3|二索が刻子。四五六を抜き三索単騎",
            "6|222 345 6?|二条作刻，取三四五，单钓六条|Keep 222 and 345. Pair the lone 6|二索が刻子。三四五を抜き六索単騎")
    };
    static readonly int[] firstStudy={0,2,4,6,8},lastStudy={2,4,6,8,10};
    Transform waitRoot,studyDraw;
    MeshFilter studyDrawFace;
    TextMesh waitTitle,waitResult,waitCount;
    readonly Transform[] studyTiles=new Transform[13],studyGold=new Transform[14],studyOuts=new Transform[5];
    readonly MeshFilter[] studyFaces=new MeshFilter[13],studyOptions=new MeshFilter[5];
    int shownStudy=-1,shownAnswer=-1,studyLang=-1;
    TextMesh WaitLabel(float x,float z,float size,Color color){
        var label=TrialText(waitRoot,size);
        label.transform.localPosition=new Vector3(x,.010f,z);
        label.color=color;return label;
    }
    void MakeWaitSchool(){
        waitRoot=ChildOf(lessonRoot,"Wait practice");
        var gold=marker.GetChild(0).GetComponent<Renderer>().sharedMaterial;
        for(int i=0;i<14;i++){
            if(i<13){
                studyTiles[i]=LessonTile(waitRoot,0,Vector3.zero,63,.90f);
                studyFaces[i]=studyTiles[i].GetComponent<MeshFilter>();
            }
            studyGold[i]=LessonStrip(waitRoot,gold,0,.004f,0,.026f,.0014f,.003f);
        }
        for(int i=0;i<5;i++){
            studyOuts[i]=LessonTile(waitRoot,0,Vector3.zero,60,.97f);
            studyOptions[i]=studyOuts[i].GetComponent<MeshFilter>();
        }
        studyDraw=LessonTile(waitRoot,0,Vector3.zero,63,.90f);
        studyDrawFace=studyDraw.GetComponent<MeshFilter>();
        waitTitle=WaitLabel(-.153f,-.079f,.020f,seaInk);
        waitCount=WaitLabel(.153f,-.079f,.017f,whiteInk);
        waitResult=WaitLabel(0,-.162f,.023f,whiteInk);
    }
    static float StudyX(int slot,int group,int count,int last){
        return (slot-(count-1)*.5f)*.0312f+(group-last*.5f)*.015f;
    }
    static string FaceLabel(int face,int lang){
        if(face==29)return lang==0?"西风":lang==1?"West":"西";
        int n=face%9;
        if(lang==1)return (n+1)+(face<9?" Characters":face<18?" Dots":" Bamboo");
        return "一二三四五六七八九"[n].ToString()+(lang==0?"万筒条":"萬筒索")[face/9];
    }
    string WaitExample(float t){
        int category=lessonId==17?4:lessonId-12,start=firstStudy[category],end=lastStudy[category];
        int no=start;
        while(no<end-1&&t>=waitStudies[no].duration){t-=waitStudies[no].duration;no++;}
        var example=waitStudies[no];
        int n=example.waits.Length;
        bool complex=category>=3;
        float finish=complex?3.6f:0;
        float step=(example.duration-3.4f-finish)/example.routes.Length;
        float cursor=Mathf.Max(0,t-3.4f);
        int a=Mathf.Min(example.routes.Length-1,(int)(cursor/step));
        var route=example.routes[a];
        bool summary=complex&&t>=example.duration-finish;
        float phase=Mathf.Clamp01(cursor/step-a);
        float spread=LessonEase(phase,0,.135f)-LessonEase(phase,.885f,1);
        float insert=LessonEase(phase,complex?.38f:.15f,complex?.56f:.36f)-LessonEase(phase,.79f,.92f);
        float display=LessonEase(t,.10f,.45f)*(1-LessonEase(t,example.duration-.3f,example.duration));
        if(shownStudy!=no||language!=studyLang){
            shownStudy=no;shownAnswer=-2;studyLang=language;
            waitTitle.text=language==1?"Waits":language==2?"待ち牌":"听张";
            waitCount.text=(no-start+1)+"  /  "+(end-start);
            for(int i=0;i<13;i++)studyFaces[i].sharedMesh=faces[example.hand[i]];
            for(int i=0;i<5;i++){
                studyOuts[i].gameObject.SetActive(i<n);
                if(i<n)studyOptions[i].sharedMesh=faces[example.waits[i]];
            }
        }
        int answer=summary?-3:t<3.4f?-1:a;
        if(answer!=shownAnswer){
            shownAnswer=answer;
            if(answer==-1){
                waitResult.text=example.fixedCount==11?(language==0?"三组面子   一对雀头   一组搭子":language==1?"3 sets   +   1 pair   +   1 partial set":"三面子   一雀頭   一搭子"):
                    language==0?"试着重新拆牌":language==1?"Try grouping these tiles again":"面子を組み直してみよう";
            }else if(summary){
                string result="";
                foreach(int face in example.waits)result+=(result==""?"":"  ·  ")+FaceLabel(face,language);
                waitResult.text=result;
            }else{
                string draw=FaceLabel(route.face,language);
                waitResult.text=(language==0?"补入  ":language==1?"Add  ":"ツモ  ")+draw;
                studyDrawFace.sharedMesh=faces[route.face];
            }
            FitTabletLine(waitResult,.0215f,.407f);
        }
        int last=example.groups[12];
        float split=LessonEase(t,.43f,1.39f);
        var source=new Vector3((route.option-(n-1)*.5f)*.046f,.021f,-.079f);
        for(int i=0;i<14;i++){
            bool newTile=i==13;
            float x=StudyX(route.slots[i],route.groups[i],14,4);
            var target=new Vector3(x,.020f,-.249f);
            if(!newTile){
                float initial=Mathf.Lerp((i-6)*.0312f,StudyX(i,example.groups[i],13,last),split);
                var tr=studyTiles[i];
                tr.localPosition=Vector3.Lerp(new Vector3(initial,.020f,-.249f),target,spread);
                tr.localScale=Vector3.one*(.9f*display);
            }else{
                studyDraw.localPosition=Vector3.Lerp(source,target,insert)+Vector3.up*(.078f*Mathf.Sin(insert*Mathf.PI));
                studyDraw.localScale=Vector3.one*(.9f*LessonEase(insert,.002f,.17f));
            }
            var line=studyGold[i];
            bool active=t<1.64f?i<example.fixedCount:spread<.4f?i>=example.fixedCount:route.groups[i]==route.groups[13];
            line.gameObject.SetActive(active&&display>.6f&&(!newTile||spread>.74f));
            line.localPosition=new Vector3(newTile?x:studyTiles[i].localPosition.x,.0035f,-.279f);
        }
        for(int j=0;j<n;j++){
            float rise=route.option==j?spread:0;
            studyOuts[j].localPosition=new Vector3((j-(n-1)*.5f)*.046f,.021f+.014f*rise,-.079f);
            studyOuts[j].localScale=Vector3.one*(display*LessonEase(t,1.45f,2.12f)*(.93f+.12f*rise));
        }
        if(t<1.64f)return example.fixedCount==11?
            (language==0?"先分出三个面子和一对雀头":language==1?"Find three sets and a pair":"まず三面子と雀頭を分ける"):
            (language==0?"先看金线标出的固定牌组":language==1?"Start with the gold groups":"金線の部分はそのまま残す");
        if(summary){
            if(no==6)return language==0?"两种单钓，合听一万和四万":language==1?"Two pair waits. Either 1 or 4 wins":"二通りの単騎で一・四萬のノベタン";
            if(no==7)return language==0?"四万既能成顺也能成刻，只算一次":language==1?"4 makes a run or a triplet. Count it once":"四萬は両面と双碰で重なるので一度だけ";
            return language==0?"合并所有拆法，重复的牌只算一次":language==1?"Combine the waits. Skip duplicates":"待ちを合わせ、同じ牌は一度だけ数える";
        }
        if(no==7&&a==2&&phase>.49f)return language==0?"这次来四万成刻，西风作雀头":language==1?"4 makes a triplet. West is the pair":"今度は四萬が刻子になり、西が雀頭";
        return t<3.4f?example.hints[language]:route.explanation[language];
    }
}
#endif
