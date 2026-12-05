Shader "Marai/Quadrinhos"
{
 Properties {
  [MainTexture] _BaseMap("Tecido",2D)="white"{}
  [MainColor] _BaseColor("Roupa",Color)=(1,1,1,1)
  _Estampa("Estampa",Float)=0
  _HeroTint("Tinta",Color)=(0.13,0.88,0.76,1)
  _BumpMap("Normal",2D)="bump"{}
  _MetallicGlossMap("Acabamento",2D)="white"{}
  _BumpScale("Relevo",Float)=0.45
  _Smoothness("Brilho",Float)=0.5
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST; half4 _BaseColor,_HeroTint; half _BumpScale,_Smoothness,_Estampa;
   CBUFFER_END
   struct A {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2;half fog:TEXCOORD3;};
   V vert(A i){ V o;o.world=TransformObjectToWorld(i.vertex.xyz);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normal);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);return o; }
   half4 frag(V i):SV_Target{
    half3 n=normalize(i.normal); Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half highlight=dot(n,sun.direction)*sun.shadowAttenuation;
    half band=.54h+.30h*smoothstep(-.14h,-.09h,highlight)+.23h*smoothstep(.48h,.54h,highlight);
    half luma=dot(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,half3(.21,.72,.07));
    half3 paint=lerp(half3(.035,.046,.11),_HeroTint.rgb,saturate(.38h+luma*2.3h))*_BaseColor.rgb;
    half2 cell=frac(i.uv*18);
    half mark=0;
    if(_Estampa>2.5h) mark=step(abs(cell.x-.5h)+abs(cell.y-.5h),.32h);
    else if(_Estampa>1.5h) mark=step(.73h,cell.x)*step(.73h,cell.y)+step(cell.x,.18h)*step(cell.y,.18h);
    else if(_Estampa>.5h) mark=step(.68h,cell.x);
    paint=lerp(paint,half3(1,.9,.66),mark*.48h);
    half rim=1-smoothstep(.10h,.20h,saturate(dot(n,normalize(GetWorldSpaceViewDir(i.world)))));
    return half4(MixFog(lerp(paint*band,half3(.065,.065,.13),rim*.73h),i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
