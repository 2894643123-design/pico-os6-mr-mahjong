#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_PICO || TABLE_DESKTOP
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if TABLE_PICO
using UnityEngine.XR.Hands;
#endif

// One fitted shell in tracking space. The seams, cuff and finger rings follow
// the same section frames as the leather. Only positions and normals stream.
public sealed class SalonGlove : IDisposable {
    const int Silk=0,Leather=1,Brass=2,Jade=3;
    const int FingerSides=12,HandSides=24;
    readonly int side;
    readonly GameObject shell;
    readonly Mesh mesh;
    readonly Renderer skin;
#if TRIAL_SPACEPRO
    public bool CastsShadow=>skin.shadowCastingMode!=ShadowCastingMode.Off&&finish[0].FindPass("ShadowCaster")>=0;
#endif
    readonly Material[] finish=new Material[4];
    readonly Vector3[] joint=new Vector3[26],path=new Vector3[4];
    readonly float[] fingerSize={1.13f,1f,1.01f,.94f,.81f};
    readonly float[] length={.038f,.043f,.040f,.032f};
    readonly float[] spread={-.085f,-.025f,.035f,.13f};
    readonly float[] knuckleZ={.095f,.098f,.093f,.084f};
    readonly float[] knuckleX={-.029f,-.009f,.010f,.029f};
    readonly float[] cosine=new float[HandSides],sine=new float[HandSides];
    readonly float[] wide=new float[HandSides],flat=new float[HandSides];
    List<int>[] triangles;
    Vector3[] v,n;
    int count;
    Vector3 wrist,right,front,back,knuckle;
    float scale,width;
    bool baking=true;

    public SalonGlove(Transform parent,int hand,Material source){
        side=hand==0?-1:1;
        shell=new GameObject(hand==0?"L · Jade silk":"R · Jade silk");
        shell.transform.SetParent(parent,false);
        mesh=new Mesh{name="Court glove"};
        mesh.MarkDynamic();
        shell.AddComponent<MeshFilter>().sharedMesh=mesh;
        skin=shell.AddComponent<MeshRenderer>();
#if TRIAL_SPACEPRO
        // Cast with the actual animated fingers, palm and cuff. Both hands
        // share this mesh path for optical, controller and dealer poses.
        skin.shadowCastingMode=ShadowCastingMode.TwoSided;
#else
        skin.shadowCastingMode=ShadowCastingMode.Off;
#endif
        skin.receiveShadows=false;
        skin.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        finish[Silk]=Dye(source,"Peacock satin",25,71,76,.32f,.16f);
        finish[Leather]=Dye(source,"Ink leather",22,35,48,.41f,.11f);
        finish[Brass]=Dye(source,"Gilt thread",246,194,116,.61f,.41f);
        finish[Jade]=Dye(source,"Jade clasp",62,195,164,.72f,.19f);
        skin.sharedMaterials=finish;
        for(int i=0;i<HandSides;i++){
            float a=i*Mathf.PI*2f/HandSides;
            cosine[i]=Mathf.Cos(a);sine[i]=Mathf.Sin(a);
            wide[i]=Rounded(cosine[i],.80f);
            flat[i]=Rounded(sine[i],.69f);
        }
        // Bake once using a valid neutral pose. The tracked shape never
        // branches on hand size or visibility when generating topology.
        triangles=new List<int>[4];
        for(int i=0;i<4;i++)triangles[i]=new List<int>();
        v=new Vector3[2400];n=new Vector3[2400];
        Controller(Vector3.zero,Quaternion.identity,0,true);
        Array.Resize(ref v,count);Array.Resize(ref n,count);
        mesh.vertices=v;mesh.normals=n;mesh.subMeshCount=4;
        for(int i=0;i<4;i++)mesh.SetTriangles(triangles[i],i,false);
        triangles=null;baking=false;
        Hide();
    }
    static float Rounded(float value,float exponent){
        if(Mathf.Abs(value)<.00001f)return 0;
        return Mathf.Sign(value)*Mathf.Pow(Mathf.Abs(value),exponent);
    }
    static Material Dye(Material source,string name,byte red,byte green,byte blue,float polish,float metal){
        var m=new Material(source){name=name};
        m.mainTexture=null;
        m.DisableKeyword("_NORMALMAP");m.DisableKeyword("_PARALLAXMAP");
        m.color=new Color32(red,green,blue,255);
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",polish);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",polish);
        return m;
    }
    public void Hide(){if(skin.enabled)skin.enabled=false;}
    public void Dispose(){
#if TABLE_SOLO && UNITY_EDITOR
        if(!Application.isPlaying){
            if(shell)UnityEngine.Object.DestroyImmediate(shell);
            if(mesh)UnityEngine.Object.DestroyImmediate(mesh);
            foreach(var m in finish)if(m)UnityEngine.Object.DestroyImmediate(m);
            return;
        }
#endif
        if(shell)UnityEngine.Object.Destroy(shell);
        if(mesh)UnityEngine.Object.Destroy(mesh);
        foreach(var mat in finish)if(mat)UnityEngine.Object.Destroy(mat);
    }

#if TABLE_PICO
    // Positions come directly from XR Hands. A joint missing briefly during
    // self-occlusion can use the previous pose expressed in the moving palm.
    readonly Vector3[] remembered=new Vector3[26];
    readonly float[] validUntil=new float[26];
    bool seenOptical;
    bool Read(XRHand hand,XRHandJointID id,Pose palm,Quaternion inverse,float now){
        int k=id.ToIndex();
        Pose p;
        if(hand.GetJoint(id).TryGetPose(out p)&&(p.position-palm.position).sqrMagnitude<.055f){
            joint[k]=p.position;
            remembered[k]=inverse*(p.position-palm.position);validUntil[k]=now+.14f;
            return true;
        }
        if(validUntil[k]<=now)return false;
        joint[k]=palm.position+palm.rotation*remembered[k];
        return true;
    }
    public void Track(XRHand hand,Pose palm){
        float now=Time.unscaledTime;
        var inverse=Quaternion.Inverse(palm.rotation);
        bool ok=Read(hand,XRHandJointID.Wrist,palm,inverse,now);
        // XR Hands layout after wrist/palm is thumb (4), then 4 x 5.
        // The metacarpals inside the palm are optional for the four fingers.
        for(int i=2;i<26;i++){
            if(i>=6&&(i-6)%5==0)continue;
            ok&=Read(hand,XRHandJointIDUtility.FromIndex(i),palm,inverse,now);
        }
        if(!ok){Hide();return;}
        Render();
        if(!seenOptical&&skin.enabled){
            seenOptical=true;
            Debug.Log("NIGHT_XR glove tracked "+(side==1?1:0)+" vertices="+count);
        }
    }
#endif

    // The wrist and knuckles are rigidly attached to the tracked grip. Only
    // the finger chains animate, keeping the contact centre between the pads.
    public Vector3 IndexTip{get{return joint[10];}}
    public Vector3 ThumbTip{get{return joint[5];}}
#if TABLE_SOLO
    // Pose an independent demonstration or opponent glove in its parent's
    // space. +Z goes from wrist to knuckles. The two pads approach opposite
    // X faces of a tile with the requested width, without moving the wrist.
    public void Demonstrate(Vector3 point,Quaternion orientation,float grip,bool pointing=false,float gap=.024f){
        DemonstrateBlend(point,orientation,grip,pointing?1:0,gap);
    }
    public void DemonstrateBlend(Vector3 point,Quaternion orientation,float grip,float pointing,float gap){
        grip=Mathf.Clamp01(grip);
        pointing=Mathf.Clamp01(pointing);
        float half=Mathf.Clamp(gap*.5f,.001f,.022f)+.0072f;
        Vector3 centre=new Vector3(-side*.032f,-.059f,.085f);
        joint[0]=Vector3.zero;
        for(int f=0;f<4;f++){
            int k=7+5*f;
            joint[k]=new Vector3(side*knuckleX[f],f==1?.003f:0,knuckleZ[f]);
            if(f==0)continue;
            // Fold the free fingers progressively, keeping them behind the pinch.
            float bend=Mathf.Lerp(.52f+.052f*f,1.06f+.048f*f,Mathf.Lerp(grip,1,pointing));
            for(int j=1;j<=3;j++){
                float a=bend*(j==1?1:j==2?2.08f:2.72f);
                var axis=new Vector3(side*(spread[f]+.12f),-Mathf.Sin(a),Mathf.Cos(a)).normalized;
                joint[k+j]=joint[k+j-1]+axis*length[f]*(j==1?1:j==2?.61f:.52f);
            }
        }
        joint[2]=new Vector3(-side*.020f,-.009f,.022f);
        Vector3 thumb=Vector3.Lerp(new Vector3(-side*.071f,-.032f,.092f),
            centre-Vector3.right*(side*half),Mathf.Lerp(grip,.42f,pointing));
        Vector3 index=Vector3.Lerp(new Vector3(-side*.020f,-.043f,.146f),
            centre+Vector3.right*(side*half),grip);
        index=Vector3.Lerp(index,new Vector3(-side*.029f,-.017f,.1725f),pointing);
        PoseDigit(2,thumb,new Vector3(-side,.18f,-.36f),.043f,.050f);
        PoseDigit(7,index,new Vector3(side*.48f,.06f,1),.038f,.042f);
        Vector3 anchor=Vector3.Lerp(centre,index,pointing);
        for(int i=0;i<26;i++)joint[i]=point+orientation*(joint[i]-anchor);
        Render();
    }
    // Two-link inverse kinematics. The distal link is split at the last
    // knuckle and bowed slightly so the finger pad curls around the edge.
    void PoseDigit(int k,Vector3 tip,Vector3 outward,float first,float rest){
        Vector3 delta=tip-joint[k];
        float d=delta.magnitude;
        Vector3 axis=delta/d;
        Vector3 arc=Vector3.ProjectOnPlane(outward,axis).normalized;
        float along=(d*d+first*first-rest*rest)/(2*d);
        float height=Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
        joint[k+1]=joint[k]+axis*along+arc*height;
        joint[k+2]=Vector3.Lerp(joint[k+1],tip,.55f)+arc*(height*.16f);
        joint[k+3]=tip;
    }
#endif
    Vector3 GripCentre{get{return new Vector3(-side*.012f,-.031f,.071f);}}
    Vector3 PinchCentre{get{return new Vector3(-side*.039f,-.055f,.104f);}}
    public Vector3 ControllerAtGrip(Vector3 origin,Quaternion rotation,float grip,bool pointing){
        // Neutral controller hold: mirrored 52 degree roll of the palm.
        Quaternion palm=rotation*new Quaternion(0,0,-side*.43837115f,.89879405f);
        Vector3 contact=origin+palm*(PinchCentre-GripCentre);
        Controller(contact,palm,grip,pointing);
        return contact;
    }
    // Desktop recordings use the contact point and palm orientation directly.
    public void Controller(Vector3 point,Quaternion orientation,float grip,bool pointing){
        grip=Mathf.Clamp01(grip);
        joint[0]=Vector3.zero;
        for(int f=0;f<4;f++){
            int k=7+5*f;
            joint[k]=new Vector3(side*knuckleX[f],f==1?.003f:0,knuckleZ[f]);
            float bend=f==0?Mathf.Lerp(pointing?.045f:.16f,.814f,grip)
                             :Mathf.Lerp(.46f+f*.05f,.955f+f*.043f,grip);
            for(int j=1;j<=3;j++){
                float a=j==1?bend:j==2?bend*2.12f:bend*2.83f;
                var axis=new Vector3(side*spread[f]*(1-grip*.8f),-Mathf.Sin(a),Mathf.Cos(a)).normalized;
                joint[k+j]=joint[k+j-1]+axis*length[f]*(j==1?1:j==2?.61f:.52f);
            }
        }
        joint[2]=new Vector3(-side*.020f,-.009f,.022f);
        joint[3]=new Vector3(-side*.047f,-.017f,.050f);
        joint[4]=new Vector3(-side*.064f,-.020f,.076f);
        joint[5]=Vector3.Lerp(new Vector3(-side*.064f,-.026f,.103f),
                              new Vector3(-side*.050f,-.044f,.101f),grip);
        joint[3]=Vector3.Lerp(joint[3],new Vector3(-side*.041f,-.032f,.043f),grip);
        joint[4]=Vector3.Lerp(joint[4],(joint[3]+joint[5])*.5f+new Vector3(-side*.009f,0,.006f),grip);
        Vector3 anchor=PinchCentre;
        for(int i=0;i<26;i++)joint[i]=point+orientation*(joint[i]-anchor);
        Render();
    }

    void Render(){
        wrist=joint[0];
        knuckle=(joint[7]+joint[12]+joint[17]+joint[22])*.25f;
        front=(knuckle-wrist).normalized;
        Vector3 across=(joint[22]-joint[7])*side;
        back=Vector3.Cross(front,across).normalized;
        right=Vector3.Cross(back,front);
        if(back.sqrMagnitude<.5f||across.sqrMagnitude<.00065f){Hide();return;}
        scale=Mathf.Clamp(across.magnitude/.060f,.80f,1.23f);
        width=Vector3.Dot(across,right)*.5f+.0104f*scale;
        count=0;
        Palm();
        for(int f=0;f<5;f++)Finger(f);
        if(baking)return;
        mesh.SetVertices(v);mesh.SetNormals(n);
        mesh.bounds=new Bounds(wrist,Vector3.one*.60f);
        if(!skin.enabled)skin.enabled=true;
    }
    void Vertex(Vector3 pos,Vector3 norm){v[count]=pos;n[count]=norm;count++;}
    void Quad(int mat,int a,int b,int c,int d){
        var t=triangles[mat];
        t.Add(a);t.Add(b);t.Add(c);
        t.Add(a);t.Add(c);t.Add(d);
    }
    void Join(int mat,int start,int sides,bool stripe=false){
        if(!baking)return;
        int last=start-sides;
        for(int i=0;i<sides;i++){
            int next=(i+1)%sides;
            int m=(stripe&&(i==0||i==sides/2))?Leather:mat;
            Quad(m,last+i,last+next,start+next,start+i);
        }
    }
    void Palm(){
        // Splayed bell cuff, rolled piping, leather band, fitted wrist.
        float mm=scale*.001f;
        PalmRing(wrist-front*(51*mm),.003f,.003f,0,Leather,true);
        PalmRing(wrist-front*(50*mm),.032f,.023f,0,Leather);
        PalmRing(wrist-front*(49*mm),.033f,.024f,0,Brass);
        PalmRing(wrist-front*(46*mm),.033f,.024f,0,Leather);
        PalmRing(wrist-front*(44*mm),.032f,.023f,0,Brass);
        PalmRing(wrist-front*(21*mm),.030f,.0205f,0,Silk);
        PalmRing(wrist-front*(19*mm),.030f,.0205f,0,Brass);
        PalmRing(wrist-front*(16*mm),.0305f,.021f,0,Leather);
        PalmRing(wrist-front*(14*mm),.0305f,.021f,0,Brass);
        PalmRing(wrist-front*(7*mm),.028f,.018f,0,Leather);
        PalmRing(wrist,.028f,.0175f,0,Leather);
        PalmRing(wrist+front*(3*mm),.029f,.018f,0,Silk);
        PalmRing(wrist+front*(5*mm),.029f,.018f,0,Leather);
        PalmRing(Vector3.Lerp(wrist,knuckle,.24f),.033f,.0185f,.24f,Silk);
        PalmRing(Vector3.Lerp(wrist,knuckle,.51f),.037f,.017f,.51f,Silk);
        PalmRing(Vector3.Lerp(wrist,knuckle,.77f),.039f,.0147f,.77f,Silk);
        PalmRing(Vector3.Lerp(wrist,knuckle,.94f),.039f,.012f,.94f,Silk);
        PalmRing(knuckle+front*(4*mm),.038f,.009f,1,Leather);
        PalmRing(knuckle+front*(6*mm),.037f,.001f,1,Leather);
        Cap(HandSides,Leather,front);
        // Three tailored welts taper toward the wrist.
        for(int s=-1;s<=1;s++){
            for(int row=0;row<4;row++){
                int k=HandSides*(13+row)+6+s;
                Vector3 p=v[k];
                float w=(row==0?.00033f:row==3?.00048f:.00084f)*scale;
                Vertex(p-right*w+n[k]*.00030f,n[k]);
                Vertex(p+n[k]*.0010f,n[k]);
                Vertex(p+right*w+n[k]*.00030f,n[k]);
                if(baking&&row>0){
                    int a=count-6;
                    Quad(Leather,a,a+3,a+4,a+1);
                    Quad(Leather,a+1,a+4,a+5,a+2);
                }
            }
        }
        // A stepped lozenge of gilt around a faceted jade cabochon.
        var center=wrist+back*(22.3f*mm)-front*(32*mm);
        for(int j=0;j<4;j++){
            float r=(j==0?10:j==1?8.9f:j==2?6.6f:3.7f)*mm;
            float top=(j==0?-1:j==1?1:j==2?1.2f:3)*mm;
            var normal=(back+front*.1f).normalized;
            for(int i=0;i<4;i++){
                var axis=i==0?right:i==1?-front:i==2?-right:front;
                Vertex(center+axis*r+normal*top,(normal+axis*.52f).normalized);
            }
            if(j>0)Join(j==3?Jade:Brass,count-4,4);
        }
        Cap(4,Jade,back);
    }
    void PalmRing(Vector3 center,float w,float d,float along,int mat,bool first=false){
        int start=count;
        w=Mathf.Lerp(w*scale,width,Mathf.SmoothStep(0,1,along));
        d*=scale;
        float profile=Mathf.SmoothStep(0,1,along);
        for(int i=0;i<HandSides;i++){
            float x=wide[i],y=flat[i];
            float a=Mathf.Clamp01((side*x+.75f)/1.50f)*3;
            int f=Mathf.Min(2,(int)a);
            Vector3 edge=Vector3.Lerp(joint[7+f*5],joint[12+f*5],a-f)-knuckle;
            Vector3 contour=edge-right*Vector3.Dot(edge,right);
            Vector3 pos=center+right*(x*w)+back*(y*d)+contour*profile;
            Vector3 normal=(right*(cosine[i]*d)+back*(sine[i]*w)).normalized;
            Vertex(pos,normal);
        }
        if(first)Cap(HandSides,mat,-front,true);
        else Join(mat,start,HandSides);
    }
    void Cap(int sides,int material,Vector3 normal,bool invert=false){
        Vector3 center=Vector3.zero;
        int start=count-sides;
        // Keep the start ring contiguous with the next one. A reversed fan
        // uses its existing vertices and needs no extra pole in between.
        if(invert){
            if(baking){
                var fan=triangles[material];
                for(int i=1;i<sides-1;i++){
                    fan.Add(start);fan.Add(start+i+1);fan.Add(start+i);
                }
            }
            return;
        }
        for(int i=0;i<sides;i++)center+=v[start+i];
        int mid=count;
        Vertex(center/sides,normal);
        if(!baking)return;
        var t=triangles[material];
        for(int i=0;i<sides;i++){
            int a=start+i,b=start+(i+1)%sides;
            t.Add(a);t.Add(b);t.Add(mid);
        }
    }
    void Finger(int finger){
        int k=finger==0?2:7+(finger-1)*5;
        for(int i=0;i<4;i++)path[i]=joint[k+i];
        float r=.0093f*scale*fingerSize[finger];
        Vector3 a=(path[1]-path[0]).normalized;
        Vector3 b=(path[2]-path[1]).normalized;
        Vector3 c=(path[3]-path[2]).normalized;
        if(a.sqrMagnitude<.5f)a=front;
        if(b.sqrMagnitude<.5f)b=a;
        if(c.sqrMagnitude<.5f)c=b;
        Vector3 x=right;
        bool thumb=finger==0;
        DigitRing(path[0]-a*r*.55f,a,ref x,r*(thumb?1.29f:1.08f),Silk,true);
        DigitRing(path[0],a,ref x,r*(thumb?1.59f:1.14f),Silk);
        DigitRing(Vector3.Lerp(path[0],path[1],.32f),a,ref x,r*(thumb?1.48f:1.05f),Silk);
        DigitRing(Vector3.Lerp(path[0],path[1],.42f),a,ref x,r*(thumb?1.42f:1.02f),finger==3?Brass:Silk);
        DigitRing(Vector3.Lerp(path[0],path[1],.81f),a,ref x,r*.97f,Silk);
        DigitRing(path[1],a+b,ref x,r*1.05f,Silk);
        DigitRing(Vector3.Lerp(path[1],path[2],.17f),b,ref x,r*.95f,Leather);
        DigitRing(Vector3.Lerp(path[1],path[2],.76f),b,ref x,r*.86f,Silk);
        DigitRing(path[2],b+c,ref x,r*.90f,Silk);
        DigitRing(Vector3.Lerp(path[2],path[3],.12f),c,ref x,r*.85f,Leather);
        DigitRing(Vector3.Lerp(path[2],path[3],.20f),c,ref x,r*.84f,finger==1?Brass:Leather);
        DigitRing(Vector3.Lerp(path[2],path[3],.58f),c,ref x,r*.79f,Leather);
        DigitRing(Vector3.Lerp(path[2],path[3],.78f),c,ref x,r*.68f,Leather,false,.4f);
        DigitRing(Vector3.Lerp(path[2],path[3],.93f),c,ref x,r*.46f,Leather,false,1.2f);
        DigitRing(path[3],c,ref x,r*.20f,Leather,false,2.8f);
        Cap(FingerSides,Leather,c);
    }
    void DigitRing(Vector3 center,Vector3 axis,ref Vector3 x,float radius,int mat,bool first=false,float taper=0){
        axis=axis.sqrMagnitude>.001f?axis.normalized:front;
        Vector3 y=Vector3.Cross(axis,x);
        if(y.sqrMagnitude<.001f)y=Vector3.Cross(axis,front);
        y.Normalize();x=Vector3.Cross(y,axis);
        int start=count;
        for(int i=0;i<FingerSides;i++){
            Vector3 outward=x*cosine[2*i]+y*sine[2*i];
            Vertex(center+outward*radius,taper==0?outward:(outward+axis*taper).normalized);
        }
        if(first)Cap(FingerSides,mat,-axis,true);
        else Join(mat,start,FingerSides,mat==Silk);
    }
}
#endif
