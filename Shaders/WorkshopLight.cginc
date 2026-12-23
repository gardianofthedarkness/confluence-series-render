#include "UnityCG.cginc"
#include "Spill08.cginc"
 #include "RainCommon.cginc"
#include "Canopy.cginc"
float _Day,_ViewProof,_Indoors;float _Inspect71,_Use70;float4 _U70,_V70,_W70;Texture3D _Field70;SamplerState sampler_Field70;
#ifndef WORKSHOP_GLASS
Texture3D _Transport81;
float4 _X81,_Y81,_Z81,_Dim81;
float3 incident81(float3 uv,float index){
 float z=(uv.z+index)/12.;
 float3 room=_Transport81.SampleLevel(sampler_Field70,float3(uv.xy,z),0).rgb;
 float3 sky=_Transport81.SampleLevel(sampler_Field70,float3(uv.xy,z+.5),0).rgb;
 return room+sky*_Day*(1.-.55*saturate(_SkySoft));
}
float3 diffuse81(float3 w,float3 n){
 float4 h=float4(w,1);
 float3 p=float3(-dot(_X81,h),dot(_Y81,h),dot(_Z81,h));
 float3 N=float3(-dot(_X81.xyz,n),dot(_Y81.xyz,n),dot(_Z81.xyz,n));
 float3 hi=float3((_Dim81.x+1.)*.25-.19,2.74,(_Dim81.z+1.)*.25-.19);
 float3 lo=float3(-hi.x,.23,-hi.z);
 float3 uv=(saturate((p+.255*N-lo)/(hi-lo))*(_Dim81.xyz-1.)+.5)/_Dim81.xyz;
 float3 wt=N*N;
 return wt.x*incident81(uv,N.x<0.?3.:0.)+wt.y*incident81(uv,N.y<0.?4.:1.)+wt.z*incident81(uv,N.z<0.?5.:2.);
}
#endif


#ifndef WORKSHOP_GLASS
Texture3D _Mall85;
Texture3D _SunGrid89;
float _Enable89;
float4 _Pair89;
float4 _C890,_X890,_Z890,_H890,_C891,_X891,_Z891,_H891,_C892,_X892,_Z892,_H892;
float3 fetch89(float3 uv,float l){
 float3 q=float3(uv.xy,(uv.z+l+_Pair89.x)/360.);
 return lerp(_SunGrid89.SampleLevel(sampler_Field70,q,0).rgb,_SunGrid89.SampleLevel(sampler_Field70,q+float3(0,0,.05),0).rgb,_Pair89.y);
}
float3 box89(float3 p,float3 n,float3 x,float3 z,float3 hi,float baseL){
 float3 a=float3(dot(p,x),p.y,dot(p,z));
 float3 edge=float3(hi.x+.21-abs(a.x),min(a.y,hi.y+.12-a.y),hi.z+.21-abs(a.z));
 float mask=smoothstep(-.06,.04,min(edge.y,min(edge.x,edge.z)));
 UNITY_BRANCH if(mask<=0.)return 0.;
 float3 N=normalize(float3(dot(n,x),n.y,dot(n,z)));
 float3 lo=float3(-hi.x,.21,-hi.z);
 float3 uv=(saturate((a+.22*N-lo)/(hi-lo))*float3(6,2,4)+.5)/float3(7,3,5);
 float3 w=N*N;
 return mask*(w.x*fetch89(uv,baseL+(N.x<0?3:0))+w.y*fetch89(uv,baseL+(N.y<0?4:1))+w.z*fetch89(uv,baseL+(N.z<0?5:2)));
}
float3 indirect89(float3 p,float3 n){
 UNITY_BRANCH if(abs(p.y-_C890.y-1.35)<1.55)return box89(p-_C890.xyz,n,_X890.xyz,_Z890.xyz,_H890.xyz,0.);
 UNITY_BRANCH if(abs(p.y-_C891.y-1.35)<1.55)return box89(p-_C891.xyz,n,_X891.xyz,_Z891.xyz,_H891.xyz,6.);
 UNITY_BRANCH if(abs(p.y-_C892.y-1.35)<1.55)return box89(p-_C892.xyz,n,_X892.xyz,_Z892.xyz,_H892.xyz,12.);
 return 0.;
}

Texture3D<float> _Depth810;
float3 _AxisA810,_AxisB810;
float shadow810(float3 pos,float3 x,float3 z,float3 hi,float3 axis,int layer){
 float3 u=normalize(cross(float3(0,1,0),axis));
 float3 v=cross(axis,u);
 float3 e=hi+float3(.3,-1.1,.3);
 float w=dot(abs(float3(dot(x,u),u.y,dot(z,u))),e)+.35;
 float h=dot(abs(float3(dot(x,v),v.y,dot(z,v))),e)+.35;
 float2 uv=.5+.5*float2(dot(pos,u)/w,dot(pos,v)/h);
 float2 st=clamp(uv*float2(256,160)-.5,0.,float2(254.99,158.99));
 int2 tex=(int2)st;
 float2 f=frac(st);
 float4 depth=float4(_Depth810.Load(int4(tex,layer,0)),_Depth810.Load(int4(tex+int2(1,0),layer,0)),_Depth810.Load(int4(tex+int2(0,1),layer,0)),_Depth810.Load(int4(tex+int2(1,1),layer,0)));
 float4 yes=smoothstep(-.045,.045,dot(pos,axis)+.045-depth);
 return lerp(lerp(yes.x,yes.y,f.x),lerp(yes.z,yes.w,f.x),f.y);
}
Texture3D _DayGrid810;
float _Mix810;
float4 _SolarPair810;
float4 read810(float3 uv,float slice){
 float4 s=_DayGrid810.SampleLevel(sampler_Field70,float3(uv.xy,(uv.z+slice)/21.),0);
 return s*s;
}
float4 transfer810(float3 wp,float3 wn,float3 x,float3 z,float3 hi,float start){
 float3 a=float3(dot(wp,x),wp.y,dot(wp,z));
 float3 edge=float3(hi.x+.24-abs(a.x),min(a.y+.12,hi.y+.38-a.y),hi.z+.24-abs(a.z));
 float fade=smoothstep(-.18,.14,min(edge.x,min(edge.y,edge.z)));
 UNITY_BRANCH if(fade<=0.) return 0.;
 float3 N=normalize(float3(dot(wn,x),wn.y,dot(wn,z)));
 float3 lo=float3(-hi.x,.21,-hi.z);
 float3 uv=(saturate((a+.17*N-lo)/(hi-lo))*float3(16,4,12)+.5)/float3(17,5,13);
 float4 A=read810(uv,start),B=read810(uv,start+1.);
 float3 w=N*N;
 float sky=dot(w,lerp(float3(A.w,B.xy),A.xyz,step(0.,N)));
 float4 s=read810(uv,start+2.+_SolarPair810.x);
 float4 t=read810(uv,start+2.+_SolarPair810.z);
 float beam=lerp(s[(int)_SolarPair810.y],t[(int)_SolarPair810.w],_Pair89.y);
 float3 pos=wp-float3(0,1.5,0)+.032*wn;
 int layer=(int)round(start/7.)*20+(int)round(_Pair89.x/18.);
 float sunlit=lerp(shadow810(pos,x,z,hi,_AxisA810,layer),shadow810(pos,x,z,hi,_AxisB810,layer+1),_Pair89.y);
 return float4(sky,B.w,sunlit,1.)*fade;
}
float4 ingress810(float3 p,float3 n){
 UNITY_BRANCH if(abs(p.y-_C890.y-1.45)<1.85)return transfer810(p-_C890.xyz,n,_X890.xyz,_Z890.xyz,_H890.xyz,0.);
 UNITY_BRANCH if(abs(p.y-_C891.y-1.45)<1.85)return transfer810(p-_C891.xyz,n,_X891.xyz,_Z891.xyz,_H891.xyz,7.);
 UNITY_BRANCH if(abs(p.y-_C892.y-1.45)<1.85)return transfer810(p-_C892.xyz,n,_X892.xyz,_Z892.xyz,_H892.xyz,14.);
 return 0.;
}

float4x4 _World85;
float _Live85;
float3 lobe85(float3 uv,float l) {
 float3 q=float3(uv.xy,(uv.z+l)/12.);
 return _Mall85.SampleLevel(sampler_Field70,q,0).rgb+_Mall85.SampleLevel(sampler_Field70,q+float3(0,0,.5),0).rgb*_Day*(1.-.55*saturate(_SkySoft));
}
float3 diffuse85(float3 p,float3 n) {
 float3 N=normalize(mul((float3x3)_World85,n))*float3(-1,1,1);
 float3 uv=(saturate((p+.48*N+float3(16.,-.55,15.))/float3(32.,31.5,30.))*float3(16,21,15)+.5)/float3(17,22,16);
 float3 w=N*N;
 return w.x*lobe85(uv,N.x<0?3:0)+w.y*lobe85(uv,N.y<0?4:1)+w.z*lobe85(uv,N.z<0?5:2);
}
#endif

float4 _PaneA70,_PaneB70;
float _PaneA70H,_PaneB70H;
float aperture70(float3 P,float3 D,float4 pane,float halfHeight){
 float3 q=P-pane.xyz;
 if(halfHeight<.01)return 0.;
 if(pane.w<0.){q=q.zyx;D=D.zyx;}
 if(abs(D.z)<.001)return 0.;
 float t=-q.z/D.z;
 float2 margin=float2(abs(pane.w),halfHeight)-abs(q.xy+t*D.xy);
 float pen=(.02+.005*max(0.,t))*max(length(_U70.xyz),length(_V70.xyz));
 return smoothstep(-pen,pen,min(margin.x,margin.y))*smoothstep(.015,.1,t);
}

float3 _KeyDir;float _Run87,_NoDirect87;
float4 _UVSet; float _EmissionUV;
float4 _WetResponseRT;
float4 _Anchor,_LightAt,_Factor,_GlowRGB,_Surface,_Optic,_Finish,_Absorb;
sampler2D _Albedo,_Bump,_MR,_AO,_Emissive,_StreetField;
#define RD_WORKSHOP 1
#include "StreetSun.cginc"
#include "MapLight.cginc"
#include "CityProjection.cginc"
#include "BlueNight.cginc"
#ifdef WORKSHOP_GLASS
sampler2D _WorkshopBackground;float _AdaptPane86;float4 _Pane83,_Eye83,_Side83,_Front83;
#endif
struct WIn {float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;};
struct WOut {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float3 p:TEXCOORD3;float4 grab:TEXCOORD4;float2 uv2:TEXCOORD5;};
WOut WVert(WIn v){
 WOut o;o.pos=UnityObjectToClipPos(v.p);o.uv=v.uv;o.uv2=v.uv2;
 o.n=UnityObjectToWorldNormal(v.n);o.t=float4(UnityObjectToWorldDir(v.t.xyz),v.t.w*unity_WorldTransformParams.w);
 o.p=mul(unity_ObjectToWorld,v.p).xyz;
 if(_Plant.y>.0001){
  o.p=lerp(o.p,acMove(o.p,v.uv),1.-saturate(_Indoors)*.955);
  o.pos=UnityWorldToClipPos(o.p);
 }
 o.grab=ComputeGrabScreenPos(o.pos);return o;
}
#include "CityGrid.cginc"
float3 wF(float3 f,float c){return f+(1.-f)*pow(1.-saturate(c),5.);}
#define GREEN_WORKSHOP 1
#include "Botanic.cginc"
#include "DetailsRD.cginc"
float3 wLight(float3 n,float3 v,float3 l,float3 diffuse,float3 f0,float rough,float coat,float cr){
 float nl=saturate(dot(n,l)),nv=max(.003,saturate(dot(n,v)));
 float3 h=normalize(v+l);
 float nh=saturate(dot(n,h)),lh=saturate(dot(l,h));
 float3 F=wF(f0,lh);
 float a2=max(.0001,pow(rough,4.));
 float d=nh*nh*(a2-1.)+1.;
 float D=a2/(UNITY_PI*d*d);
 float vis=.5/max(.0001,nl*sqrt(nv*nv*(1.-a2)+a2)+nv*sqrt(nl*nl*(1.-a2)+a2));
 float c2=max(.0001,pow(cr,4.));float cd=nh*nh*(c2-1.)+1.;
 float Fc=coat*(.04+.96*pow(1.-lh,5.));
 float Vc=.5/max(.0001,nl*sqrt(nv*nv*(1.-c2)+c2)+nv*sqrt(nl*nl*(1.-c2)+c2));
 return nl*((diffuse*(1.-F)/UNITY_PI+F*D*vis)*(1.-Fc)+Fc*c2*Vc/(UNITY_PI*cd*cd));
}
float4 WFrag(WOut i,float face:VFACE):SV_Target {
 float4 color=tex2D(_Albedo,lerp(i.uv,i.uv2,_UVSet.x));
 float3 emit=tex2D(_Emissive,lerp(i.uv,i.uv2,_EmissionUV)).rgb;
 #ifdef UNITY_COLORSPACE_GAMMA
 color.rgb=GammaToLinearSpace(color.rgb);emit=GammaToLinearSpace(emit);
 #endif
 color*=_Factor;
 clip(color.a-_Finish.z);
 float3 mr=tex2D(_MR,lerp(i.uv,i.uv2,_UVSet.y)).rgb;
 float m=saturate(mr.b*_Surface.x),r=clamp(mr.g*_Surface.y,.06,1.);
 float ao=lerp(1.,tex2D(_AO,lerp(i.uv,i.uv2,_UVSet.w)).r,_Surface.w);
 float3 normal=normalize(i.n),tangent=normalize(i.t.xyz-normal*dot(i.t.xyz,normal)+1.e-7);
 float3 b=cross(normal,tangent)*i.t.w;
 float3 localNormal=tex2D(_Bump,lerp(i.uv,i.uv2,_UVSet.z)).xyz*2.-1.;
 localNormal.xy*=_Surface.z;
 float3 n=normalize(normal*max(.02,localNormal.z)+tangent*localNormal.x+b*localNormal.y)*(face>0.?1.:-1.);
 float3 delta=_WorldSpaceCameraPos-i.p;float dist=length(delta);float3 view=delta/max(dist,.00001);
 finishSurface(i.p,dist,n,color.rgb,r);
 float glassRT=saturate(max(_WetResponseRT.z,_Optic.y));
 float absorbRT=lerp(_WetResponseRT.x,saturate(r*(1.-m)*(1.-glassRT)),.34);
 float coatRT=wetPBRRT(i.p,view,absorbRT,glassRT,max(max(_Indoors,_Enclosure05),1.-_WetResponseRT.w),n,color.rgb,r);
 coatRT*=.5+.5*_WetResponseRT.y;
 if(glassRT>.2&&coatRT>.01&&dist<10.){
  float3 relRT=i.p-unity_ObjectToWorld._m03_m13_m23;
  float4 beadRT=beadsRT(float2(dot(relRT,tangent),dot(relRT,b)),coatRT);
  n=normalize(n+(tangent*beadRT.x+b*beadRT.y)*(.41*(1.-smoothstep(5.,10.,dist))));
 }
 acMicro(n,r,i.p,dist);
 float3 refl=reflect(-view,n);
 float dielectric=(_Optic.x-1.)/max(.01,_Optic.x+1.);
 float3 f0=lerp(dielectric*dielectric,color.rgb,m);
 float3 diff=color.rgb*(1.-m)*(1.-_Optic.y);
 float vis=mapVisibility(i.p,n,dist,shadeStreet(i.p,n));
 float4 gi=mapLighting(i.p,n,dist);
 float3 street=tex2D(_StreetField,i.p.xz/2304.+.5).rgb*(1.-_SiteLink);
 float3 amb=lerp(float3(.048,.077,.14)+street*.6,float3(.36,.43,.52),_Day);
 amb=lerp(amb,float3(.32,.254,.192)+_Day*float3(.115,.167,.21),_Indoors);
 amb*=.78+.22*n.y;
 amb=amb*(1.-gi.a*.52*_MapLayer.x)+gi.rgb*(.055+.28*_Day)*_MapLayer.y;
 // A volume replaces part of the hemisphere. The fallback uses the same sky transfer.
 float3 skyTransfer=amb*float3(.66,.74,.86)*(.35+.65*_Day);
 // Shade beneath cantilevers receives less of the upper sky, including on a
 // mesh with no volume. Baked interiors already have directional occlusion.
 float overhang=(1.-saturate(vis))*(1.-saturate(_SiteLink))*(1.-_Indoors)*_Day;
 skyTransfer*=lerp(float3(1.,1.,1.),float3(.65,.70,.81),overhang);
 amb=lerp(skyTransfer,amb,_Indoors);
 if(_SiteLink>.001){
  float mixCL=0;float3 indirectCL=roomLightCL(i.p,n,mixCL);
  amb=lerp(amb,indirectCL,mixCL*saturate(_SiteLink*1.82));
 }
 vis=saturate(1.08*vis-.08);
 if(dist>40.)vis=lerp(vis,seeOuterRD(i.p,n),smoothstep(40.,66.,dist));
 float3 env=lerp(amb*.19,amb*1.43,smoothstep(-.3,.41,refl.y));
 float3 lit=wLight(n,view,_KeyDir,diff,f0,r,_Finish.x,_Finish.y)*vis*_Day*float3(3.1,2.94,2.62)*(1.-.85*_Indoors);
 lit*=float3(1.8,1.725,1.61);
 float3 fromLight=_LightAt.xyz-i.p;
 float3 lamp=normalize(_LightAt.w>0.?fromLight:float3(-.58,1.6,.42));
 float proximity=_LightAt.w>0.?_LightAt.w/(1.+.23*dot(fromLight,fromLight)):0.;
 float canopy=step(.001,_LightAt.w)*(1.-_Indoors);
 float3 lampColor=lerp(float3(1.,.83,.67),float3(1.,.68,.36),canopy);
 #ifndef WORKSHOP_GLASS
 float mask70=_Use70*saturate(_Indoors*2.);
 UNITY_BRANCH if(mask70>.001){
   float4 P70=float4(i.p,1.);
   float3 coord70=float3(dot(P70,_U70),dot(P70,_V70),dot(P70,_W70));
   float4 F70=_Field70.SampleLevel(sampler_Field70,saturate(coord70),0);
   float2 lateral70=F70.xy*2.-1.;
   float3 local70=normalize(float3(lateral70.x,sqrt(max(.09,1.-dot(lateral70,lateral70))),lateral70.y));
   float3 L70=normalize(local70.x*normalize(_U70.xyz)+local70.y*normalize(_V70.xyz)+local70.z*normalize(_W70.xyz));
   float sky70=F70.a*_Day*(1.-.46*saturate(_SkySoft));
   UNITY_BRANCH if(_Day>.001 && _PaneA70H>.01){
    float3 localP70=coord70;
    float3 ray70=float3(dot(_U70.xyz,_KeyDir),dot(_V70.xyz,_KeyDir),dot(_W70.xyz,_KeyDir));
    float3 localSun70=ray70;
    float aperture=max(aperture70(localP70,localSun70,_PaneA70,_PaneA70H),aperture70(localP70,localSun70,_PaneB70,_PaneB70H));
    if(_Inspect71>.5)return float4(aperture,vis,.731,1.);
    float sun70=aperture*lerp(1.-saturate(_SkySoft),1.,_Solar88)*smoothstep(.115,.88,vis);
    lit*=lerp(1.,.28+sun70*.83/max(.15,1.-.85*_Indoors),mask70);
   }
   float flux70=F70.b*(1.23-.43*sky70);
   float3 fill70=float3(.074,.088,.114)+float3(.20,.26,.32)*_Day*(.18+.82*F70.a)+float3(.24,.196,.159)*flux70;
   amb=lerp(amb,fill70+float3(.69,.76,.82)*sky70,mask70*.64);
   lamp=lerp(lamp,L70,mask70);
   proximity=lerp(proximity,flux70,mask70);
   lampColor=lerp(lampColor,float3(1.,.895,.785),mask70);
 }

#endif


 float alignment=saturate(dot(refl,lamp));
 float broad=pow(alignment,lerp(160.,6.,r*r));
 float3 reflected=lerp(float3(.30,.54,.88),float3(.72,.85,1.),_Day);
 // The probe supplies the skyline. Only the sky hemisphere contributes outside probe range.
 float open04=saturate(.5+.5*refl.y)*(1.-saturate(_Indoors))*(1.-gi.a*.72)*smoothstep(-.3,.5,i.p.y);
 float bounce04=proximity*(.35+.65*saturate(dot(n,lamp)));
 env+=open04*reflected*(1.-r)*(.05+.28*_Day)+lampColor*proximity*broad*(1.-r)*.72;
 amb+=lampColor*bounce04*(.056+.057*(1.-_Day))*(1.-.35*gi.a);
 lit*=lerp(float3(1.,1.,1.),float3(1.45,.92,.63),_S5Radiance.x);
 amb+=lampColor*proximity*(.078+.046*saturate(n.y));

 float artificial=lerp(.13+dot(street,float3(.6,.7,.6)),.32,_Indoors)+proximity;
 if(_Run87>.5){
   float solar87=1.-smoothstep(.18,.88,_SkySoft);
   float beam88=1.-smoothstep(.13,.82,_SkySoft);
   lit*=lerp(lerp(.08,1.52,solar87),1.52*beam88*_Elevation88,_Solar88)*(1.-_NoDirect87);
  }
  float3 sun81=lit;lit+=wLight(n,view,lamp,diff,f0,r,_Finish.x,_Finish.y)*lampColor*artificial;
 float localRD=weightRD(i.p);
 UNITY_BRANCH if(localRD>.01){
  float3 ambientRD=sampleEnv(i.p,n,1.);
  amb=lerp(amb,clamp(ambientRD*.78,amb*.42,amb*1.55),localRD*(1.-_SiteLink)*.31);
  if(r<.8)env=lerp(env,sampleEnv(i.p,refl,max(.075,r)),localRD*saturate(1.31-.98*r));
 }
 float3 fr=wF(f0,saturate(dot(n,view)));
 float3 indirect=amb*diff*(1.-fr)+env*fr*(1.-.64*r);
 float contact=lerp(.63,1.,smoothstep(0.,.049,i.p.y-_Anchor.y));
 #ifndef WORKSHOP_GLASS
 // Replace a portion of the legacy constant interior fill with the directional field.
 float transfer70=lerp(.38,.84,saturate(_Day));
 lit*=lerp(1.,transfer70,mask70);
 indirect*=lerp(1.,transfer70,mask70);
 #endif
 float3 res=lit+indirect*ao*contact*lerp(footprintShade(i.p,n),1.,_SiteLink)+emit*_GlowRGB.rgb;
 #ifndef WORKSHOP_GLASS
 UNITY_BRANCH if(_Dim81.x>1. && _Use70>.5){
  float3 bounced=diffuse81(i.p,n)*diff*(1.-fr);
  float3 spec=env*fr*(1.-.64*r)*ao;
  // A single smooth shadow toe, shared across all sites and states.
  // AO is already present in traced visibility, so retain only high-frequency material detail.
  float3 energy=4.*bounced*lerp(1.,ao,.2);
  float luminance=dot(energy,float3(.2126,.7152,.0722));
  res=energy*(1.+1.1/(1.+luminance*135.))+spec*transfer70+sun81+emit*_GlowRGB.rgb;
 }
 else if(_Live85>.5){
  float3 local85=mul(_World85,float4(i.p,1.)).xyz*float3(-1,1,1);
  float3 edge85=float3(16.6,16.5,15.5)-abs(local85-float3(0.,16.5,0.));
  float mask85=smoothstep(0.,1.65,min(edge85.x,edge85.z))*smoothstep(0.,.18,edge85.y);
  UNITY_BRANCH if(mask85>0.) {
   float3 E85=4.*diffuse85(local85,n)*diff*(1.-fr)*lerp(1.,ao,.35);
   float L85=dot(E85,float3(.2126,.7152,.0722));
   float3 bounce85=E85*(1.+1.1/(1.+135.*L85));
   float3 reflected85=env*fr*(1.-.64*r)*ao;
   res=lerp(res,bounce85+reflected85+sun81+emit*_GlowRGB.rgb,.6*mask85);
  }
 }


 UNITY_BRANCH if(_Enable89>.5 && _Solar88>.5 && _Live85>.5 && _Elevation88>0.) {
  float direct89=_Day*_Elevation88*(1.-smoothstep(.13,.82,_SkySoft))*(1.-_NoDirect87);
  float3 wp89=mul(_World85,float4(i.p,1.)).xyz*float3(-1,1,1);
  float3 wn89=mul((float3x3)_World85,n)*float3(-1,1,1);
  res+=4.*direct89*float3(5.58,5.0715,4.2182)*indirect89(wp89,wn89)*diff*(1.-fr)*lerp(1.,ao,.2);
 }
 #endif
 if(_Plant.x>.01&&_GreenOn>.5){
  float3 plant=acLeaves(i.p,n,view,color.rgb,r,ao,vis,float3(5.8,5.35,4.4)*_Day*(1.-.86*_Indoors)*(1.-.75*_SkySoft),amb,lampColor*artificial*.29,i.uv,dist);
  res=lerp(res,plant,1.-.52*_Indoors);
 }
 res+=emit*_GlowRGB.rgb*(1.72+4.81*(1.-_Day));
 #ifndef WORKSHOP_GLASS
 UNITY_BRANCH if(_Mix810>0. && _Live85>.5 && _Enable89>.5 && _Day>.01){
  float3 local810=mul(_World85,float4(i.p,1.)).xyz*float3(-1,1,1);
  float3 normal810=mul((float3x3)_World85,n)*float3(-1,1,1);
  float4 q810=ingress810(local810,normal810);
  UNITY_BRANCH if(q810.w>0.){
   float clear810=(1.-smoothstep(.13,.82,_SkySoft))*_Elevation88*(1.-_NoDirect87);
   float sky810=_Day*(1.-.65*saturate(_SkySoft));
   float through810=saturate(dot(n,_KeyDir));
   float sun810=_Day*clear810*q810.z;
   float3 daylight810=float3(.55,.82,1.18)*(q810.x*7.8+q810.y*2.2)*sky810;
   float3 warm810=lerp(float3(1.0,.68,.38),float3(1.,.93,.8),smoothstep(.08,.65,_KeyDir.y));
   daylight810+=warm810*sun810*(.08+through810*21.);
   float3 reflected810=indirect89(local810,normal810)*_Day*clear810*float3(110.,87.,58.);
   float meter810=saturate((q810.y*16.+q810.x*1.75+sun810*.6));
   float fixture810=lerp(.49,.66,meter810)*sky810*q810.w*smoothstep(0.,.009,.003+q810.y);
   float3 response810=(daylight810+reflected810)*diff*(1.-fr)*lerp(1.,ao,.53);
   float3 base810=max(0.,res-sun81);
   float3 balanced810=res-base810*fixture810+response810;
   float energy810=dot(balanced810,float3(.2126,.7152,.0722));
   // Compress only added energy. Keep materials and fixture colours in the scene-linear blend.
   float signal810=dot(response810,float3(.2126,.7152,.0722));
   float shoulder810=max(0.,energy810-.7)*smoothstep(.03,.7,signal810);
   balanced810-=response810*(shoulder810/(shoulder810+3.4));
   res=lerp(res,balanced810,_Mix810);
  }
 }
 #endif

 if(coatRT>.001){
  float fresRT=pow(1.-saturate(dot(n,view)),5.);
  float3 envRT=env;
  if(dist<32.&&weightRD(i.p)>.01)envRT=sampleEnv(i.p,refl,.10+.32*absorbRT);
  res+=min(1.63,envRT)*coatRT*(.032+.26*fresRT);
 }
 if(_PoolRD>.5&&_FinishID.x>5.5&&_FinishID.x<6.5&&abs(i.p.y-_WaterY)<.105)res=ripple(i.p,n,view,dist,res);
 float4 spill08=street08(i.p);
 if(spill08.a>.001){
  res+=color.rgb*ao*(spill08.rgb*.21+spill08.a*float3(.028,.026,.025))*(1.-.85*_Day)*(.42+.58*saturate(n.y+.55));
  #ifdef WORKSHOP_GLASS
  float edge08=pow(1.-saturate(abs(dot(n,view))),5.);
  float3 scene08=env;
  if(dist<38.&&weightRD(i.p)>.02)scene08=sampleEnv(i.p,refl,max(.07,r*.5));
  res+=max(0.,scene08)*(.042+.55*edge08)*spill08.a;
  #endif
 }
 float alpha=lerp(1.,color.a,_Finish.w);
 #ifdef WORKSHOP_GLASS
 if(_Finish.w>.5)alpha=clamp(lerp(alpha,.83,pow(1.-saturate(abs(dot(n,view))),3.6)),.17,.86);
 if(_Optic.y>.001){
  float3 vn=mul((float3x3)UNITY_MATRIX_V,n);
  float2 uv=i.grab.xy/i.grab.w+vn.xy*min(.05,_Optic.z*.27)*(_Optic.x-1.)/max(.33,dist);
  float3 back=tex2D(_WorkshopBackground,saturate(uv)).rgb;
  #ifdef UNITY_COLORSPACE_GAMMA
  back=GammaToLinearSpace(back);
  #endif
  float3 absorb=pow(max(.001,_Absorb.rgb),_Optic.z/max(.001,_Optic.w));
  res+=back*absorb*color.rgb*(1.-fr)*_Optic.y*(1.-m);
 }
// Interior view through a tagged window. Keep the true framebuffer and all opaque blockers.
 UNITY_BRANCH if(_Pane83.w>.5 && _CapturingRD<.5){
  float3 q=_WorldSpaceCameraPos-_Eye83.xyz;
  float3 s=float3(dot(q,_Side83.xyz),q.y,dot(q,_Front83.xyz));
  float3 edge=_Pane83.xyz-abs(s);
  float indoor=smoothstep(-.34,.32,min(edge.x,min(edge.y,edge.z)));
  float3 eyeN=normalize(view);
  float mu=saturate(abs(dot(n,eyeN)));
  float f=.04+.96*pow(1.-mu,5.);
  // Two interfaces and weak absorption. Retain a second layer drawn behind this pane.
  float T=(1.-f)/(1.+f)*exp(-.035/max(.24,mu));
  float2 st=saturate(i.grab.xy/i.grab.w);
  float3 source=tex2D(_WorkshopBackground,st).rgb;
  #ifdef UNITY_COLORSPACE_GAMMA
   source=GammaToLinearSpace(source);
  #endif
  float L=dot(source,float3(.2126,.7152,.0722));
  float sun=saturate(_Day)*(1.-.65*saturate(_SkySoft));
  // Fade the metering gain before the lens reaches the pane.
  float transition83=smoothstep(.06,1.42,dist*mu);
  float adapt=exp2(lerp(2.85,1.65,_AdaptPane86)*sun*indoor*transition83);
  float3 outside=source*adapt/(1.+.27*L*(adapt-1.));
  float3 reflected83=max(0.,res);
  float opacity=max(.04,1.-T);
  float3 pane=opacity*reflected83+T*.73*outside;
  float blend=opacity+T*.73;
  res=lerp(res,pane/max(.01,blend),indoor);
  alpha=lerp(alpha,blend,indoor)*smoothstep(.045,.32,dist*mu);
 }


 #endif
 #ifdef UNITY_COLORSPACE_GAMMA
 res=LinearToGammaSpace(max(0.,res));
 #endif
 if(_ViewProof>.5)res=color.rgb;
 if(_CapturingRD>.5)res=lerp(res,float3(.36,.43,.56)*(.16+.78*_Day),1.-exp(-dist*.0025));
 if(_SiteLink>.5||dist<66.)return float4(res,alpha);
 return float4(lerp(res,cityAir(res,dist,_Day),smoothstep(66.,172.,dist)),alpha);
}
