#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_PICO || TABLE_DESKTOP
using System.Collections.Generic;
using UnityEngine;

// All sculpting dimensions are millimetres. The rig and its targets are in desk-local metres.
public sealed class SalonGuest : MonoBehaviour
{
    public static SalonGuest Create(Transform desk, Material lit)
    {
        var guest = Child(desk, "The porcelain guest").gameObject.AddComponent<SalonGuest>();
        guest.Sculpt(lit);
        guest.Pose(0);
        return guest;
    }

    // Origin at the centre of the felt. The figure stays behind the opposite rail.
    public void Reach(Vector3 localDeskPosition)
    {
        var next = localDeskPosition.x > .04f ? 1 : localDeskPosition.x < -.04f ? 0 : 1 - arm;
        if (Time.time - began < .75f) return;
        arm = next;
        aim = new Vector3(Mathf.Clamp(localDeskPosition.x,-.40f,.40f),
                          Mathf.Clamp(localDeskPosition.y,.037f,.18f),
                          Mathf.Clamp(localDeskPosition.z,.035f,.44f));
        began = Time.time;
    }

    const float Upper = .261f, Lower = .237f;
    readonly Transform[] sleeves=new Transform[2], cuffs=new Transform[2], hands=new Transform[2];
    Transform jacket, face;
    Material silk;
    Texture2D dyes;
    readonly List<Mesh> meshes = new List<Mesh>();
    int arm;
    float began = -10;
    Vector3 aim;

    void OnDisable() { began = -10; }
    void OnDestroy()
    {
        foreach (Mesh mesh in meshes) if (mesh) Destroy(mesh);
        if (silk) Destroy(silk);
        if (dyes) Destroy(dyes);
    }

    static Transform Child(Transform p, string title)
    {
        var node = new GameObject(title).transform;
        node.SetParent(p,false);
        return node;
    }
    static Vector3 V(float x, float y, float z) { return new Vector3(x,y,z); }
    static float Ease(float t) { return Mathf.SmoothStep(0,1,t); }

    void LateUpdate() { Pose(Time.time); }
    void Pose(float now)
    {
        float t = now - began;
        float focus = Ease(t/.28f) * (1-Ease((t-.63f)/.52f));
        float reach = Ease((t-.07f)/.40f) * (1-Ease((t-.56f)/.47f));
        float lift = Mathf.Sin(reach*Mathf.PI);
        float breath = Mathf.Sin(1.67f*now);
        float drift = Mathf.Sin(.74f*now)*.6f + Mathf.Sin(1.27f*now)*.4f;
        float look = Mathf.Atan2(aim.x,.62f-aim.z)*Mathf.Rad2Deg;
        jacket.localPosition = V(0,.0024f*breath,.675f);
        jacket.localRotation = Quaternion.Euler(-1.8f-.7f*breath-8*focus,-.19f*focus*look,1.3f*focus*(arm==1?-1:1));
        face.localRotation = Quaternion.Euler(-8+2*drift-7*focus,4.5f*drift-.42f*focus*look,1.4f*breath);

        for (int i=0; i<2; i++)
        {
            float sign = i==0 ? -1 : 1;
            Vector3 shoulder = jacket.localPosition+jacket.localRotation*V(sign*.179f,.246f,-.004f);
            Vector3 wrist = V(sign*.203f,.079f+.0016f*breath,.555f);
            Quaternion rot = Quaternion.Euler(-9,sign*19,sign*8);
            if (i==arm && reach>0)
            {
                float yaw = Mathf.Clamp(-Mathf.Atan2(aim.x-shoulder.x,shoulder.z-aim.z)*Mathf.Rad2Deg,-45,45);
                Quaternion press = Quaternion.Euler(-23,yaw,sign*14);
                Vector3 goal = aim - press*V(-sign*.024f,-.024f,-.162f);
                wrist = Vector3.Lerp(wrist,goal,reach) + Vector3.up*(lift*.088f);
                rot = Quaternion.Slerp(rot,press,reach);
            }
            // Analytic two-bone IK, using an outward elbow pole so neither sleeve crosses the chest.
            Vector3 delta = wrist-shoulder;
            float length = Mathf.Clamp(delta.magnitude,.08f,Upper+Lower-.003f);
            Vector3 axis = delta.normalized;
            wrist = shoulder+axis*length;
            Vector3 pole = Vector3.ProjectOnPlane(V(sign*.57f,-1,.64f),axis).normalized;
            float along = (length*length+Upper*Upper-Lower*Lower)/(2*length);
            Vector3 elbow = shoulder+axis*along + pole*Mathf.Sqrt(Mathf.Max(0,Upper*Upper-along*along));
            sleeves[i].localPosition = shoulder;
            sleeves[i].localRotation = Quaternion.FromToRotation(Vector3.up,elbow-shoulder);
            cuffs[i].localPosition = elbow;
            cuffs[i].localRotation = Quaternion.FromToRotation(Vector3.up,wrist-elbow);
            hands[i].localPosition = wrist;
            hands[i].localRotation = rot;
        }
    }

    // A single point-filtered colour strip serves the whole rig, one draw for each moving part.
    enum Ink { Onyx, Wool, Satin, Piping, Brass, Gold, Paper, Pearl, Jade, Rouge, Shadow, Linen, Copper, Seat, Glove, Coal }
    void Sculpt(Material lit)
    {
        var hex = new[]{"091218","1A2936","283E49","456267","AB6F37","F5C878","E4CCA5","FFF1D6",
                        "269A89","A83237","0C2026","C3AE8B","714832","4D2630","2C3B48","0D151E"};
        dyes=new Texture2D(hex.Length,1,TextureFormat.RGBA32,false);
        dyes.name="Guest · enamel samples";
        dyes.filterMode=FilterMode.Point;
        dyes.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<hex.Length;i++)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#"+hex[i],out c);
            dyes.SetPixel(i,0,c);
        }
        dyes.Apply(false,true);
        silk=new Material(lit.shader);
        silk.name="Guest · satin";
        silk.color=Color.white;
        silk.mainTexture=dyes;
        if(silk.HasProperty("_BaseMap")) silk.SetTexture("_BaseMap",dyes);
        if(silk.HasProperty("_Smoothness")) silk.SetFloat("_Smoothness",.36f);
        if(silk.HasProperty("_Glossiness")) silk.SetFloat("_Glossiness",.36f);
        if(silk.HasProperty("_Metallic")) silk.SetFloat("_Metallic",.095f);

        var pen = new Carver();
        Seated(pen);
        Mount(transform,pen,"Chair and trousers").localPosition=V(0,0,.675f);
        Jacket(pen);
        jacket=Mount(transform,pen,"Dinner coat");
        Mask(pen);
        face=Mount(jacket,pen,"Celadon");
        face.localPosition=V(0,.409f,-.026f);
        for(int i=0;i<2;i++)
        {
            Sleeve(pen,false);
            sleeves[i]=Mount(transform,pen,"Shoulder");
            Sleeve(pen,true);
            cuffs[i]=Mount(transform,pen,"Cuff");
            Glove(pen,i==0?-1:1);
            hands[i]=Mount(transform,pen,"Glove");
        }
    }
    Transform Mount(Transform parent,Carver pen,string label)
    {
        var part = Child(parent,label);
        Mesh mesh = pen.Flush(label);
        meshes.Add(mesh);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var skin = part.gameObject.AddComponent<MeshRenderer>();
        skin.sharedMaterial=silk;
        skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return part;
    }

    // Elliptical horizontal sections or oblique sections along a limb.
    struct Section
    {
        public Vector3 p;
        public float w,d;
        public Section(float y,float width,float depth,float z=0,float x=0)
        { p=V(x,y,z);w=width;d=depth; }
        public Section(Vector3 at,float width,float depth)
        { p=at;w=width;d=depth; }
    }
    static Section S(float y,float w,float d,float z=0,float x=0) { return new Section(y,w,d,z,x); }
    static Section K(Vector3 p,float w,float d) { return new Section(p,w,d); }
    static Vector3 Skin(Section[] forms,float x,float y,float relief=0)
    {
        int n=1;
        while(n<forms.Length-1 && forms[n].p.y<y) n++;
        Section a=forms[n-1], b=forms[n];
        float t=Mathf.InverseLerp(a.p.y,b.p.y,y);
        float w=Mathf.Lerp(a.w,b.w,t), d=Mathf.Lerp(a.d,b.d,t);
        Vector3 p=Vector3.Lerp(a.p,b.p,t);
        float u=(x-p.x)/w;
        return V(x,y,p.z-relief-d*Mathf.Sqrt(Mathf.Max(0,1-u*u)));
    }
    sealed class Carver
    {
        readonly List<Vector3> v=new List<Vector3>(3000);
        readonly List<Vector2> uv=new List<Vector2>(3000);
        readonly List<int> tri=new List<int>(13000);
        int Dot(Vector3 point,Ink ink)
        {
            v.Add(point*.001f);
            uv.Add(new Vector2(((int)ink+.5f)/16,.5f));
            return v.Count-1;
        }
        void Tri(int a,int b,int c) { tri.Add(a);tri.Add(b);tri.Add(c); }
        public Mesh Flush(string label)
        {
            var result=new Mesh{name=label};
            result.SetVertices(v); result.SetUVs(0,uv); result.SetTriangles(tri,0);
            result.RecalculateNormals();
            result.UploadMeshData(true);
            v.Clear();uv.Clear();tri.Clear();
            return result;
        }
        public void Turn(Ink ink,int sides,params Section[] forms)
        { Sweep(ink,sides,Vector3.up,Vector3.right,forms); }
        public void Sweep(Ink ink,int sides,Vector3 axis,Vector3 horizontal,params Section[] forms)
        {
            Vector3 u=Vector3.ProjectOnPlane(horizontal,axis).normalized;
            Vector3 w=Vector3.Cross(u,axis).normalized;
            int first=v.Count;
            for(int j=0;j<forms.Length;j++)
            {
                var section=forms[j];
                int start=v.Count;
                for(int k=0;k<sides;k++)
                {
                    float a=k*(Mathf.PI*2/sides);
                    Dot(section.p+u*(section.w*Mathf.Sin(a))-w*(section.d*Mathf.Cos(a)),ink);
                }
                if(j==0) continue;
                for(int k=0;k<sides;k++)
                {
                    int a=start+k,b=start+(k+1)%sides;
                    Tri(a-sides,a,b);Tri(a-sides,b,b-sides);
                }
            }
            int last=v.Count-sides;
            int lo=Dot(forms[0].p,ink),hi=Dot(forms[forms.Length-1].p,ink);
            for(int k=0;k<sides;k++)
            {
                int n=(k+1)%sides;
                Tri(lo,first+k,first+n); Tri(hi,last+n,last+k);
            }
        }
        public void Cord(Ink ink,float r,params Vector3[] path)
        {
            Vector3 dir=(path[path.Length-1]-path[0]).normalized;
            Vector3 baseAxis=Mathf.Abs(dir.x)>.86f ? Vector3.up : Vector3.right;
            var f=new Section[path.Length];
            for(int i=0;i<path.Length;i++) f[i]=K(path[i],r,r);
            Sweep(ink,r>5?10:6,dir,baseAxis,f);
        }
        public void Inlay(Ink ink,Vector3 p,float radius,float depth,int sides=12)
        {
            Sweep(ink,sides,Vector3.back,Vector3.right,
                K(p,radius*.95f,radius*.95f),
                K(p+Vector3.back*depth*.53f,radius,radius),
                K(p+Vector3.back*depth,radius*.8f,radius*.8f));
        }
        public void Ribbon(Ink ink,params Vector3[] pairs)
        {
            bool flip=Vector3.Cross(pairs[1]-pairs[0],pairs[2]-pairs[0]).z>0;
            int start=v.Count;
            for(int i=0;i<pairs.Length;i+=2)
            {
                Dot(pairs[i+(flip?1:0)],ink);Dot(pairs[i+(flip?0:1)],ink);
                if(i==0) continue;
                int a=start+i;
                Tri(a-2,a-1,a);Tri(a,a-1,a+1);
            }
        }
    }

    static void Seated(Carver b)
    {
        b.Turn(Ink.Seat,24,S(-322,202,172,4),S(-310,212,183,4),S(-278,207,179,4),S(-264,181,152,4));
        b.Turn(Ink.Copper,20,S(-335,195,170,4),S(-320,205,177,4));
        b.Turn(Ink.Seat,24,S(-280,194,32,159),S(90,210,33,159),S(163,203,32,158),S(185,175,31,158),S(201,86,29,158));
        b.Turn(Ink.Wool,18,S(-274,137,93),S(-227,155,119),S(-86,133,109));
        for(int s=-1;s<=1;s+=2)
        {
            for(int z=-1;z<=1;z+=2)
            {
                b.Cord(Ink.Copper,18,V(159*s,-730,z*149),V(145*s,-318,z*120));
                b.Cord(Ink.Brass,19,V(158*s,-733,z*149),V(158*s,-705,z*149));
            }
            b.Cord(Ink.Copper,18,V(s*171,-329,159),V(s*193,122,161),V(s*185,164,160));
            b.Cord(Ink.Brass,18.7f,V(s*193,103,161),V(s*193,115,161));
            b.Sweep(Ink.Wool,12,Vector3.back,Vector3.right,
                K(V(s*72,-197,33),74,70),K(V(s*85,-198,-154),65,66),
                K(V(s*95,-209,-338),58,55),K(V(s*95,-224,-386),41,42));
            b.Turn(Ink.Wool,12,S(-656,42,53,-310,s*99),S(-639,46,49,-310,s*99),
                S(-438,48,56,-324,s*99),S(-246,55,59,-340,s*96),S(-209,52,51,-338,s*95));
            b.Turn(Ink.Onyx,16,S(-730,49,102,-374,s*99),S(-707,53,116,-374,s*99),
                S(-683,47,100,-363,s*99),S(-632,42,50,-310,s*99));
        }
    }

    static void Jacket(Carver b)
    {
        Section[] coat={S(-154,152,106),S(-112,158,119),S(-18,139,99),S(58,140,97),
            S(141,159,108),S(194,176,117),S(235,194,111),S(263,183,95),
            S(282,152,82),S(306,80,62),S(309,42,44)};
        b.Turn(Ink.Wool,36,coat);
        b.Turn(Ink.Shadow,24,S(275,60,53,-6),S(318,49,45,-11),S(366,45,49,-19));
        b.Turn(Ink.Satin,32,S(286,90,71,-9),S(298,73,64,-9),S(326,62,57,-8));
        b.Turn(Ink.Gold,32,S(324,63,58,-8),S(327,63,58,-8));
        b.Turn(Ink.Onyx,24,S(328,48,48,-13),S(340,48,48,-13));
        for(int s=-1;s<=1;s+=2)
        {
            // Satin facing over the high collar. A narrow welt follows each turned edge.
            Vector3[] seam={Skin(coat,s*7,55,4),Skin(coat,s*41,133,4),Skin(coat,s*68,194,4),
                            Skin(coat,s*96,234,4),Skin(coat,s*122,272,4)};
            b.Ribbon(Ink.Satin,
                Skin(coat,0,55,4),seam[0],
                Skin(coat,s*16,133,4),seam[1],
                Skin(coat,s*31,194,4),seam[2],
                Skin(coat,s*44,234,4),seam[3],
                Skin(coat,s*53,272,4),seam[4]);
            b.Cord(Ink.Piping,1.9f,seam);
            b.Ribbon(Ink.Shadow,Skin(coat,s*54,231,7),Skin(coat,s*65,231,7),
                     Skin(coat,s*50,267,7),Skin(coat,s*110,267,7),
                     V(s*43,304,-75),V(s*61,304,-64));
            b.Cord(Ink.Brass,1.6f,V(s*43,304,-75),Skin(coat,s*48,271,7),Skin(coat,s*54,231,7));
            b.Cord(Ink.Piping,1.6f,Skin(coat,122*s,77,3),Skin(coat,128*s,143,3),Skin(coat,154*s,227,3));
        }
        b.Ribbon(Ink.Onyx,Skin(coat,-1,53,6),Skin(coat,1,53,6),
            Skin(coat,-16,133,6),Skin(coat,16,133,6),Skin(coat,-32,194,6),Skin(coat,32,194,6),
            Skin(coat,-46,239,6),Skin(coat,46,239,6),Skin(coat,-51,276,6),Skin(coat,51,276,6),
            V(-46,310,-80),V(46,310,-80));
        // Jade silk cravat and stepped clasp.
        b.Ribbon(Ink.Jade,Skin(coat,-1,112,9),Skin(coat,1,112,9),
            Skin(coat,-17,190,10),Skin(coat,17,190,10),Skin(coat,-8,249,10),Skin(coat,8,249,10));
        b.Ribbon(Ink.Satin,Skin(coat,-1,169,12),Skin(coat,1,169,12),
            Skin(coat,-9,222,12),Skin(coat,9,222,12),Skin(coat,-7,249,12),Skin(coat,7,249,12));
        b.Cord(Ink.Brass,1.5f,Skin(coat,0,237,14),Skin(coat,0,265,14),V(0,309,-84));
        var jewel=Skin(coat,0,260,15);
        b.Inlay(Ink.Gold,jewel,17,5,4);
        b.Inlay(Ink.Jade,jewel+Vector3.back*5,10,4,4);
        b.Inlay(Ink.Pearl,jewel+Vector3.back*9,3,2,4);
        for(int i=0;i<3;i++)
        {
            Vector3 p=Skin(coat,0,43-i*49,3);
            b.Inlay(Ink.Brass,p,8,4);b.Inlay(Ink.Gold,p+Vector3.back*4,4,2,4);
        }
        // Folded pocket square on the left breast.
        b.Ribbon(Ink.Rouge,Skin(coat,74,174,6),Skin(coat,133,183,6),
            Skin(coat,94,193,7),Skin(coat,123,197,7));
        b.Ribbon(Ink.Rouge,Skin(coat,87,175,8),Skin(coat,121,184,8),
            Skin(coat,108,207,7),Skin(coat,110,207,7));
        b.Cord(Ink.Satin,4.7f,Skin(coat,69,173,9),Skin(coat,102,178,9),Skin(coat,137,184,9));
    }

    static void Mask(Carver b)
    {
        // Porcelain shell with a long chin and a high, lacquered crown.
        b.Turn(Ink.Onyx,32,S(-83,34,52,11),S(-45,68,80,8),S(21,84,92,5),
            S(69,78,83,9),S(95,60,63,9),S(111,31,34,12),S(114,9,12,12));
        Section[] mask={S(-95,9,11,-53),S(-92,24,23,-52),S(-81,38,34,-47),
            S(-58,54,42,-42),S(-28,69,54,-32),S(-6,74,62,-26),
            S(24,77,62,-27),S(55,73,59,-24),S(77,61,51,-19),S(91,40,40,-14),S(98,10,14,-12)};
        b.Turn(Ink.Pearl,40,mask);
        for(int s=-1;s<=1;s+=2)
        {
            // Polished temple pivots with nested rings.
            Vector3 ear=V(s*75,-1,0);
            Vector3 normal=V(s*.92f,0,-.39f);
            b.Sweep(Ink.Brass,20,normal,Vector3.up,K(ear-normal*5,30,30),K(ear+normal*10,31,31),K(ear+normal*13,27,27));
            b.Sweep(Ink.Onyx,20,normal,Vector3.up,K(ear+normal*13,24,24),K(ear+normal*15,24,24));
            b.Sweep(Ink.Gold,16,normal,Vector3.up,K(ear+normal*15,13,13),K(ear+normal*18,10,10));
            b.Sweep(Ink.Jade,8,normal,Vector3.up,K(ear+normal*18,6,6),K(ear+normal*20,5,5));
            // Layered eyes. Their tips run into a gold line at the temple.
            b.Ribbon(Ink.Onyx,
                Skin(mask,s*10,-5,3),Skin(mask,s*10,-3,3),
                Skin(mask,s*21,-9,3),Skin(mask,s*21,1,3),
                Skin(mask,s*34,-11,3),Skin(mask,s*34,4,3),
                Skin(mask,s*45,-7,3),Skin(mask,s*45,6,3),
                Skin(mask,s*57,2,3),Skin(mask,s*57,8,3),
                Skin(mask,s*66,10,3),Skin(mask,s*66,11,3));
            Vector3 eye=Skin(mask,s*32,-4,5);
            b.Inlay(Ink.Gold,eye,4.8f,2,8);
            b.Inlay(Ink.Onyx,eye+Vector3.back*2,2,1);
            b.Ribbon(Ink.Onyx,
                Skin(mask,s*12,16,3),Skin(mask,s*12,20,3),
                Skin(mask,s*28,22,3),Skin(mask,s*28,29,3),
                Skin(mask,s*45,25,3),Skin(mask,s*45,31,3),
                Skin(mask,s*60,22,3),Skin(mask,s*60,23,3));
            b.Ribbon(Ink.Brass,
                Skin(mask,s*31,-18,3),Skin(mask,s*31,-16,3),
                Skin(mask,s*48,-15,3),Skin(mask,s*48,-9,3),
                Skin(mask,s*65,-5,3),Skin(mask,s*65,2,3),
                Skin(mask,s*70,3,3),Skin(mask,s*70,5,3));
            b.Cord(Ink.Brass,1.25f,Skin(mask,38*s,-65,2),Skin(mask,49*s,-46,2),Skin(mask,53*s,-25,2),Skin(mask,64*s,-15,2));
            b.Inlay(Ink.Rouge,Skin(mask,s*45,-25,3),4,2,4);
            b.Cord(Ink.Gold,1.8f,Skin(mask,s*64,19,2),Skin(mask,s*68,41,2),Skin(mask,s*60,63,2),
                Skin(mask,s*49,78,2),Skin(mask,s*34,88,2));
            b.Cord(Ink.Brass,1.1f,Skin(mask,8*s,48,2),Skin(mask,20*s,60,2),Skin(mask,28*s,76,2),Skin(mask,30*s,89,2));
        }
        b.Turn(Ink.Pearl,12,S(-31,4,4,-86),S(-27,10,10,-89),S(-20,8,13,-91),
            S(-5,6,8,-89),S(13,4,4,-88));
        b.Inlay(Ink.Brass,Skin(mask,0,46,2),11,4,4);
        b.Inlay(Ink.Rouge,Skin(mask,0,46,6),6.8f,2,4);
        b.Ribbon(Ink.Rouge,Skin(mask,-21,-43,3),Skin(mask,-21,-42,3),
            Skin(mask,-9,-49,3),Skin(mask,-9,-45,3),Skin(mask,0,-51,3),Skin(mask,0,-46,3),
            Skin(mask,9,-49,3),Skin(mask,9,-45,3),Skin(mask,21,-43,3),Skin(mask,21,-42,3));
        b.Inlay(Ink.Brass,Skin(mask,0,-69,2),3,2,4);
        b.Turn(Ink.Brass,24,S(87,61,68,9),S(92,60,65,9),S(95,54,58,9));
        b.Turn(Ink.Onyx,24,S(93,54,59,9),S(109,41,42,12),S(115,21,24,13));
        b.Turn(Ink.Gold,24,S(111,34,35,13),S(114,33,34,13));
    }

    static void Sleeve(Carver b,bool lower)
    {
        if(!lower)
        {
            b.Turn(Ink.Wool,16,S(-36,24,26),S(-26,48,46),S(-5,62,61),S(29,67,66),
                S(66,61,60),S(133,50,52),S(197,47,49),S(209,49,51),S(216,46,48),
                S(234,49,48),S(261,46,46),S(289,31,31),S(300,10,10));
        }
        else
        {
            b.Turn(Ink.Wool,16,S(-31,20,21),S(-22,39,40),S(4,49,50),S(52,49,50),S(120,43,43),S(197,40,40));
            b.Turn(Ink.Satin,16,S(161,42,42),S(165,43,43),S(200,41,41),S(203,39,39));
            b.Turn(Ink.Brass,16,S(166,44,44),S(169,44,44));
            b.Turn(Ink.Gold,16,S(194,42,42),S(196,42,42));
            b.Turn(Ink.Linen,16,S(199,36,36),S(211,36,36),S(214,34,34));
            b.Turn(Ink.Onyx,16,S(206,30,30),S(244,26,26));
            b.Turn(Ink.Brass,16,S(222,31,31),S(228,31,31));
        }
    }

    static void Glove(Carver b,int s)
    {
        b.Sweep(Ink.Glove,14,Vector3.back,Vector3.right,
            K(V(0,0,17),23,17),K(V(0,0,0),29,22),K(V(0,1,-39),39,22),
            K(V(0,0,-73),42,17),K(V(0,-2,-92),34,12));
        for(int j=0;j<4;j++)
        {
            float x=(j-1.5f)*19*s;
            float spread=(j-1.5f)*4*s;
            float len=j==0?77:j==1?81:j==2?73:59;
            float r=j==3?7.4f:8.9f;
            b.Sweep(Ink.Glove,8,Vector3.back,Vector3.right,
                K(V(x,-2,-68),r,r),K(V(x,0,-86),r*1.05f,r),
                K(V(x+spread*.55f,-4,-82-len*.43f),r,r),
                K(V(x+spread,-9,-82-len*.72f),r*.87f,r*.91f),
                K(V(x+spread,-19,-82-len),r*.73f,r*.8f),
                K(V(x+spread,-21,-86-len),r*.43f,r*.45f));
            if(j==2)
                b.Sweep(Ink.Gold,10,Vector3.back,Vector3.right,
                    K(V(x+spread*.2f,-1,-95),10,10),K(V(x+spread*.33f,-2,-101),10,10));
        }
        b.Sweep(Ink.Glove,10,Vector3.back,Vector3.right,
            K(V(-s*18,-4,-21),13,13),K(V(-s*35,-6,-43),15,13),
            K(V(-s*48,-12,-75),11,10),K(V(-s*49,-19,-96),9,9),K(V(-s*45,-22,-103),6,6));
        for(int i=-1;i<=1;i++)
            b.Cord(Ink.Piping,1.45f,V(i*9,20,-14),V(i*13,21,-40),V(i*17,15,-75));
    }
}
#endif
