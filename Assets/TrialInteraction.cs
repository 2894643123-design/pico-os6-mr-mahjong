#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if UNITY_EDITOR
using UnityEngine;
using System.IO;
public partial class NightTable {
    void TrialShot(string name,Vector3 at,float fov){
        var output=Path.GetFullPath("../../Output/"+new DirectoryInfo(Path.GetFullPath(".")).Name+"-V2Preview");
        Directory.CreateDirectory(output);
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1400,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,eye.allowMSAA?4:1);
        var resolved=RenderTexture.GetTemporary(1400,1000,0,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(1400,1000,TextureFormat.RGB24,false);
        try{
            eye.transform.position=rack.TransformPoint(0,.44f,-.60f);
            eye.transform.LookAt(rack.TransformPoint(at));eye.fieldOfView=fov;
            eye.stereoTargetEye=StereoTargetEyeMask.None;
            eye.targetTexture=rt;
            eye.Render();Graphics.Blit(rt,resolved);RenderTexture.active=resolved;
            tex.ReadPixels(new Rect(0,0,1400,1000),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());
        }finally{
            eye.targetTexture=null;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(resolved);
            RenderTexture.ReleaseTemporary(rt);DestroyImmediate(tex);
        }
    }

    void TrialReading(){
        TrialShot("Lobby",new Vector3(-.083f,.048f,-.198f),91);
        float prev=Time.timeScale;
        tracking.valid[0]=tracking.fingers[0]=tracking.valid[1]=tracking.fingers[1]=true;
        tracking.points[0]=book.TransformPoint(-.15f,0,0);
        tracking.began[0]=true;bookLock=-1;
        TrialCheck(ReadBook()&&bookHand==0&&Time.timeScale==0,"pinch docked tablet");
        tracking.began[0]=false;
        var pos=new Vector3(0,.251f,-.277f);
        var turn=rack.rotation*Quaternion.Euler(-58,0,0);
        tracking.angles[0]=turn*Quaternion.Inverse(relativePose);
        tracking.points[0]=rack.TransformPoint(pos)+turn*localPin*(tablePercent*.01f);
        ReadBook();
        TrialCheck(Vector3.Distance(book.localPosition,pos)<.001f&&Quaternion.Angle(book.rotation,turn)<.1f,"six degree tablet hold");
        int total=0;
        for(int i=0;i<10;i++){
            tracking.indexTips[1]=book.TransformPoint(-.11f,.047f,FirstTab-TabStep*i);ReadBook();
            tracking.indexTips[1]=book.TransformPoint(-.11f,.011f,FirstTab-TabStep*i);ReadBook();
            TrialCheck(chapter==i,"direct index tab "+i);
            foreach(string row in content)TrialCheck(row.Length>0&&row.Length<=18,"bad line "+row);
            total+=SoloGuide.Pages[i].Length;
            PaintGuide(scrollMax);
            TrialCheck(offsets[i]==scrollMax,"scroll bottom");
            PaintGuide(0);
        }
        SelectGuide(3);
        tracking.indexTips[1]=book.TransformPoint(.064f,.08f,-.06f);ReadBook();
        tracking.indexTips[1]=book.TransformPoint(.064f,.011f,-.06f);ReadBook();
        tracking.indexTips[1]=book.TransformPoint(.071f,.013f,.023f);ReadBook();
        TrialCheck(Mathf.Abs(offsets[3]-.083f)<.001f,"drag up one to one");
        tracking.indexTips[1]=book.TransformPoint(-.025f,.013f,.023f);ReadBook();
        TrialCheck(Mathf.Abs(offsets[3]-.083f)<.001f,"no horizontal paging");
        tracking.indexTips[1]=book.TransformPoint(-.025f,.013f,-.037f);ReadBook();
        TrialCheck(Mathf.Abs(offsets[3]-.023f)<.001f,"reverse drag");
        tracking.indexTips[1]=book.TransformPoint(.02f,.085f,0);ReadBook();
        tracking.ended[0]=true;ReadBook();tracking.ended[0]=false;
        TrialCheck(bookOpen&&bookHand==-1&&swiping==-1,"let go away from stand");
        scrollSpeed=0;PaintGuide(0);
        TrialShot("Tablet",book.localPosition,36);
        tracking.began[0]=true;ReadBook();tracking.began[0]=false;
        tracking.angles[0]=standDock.rotation*Quaternion.Inverse(relativePose);
        tracking.points[0]=standDock.TransformPoint(localPin);
        tracking.ended[0]=true;ReadBook();tracking.ended[0]=false;
        TrialCheck(!bookOpen&&Time.timeScale==prev&&book.position==standDock.position,"return to dock, resume");
        for(int h=0;h<2;h++){
            tracking.valid[h]=tracking.fingers[h]=false;
            tracking.angles[h]=Quaternion.identity;
        }
        SelectGuide(0);
        Debug.Log("MR_SOLO tablet physical grab, rotation, release, return, direct touch, scroll, "+total+" sections passed");
    }
    void TrialWaits(){
        var game=new SalonRules();
        TrialCheck(game.Start(0,133),"wait fixture");
        var mask=typeof(SalonRules).GetMethod("WaitMask",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        TrialCheck(mask!=null,"shape checker");
        int routes=0,rows=0;
        void CheckRow(int[] hand,int[] outs){
            TrialCheck(hand.Length==13,"thirteen before draw");
            game.Hands[0].Clear();game.Hands[0].AddRange(hand);
            long actual=(long)mask.Invoke(game,new object[]{0});
            long expected=0;
            foreach(int face in outs)expected|=1L<<face;
            TrialCheck(expected==actual,"wrong waits in row "+rows+" expected "+expected+" got "+actual);
            rows++;
        }
        for(int c=0;c<firstStudy.Length;c++){
            float length=0;
            for(int i=firstStudy[c];i<lastStudy[c];i++)length+=waitStudies[i].duration;
            TrialCheck(length==lessonLengths[units[2][c]],"lesson duration "+c);
        }
        foreach(var example in waitStudies){
            CheckRow(example.hand,example.waits);
            foreach(var route in example.routes){
                var row=new int[14];var groups=new int[14];var used=new bool[14];
                for(int k=0;k<14;k++){
                    int slot=route.slots[k];
                    TrialCheck(slot>=0&&slot<14&&!used[slot],"slot conservation "+routes);
                    used[slot]=true;
                    row[slot]=k==13?route.face:example.hand[k];
                    groups[slot]=route.groups[k];
                }
                int pairs=0,sets=0;
                for(int j=0;j<14;){
                    int end=j+1;
                    while(end<14&&groups[end]==groups[j])end++;
                    bool pair=end-j==2&&row[j]==row[j+1];
                    bool set=end-j==3&&((row[j]==row[j+1]&&row[j]==row[j+2])||
                        (row[j]<27&&row[j]/9==row[j+2]/9&&row[j]+1==row[j+1]&&row[j]+2==row[j+2]));
                    TrialCheck(pair||set,"invalid visual group "+j+" in route "+routes);
                    if(pair)pairs++;else sets++;
                    j=end;
                }
                TrialCheck(pairs==1&&sets==4,"visual decomposition "+routes);
                routes++;
            }
        }
        for(int i=0;i<orphanRows.Length;i++)CheckRow(orphanRows[i],orphanWaits[i]);
        Debug.Log("MR_SOLO "+rows+" wait examples x 34 faces, "+routes+" grouping routes passed");
    }
    void TrialSchool(){
        Control(4);
        TrialCheck(school&&schoolGroup<0&&lessonId==-1,"enter school");
        TrialWaits();TrialFilm();
        for(int d=0;d<units.Length;d++){
            Control(d);
            for(int entry=0;entry<units[d].Length;entry++){
                int j=units[d][entry];
                Control(entry);
                for(int slot=0;slot<units[d].Length;slot++)TrialKey(slot,lessons[units[d][slot]]);
                TrialKey(5,"课程");
                TrialCheck(lessonId==j&&lessonRoot.gameObject.activeInHierarchy&&
                    !selector.gameObject.activeSelf&&!frame.gameObject.activeSelf,"select lesson "+j);
                for(int k=0;k<=60;k++){
                    ShowLesson(k*lessonLengths[j]/60);
                    TrialCheck(lessonCaption.text.Length>0,"lesson "+j);
                    if(k==(j==1?29:j==7?27:j==8?31:j==9?25:j==12?16:j==13||j==14?23:j==11?22:j==15?45:j==17?36:43))TrialShot("Lesson"+j,new Vector3(0,.042f,-.171f),60);
                }
                if(j==15||j==8||j==11){
                    float[] shots=j==8?new[]{4.9f,13.9f,22.9f}:j==11?new[]{3f,9f,16f,22f}:new[]{5f,7f,12.6f,23f,25.6f,32.5f,39.5f,46f,50f,36.9f};
                    for(int i=0;i<shots.Length;i++){
                        ShowLesson(shots[i]);TrialShot("Study"+j+"-"+i,new Vector3(0,.042f,-.171f),60);
                    }
                }
            }
            Control(5);
        }
        Control(5);TrialLobby();
        Debug.Log("MR_SOLO "+lessons.Length+" tutorial animations, routing and exit passed");
    }
    void TrialLanguages(){
        foreach(int lang in new[]{1,2,0}){
            Control(1);
            TrialCheck(settingsOpen&&!selector.gameObject.activeSelf,"open language settings");
            Control(lang);LateUpdate();
            TrialCheck(language==lang&&status.text==SoloGameText.Translate("语言",lang),"select language");
            for(int i=0;i<3;i++)TrialKey(i,languageNames[i]);
            Control(5);LateUpdate();
            TrialCheck(!settingsOpen&&choiceLabels[0].text=="立直四麻","source and menu restored");
            TrialKey(0,SoloGameText.Translate("开始人机",lang));
            if(lang==0)break;
            string code=lang==1?"EN":"JA";
            TrialShot("Lobby"+code,new Vector3(-.083f,.048f,-.198f),91);
            for(int i=0;i<10;i++){
                SelectGuide(i);
                TrialCheck(tabs[i].text==optionViews[i].text&&content[0]==SoloGuideText.Sections(lang,i)[0].Split('\n')[0],"localized rules "+i);
            }
            SelectGuide(0);PaintGuide(0);
            book.localPosition=new Vector3(0,.251f,-.277f);book.localRotation=Quaternion.Euler(-58,0,0);
            TabletClip();TrialShot("Tablet"+code,book.localPosition,36);DockTablet();
            Control(4);LateUpdate();
            for(int i=0;i<departments.Length;i++)TrialKey(i,SoloGameText.Translate(departments[i],lang));
            Control(2);ShowLesson(lessonLengths[lessonId]*.72f);
            string cue=lessonCaption.text;
            LateUpdate();LateUpdate();
            TrialCheck(cue.Length>0&&lessonCaption.text==cue,"localized lesson preserved");
            TrialShot("Lesson"+code,new Vector3(0,.042f,-.171f),60);
            Control(5);Control(5);LateUpdate();
        }
        TrialLobby();
        Debug.Log("MR_SOLO language selection, game menu, lessons and tablet in English and Japanese passed");
    }
    void TrialSeries(){
        Control(2);TrialKey(2,"困难");
        for(int s=0;s<2;s++){
            Control(60+s);
            Control(3);TrialKey(3,"东风战");
            Control(3);TrialKey(3,"半庄战");
            Control(0);TrialRaise();
            TrialCheck(match.HardBots&&match.Series,"carry settings");
            match.Won[0]=true;match.Winner=0;match.Scores[0]=1000;match.Scores[1]=-1000;
            match.Phase=3;Changed();Control(0);TrialRaise();
            TrialCheck(match.Honba==1&&match.Turn==0&&match.Scores[0]==1000,"repeat and scores");
            for(int j=1;j<=match.Seats*2;j++){
                match.Winner=0;match.Won[0]=false;
                match.Won[(match.Dealer+1)%match.Seats]=true;
                match.Phase=3;Changed();
                if(j==match.Seats*2){TrialCheck(LastHand&&labels[0].text=="再开一场","final");break;}
                Control(0);TrialRaise();
                TrialCheck(match.Dealer==j%match.Seats&&match.Turn==match.Dealer&&
                    match.Round==j/match.Seats&&match.WindMark(match.Dealer)=='东',"rotate "+j);
            }
            Control(5);TrialLobby();Control(3);TrialKey(3,"一局战");
        }
        Control(2);Control(60);TrialKey(2,"简单");
        Debug.Log("MR_SOLO difficulty, rotating dealer, honba, East and South rounds in 3/4 player passed");
    }
}
#endif
