#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    const float KongLength=15.5f;
    Transform kongRoot,kongArrow;
    readonly Transform[] kongTiles=new Transform[15],kongMarks=new Transform[15];
    readonly Transform[] kongWall=new Transform[13];
    // 123m 456p 99p 45s EEEE. The replacement 8m is not a winning tile.
    // After discarding it, ten concealed tiles plus the kan wait on 3s/6s.
    static readonly int[] kongFaces={0,1,2, 12,13,14, 17,17, 21,22, 27,27,27,27, 7};
    static readonly Vector3 kongPick=new Vector3(.094f,.0254f,-.102f);
    void MakeKongLesson(){
        kongRoot=ChildOf(lessonRoot,"Closed kan");
        var gold=marker.GetChild(0).GetComponent<Renderer>().sharedMaterial;
        for(int i=0;i<kongTiles.Length;i++){
            kongTiles[i]=LessonTile(kongRoot,kongFaces[i],Vector3.zero,63,.9f);
            kongMarks[i]=LessonStrip(kongRoot,gold,0,0,0,.026f,.0016f,.003f);
        }
        // Only the top tile of the first stack will move.
        for(int i=0;i<kongWall.Length;i++){
            int stack=(i+1)/2,level=i==0?0:(i+1)%2;
            var p=new Vector3(kongPick.x+stack*.0236f,.0086f+level*.0168f,kongPick.z);
            kongWall[i]=LessonTile(kongRoot,31,p,-90,.715f);
        }
        kongArrow=Instantiate(marker,kongRoot,false);
        kongRoot.gameObject.SetActive(false);
    }

    string KongExample(float t,float length){
        t*=KongLength/length;
        float visible=LessonEase(t,0,.42f)-LessonEase(t,14.97f,KongLength);
        float gather=LessonEase(t,2.25f,4.25f);
        float cover=LessonEase(t,4.52f,5.64f);
        float recap=LessonEase(t,12.83f,13.49f);
        for(int i=0;i<14;i++){
            bool east=i>=10;
            var p=new Vector3((i-6.5f)*.031f,.020f,-.249f);
            float pitch=63,size=.9f;
            bool accent;
            if(east){
                int slot=i-10;
                // Shift all four together. The ends lift by the additional
                // clearance needed to rotate across the long edge.
                p=Vector3.Lerp(p,new Vector3(.148f+slot*.029f,.009f,-.204f),gather);
                p.y+=.047f*Mathf.Sin(Mathf.PI*gather);
                pitch=Mathf.Lerp(63,90,gather);
                size=Mathf.Lerp(.9f,.775f,gather);
                if(slot==0||slot==3){
                    pitch-=180*cover;
                    p.y+=.019f*Mathf.Sin(Mathf.PI*cover);
                }
                accent=t<7.62f&&(t<4.4f||t>=5.9f||slot==0||slot==3);
            }else{
                // Separate the completed blocks slightly at the final wait.
                int block=i<3?0:i<6?1:i<8?2:3;
                p.x+=.051f*gather+(block-1.5f)*.012f*recap;
                accent=recap>.5f&&i>=8;
            }
            kongTiles[i].localPosition=p;
            kongTiles[i].localRotation=Quaternion.Euler(pitch,0,0);
            kongTiles[i].localScale=Vector3.one*(size*visible);
            kongMarks[i].gameObject.SetActive(accent&&visible>.72f);
            kongMarks[i].localPosition=new Vector3(p.x,.003f,p.z-.029f);
        }
        float wallShow=LessonEase(t,6.55f,7.21f)*visible;
        foreach(var tile in kongWall)tile.localScale=Vector3.one*(.715f*wallShow);
        kongArrow.gameObject.SetActive(t>=7.2f&&t<8.36f);
        kongArrow.localPosition=kongPick+Vector3.up*(.046f+.006f*Mathf.Sin(5*t));
        kongArrow.localRotation=Quaternion.Euler(36,0,0);

        float approach=LessonEase(t,7.52f,8.63f);
        float grip=LessonEase(t,8.39f,8.92f)-LessonEase(t,11.93f,12.21f);
        float lift=LessonEase(t,8.95f,9.95f);
        float roll=LessonEase(t,9.25f,10.21f);
        float carry=LessonEase(t,11.07f,12.01f);
        float retreat=LessonEase(t,12.15f,13.24f);
        var home=new Vector3(.57f,.15f,-.36f);
        var look=new Vector3(.025f,.142f,-.218f);
        var discard=RiverSlot(0,1);
        var held=Vector3.Lerp(kongPick,look,lift);
        held=Vector3.Lerp(held,discard+Vector3.up*.093f,carry);
        held.y+=.021f*Mathf.Sin(Mathf.PI*carry);
        float angle=roll*135f+carry*24f;
        if(t>7.52f&&t<13.24f){
            var point=Vector3.Lerp(home,held,approach);
            point=Vector3.Lerp(point,home,retreat);
            point.y+=.062f*(Mathf.Sin(approach*Mathf.PI)+Mathf.Sin(retreat*Mathf.PI));
            var pose=Quaternion.Euler(angle*(1-retreat),0,0)*Quaternion.Euler(0,-90,0);
            lessonGloves[1].Demonstrate(point,pose,grip,false,.032f);
        }else lessonGloves[1].Hide();
        float fall=Mathf.Clamp01((t-12.06f)/Mathf.Sqrt(2*.093f/9.81f));
        kongTiles[14].localPosition=Vector3.Lerp(held,discard,fall*fall);
        kongTiles[14].localRotation=Quaternion.Euler(Mathf.Lerp(angle-90,90,fall),0,0);
        kongTiles[14].localScale=Vector3.one*(Mathf.Lerp(.715f,.642f,fall)*wallShow);
        kongMarks[14].gameObject.SetActive(t>=12.21f&&t<13.08f);
        kongMarks[14].localPosition=discard+new Vector3(0,-.006f,-.019f);
        int cue=t<2.25f?0:t<4.4f?1:t<5.9f?2:t<7.62f?3:t<10.85f?4:t<13.08f?5:6;
        return kongCaption[language,cue];
    }
    static readonly string[,] kongCaption={
        {"手里有四张相同的东风","点「杠」，把四张东风放到右边","暗杠，两端盖起","四张合算一个面子",
         "杠后，从金标处补一张","补到八万，没和，打出八万","继续等三条或六条"},
        {"You hold four East tiles","Choose Kan and move all four right","Turn both ends face down","A closed kan counts as one set",
         "Draw a replacement at the marker","No win. Discard the 8 of characters","Wait for 3 or 6 of bamboo"},
        {"手の中に東が四枚","「カン」を選び、四枚を右へ","暗槓は両端を伏せる","四枚で一つの面子",
         "金の目印から一枚補充","八萬では和了れず、ツモ切り","三索か六索を待つ"}
    };
}
#endif
