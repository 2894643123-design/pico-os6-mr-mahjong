#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_PICO || TABLE_DESKTOP
using UnityEngine;

// Presentation only. Positions are relative to the felt, even if the prop belongs to a seat.
public sealed class SalonToy
{
    const float Duration=3.04f, PassTime=.68f;
    const int MaxBubbles=18, Columns=12, Rows=7, Stride=(Rows+1)*Columns;
    readonly Transform desk,toy;
    readonly TextMesh label;
    readonly Mesh pearls;
    readonly Material enamel;
    readonly Texture2D palette;
    readonly Transform wheel;
    readonly Vector3[] vertices=new Vector3[MaxBubbles*Stride];
    readonly Vector3[] normals=new Vector3[MaxBubbles*Stride];
    readonly Vector2[] uv=new Vector2[MaxBubbles*Stride];
    static readonly Vector3 Near=new Vector3(.142f,.054f,-.255f);
    static readonly Vector3 Far=new Vector3(.142f,.054f,.29f);
    static readonly Vector3 Pivot=new Vector3(0,.076f,.008f);
    int total,red,shown,preview;
    float started,passAt,spinAt;
    Vector3 origin;
    Quaternion orientation;
    bool visible,introducing,away,inHand,aggregate,masked;
    public bool Intro { get { return visible && introducing && Time.time-started<Duration; } }

    public SalonToy(Transform desk,Transform toy,Material lit,TextMesh label)
    {
        this.desk=desk;
        this.toy=toy;
        this.label=label;
        label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;
        label.characterSize=.014f*10/Mathf.Max(1,label.fontSize);
        label.color=new Color(.98f,.88f,.64f);
        label.transform.localScale=Vector3.one;
        label.transform.rotation=desk.rotation*Quaternion.Euler(90,0,0);
        // One draw call for all bubbles. No colliders, pickup regions or random game state.
        wheel=new GameObject("Foam · wheel").transform;
        wheel.SetParent(toy,false);
        wheel.localPosition=Pivot;
        pearls=new Mesh{name="Whale · pearls"};
        pearls.MarkDynamic();
        var triangles=new int[MaxBubbles*Rows*Columns*6];
        int index=0;
        for(int k=0;k<MaxBubbles;k++)
        for(int j=0;j<=Rows;j++)
        for(int i=0;i<Columns;i++)
        {
            float a=2*Mathf.PI*i/Columns, b=Mathf.PI*(.5f-(float)j/Rows);
            int v=k*Stride+j*Columns+i;
            normals[v]=new Vector3(Mathf.Cos(b)*Mathf.Sin(a),Mathf.Sin(b),-Mathf.Cos(b)*Mathf.Cos(a));
            if(j==Rows)continue;
            int next=k*Stride+j*Columns+(i+1)%Columns;
            triangles[index++]=v;triangles[index++]=next;triangles[index++]=v+Columns;
            triangles[index++]=next;triangles[index++]=next+Columns;triangles[index++]=v+Columns;
        }
        pearls.vertices=vertices;pearls.normals=normals;pearls.uv=uv;
        pearls.triangles=triangles;
        wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=pearls;
        var render=wheel.gameObject.AddComponent<MeshRenderer>();
        render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        palette=new Texture2D(4,2,TextureFormat.RGBA32,false);
        palette.name="Whale · glaze";
        palette.filterMode=FilterMode.Point;
        palette.wrapMode=TextureWrapMode.Clamp;
        palette.SetPixels(new[]{new Color(1,.17f,.11f),new Color(.14f,.56f,1),new Color(.91f,1,.96f),Color.white,
                                Color.white,Color.white,Color.white,Color.white});
        palette.Apply(false,true);
        enamel=new Material(lit.shader){name="Whale · bubbles",color=Color.white,mainTexture=palette};
        if(enamel.HasProperty("_BaseMap"))enamel.SetTexture("_BaseMap",palette);
        if(enamel.HasProperty("_Smoothness"))enamel.SetFloat("_Smoothness",.62f);
        if(enamel.HasProperty("_Glossiness"))enamel.SetFloat("_Glossiness",.62f);
        render.sharedMaterial=enamel;
        Hide();
    }

    public void Dispose()
    {
        if(pearls)Object.Destroy(pearls);
        if(enamel)Object.Destroy(enamel);
        if(palette)Object.Destroy(palette);
        if(wheel)Object.Destroy(wheel.gameObject);
    }
    public void Hide()
    {
        visible=introducing=inHand=false;
        toy.gameObject.SetActive(false);
        label.gameObject.SetActive(false);
    }
    public void Show(int count,int red)
    {
        if(count<=0){Hide();return;}
        total=shown=count;
        this.red=Mathf.Clamp(red,0,total);
        aggregate=total>MaxBubbles;
        preview=aggregate ? (red>0 && red<total ? 2 : 1) : count;
        started=Time.time;
        passAt=spinAt=started-2;
        introducing=visible=true;
        away=inHand=masked=false;
        toy.gameObject.SetActive(true);
        label.gameObject.SetActive(aggregate);
        label.text=aggregate ? (this.red+"   ·   "+(total-this.red)) : "";
        LabelAt(0,0,-.15f);
        wheel.localRotation=Quaternion.identity;
        Dyes(false);
        Opening(0);
    }
    static float Ease(float f){return Mathf.SmoothStep(0,1,f);}
    void Pose(Vector3 p,Quaternion r)
    {
        toy.SetPositionAndRotation(desk.TransformPoint(p),desk.rotation*r);
    }
    void LabelAt(float x,float y,float z)
    {
        label.transform.SetPositionAndRotation(desk.TransformPoint(x,y+.0065f,z),desk.rotation*Quaternion.Euler(90,0,0));
    }
    void Dyes(bool neutral)
    {
        int split=aggregate ? (red==0?0:1) : red;
        for(int k=0;k<MaxBubbles;k++)
        for(int j=0;j<Stride;j++)
        {
            // Small glints are baked into the surface, preserving legibility in a dim room.
            var n=normals[k*Stride+j];
            int dye=neutral ? 2 : k<split ? 0 : 1;
            bool glint=n.y>.58f && n.x<-.26f && n.z>.36f;
            uv[k*Stride+j]=new Vector2((dye+.5f)*.25f,glint?.75f:.25f);
        }
        pearls.uv=uv;
    }
    void Bead(int k,Vector3 p,float radius)
    {
        int start=k*Stride;
        for(int j=start;j<start+Stride;j++) vertices[j]=p+radius*normals[j];
    }
    static Vector3 OnRim(float a)
    {
        return new Vector3(.017f*Mathf.Sin(a),.0046f,.017f*Mathf.Cos(a));
    }
    void Ring()
    {
        int n=Mathf.Min(6,shown);
        for(int k=0;k<MaxBubbles;k++)
        {
            if(k<n)Bead(k,OnRim(2*Mathf.PI*k/n),.006f);
            else Bead(k,Vector3.zero,0);
        }
        pearls.vertices=vertices;
        pearls.RecalculateBounds();
    }
    static Quaternion Heading(bool bot){return Quaternion.Euler(0,bot?33:-146,0);}
    void Opening(float elapsed)
    {
        // Surface, show a shallow arc of coloured bubbles, then draw them into a whirlpool.
        float rise=Ease(elapsed/.51f);
        float whirl=Ease((elapsed-1.20f)/1.10f);
        float descend=Ease((elapsed-2.25f)/(Duration-2.25f));
        float turn=Ease((elapsed-2.04f)/.94f);
        var at=Vector3.Lerp(new Vector3(0,.065f+.057f*rise,.034f),Near,descend);
        at.y+=.047f*Mathf.Sin(Mathf.PI*descend);
        float tilt=(12*rise+10*whirl)*(1-descend);
        Pose(at,Quaternion.Euler(tilt,-146-34*rise*(1-turn)+360*turn,6*Mathf.Sin(whirl*Mathf.PI)));
        if(elapsed>=2.19f)
        {
            wheel.localRotation=Quaternion.Euler(0,270*Ease((elapsed-2.19f)/.75f),0);
            return;
        }
        for(int k=0;k<preview;k++)
        {
            int row=k/9, col=k%9, width=Mathf.Min(9,preview-9*row);
            float x=(col-(width-1)*.5f)*.036f;
            float pop=Ease((elapsed-.10f-.31f*k/preview)/.28f);
            Vector3 start=new Vector3(x,.248f-.036f*row-x*x*.65f,-.034f-row*.03f);
            start.y+=.004f*Mathf.Sin(5*elapsed+k*.7f);
            float angle=k*2*Mathf.PI/preview + whirl*(3.9f*Mathf.PI);
            var rim=OnRim(angle);
            float orbit=Mathf.Sin(Mathf.PI*whirl);
            var swirl=rim+new Vector3(.075f*orbit*Mathf.Sin(angle),.036f*orbit,.075f*orbit*Mathf.Cos(angle));
            var from=wheel.InverseTransformPoint(desk.TransformPoint(start));
            var center=Vector3.Lerp(rim,Vector3.Lerp(from,swirl,whirl),pop);
            float radius=Mathf.Lerp(.014f,k<6?.006f:0,whirl)*pop;
            Bead(k,center,radius);
        }
        for(int k=preview;k<MaxBubbles;k++)Bead(k,Vector3.zero,0);
        pearls.vertices=vertices;
        pearls.RecalculateBounds();
    }
    public void Tick(int count,bool bot,bool held)
    {
        if(!visible)return;
        float now=Time.time;
        if(introducing)
        {
            float elapsed=now-started;
            if(elapsed>=2.19f && !masked)
            {
                masked=true;
                Dyes(true);
                Ring();
                label.gameObject.SetActive(false);
            }
            if(elapsed<Duration)
            {
                if(!held)Opening(elapsed);
                return;
            }
            introducing=false;
            label.gameObject.SetActive(true);
            label.text=shown+" / "+total;
            if(!held)Pose(Near,Heading(false));
            masked=false;
        }
        count=Mathf.Max(0,count);
        if(shown!=count)
        {
            shown=count;total=Mathf.Max(total,count);
            label.text=shown+" / "+total;
            spinAt=now;
            Ring();
        }
        if(away!=bot || (!held&&inHand))
        {
            away=bot;
            passAt=now;
            origin=desk.InverseTransformPoint(toy.position);
            orientation=Quaternion.Inverse(desk.rotation)*toy.rotation;
        }
        inHand=held;
        float spin=Ease((now-spinAt)/.50f);
        wheel.localRotation=Quaternion.Euler(0,270+360*spin,0);
        if(bot)LabelAt(.05f,0,.29f);else LabelAt(.045f,0,-.30f);
        if(held)return;
        float travel=Ease((now-passAt)/PassTime);
        var pos=Vector3.Lerp(origin,bot?Far:Near,travel);
        float arch=Mathf.Sin(Mathf.PI*travel);
        pos.y+=.135f*arch;
        var rot=travel>=1 ? Heading(bot) : Quaternion.Slerp(orientation,Heading(bot),travel);
        rot*=Quaternion.Euler(-11*arch,360*spin,5*arch);
        Pose(pos,rot);
    }
}
#endif
