#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
using System.Collections.Generic;

public partial class NightTable {
    // The display is one physical object. All input is measured in its moving
    // coordinate system, including when the other hand is carrying it.
    Transform book,standDock,tabLight,thumbBar,dockLight,touchDot;
    Material ink,teal,night;
    readonly List<Object> tabletAssets=new List<Object>();
    TextMesh[] tabs=new TextMesh[10];
    readonly TextMesh[] lines=new TextMesh[15];
    readonly List<string> content=new List<string>();
    readonly List<float> baselines=new List<float>();
    readonly List<bool> titles=new List<bool>();
    readonly float[] offsets=new float[10];
    readonly bool[] armed=new bool[2];
    int chapter=-1,lastStyle=-1,bookHand=-1,swiping=-1;
    float oldScale,bookLock,scrollMax,scrollSpeed,dragStart,offsetStart,dragLast;
    bool bookOpen;
    Vector3 localPin;
    Quaternion relativePose;
    static readonly Color whiteInk=new Color(.94f,.97f,1),seaInk=new Color(.44f,.96f,.83f);
    const float FirstTab=.0846f,TabStep=.0188f,ScreenX=.146f,ScreenZ=.095f;
    Material TabletFinish(Color color,float gloss=0){
        var m=new Material(inset);tabletAssets.Add(m);
        m.color=color;m.mainTexture=null;
        m.SetFloat("_Metallic",gloss*.52f);m.SetFloat("_Glossiness",gloss);
        m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color.linear*.55f);
        return m;
    }
    Transform Surface(Transform root,string name,Material mat,Vector3 center,float width,float height,float depth,float radius){
        var obj=ChildOf(root,name);obj.localPosition=center;
        var mesh=new Mesh{name=name};tabletAssets.Add(mesh);
        const int steps=6,n=4*(steps+1);
        var pts=new Vector3[n*4];var faces=new List<int>();
        for(int i=0;i<n;i++){
            int corner=i/(steps+1);
            float a=(corner+i%(steps+1)/(float)steps)*Mathf.PI*.5f;
            var p=new Vector3((corner==0||corner==3?1:-1)*(width*.5f-radius)+radius*Mathf.Cos(a),
                depth*.5f,(corner<2?1:-1)*(height*.5f-radius)+radius*Mathf.Sin(a));
            pts[i]=pts[i+2*n]=p;pts[i+n]=pts[i+3*n]=p-Vector3.up*depth;
            int j=(i+1)%n;
            if(i>0&&i<n-1)faces.AddRange(new int[]{0,j,i,n,n+i,n+j});
            faces.AddRange(new int[]{i+n*2,j+n*2,i+n*3,j+n*2,j+n*3,i+n*3});
        }
        mesh.vertices=pts;mesh.triangles=faces.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var rend=obj.gameObject.AddComponent<MeshRenderer>();rend.sharedMaterial=mat;
        rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj;
    }
    void MakeBook(){
        var shell=TabletFinish(new Color(.28f,.33f,.34f),.64f);
        var glass=TabletFinish(new Color(.012f,.017f,.021f),.13f);
        var under=TabletFinish(new Color(.074f,.127f,.154f));
        night=TabletFinish(new Color(.045f,.072f,.098f));
        teal=TabletFinish(new Color(.036f,.31f,.28f));
        var water=TabletFinish(new Color(.35f,.92f,.79f));
        standDock=ChildOf(rack,"Tablet dock");
        standDock.localPosition=new Vector3(-.48f,.124f,-.263f);
        standDock.localRotation=Quaternion.Euler(-55,-54,0);
        Surface(standDock,"Backrest",shell,new Vector3(0,-.019f,-.03f),.13f,.15f,.012f,.014f);
        Surface(standDock,"Pad",glass,new Vector3(0,-.012f,-.03f),.124f,.142f,.01f,.012f);
        Surface(standDock,"Ledge",shell,new Vector3(0,0,-.114f),.167f,.009f,.037f,.004f);
        dockLight=Surface(standDock,"Dock light",water,new Vector3(0,.019f,-.114f),.071f,.003f,.001f,.0014f);
        var foot=Surface(standDock,"Foot",shell,Vector3.zero,.15f,.086f,.012f,.014f);
        foot.localRotation=Quaternion.Euler(55,0,0);
        foot.localPosition=standDock.InverseTransformPoint(rack.TransformPoint(-.445f,.018f,-.287f));
        var hinge=Surface(standDock,"Hinge",shell,new Vector3(0,-.035f,-.077f),.075f,.057f,.041f,.009f);
        hinge.localRotation=Quaternion.Euler(25,0,0);
        book=ChildOf(rack,"Rules tablet");
        Surface(book,"Aluminium",shell,Vector3.zero,.322f,.22f,.010f,.016f);
        Surface(book,"Glass",glass,new Vector3(0,.0056f,0),.320f,.218f,.002f,.015f);
        Surface(book,"Screen",night,new Vector3(0,.0069f,0),.298f,.196f,.001f,.009f);
        Surface(book,"Camera",under,new Vector3(0,.007f,.103f),.004f,.004f,.001f,.002f);
        Surface(book,"Home",shell,new Vector3(0,.007f,-.103f),.050f,.0018f,.001f,.0009f);
        Surface(book,"Button",shell,new Vector3(.105f,0,.1106f),.027f,.002f,.004f,.0008f);
        Surface(book,"Navigation",under,new Vector3(-.110f,.00765f,0),.074f,.194f,.0007f,.008f);
        tabLight=Surface(book,"Selected",teal,new Vector3(-.110f,.0084f,0),.066f,.0179f,.0006f,.005f);
        thumbBar=Surface(book,"Scroll",water,new Vector3(.143f,.008f,0),.002f,.025f,.0005f,.001f);
        touchDot=Surface(book,"Contact",water,new Vector3(0,.011f,0),.006f,.006f,.0006f,.003f);
        ink=new Material(Resources.Load<Shader>("TabletInk"));tabletAssets.Add(ink);
        ink.mainTexture=callout.font.material.mainTexture;
        for(int i=0;i<10;i++){
            var tab=tabs[i]=TrialText(book,.0126f);tab.text=SoloGuide.Titles[i];
            tab.transform.localPosition=new Vector3(-.110f,.0094f,FirstTab-i*TabStep);
        }
        for(int i=0;i<lines.Length;i++){
            var t=lines[i]=TrialText(book,.0111f);
            t.anchor=TextAnchor.MiddleLeft;t.alignment=TextAlignment.Left;
            t.GetComponent<Renderer>().sharedMaterial=ink;
        }
        DockTablet();SelectGuide(0);
    }
    void DisposeTablet(){
        if(Application.isPlaying)foreach(var a in tabletAssets)if(a)Destroy(a);
        tabletAssets.Clear();
    }
    void SelectGuide(int i){
        chapter=i;scrollSpeed=0;swiping=-1;
        tabLight.localPosition=new Vector3(-.110f,.0084f,FirstTab-i*TabStep);
        for(int j=0;j<tabs.Length;j++)tabs[j].color=j==i?Color.white:new Color(.73f,.83f,.86f);
        content.Clear();baselines.Clear();titles.Clear();
        float y=0;
        var sections=language==0?SoloGuide.Pages[i]:SoloGuideText.Sections(language,i);
        foreach(string section in sections){
            var rows=section.Split('\n');
            for(int r=0;r<rows.Length;r++){
                baselines.Add(y);titles.Add(r==0);content.Add(rows[r]);
                y+=r==0?.0195f:.0156f;
            }
            y+=.010f;
        }
        scrollMax=Mathf.Max(0,baselines[baselines.Count-1]-.163f);
        PaintGuide(offsets[i]);
    }
    void PaintGuide(float offset){
        offset=offsets[chapter]=Mathf.Clamp(offset,0,scrollMax);
        int k=0;
        for(int j=0;j<content.Count;j++){
            float z=.081f+offset-baselines[j];
            if(z>.106f)continue;
            if(z<-.106f)break;
            var t=lines[k++];
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            if(t.text!=content[j]||t.characterSize<=0){
                t.text=content[j];
                FitTabletLine(t,titles[j]?.0144f:.0111f,.197f);
            }
            t.color=titles[j]?seaInk:whiteInk;
            t.transform.localPosition=new Vector3(-.061f,.0094f,z);
        }
        for(;k<lines.Length;k++)lines[k].gameObject.SetActive(false);
        thumbBar.gameObject.SetActive(scrollMax>0);
        if(scrollMax>0)thumbBar.localPosition=new Vector3(.143f,.008f,.077f-.154f*offset/scrollMax);
    }
    void TabletClip(){
        var axis=book.forward/book.lossyScale.z;
        ink.SetVector("_Axis",new Vector4(axis.x,axis.y,axis.z,-Vector3.Dot(book.position,axis)));
    }
    void DockTablet(){
        book.SetPositionAndRotation(standDock.position,standDock.rotation);
        dockLight.gameObject.SetActive(false);
        touchDot.gameObject.SetActive(false);TabletClip();
    }
    void HoldTablet(int h,Vector3 grip){
        if(!bookOpen){bookOpen=true;oldScale=Time.timeScale;Time.timeScale=0;}
        localPin=grip;relativePose=Quaternion.Inverse(tracking.angles[h])*book.rotation;
        bookHand=h;armed[h]=false;
        if(swiping==h)swiping=-1;
        Play(0);
    }
    void CloseBook(){
        if(!bookOpen)return;
        bookOpen=false;Time.timeScale=oldScale;swiping=bookHand=-1;
        bookLock=nextButton=lockInput=Time.unscaledTime+.30f;
        for(int h=0;h<2;h++){armed[h]=pointKnown[h]=false;downOnKey[h]=true;}
        scrollSpeed=0;DockTablet();
    }
    bool FollowGrip(){
        int h=bookHand;
        if(!tracking.valid[h]){CloseBook();return true;}
        Quaternion rotation=tracking.angles[h]*relativePose;
        Vector3 pos=tracking.points[h]-rotation*Vector3.Scale(localPin,book.lossyScale);
        if(Vector3.Distance(pos,eye.transform.position)>.98f){CloseBook();return true;}
        book.SetPositionAndRotation(pos,rotation);
        bool near=Vector3.Distance(pos,standDock.position)<.115f;
        dockLight.gameObject.SetActive(near);
        TabletClip();
        if(tracking.ended[h]){
            bookHand=-1;
            // Away from the cradle the reader can park the display in space
            // and use either hand. The vacant cradle is a second return target.
            if(near||book.localPosition.y<-.04f){CloseBook();return true;}
        }
        return false;
    }
    bool ReadBook(){
        if(tableSettingsOpen)return true;
        if(!bookOpen){
            bool show=!customPack&&!lounge&&!tracking.calibrating;
            if(book.gameObject.activeSelf!=show){book.gameObject.SetActive(show);standDock.gameObject.SetActive(show);}
            if(Time.unscaledTime<bookLock)return true;
            if(!show||tileHand>=0||endGrip[0]+endGrip[1]!=0||waterHand>=0||
                held[0]>=0||held[1]>=0){armed[0]=armed[1]=false;swiping=-1;return false;}
            if(lastStyle!=selectedStyle){lastStyle=selectedStyle;SelectGuide(selectedStyle);}
            TabletClip();
        }else{
            if(tracking.resetKey){CloseBook();return true;}
            if(bookHand>=0&&FollowGrip())return true;
        }
        float dt=Mathf.Clamp(Time.unscaledDeltaTime,.004f,.045f);
        if(swiping<0&&Mathf.Abs(scrollSpeed)>.003f){
            PaintGuide(offsets[chapter]+scrollSpeed*dt);scrollSpeed*=Mathf.Exp(-8*dt);
        }
        touchDot.gameObject.SetActive(false);
        bool consume=bookOpen;
        for(int h=0;h<2;h++){
            if(!tracking.valid[h]||h==bookHand){
                armed[h]=false;if(swiping==h){swiping=-1;scrollSpeed=0;}continue;
            }
            bool finger=tracking.fingers[h];
            var grip=book.InverseTransformPoint(tracking.points[h]);
            var p=book.InverseTransformPoint(finger?tracking.indexTips[h]:tracking.points[h]);
            if(bookOpen&&bookHand<0){
                var dock=standDock.InverseTransformPoint(finger?tracking.indexTips[h]:tracking.points[h]);
                if(Mathf.Abs(dock.x)<.065f&&Mathf.Abs(dock.z+.03f)<.068f&&Mathf.Abs(dock.y)<.026f&&
                    (tracking.began[h]||tracking.triggerDown[h])){CloseBook();return true;}
            }
            bool rim=Mathf.Abs(grip.x)>.133f||Mathf.Abs(grip.z)>.083f;
            if(bookHand<0&&tracking.began[h]&&rim&&Mathf.Abs(grip.x)<.19f&&
                Mathf.Abs(grip.z)<.14f&&Mathf.Abs(grip.y)<.046f){
                HoldTablet(h,grip);consume=true;continue;
            }
            bool inside=Mathf.Abs(p.x)<=ScreenX&&Mathf.Abs(p.z)<=ScreenZ;
            if(!inside||p.y>.028f||p.y<-.030f)armed[h]=p.y>.019f;
            if(swiping==h){
                consume=true;
                if(p.y<-.038f||p.y>.037f||Mathf.Abs(p.x)>.166f||Mathf.Abs(p.z)>.118f||(!finger&&!tracking.action[h])){
                    swiping=-1;continue;
                }
                float next=offsetStart+p.z-dragStart;
                if(Mathf.Abs(p.z-dragLast)>.00055f){
                    scrollSpeed=Mathf.Lerp(scrollSpeed,Mathf.Clamp((p.z-dragLast)/dt,-.86f,.86f),.46f);
                    dragLast=p.z;PaintGuide(next);
                }else scrollSpeed*=Mathf.Exp(-30*dt);
            }else if(inside&&p.y>-.022f&&p.y<(finger?.015f:.038f)&&swiping<0&&
                (finger?armed[h]&&!tracking.pinching[h]:tracking.triggerDown[h])){
                armed[h]=false;consume=true;scrollSpeed=0;
                if(p.x<-.073f){
                    int tab=Mathf.Clamp(Mathf.RoundToInt((FirstTab-p.z)/TabStep),0,9);
                    if(chapter!=tab){SelectGuide(tab);Play(0);}
                }else{
                    swiping=h;dragLast=dragStart=p.z;offsetStart=offsets[chapter];
                }
            }
            if(inside&&p.y>-.026f&&p.y<.022f){
                touchDot.gameObject.SetActive(true);touchDot.localPosition=new Vector3(p.x,.011f,p.z);
            }
        }
        return consume;
    }
}
#endif
