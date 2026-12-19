Shader "MRMahjong/TabletInk" {
 Properties {
    _MainTex ("Glyphs", 2D) = "white" {}
    _Axis ("Tablet up", Vector) = (0,0,1,0)
 }
 SubShader {
   Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
   Cull Off ZTest LEqual ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_instancing
    #include "UnityCG.cginc"
    struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct pixel { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
    sampler2D _MainTex;
    float4 _Axis;
    pixel vert(app v){
        pixel o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(pixel,o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.pos=UnityObjectToClipPos(v.vertex);
        o.uv=float3(v.uv,dot(mul(unity_ObjectToWorld,v.vertex),_Axis));
        o.color=v.color;
        return o;
    }
    fixed4 frag(pixel i):SV_Target {
        float d=.095-abs(i.uv.z);
        clip(d);
        fixed4 c=i.color;
        c.a*=tex2D(_MainTex,i.uv.xy).a*saturate(d/.005);
        return c;
    }
    ENDCG
   }
 }
}
