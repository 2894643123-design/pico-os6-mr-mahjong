#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_PICO || TABLE_DESKTOP
using System;
using UnityEngine;
using UnityEngine.Rendering;

// Desk-local bath toy effect. A stream and its wake are drawn in one mesh.
// Open iridescent edges leave the background visible through each bubble
// without needing a transparent shader variant in the headset player.
public sealed class SalonSpray : MonoBehaviour {
    public static SalonSpray Create(Transform desk,Material lit){
        var root=new GameObject("Tide · bath foam");
        root.transform.SetParent(desk,false);
        var spray=root.AddComponent<SalonSpray>();
        spray.Init(lit);
        return spray;
    }
    const int Aqua=0,Pearl=1,Pool=2;
    const float Life=.86f,Flight=.31f,Pour=.164f;
    readonly Vector3[] verts=new Vector3[3600],norms=new Vector3[3600];
    readonly int[][] faces={new int[12000],new int[9500],new int[4200]};
    readonly int[] used=new int[3];
    readonly Material[] paints=new Material[3];
    readonly AudioClip[] clips=new AudioClip[2];
    readonly Vector3[] circle=new Vector3[48];
    readonly Vector2[] seeds=new Vector2[24];
    Mesh mesh;
    MeshRenderer display;
    AudioSource sound;
    Transform viewer;
    Vector3 a,b,across,normal,along;
    float began,height;
    int count;
    bool wet;
    public void Splash(Vector3 start,Vector3 end,bool water){
        a=start;b=end;wet=water;began=Time.time;
        height=Mathf.Clamp(Vector3.Distance(a,b)*.18f,.048f,.186f);
        across=Vector3.Cross(Vector3.up,b-a).normalized;
        if(across.sqrMagnitude<.5f)across=Vector3.right;
        normal=b.y<.112f?Vector3.up:Vector3.ProjectOnPlane(a-b,Vector3.up).normalized;
        if(normal.sqrMagnitude<.5f)normal=Vector3.up;
        along=Vector3.Cross(normal,across);
        b+=normal*.0035f;
        sound.transform.localPosition=a;
        sound.clip=clips[water?1:0];sound.Play();
        display.enabled=true;enabled=true;
        Show(0);
    }
    public void Clear(){
        if(display)display.enabled=false;
        if(sound)sound.Stop();
        enabled=false;
    }
    void Init(Material source){
        mesh=new Mesh{name="Tide contours"};
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        display=gameObject.AddComponent<MeshRenderer>();
        display.shadowCastingMode=ShadowCastingMode.Off;
        display.receiveShadows=false;
        display.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        paints[Aqua]=Tint(source,new Color32(81,209,226,255),.26f);
        paints[Pearl]=Tint(source,new Color32(225,255,251,255),.41f);
        paints[Pool]=Tint(source,new Color32(23,136,160,255),.11f);
        display.sharedMaterials=paints;
        mesh.vertices=verts;mesh.subMeshCount=paints.Length;
        var camera=Camera.main;if(camera)viewer=camera.transform;
        for(int i=0;i<circle.Length;i++){
            float t=i*2*Mathf.PI/circle.Length;
            circle[i]=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);
        }
        var rng=new System.Random(978);
        for(int i=0;i<seeds.Length;i++)
            seeds[i]=new Vector2((float)rng.NextDouble(),(float)rng.NextDouble());
        sound=new GameObject("Sea glass").AddComponent<AudioSource>();
        sound.transform.SetParent(transform,false);
        sound.playOnAwake=false;sound.spatialBlend=.68f;sound.minDistance=.63f;
        sound.maxDistance=3.1f;sound.dopplerLevel=0;sound.volume=.56f;
        clips[0]=Voices(false);clips[1]=Voices(true);
        Clear();
    }
    static Material Tint(Material source,Color color,float glow){
        var m=new Material(source);
        m.mainTexture=null;
        m.DisableKeyword("_NORMALMAP");m.DisableKeyword("_PARALLAXMAP");
        m.color=color;
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",.12f);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.82f);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.82f);
        if(m.HasProperty("_EmissionColor")){
            m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*glow);
        }
        return m;
    }
    void OnDestroy(){
        if(mesh)Destroy(mesh);
        foreach(var paint in paints)if(paint)Destroy(paint);
        foreach(var clip in clips)if(clip)Destroy(clip);
    }
    void Update(){
        float t=Time.time-began;
        if(t>=Life){Clear();return;}
        Show(t);
    }
    void Show(float t){
        count=used[0]=used[1]=used[2]=0;
        if(wet){Stream(t);if(t>Flight)Land(t-Flight);}
        else Foam(t);
        // All geometry is pooled. Only active faces are submitted.
        mesh.SetVertices(verts);mesh.SetNormals(norms);
        for(int i=0;i<3;i++)mesh.SetTriangles(faces[i],0,used[i],i,false);
        mesh.bounds=new Bounds((a+b)*.5f,Vector3.one*(Vector3.Distance(a,b)+1.1f));
    }
    Vector3 Arc(float f){
        return Vector3.LerpUnclamped(a,b,f)+Vector3.up*(height*4*f*(1-f));
    }
    void Stream(float t){
        float head=Mathf.Clamp01(t/Flight),tail=Mathf.Clamp01((t-Pour)/Flight);
        if(head-tail>.001f){
            const int sections=19;
            for(int i=0;i<=sections;i++){
                float u=i/(float)sections,f=Mathf.Lerp(tail,head,u);
                float rad=.0061f+.0016f*Mathf.Sin(33*f-116*t);
                rad*=Mathf.Clamp01((head-tail)*9f)*Mathf.Clamp01(10*Mathf.Min(1-u,u)+.06f);
                Vector3 path=b-a+Vector3.up*(height*4*(1-2*f));
                Vector3 y=Vector3.Cross(path,across).normalized;
                Ring(Arc(f),across,y,rad,8);
                if(i>0)Join(8,Aqua,1);
            }
            Drop(Arc(head),Vector3.up,.0067f,.0076f,Aqua);
        }
        for(int i=0;i<11;i++){
            float f=(t-Pour*seeds[i].x)/Flight;
            if(f<=0||f>=1)continue;
            float s=4*f*(1-f);
            Vector3 drift=(across*(seeds[i].y-.5f)+Vector3.up*(seeds[i+1].x-.5f))*(s*.062f);
            Drop(Arc(f)+drift,(b-a)+Vector3.up*(height*4*(1-2*f)),.0029f,.0052f,i%4==0?Pearl:Aqua);
        }
    }
    void Land(float age){
        float fade=1-Mathf.SmoothStep(0,1,(age-.36f)/.19f);
        float cover=Mathf.SmoothStep(0,1,age/.10f)*fade;
        float radius=.043f*cover;
        // A shallow asymmetric wet patch, with a reflected crescent.
        if(radius>.0002f){
            int pole=count;
            Put(b+normal*.0025f,normal);
            for(int j=0;j<24;j++){
                Vector3 h=circle[j*2];
                var d=across*h.x+along*(h.y*.78f);
                Put(b+d*(radius*(.85f+.25f*seeds[j].x)),(normal+d*.32f).normalized);
            }
            for(int j=0;j<24;j++)Face(Pool,pole,pole+1+j,pole+1+(j+1)%24);
            Rim(b+normal*.0029f,across,along,normal,radius*.62f,.0019f*fade,20,12,Pearl);
        }
        for(int j=0;j<2;j++){
            float p=(age-.096f*j)/.36f;
            if(p<=0||p>=1)continue;
            Rim(b+normal*.003f,across,along,normal,.019f+.086f*(p*(2-p)),.0026f*(1-p),0,48,j==0?Aqua:Pearl);
        }
        for(int i=0;i<20;i++){
            float x=age-.09f*seeds[i].y;
            if(x<=0)continue;
            Vector3 uv=circle[(i*19)%48];
            float speed=.32f+.31f*seeds[i].x;
            Vector3 velocity=(across*uv.x+along*uv.y)*speed+normal*(.54f+seeds[i].y*.47f)+Vector3.up*.25f;
            Vector3 p=b+velocity*x-Vector3.up*(4.90f*x*x);
            if(p.y<.007f||x>.36f||Vector3.Dot(p-b,normal)<-.001f)continue;
            float r=(.003f+.004f*seeds[i].x)*Mathf.Clamp01((.36f-x)*11);
            Drop(p,velocity-Vector3.up*(9.8f*x),r,r*1.32f,i%3==0?Pearl:Aqua);
        }
    }
    void Foam(float t){
        Vector3 eye=viewer?transform.InverseTransformPoint(viewer.position):a+Vector3.back;
        for(int i=0;i<9;i++){
            float f=(t-i*.026f)/.63f;
            if(f<0||f>1)continue;
            Vector3 p=a+Vector3.up*(.022f+(.125f+.098f*seeds[i].x)*f);
            p+=across*(.022f*Mathf.Sin(f*5.8f+i*2f)+f*.205f*(seeds[i].y-.5f));
            float r=(.010f+.013f*seeds[i].y)*Mathf.Clamp01(f*11+.3f)*Mathf.Clamp01((1-f)*11);
            Vector3 z=(eye-p).normalized;
            Vector3 x=Vector3.Cross(Vector3.up,z).normalized,y=Vector3.Cross(z,x);
            Rim(p,x,y,z,r,r*.103f,0,48,Aqua);
            Rim(p+z*.0005f,x,y,z,r*.78f,r*.126f,11,8,Pearl);
            Rim(p+z*.0005f,x,y,z,r*.91f,r*.085f,33,6,Pearl);
            Drop(p+(x*.44f+y*.47f)*r,z,r*.12f,r*.08f,Pearl);
        }
    }
    void Put(Vector3 p,Vector3 norm){verts[count]=p;norms[count]=norm;count++;}
    void Face(int mat,int u,int v,int w){
        int q=used[mat];var a=faces[mat];
        a[q]=u;a[q+1]=v;a[q+2]=w;used[mat]=q+3;
    }
    void Rim(Vector3 p,Vector3 x,Vector3 y,Vector3 z,float radius,float w,int from,int steps,int mat){
        for(int j=0;j<=steps;j++){
            Vector3 q=circle[(from+j)%48],dir=x*q.x+y*q.y;
            int k=count;
            Put(p+dir*radius,z);Put(p+dir*(radius-w),z);
            if(j>0){Face(mat,k-2,k,k+1);Face(mat,k-2,k+1,k-1);}
        }
    }
    void Ring(Vector3 p,Vector3 x,Vector3 y,float r,int sides){
        for(int j=0;j<sides;j++){
            var h=circle[j*(48/sides)];
            var radial=x*h.x+y*h.y;
            Put(p+radial*r,radial);
        }
    }
    void Join(int sides,int mat,int sheen=-1){
        int last=count-2*sides;
        for(int i=0;i<sides;i++){
            int next=last+(i+1)%sides,k=last+i;
            int color=i==sheen?Pearl:mat;
            Face(color,k,next,next+sides);Face(color,k,next+sides,k+sides);
        }
    }
    void Drop(Vector3 p,Vector3 axis,float r,float l,int mat){
        Vector3 z=axis.sqrMagnitude>.00001f?axis.normalized:Vector3.up;
        Vector3 x=Vector3.Cross(z,Mathf.Abs(z.x)>.89f?Vector3.forward:Vector3.right).normalized;
        Vector3 y=Vector3.Cross(z,x);
        int first=count;
        for(int j=0;j<5;j++){
            Vector3 q=circle[j*6];
            for(int i=0;i<8;i++){
                Vector3 h=circle[i*6],outward=x*h.x+y*h.y;
                Put(p+outward*(q.y*r)-z*(q.x*l),outward*q.y-z*q.x);
            }
            if(count>first+8)Join(8,mat);
        }
    }

    // Short, softly filtered recordings synthesized once per table. All sound
    // randomness stays local and cannot disturb the game or shuffle sequence.
    static AudioClip Voices(bool water){
        const int rate=32000;
        var data=new float[(int)(rate*Life)];
        var rng=new System.Random(water?587:712);
        int count=water?82:7;
        for(int j=0;j<count;j++){
            float onset=water?(j<9?j*.021f:Flight+Mathf.Pow((float)rng.NextDouble(),2)*.31f):j*.069f;
            float depth=(float)rng.NextDouble();
            float baseHz=water?490+depth*2010:408+depth*486;
            float decay=water?.006f+.014f*(1-depth):.029f;
            float strength=water?(j<9?.025f:.046f):.129f;
            int offset=(int)(onset*rate);
            float phase=0;
            for(int k=offset;k<data.Length&&k-offset<rate*decay*7;k++){
                float t=(k-offset)/(float)rate;
                phase+=2*Mathf.PI*baseHz*(1+.42f*(1-Mathf.Exp(-t*61)))/rate;
                float env=(1-Mathf.Exp(-t*840))*Mathf.Exp(-t/decay);
                data[k]+=strength*env*(Mathf.Sin(phase)+.13f*Mathf.Sin(phase*1.98f));
            }
        }
        float low=0,high=0;
        for(int k=0;k<data.Length;k++){
            float t=k/(float)rate;
            float x=(float)rng.NextDouble()*2-1;
            low+=.36f*(x-low);high+=.063f*(low-high);
            float hush=.035f*Mathf.SmoothStep(0,1,t/.04f)*Mathf.Clamp01(1-t/.33f);
            float d=t-Flight;
            if(water&&d>0)hush+=.27f*(1-Mathf.Exp(-d*175))*Mathf.Exp(-d*11);
            data[k]=Mathf.Clamp(data[k]+(low-high)*hush,-.64f,.64f)*Mathf.Clamp01((Life-t)*32);
        }
        var clip=AudioClip.Create(water?"Little tide":"Pearls",data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
}
#endif
