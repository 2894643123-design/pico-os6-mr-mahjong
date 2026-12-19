#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    // All transforms are in the player's rack space. The demonstrations use
    // renderers only and never borrow a playing tile, a grip or an input target.
    Transform lessonRoot,lessonRange,lessonProgress,lessonKey,lessonLayout,lessonWall,lessonDraw,lessonArrow;
    readonly Transform[] lessonEnds=new Transform[2],lessonRow=new Transform[13];
    readonly SalonGlove[] lessonGloves=new SalonGlove[2];
    TextMesh lessonCaption;
    int lessonId=-1;
    static readonly float[] lessonLengths={6.9f,5.9f,7.6f,20f,11f,11f,14f,14f,OrphansLength,14f,
        KongLength,WindLessonLength,24f,18f,18f,52f,WindScoreLength,60f};
    // Face IDs match SalonRules.Face. Each lesson keeps its completed hand
    // explicit, so waiting shapes and the illustrated scoring can be checked.
    static readonly int[][] lessonHands={
        new[]{1,2,3, 14,15,16, 18,19,20, 33,33,33, 13,13},
        new[]{0,1,2, 9,10,11, 18,19,20, 33,33,33, 13,13},
        new[]{0,1,2, 13,14,15, 24,25,26, 1,1, 33,33,33},
        new[]{0,1,2, 5,6,7, 20,21,22, 24,25,26, 13,27},
        new[]{1,1, 3,3, 15,15, 17,17, 18,18, 23,23, 33,33},
        null, // Three different hands in SoloOrphans.
        new[]{0,3,6, 10,13,16, 20,23, 27,28,29,30,31,32}
    };
    Transform lessonExamples,lessonStick,lessonDora,lessonPrior;
    readonly Transform[] lessonCards=new Transform[14],lessonLines=new Transform[14];
    readonly MeshFilter[] lessonPrint=new MeshFilter[14];
    static float LessonEase(float t,float a,float b){
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    }
    Transform LessonMesh(Transform parent,string title,Mesh shape,Material material,Vector3 p,Vector3 size){
        var tr=ChildOf(parent,title);
        tr.localPosition=p;tr.localScale=size;
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=shape;
        tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        return tr;
    }
    Transform LessonStrip(Transform parent,Material material,float x,float y,float z,float w,float h,float d){
        return LessonMesh(parent,"Inlay",edges[0].GetComponent<MeshFilter>().sharedMesh,material,
            new Vector3(x,y,z),new Vector3(w,h,d));
    }
    Transform LessonTile(Transform parent,int face,Vector3 p,float pitch,float size){
        var tr=LessonMesh(parent,"Ivory",faces[face],pieces[0].GetComponent<MeshRenderer>().sharedMaterial,
            p,Vector3.one*size);
        tr.localRotation=Quaternion.Euler(pitch,0,0);
        return tr;
    }
    void MakeLesson(){
        lessonRoot=ChildOf(rack,"Hand demonstrations");
        var gold=marker.GetChild(0).GetComponent<Renderer>().sharedMaterial;
        var sign=ChildOf(lessonRoot,"Cue");
        sign.localPosition=new Vector3(0,.091f,.103f);
        sign.localRotation=Quaternion.Euler(-62,0,0);
        LessonStrip(sign,inset,0,0,0,.378f,.007f,.064f);
        LessonStrip(sign,trim,0,.004f,-.025f,.344f,.0006f,.001f);
        lessonProgress=LessonStrip(sign,gold,0,.005f,-.025f,.344f,.001f,.0026f);
        lessonCaption=TrialText(sign,.0215f);
        lessonCaption.transform.localPosition=new Vector3(0,.005f,.003f);
        lessonCaption.color=new Color(1,.94f,.78f);
        lessonRange=ChildOf(lessonRoot,"Locate");
        lessonKey=ChildOf(lessonRange,"Locate example");
        LessonStrip(lessonKey,highlight,0,0,0,.086f,.010f,.048f);
        lessonAlign=TrialText(lessonKey,.021f);
        lessonAlign.transform.localPosition=Vector3.up*.006f;
        for(int h=0;h<2;h++){
            lessonGloves[h]=new SalonGlove(lessonRoot,h,trim);
            lessonEnds[h]=LessonStrip(lessonRoot,gold,0,0,0,.040f,.002f,.004f);
        }
        lessonLayout=ChildOf(lessonRoot,"Hand");
        var support=ChildOf(lessonLayout,"Rack");
        support.localPosition=Vector3.forward*rail;
        support.gameObject.AddComponent<MeshFilter>().sharedMesh=frame.GetComponent<MeshFilter>().sharedMesh;
        support.gameObject.AddComponent<MeshRenderer>().sharedMaterials=frame.GetComponent<Renderer>().sharedMaterials;
        int[] handFaces={0,1,2,6,7,8,11,12,13,19,20,21,33};
        for(int i=0;i<lessonRow.Length;i++)lessonRow[i]=LessonTile(lessonLayout,handFaces[i],Vector3.zero,0,.75f);
        lessonWall=ChildOf(lessonRoot,"Live wall");
        // An open end with one double stack separated from the rest for pickup.
        for(int i=0;i<9;i++)for(int j=0;j<2;j++)
            LessonTile(lessonWall,31,new Vector3(.036f-i*.0236f,.0086f+j*.0168f,-.231f),-90,.715f);
        LessonTile(lessonWall,31,new Vector3(.086f,.0086f,-.231f),-90,.715f);
        // Show a discard of an isolated tile rather than a winning red dragon.
        lessonDraw=LessonTile(lessonWall,9,Vector3.zero,-90,.715f);
        int[] riverFaces={27,3,32,18,13,21,5,8};
        for(int i=0;i<riverFaces.Length;i++)LessonTile(lessonWall,riverFaces[i],RiverSlot(i,9),90,.642f);
        lessonArrow=Instantiate(marker,lessonWall,false);
        lessonExamples=ChildOf(lessonRoot,"Winning hands");
        for(int i=0;i<14;i++){
            lessonCards[i]=LessonTile(lessonExamples,0,Vector3.zero,60,.90f);
            lessonPrint[i]=lessonCards[i].GetComponent<MeshFilter>();
            lessonLines[i]=LessonStrip(lessonExamples,gold,0,0,0,.026f,.0016f,.003f);
        }
        lessonDora=LessonTile(lessonExamples,19,new Vector3(-.086f,.022f,-.126f),66,.90f);
        lessonPrior=LessonTile(lessonExamples,29,new Vector3(.065f,.009f,-.126f),90,.66f);
        lessonStick=Instantiate(stakes[0],lessonExamples,false);
        MakeKongLesson();MakeWindSchool();MakeWaitSchool();
    }
    void SetLesson(int index){
        if(index<0||index>=lessonLengths.Length){
            lessonId=-1;
            if(lessonRoot)lessonRoot.gameObject.SetActive(false);
            return;
        }
        if(!lessonRoot)MakeLesson();
        lessonId=index;
        lessonRoot.gameObject.SetActive(true);
        lessonRange.gameObject.SetActive(index==0);
        lessonLayout.gameObject.SetActive(index==1||index==2);
        lessonWall.gameObject.SetActive(index==2);
        foreach(var t in lessonEnds)t.gameObject.SetActive(index<2);
        lessonAlign.text=SoloGameText.Translate("定位",language);
        FitTabletLine(lessonAlign,.020f,.079f);
        lessonExamples.gameObject.SetActive(index>=3&&index<=9);
        kongRoot.gameObject.SetActive(index==10);
        windSchool.gameObject.SetActive(index==11||index==16);
        waitRoot.gameObject.SetActive(index>=12&&index<=15||index==17);
        if(index>=2)lessonGloves[0].Hide();
        if(index>=3)lessonGloves[1].Hide();
        ShowLesson(0);
    }
    void DisposeLesson(){
        SetLesson(-1);
        for(int h=0;h<2;h++){
            lessonGloves[h]?.Dispose();lessonGloves[h]=null;
        }
        if(!lessonRoot)return;
#if UNITY_EDITOR
        if(!Application.isPlaying)DestroyImmediate(lessonRoot.gameObject);
        else
#endif
        Destroy(lessonRoot.gameObject);
        lessonRoot=null;
    }
    void ShowLesson(float seconds){
        if(lessonId<0||!lessonRoot)return;
        float length=lessonLengths[lessonId];
        float t=Mathf.Repeat(Mathf.Max(seconds,0),length);
        string cue;
        if(lessonId==8)cue=OrphansExample(t,length);
        else if(lessonId==10)cue=KongExample(t,length);
        else if(lessonId==11||lessonId==16)cue=WindExample(t,lessonId==16);
        else if(lessonId>=12)cue=WaitExample(t);
        else {
            cue=lessonId==0?LocateExample(t):lessonId==1?RaiseExample(t):
                lessonId==2?DrawExample(t):HandExample(t,length);
            cue=CueText(cue);
        }
        if(lessonCaption.text!=cue){lessonCaption.text=cue;FitTabletLine(lessonCaption,.0215f,.349f);}
        float width=Mathf.Max(.001f,.344f*t/length);
        lessonProgress.localScale=new Vector3(width,.001f,.0026f);
        lessonProgress.localPosition=new Vector3((width-.344f)*.5f,.005f,-.025f);
    }
    int ExampleGroup(int i){
        switch(lessonId){
            case 5:return i>=11?4:i/3;
            case 7:return i/2;
            case 9:return i<8?i/3:3;
            default:return i/3;
        }
    }
    string HandExample(float t,float length){
        bool second=lessonId==3&&t>=10;
        if(lessonId==3){t%=10;length=10;}
        var row=second?secondHand:lessonHands[lessonId-3];
        float split=LessonEase(t,.45f,1.74f);
        float reveal=LessonEase(t,0,.43f)-LessonEase(t,length-.5f,length);
        float discard=LessonEase(t,2.4f,3.7f);
        float stick=LessonEase(t,3.8f,4.65f);
        lessonPrior.gameObject.SetActive(lessonId==6);
        lessonDora.gameObject.SetActive(lessonId==6);
        lessonDora.localRotation=Quaternion.Euler(Mathf.Lerp(-90,66,LessonEase(t,.4f,1.4f)),0,0);
        lessonStick.gameObject.SetActive(lessonId==6&&stick>0);
        lessonStick.localPosition=new Vector3(.081f,.007f+.024f*(1-stick),-.186f+.023f*stick);
        lessonStick.localScale=Vector3.one*stick;
        for(int i=0;i<14;i++){
            int group=ExampleGroup(i),face=row[i];
            float x=(i-6.5f)*.031f+(group-ExampleGroup(13)*.5f)*.012f*split;
            var pos=new Vector3(x,.020f,-.248f);
            float size=.9f,pitch=63,yaw=0;
            bool accent=false;
            switch(lessonId){
                case 3:
                    accent=t<3.35f?group==0:t<5.35f?group==3:t<7.55f?group==4:group<4;
                    break;
                case 4:
                case 7:{
                    float arrive=LessonEase(t,4.02f,5.31f);
                    if(i==13){
                        float show=LessonEase(t,3.24f,3.84f);
                        pos=Vector3.Lerp(new Vector3(.174f,.020f,-.122f),pos,arrive);
                        pos.y+=.045f*Mathf.Sin(arrive*Mathf.PI);
                        size*=show;
                    }
                    if(lessonId==4)accent=t<5.95f?i>=12:group<3;
                    else{
                        accent=t<2.18f?i<12:t<9.67f?i>=12:i<4;
                        // Replace the second pair by another copy of the first.
                        // The new row qualifies only under the Chinese rule.
                        if(i==2||i==3){
                            float swap=LessonEase(t,9.35f,10.41f);
                            if(swap>.5f)face=1;
                            pitch=63+180*Mathf.Min(swap,1-swap);
                            pos.y+=.024f*Mathf.Sin(Mathf.PI*swap);
                        }
                    }
                    break;
                }
                case 5:{
                    // The opposite player's discard sits sideways between
                    // the two upright copies from the player's hand.
                    if(i>=11){
                        bool called=i==13;
                        int slot=called?0:i==11?-1:1;
                        float move=called?LessonEase(t,4.7f,5.98f):LessonEase(t,2.7f,4.05f);
                        if(called){pos=new Vector3(.086f,.009f,.095f);pitch=90;size=.67f;}
                        pos=Vector3.Lerp(pos,new Vector3(.212f+slot*.037f,.013f,-.159f),move);
                        pos.y+=.041f*Mathf.Sin(Mathf.PI*move);
                        pitch=Mathf.Lerp(pitch,90,move);yaw=called?Mathf.Lerp(180,90,move):0;
                        size=Mathf.Lerp(size,.83f,move);
                    }
                    accent=t<2.2f?i<13:t<4.3f?i==11||i==12:t<6.1f?i==13:i>=11;
                    break;
                }
                case 6:
                    if(i==13){
                        pos=Vector3.Lerp(pos,new Vector3(.097f,.009f,-.126f),discard);
                        pos.y+=.049f*Mathf.Sin(Mathf.PI*discard);
                        size=Mathf.Lerp(size,.66f,discard);
                        pitch=Mathf.Lerp(pitch,90,discard);yaw=90*discard;
                    }
                    accent=t<4.2f?i==13:t<6.7f?i==12:t>=8.51f&&face==20;
                    break;
                case 9:{
                    // 147m 258p 36s ESWN white green -> 147m 258p 3s
                    // ESWN white green red. No pair, no duplicate honors.
                    float swap=LessonEase(t,7.2f,8.91f);
                    if(i==7){
                        if(swap>=.5f)face=33;
                        pos.x=Mathf.Lerp(x,.2195f,swap);
                        pos.z+=.094f*Mathf.Sin(swap*Mathf.PI);
                        pos.y+=.045f*Mathf.Sin(swap*Mathf.PI);
                        pitch=63+180*Mathf.Min(swap,1-swap);
                    }else if(i>7)pos.x-=.031f*swap;
                    accent=t<1.6f?group==0:t<3.1f?group==1:t<4.6f?group==2:
                        t<7.1f?group==3:t<9f?i==7:i>=7;
                    break;
                }
            }
            var tile=lessonCards[i];
            if(lessonPrint[i].sharedMesh!=faces[face])lessonPrint[i].sharedMesh=faces[face];
            tile.localPosition=pos;
            tile.localRotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(pitch,0,0);
            tile.localScale=Vector3.one*(size*reveal);
            var line=lessonLines[i];
            line.gameObject.SetActive(accent&&size>.45f&&reveal>.7f);
            line.localPosition=pos+new Vector3(0,.004f-pos.y,-.029f);
        }
        switch(lessonId){
            case 3:if(second)return t<3.35f?"七八九筒，连成一个顺子":t<5.35f?"三张东风也是刻子":
                    t<7.55f?"一对三条，留作雀头":"两顺两刻，再加一对雀头";
                return t<3.35f?"同花色连三张，组成顺子":t<5.35f?"三张相同，组成刻子":
                t<7.55f?"相同的两张做雀头":"四组面子，加一对雀头";
            case 4:return t<2.4f?"还缺一张五筒做雀头":t<4.6f?"单钓五筒，已经听牌":
                t<5.95f?"摸到五筒，组成一对":t<8.5f?"三色三同顺，单项 8 分":"国标至少 8 分，可以和牌";
            case 5:return t<2.2f?"没吃、碰、明杠，保持门清":t<4.3f?"碰红中，先摆自己的两张":
                t<6.1f?"拿对家的红中，横放中间":t<8.52f?"副露后不能立直":"红中刻是役牌，仍有 1 翻";
            case 6:return t<2.3f?"门清，余牌至少 4 张":t<4.2f?"点立直，打出东风听牌":
                t<6.7f?"押 1000 点，单钓五筒":t<8.51f?"指示牌是二条":t<11.1f?"三条是宝牌，每张加 1 翻":"宝牌不算役，立直本身是役";
            case 7:return t<2.18f?"六对加一张红中":t<5.2f?"再等一张红中":t<7.45f?"七种对子，日麻 2 翻 25 符":
                t<9.67f?"国标七对，单项 24 分":t<11.93f?"国标四张相同可作两对":"日麻必须有七种不同的对子";
            default:return t<1.6f?"万子用一、四、七":t<3.1f?"筒子用二、五、八":t<4.6f?"条子从三、六、九中选":
                t<7.1f?"八数牌、六字牌，全不靠 12 分":t<9f?"换个例子，六条换红中":
                t<11.5f?"七张数牌加七种字牌":"七星不靠 24 分，十四张不重样";
        }
    }
    string LocateExample(float t){
        float tap=LessonEase(t,.28f,1.03f)-LessonEase(t,1.20f,1.82f);
        float click=LessonEase(t,.94f,1.09f)-LessonEase(t,1.18f,1.36f);
        float reach=LessonEase(t,2.0f,3.03f)-LessonEase(t,5.97f,6.8f);
        float pinch=LessonEase(t,3.05f,3.47f)-LessonEase(t,5.59f,5.94f);
        lessonKey.localPosition=new Vector3(.1305f,.024f-.006f*click,-.320f);
        for(int h=0;h<2;h++){
            int dir=h==0?-1:1;
            var home=new Vector3(dir*.295f,.115f,-.302f);
            var edge=new Vector3(dir*.287f,.035f,-.454f);
            lessonEnds[h].localPosition=edge+new Vector3(0,-.011f,-.006f);
            var point=Vector3.Lerp(home,edge,reach);
            var pose=Quaternion.Euler(0,-dir*53,0);
            if(h==1&&t<1.95f){
                var tip=lessonKey.localPosition+Vector3.up*.009f;
                point=Vector3.Lerp(home,tip,tap)+Vector3.up*(.053f*Mathf.Sin(tap*Mathf.PI));
                float index=LessonEase(t,.02f,.52f)-LessonEase(t,1.37f,1.93f);
                pose=Quaternion.Slerp(pose,Quaternion.Euler(32,-46,0),index);
                lessonGloves[1].DemonstrateBlend(point,pose,0,index,.003f);
            }else lessonGloves[h].Demonstrate(point,pose,pinch,false,.003f);
        }
        return t<1.65f?"点一下「定位」":t<3.1f?"双手沿桌边分开超过 32 厘米":
            t<5.53f?"同时捏住，保持 2 秒":"松开双手，定位完成";
    }
    void LessonRack(float turn,float lift,float advance){
        float angle=Mathf.Lerp(-90,23,turn);
        float radians=angle*Mathf.Deg2Rad;
        float y=.0078f+.01675f*Mathf.Abs(Mathf.Cos(radians))+.00838f*Mathf.Abs(Mathf.Sin(radians));
        var rot=Quaternion.Euler(angle,0,0);
        for(int i=0;i<lessonRow.Length;i++){
            lessonRow[i].localPosition=new Vector3((i-6)*.026f,y+lift,rail+advance);
            lessonRow[i].localRotation=rot;
        }
    }
    string RaiseExample(float t){
        float ready=LessonEase(t,.02f,.38f)-LessonEase(t,5.38f,5.86f);
        float reach=LessonEase(t,.35f,1.22f)-LessonEase(t,3.96f,4.86f);
        float pinch=LessonEase(t,1.17f,1.68f)-LessonEase(t,3.54f,3.95f);
        float turn=LessonEase(t,1.76f,2.95f);
        float sweep=turn-LessonEase(t,3.01f,3.55f);
        // Return the row beneath the machine before resetting its orientation.
        LessonRack(turn,.045f*sweep-.065f*(1-ready),.052f*sweep);
        for(int h=0;h<2;h++){
            int dir=h==0?-1:1;
            var tr=lessonRow[h*12];
            lessonEnds[h].localPosition=new Vector3(.156f*dir,.010f,rail-.024f);
            var point=Vector3.Lerp(new Vector3(.28f*dir,.115f,-.245f),
                tr.localPosition+new Vector3(.006f*dir,.003f,0),reach);
            // Index and thumb straddle the long edge at the end of the row.
            var pose=Quaternion.Euler(26*turn*reach,0,0)*Quaternion.Euler(0,-dir*87,0);
            lessonGloves[h].Demonstrate(point,pose,pinch,false,Mathf.Lerp(.034f,.018f,turn));
        }
        return t<1.7f?"同时捏住手牌两端":t<3.42f?"向前、向上翻起整排":"立稳后松手";
    }
    string DrawExample(float t){
        LessonRack(1,0,0);
        var origin=new Vector3(.086f,.0254f,-.231f);
        var home=new Vector3(.293f,.121f,-.255f);
        var view=new Vector3(.031f,.172f,-.297f);
        var slot=RiverSlot(8,9);
        var release=slot+Vector3.up*.097f;
        float reach=LessonEase(t,.36f,1.39f);
        float pinch=LessonEase(t,1.33f,1.76f)-LessonEase(t,5.24f,5.58f);
        float lift=LessonEase(t,1.82f,2.93f);
        float roll=LessonEase(t,2.42f,3.51f);
        float carry=LessonEase(t,4.36f,5.32f);
        float retreat=LessonEase(t,5.5f,6.6f);
        var point=Vector3.Lerp(Vector3.Lerp(home,origin,reach),view,lift);
        point=Vector3.Lerp(point,release,carry)+Vector3.up*(.019f*Mathf.Sin(Mathf.PI*carry));
        var handPoint=Vector3.Lerp(point,home,retreat)+Vector3.up*(.043f*Mathf.Sin(Mathf.PI*retreat));
        // Roll around the forearm. The tile has a constant transform relative
        // to the pinching hand until release, then falls independently.
        float angle=roll*136f+carry*22f;
        var handPose=Quaternion.Euler(angle*(1-retreat),0,0)*Quaternion.Euler(0,-90,0);
        lessonGloves[1].Demonstrate(handPoint,handPose,pinch,false,.032f);
        float fall=Mathf.Clamp01((t-5.4f)/Mathf.Sqrt(2*.097f/9.81f));
        var tilePos=t<1.8f?origin:Vector3.Lerp(point,slot,fall*fall);
        float reset=LessonEase(t,6.81f,7.18f);
        tilePos.y-=reset*.042f;
        if(t>7.18f)tilePos=origin-Vector3.up*(.017f*(1-LessonEase(t,7.18f,7.57f)));
        lessonDraw.localPosition=tilePos;
        lessonDraw.localRotation=Quaternion.Euler(t>7.18f?-90:Mathf.Lerp(angle-90,90,fall),0,0);
        lessonDraw.localScale=Vector3.one*(t>7.18f?.715f:Mathf.Lerp(.715f,.642f,fall));
        lessonArrow.gameObject.SetActive(t<1.36f||t>7.18f);
        lessonArrow.localPosition=origin+Vector3.up*(.038f+.005f*Mathf.Sin(t*5));
        lessonArrow.localRotation=Quaternion.Euler(36,0,0);
        return t<1.8f?"捏住金标下的牌":t<4.24f?"抬手转腕，看清牌面":
            t<5.47f?"移到牌河上方，松手":"直接打出，无需上架";
    }
}
#endif
