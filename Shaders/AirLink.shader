Shader "City/AirLink"{
 Properties{_MainTex("Image",2D)="white"{}}
 SubShader{Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Shape,_Mist,_LightBlur,_ShadeMap,_DistrictDepth,_DistantDepth;
 float4 _Frustum,_MainTex_TexelSize,_Mist_TexelSize;
 float4 _MeasuredAir;
 sampler2D _Spread87;float _Solar88,_Elevation88;float _Run87,_SkySoft,_NoAir87,_NoGlare87;float _Day,_Fog,_Exposure,_LayerMode,_ArriveCL,_SkyRD,_PlayRD;
 float4x4 _SunVP,_DistrictVP,_DistantVP;
 float3 _SunPos,_DistrictPos,_DistantPos;
 float3 _Eye,_CX,_CY,_CZ,_KeyDir;
 float4 _Jitter;
 float4x4 _PrevVP;
 sampler2D _Previous;
 float2 slope(float2 uv){
  float2 d=uv*2.-1.;
  #if UNITY_UV_STARTS_AT_TOP
   d.y=-d.y;
  #endif
  return (d-_Jitter.xy)*_Frustum.xy;
 }
 float3 decode(float2 uv){return GammaToLinearSpace(max(0.,tex2D(_MainTex,uv).rgb));}
 sampler2D _Map86,_Eye86,_Prior86;
 float _Gain86,_Elapsed86;
 float value86(float3 rgb){return dot(rgb,float3(.2126,.7152,.0722));}
 float4 sample86(v2f_img i):SV_Target{
  float2 q=i.uv-.5;
  float weight=.28+exp2(-15.*dot(q,q));
  float a=0.,b=0.;
  [unroll] for(int j=0;j<4;j++){
   float2 uv=i.uv+(float2(j%2,j/2)-.5)/float2(128,64);
   float l=clamp(log2(max(.0039,value86(decode(uv)))),-8.,1.5);
   a+=l*.25;b+=l*l*.25;
  }
  return float4(a*weight,weight,a,b);
 }
 float4 history86(v2f_img i):SV_Target{
  float4 s=tex2Dlod(_MainTex,float4(.5,.5,0,6));
  float mean=s.x/max(.001,s.y);
  float target=clamp(( -4.25-mean)*.26,-.54,.40);
  float prev=tex2Dlod(_Prior86,float4(.5,.5,0,0)).x;
  float k=_Elapsed86<0?1.:1.-exp(-_Elapsed86*(target<prev?5.2:1.65));
  return float4(lerp(prev,target,k),target,mean,sqrt(max(0.,s.w-s.z*s.z)));
 }
 float3 lens86(float3 c,float2 uv){
  if(_Gain86<.5)return c;
  float4 eye=tex2Dlod(_Eye86,float4(.5,.5,0,0));
  float2 zone=tex2Dlod(_Map86,float4(uv,0,3)).zw;
  float contrast=sqrt(max(0.,zone.y-zone.x*zone.x));
  float level=log2(max(.0039,value86(c)));
  float local=clamp((eye.z-zone.x)*.095,-.20,.20)/(1.+contrast);
  float detail=clamp(level-zone.x,-1.,1.)*.052*saturate(1.5-contrast);
  float ev=eye.x+local+detail;
  return c*exp2(ev*(1.-.72*smoothstep(-1.,1.,level)*saturate(ev*3.)));
 }

 float _StreetSun,_StreetNear;
 float shadowLookup(float3 p){
  if(_StreetSun<.5)return 0.;
  float2 u=mul(_SunVP,float4(p,1.)).xy*.5+.5;
  if(_StreetNear>.5&&max(abs(u.x-.5),abs(u.y-.5))<.482)return smoothstep(-.17,.17,tex2Dlod(_ShadeMap,float4(u,0,0)).r-dot(_SunPos-p,_KeyDir));
  u=mul(_DistrictVP,float4(p,1.)).xy*.5+.5;
  if(max(abs(u.x-.5),abs(u.y-.5))<.48)return smoothstep(-.28,.28,tex2Dlod(_DistrictDepth,float4(u,0,0)).r-dot(_DistrictPos-p,_KeyDir));
  u=mul(_DistantVP,float4(p,1.)).xy*.5+.5;
  if(max(abs(u.x-.5),abs(u.y-.5))<.484)return smoothstep(-.51,.51,tex2Dlod(_DistantDepth,float4(u,0,0)).r-dot(_DistantPos-p,_KeyDir));
  return 1.;
 }
 float random(float2 coord){return frac(52.982*frac(dot(coord,float2(.06711056,.00583715))));}
 float4 march(v2f_img i):SV_Target{
  float z=tex2Dlod(_Shape,float4(i.uv.x,1.-i.uv.y,0,0)).a;if(z<.001)z=1600.;
  float2 xy=slope(i.uv);float3 ray=_CZ+_CX*xy.x+_CY*xy.y;
  float range=min(z*length(ray),128.);
  ray=normalize(ray);
  float h=saturate(dot(ray,_KeyDir));
  float scatter=0;float weight=0;
  float seed=.5+(random(floor(i.pos.xy)+_Jitter.w*float2(2.73,1.98))-.5)*.85;
  float prev=0.;
  [loop]for(int l=0;l<24;l++){
   float u=(l+seed)/24.;float d=range*u*(.37+.63*u);
   float span=range*(.37+1.26*u)/24.;
   float3 p=_Eye+ray*d;
   float height=exp(-max(0.,p.y-_MeasuredAir.y-1.2)*.047);
   float transmission=exp(-d*_Fog*.72);
   float extinction=span*_Fog*height*transmission;
   scatter+=shadowLookup(p)*extinction;weight+=extinction;
  }
  float3 soft=lerp(float3(.027,.069,.144),float3(.15,.174,.237),_Day);
  float3 sun=float3(1.12,1.02,.94)*(.336+.97*h*h+1.78*pow(h,13.));
  float3 air=soft*weight*.403+sun*scatter*_Day*.94;
    if(_Run87>.5){
   // Add single scattering only for the shadow-tested part of each view ray.
   float clear87=1.-smoothstep(.18,.88,_SkySoft);
   clear87=lerp(clear87,_Elevation88*(1.-smoothstep(.13,.82,_SkySoft)),_Solar88);
   float phase87=.64/pow(max(.16,1.36-1.2*h),1.5);
   float extra87=scatter*(.24+.32*phase87);
   // Limit added radiance in long street canyons without introducing a cutoff.
   float volume87=extra87/(1.+extra87/.145)*_Day*clear87*(1.-_NoAir87);
   air=soft*weight*.403+sun*scatter*_Day*.94*lerp(.12*(1.-_Solar88),1.,clear87)
       +float3(1.,.89,.73)*volume87;
  }

  return float4(air,min(z,256.));
 }
 float4 glow(v2f_img i):SV_Target{
  float3 energy=0.;
  [unroll]for(int y=0;y<2;y++) [unroll]for(int x=0;x<2;x++){
   float3 c=decode(i.uv+(float2(x,y)-.5)*_MainTex_TexelSize.xy*2.15);
   float3 high=max(0.,c-lerp(.84,.69,_PlayRD));
   float l=max(c.r,max(c.g,c.b));
   // A soft shoulder keeps narrow fixture edges in the half-resolution bloom buffer.
   float knee=smoothstep(.46,1.14,l);
   high=lerp(high,c*(.33*knee)+max(0.,c-.98)*.67,_MeasuredAir.x);
   float3 night=sqrt(saturate(c))*smoothstep(.039,.21,l);
   if(_Run87>.5&&_NoGlare87<.5){
    float tail87=max(0.,l-.31);
    high=c*tail87*tail87/max(.0001,l*(tail87+.78));
   }
   if(_Gain86>.5){
     float4 eye=tex2Dlod(_Eye86,float4(.5,.5,0,0));
     float ratio=l/max(.015,exp2(eye.z));
     float knee86=ratio/(ratio+6.);
     high=lerp(high,c*knee86*smoothstep(.04,.98,l),.33)*lerp(.55,1.04,knee86);
     night*=lerp(.60,1.,knee86);
    }
    energy+=lerp(high,night,_SkyRD);
  }
  return float4(min(energy*.25,5.),1.);
 }
 sampler2D _Wing70;float _Split70;sampler2D _Old60;float _Optics60,_Vertical60;
 float4 blur(v2f_img i):SV_Target{
  UNITY_BRANCH if(_Optics60>0.){
   float2 axis=float2(1.-_Vertical60,_Vertical60)*abs(_MainTex_TexelSize.xy);
   float3 accum=tex2Dlod(_MainTex,float4(i.uv,0,0)).rgb;
   float norm=1.;
   UNITY_BRANCH if(_Split70>.5){
    float3 n70=accum;float z70=1.;
    [unroll]for(int i70=1;i70<=5;i70+=2){
     float2 d70=float2(i70,i70+1);float2 a70=exp(-.265*d70*d70);
     float p70=a70.x+a70.y;float2 off70=axis*(i70+a70.y/p70);
     n70+=p70*(tex2Dlod(_MainTex,float4(i.uv+off70,0,0)).rgb+tex2Dlod(_MainTex,float4(i.uv-off70,0,0)).rgb);z70+=2.*p70;
    }
    if(_Split70<1.5)return float4(n70/z70,1.);
    float3 w70=tex2Dlod(_Wing70,float4(i.uv,0,0)).rgb;float total70=1.;
    [unroll]for(int j70=1;j70<=13;j70+=2){
     float2 d70=float2(j70,j70+1);float2 b70=exp(-.026*d70*d70);
     float p70=b70.x+b70.y;float2 off70=axis*(j70+b70.y/p70);
     w70+=p70*(tex2Dlod(_Wing70,float4(i.uv+off70,0,0)).rgb+tex2Dlod(_Wing70,float4(i.uv-off70,0,0)).rgb);total70+=2.*p70;
    }
    float3 f70=lerp(n70/z70,w70/total70,.22687);
    return float4(f70,1.);
   }


   // Smooth core and weak broad skirt. Pair adjacent samples using bilinear filtering.
   [unroll]for(int k=1;k<=13;k+=2){
    float2 d=float2(k,k+1);
    float2 w=_Split70<-.5?exp(-.026*d*d):exp(-.265*d*d)+.092*exp(-.026*d*d);
    float sum=w.x+w.y;
    float2 u=axis*(k+w.y/sum);
    accum+=sum*(tex2Dlod(_MainTex,float4(i.uv+u,0,0)).rgb+tex2Dlod(_MainTex,float4(i.uv-u,0,0)).rgb);
    norm+=2.*sum;
   }
   float3 filt=accum/norm; if(_Vertical60>.5&&_Optics60<1.)filt=lerp(tex2Dlod(_Old60,float4(i.uv,0,0)).rgb,filt,_Optics60);return float4(filt,1.);
  }
  float3 c=tex2D(_MainTex,i.uv).rgb*.25;
  [unroll]for(int l=0;l<12;l++){
   float a=l*2.399963;
   float2 q=i.uv+float2(cos(a),sin(a))*(1.28+.54*l)*_MainTex_TexelSize.xy;
   c+=tex2D(_MainTex,q).rgb*.0625;
  }
  return float4(c,1.);
 }
 float obscured(float2 uv,float z,float3 n,float2 seed){
  if(z>130.||z<.06)return 0.;
  float3 p=float3(slope(uv),-1)*z;
  float phi=6.283185*random(seed);
  float occ=0.;
  float scale=lerp(.28,1.42,smoothstep(1.,21.,z));
  [unroll]for(int k=0;k<16;k++){
   float a=(k+1.)*.0625;float theta=k*2.399963+phi;
   float2 s=uv+float2(cos(theta),sin(theta))*(a*a+.008)*min(.165,.5*scale/z)/_Frustum.xy;
   float sd=tex2Dlod(_Shape,float4(s,0,0)).a;
   float3 r=float3(slope(s),-1)*sd-p;
   float rr=length(r);
   occ+=saturate(dot(n,r)/max(.001,rr)-.084-.003/max(.001,rr))*saturate(1.-rr/scale);
  }
  return min(.61,occ*.181);
 }
 // Short directional visibility ray. A depth difference gate rejects foreground leakage.
 float shortShadow(float2 uv,float z,float3 n,float2 px){
   if(z>24.||z<.145)return 0.;
   float3 l=float3(dot(_CX,_KeyDir),dot(_CY,_KeyDir),dot(_CZ,_KeyDir));
   float facing=dot(n,float3(l.xy,-l.z));
   if(facing<.08)return 0.;
   float3 eyePt=float3(slope(uv),1)*z;
   float blocked=0.;
   float noise=random(px+3.);
   [unroll]for(int k=0;k<8;k++){
    float t=(float(k)+.42+noise*.84)*(.034+.0016*z);
    float3 dest=eyePt+l*t;
    float2 off=dest.xy/max(dest.z,.001)/_Frustum.xy+_Jitter.xy;
    #if UNITY_UV_STARTS_AT_TOP
     off.y=-off.y;
    #endif
    float2 s=.5+.5*off;
    float delta=dest.z-tex2Dlod(_Shape,float4(s,0,0)).a;
    float bias=.009+.0014*z;
    blocked=max(blocked,(1.-smoothstep(.04+t*.14,.13+t*.45,delta))*smoothstep(bias,2.*bias,delta)*(1.-.069*k));
   }
   return .36*blocked*saturate(4.*facing)*_Day*(1.-smoothstep(14.,24.,z));
 }
 // Previous frame reprojection. Keep radiance edges and reject history through
 // disocclusions, camera cuts or crossing the near plane. A 3x3 YCoCg envelope
 // bounds colour history on leaves, reflective glass and moving water.
 float3 rgbToYC(float3 c){return float3(dot(c,float3(.25,.5,.25)),.5*(c.r-c.b),dot(c,float3(-.25,.5,-.25)));}
 float3 ycToRGB(float3 c){return float3(c.x+c.y-c.z,c.x+c.z,c.x-c.y-c.z);}
 float4 temporal(v2f_img i):SV_Target{
   float2 uv=i.uv;float z=tex2Dlod(_Shape,float4(uv.x,1.-uv.y,0,0)).a;if(z<.001)z=1600.;
   float3 cur=tex2D(_MainTex,uv).rgb;
   if(_Jitter.z<.01)return float4(cur,z);
   float2 xy=slope(uv);
   float3 p=_Eye+(_CZ+_CX*xy.x+_CY*xy.y)*z;
   float4 prev=mul(_PrevVP,float4(p,1));
   float2 at=prev.xy/max(.02,prev.w);
   #if UNITY_UV_STARTS_AT_TOP
    at.y=-at.y;
   #endif
   at=at*.5+.5;
   if(prev.w<.05||any(at<.002)||any(at>.998))return float4(cur,z);
   float4 hist=tex2Dlod(_Previous,float4(at,0,0));
   float3 mean=0,variance=0;
   float3 lo=1.,hi=0.;
   [unroll]for(int l=0;l<9;l++){
    float2 d=float2(l%3,l/3)-1.;
    float3 q=rgbToYC(tex2Dlod(_MainTex,float4(uv+d*abs(_MainTex_TexelSize.xy),0,0)).rgb);
    mean+=q;variance+=q*q;lo=min(lo,q);hi=max(hi,q);
   }
   mean*=1./9.;
   float3 expand=1.43*sqrt(max(0.,variance*(1./9.)-mean*mean))+.009;
   float3 h=rgbToYC(hist.rgb);
   float3 prior=clamp(h,max(lo-.006,mean-expand),min(hi+.006,mean+expand));
   float vel=length((at-uv)*_MainTex_TexelSize.zw);
   float depthError=abs(hist.a-prev.w)/max(.1,prev.w);
   float reject=smoothstep(.011,.086,depthError);
   float movement=smoothstep(1.,17.,vel);
   float confidence=lerp(.84,.71,_PlayRD)-(.34+.57*movement)*reject-.36*movement;
   confidence-=.17*smoothstep(.07,.36,hi.x-lo.x);
   if(z>500.&&hist.a>500.)confidence=.8;
   confidence=min(_Jitter.z,max(.0,confidence))*(1.-.63*saturate(length(h-prior)*4.));
   return float4(lerp(cur,ycToRGB(prior),confidence),z);
 }
 float _ArcOn;
 float4 _ForecastSW;float _Room60;

// Project world-space candidates using the same jitter and vertical convention as compose.
float2 project60(float3 q){
 float2 v=float2(dot(q,_CX),dot(q,_CY))/(max(.01,dot(q,_CZ))*_Frustum.xy)+_Jitter.xy;
 #if UNITY_UV_STARTS_AT_TOP
 // Color target sampled bottom-up on this Vulkan path.
 #endif
 return .5+.5*v;
}
float depth60(float2 s){return tex2Dlod(_Shape,float4(s.x,1.-s.y,0,0)).a;}
float3 fetch60(float2 s){return GammaToLinearSpace(max(0.,tex2Dlod(_MainTex,float4(s,0,0)).rgb));}
float4 _Src60[16],_Col60[16];
float3 spill60(float3 rgb,float3 q,float wet,float water,float up){
 float3 addition=0.;
 float3 eye=normalize(-q);
 [loop]for(int k=0;k<8;k++){
  float4 src=_Src60[k];
  if(src.w<=0.)break;
  float3 delta=src.xyz-(_Eye+q);
  float d2=dot(delta,delta);
  if(delta.y<.1||d2>625.)continue;
  float3 l=delta*rsqrt(.001+d2);
  float3 h=normalize(eye+l);
  float sigma=.003+.025*(1.-water)+.16*src.w*src.w/(d2+1.);
  float spec=exp(-dot(h.xz,h.xz)/sigma);
  float atten=src.w*src.w/(d2+1.5*src.w*src.w);
  float3 mid=q+delta*.56;
  float2 st=project60(mid);
  float scene=depth60(saturate(st));
  float occ=scene>.01&&all(st>0.)&&all(st<1.)?smoothstep(-.45,.05,scene-dot(mid,_CZ)):0.;
  addition+=_Col60[k].rgb*occ*(.009*l.y*atten+wet*spec*sqrt(atten)*(.043+.095*water))*(1.-smoothstep(340.,625.,d2));
 }
 return rgb+addition*up/(1.+18.*max(addition.x,max(addition.y,addition.z)));
}
float3 rain60(float3 base,float2 uv,float z){
 float2 k=slope(uv);
 #if UNITY_UV_STARTS_AT_TOP
 k.y=-k.y-2.*_Jitter.y*_Frustum.y;
 #endif
 float3 q=(_CZ+_CX*k.x+_CY*k.y)*z;
 float3 ng=cross(ddx(q),ddy(q));
 float up=abs(ng.y)*rsqrt(max(1e-15,dot(ng,ng)));
 float outside=(1.-smoothstep(.01,.55,_Room60))*(1.-smoothstep(.03,.32,_Day))*(1.-smoothstep(38.,55.,z))*smoothstep(.18,.5,-q.y);
 float wet=saturate(_ForecastSW.x*1.42)*outside*smoothstep(.94,.997,up)*(1.-smoothstep(37.,69.,z));
 UNITY_BRANCH if(up<.92||outside<.001||z<.5)return base;
 float2 p=(_Eye+q).xz;
 float pit=sin(dot(p,float2(.83,1.91))+.6*sin(2.1*p.x))*.28+sin(dot(p,float2(2.19,-.97)))*.25+sin(dot(p,float2(5.2,4.8)))*.08;
 float water=smoothstep(-.28,.33,pit);
 base=spill60(base,q,wet,water,outside*smoothstep(.92,.99,up));
 if(wet<.005)return base;
 float3 dir=normalize(q)*float3(1.,-1.,1.);
 float t=.06,prev=.03;
 [loop]for(int j=0;j<17;j++){
  t=t*1.305+.087;
  float3 x=q+t*dir;float2 s=project60(x);
  float border=min(min(s.x,s.y),min(1.-s.x,1.-s.y));
  if(border<=0.||dot(x,_CZ)<.05)break;
  float surface=depth60(s);
  float gap=dot(x,_CZ)-surface;
  if(surface>z+.05&&gap>=0.&&gap<.44+t*.31){
   float lo=prev,hi=t;
   [unroll]for(int j2=0;j2<4;j2++){
    float mid=.5*(lo+hi);float3 a=q+mid*dir;
    if(dot(a,_CZ)>depth60(project60(a)))hi=mid;else lo=mid;
   }
   float3 at=q+hi*dir;s=project60(at);
   float err=abs(dot(at,_CZ)-depth60(s));
   if(err>.09+.018*hi)break;
   float2 blur=float2(.0025,.011)*lerp(1.5,.22,water)*smoothstep(0.,5.,hi);
   float3 c=.4*fetch60(s)+.15*(fetch60(s+blur)+fetch60(s-blur)+fetch60(s+blur*float2(-1,1))+fetch60(s-blur*float2(-1,1)));
   float fres=.055+.945*pow(saturate(1.-dir.y),4.);
   float weight=wet*smoothstep(0.,.065,border)*lerp(.23,.67,water)*sqrt(fres)*smoothstep(.13,.85,hi);
   return base+max(0.,min(c,2.5)-base)*weight;
  }
  prev=t;
 }
 return base;
}



 float4 _S5Radiance;
 float4 compose(v2f_img i):SV_Target{
  float2 uv=i.uv;
  float4 g=tex2D(_Shape,float2(uv.x,1.-uv.y));float z=g.a;if(z<.001)z=1600.;
  float3 rgb=decode(uv);float2 dt=abs(_MainTex_TexelSize.xy);
  // Resolve narrow opaque edges without a temporal history.
  float3 halfX=decode(uv+float2(dt.x,0))+decode(uv-float2(dt.x,0));
  float3 halfY=decode(uv+float2(0,dt.y))+decode(uv-float2(0,dt.y));
  float edge=saturate(length(rgb-(halfX+halfY)*.25)*1.9);
  rgb=lerp(rgb,.25*(halfX+halfY),.235*edge*(1.-.92*_Jitter.z));
  rgb=rain60(rgb,uv,z);
  // Input already has the live XeGTAO and contact pass.
  float ao=0., directional=0.;
  float3 light=tex2D(_LightBlur,uv).rgb;float room70=saturate(_Room60);light*=1.-.245*room70;
  if(_Run87>.5&&_NoGlare87<.5){
   // Optical spread crosses silhouettes, unlike the volumetric term.
   float3 a87=tex2Dlod(_Spread87,float4(uv,0,1.45)).rgb;
   float3 b87=tex2Dlod(_Spread87,float4(uv,0,2.75)).rgb;
   float3 c87=tex2Dlod(_Spread87,float4(uv,0,4.3)).rgb;
   light=.40*light+.29*a87+.20*b87+.11*c87;
   light*=1.-.21*saturate(value86(light)*.65);
  }

  float3 air=0.;float w=0.;
  [unroll]for(int j=0;j<9;j++){
   float2 x=float2(j%3,j/3)-1.;
   float4 a=tex2D(_Mist,uv+x*dt*2.24);
   float weight=1./(1.+abs(min(z,256.)-a.w)*.76+dot(x,x)*.42);
   air+=a.rgb*weight;w+=weight;
  }
  float d=length(float3(slope(uv),1))*z;
  float horizon=exp(-max(0.,_Eye.y-_MeasuredAir.y-8.)*.019);
  float through=exp(-min(d,166.)*_Fog*.577*horizon);
  through=lerp(through,.96,smoothstep(280.,465.,z));
  float3 sc=air/max(.001,w);
  if(_LayerMode>3.5)return float4(LinearToGammaSpace(light),1.);
  if(_LayerMode>2.5)return float4(g.rgb,1.);
  if(_LayerMode>1.5)return float4(((1.-ao)*(1.-directional)).xxx,1.);
  if(_LayerMode>.5)return float4(LinearToGammaSpace(sc*1.8),1.);
  rgb=rgb*through+sc*lerp(1.,.23,smoothstep(280.,465.,z))+light*lerp(.17,.23,_PlayRD)*(1.-.45*_Optics60)*(1.-_SkyRD);
  if(_MeasuredAir.x>.5){
   float2 spread=dt*13.*(1.-_Optics60);
   float3 halo=(tex2D(_LightBlur,uv+spread).rgb+tex2D(_LightBlur,uv-spread).rgb+
                 tex2D(_LightBlur,uv+spread*float2(-1,1)).rgb+tex2D(_LightBlur,uv+spread*float2(-1,1)).rgb)*.25;
   rgb+=(1.-room70)*(.115*light+.085*halo)*(1.-.45*_Optics60)*(1.-_SkyRD)*(1.-.62*_Day);
  }
  UNITY_BRANCH if(_SkyRD>.002){
   float2 r=dt*14.*(1.-_Optics60);
   float3 farLight=(tex2D(_LightBlur,uv+r).rgb+tex2D(_LightBlur,uv-r).rgb+
      tex2D(_LightBlur,uv+float2(r.x,-r.y)).rgb+tex2D(_LightBlur,uv+float2(-r.x,r.y)).rgb)*.25;
   float3 radiance=light*1.22+farLight*.68;
   rgb+=_SkyRD*(radiance*(.17+radiance*.925)*float3(.73,.91,1.16)+.0032*float3(.24,.6,1.));
  }
  float nightAV=_ArcOn*_PlayRD*(1.-smoothstep(.03,.56,_Day));
  float3 vapour=lerp(float3(.045,.09,.155),float3(.42,.54,.645),_Day);
  float hazeSW=(1.-exp(-min(z,430.)*(.023*_ForecastSW.z+.0033*_ForecastSW.x+.005*_ForecastSW.y)));
  vapour=lerp(vapour,float3(.022,.040,.059),nightAV);
  float skyHigh=smoothstep(40.,820.,_Eye.y-_MeasuredAir.y);
  float coat=lerp(.27,.69,saturate(_ForecastSW.x+_ForecastSW.y));
  rgb=lerp(rgb,vapour,hazeSW*coat*(1.-.49*nightAV)*(1.-.41*skyHigh));
  rgb+=_S5Radiance.x*float3(.034,.014,.006)*smoothstep(100.,3500.,z);
  float sourceLuma=dot(rgb,float3(.23,.63,.14));
  float3 cleaned=max(0.,(rgb-float3(.002,.004,.009)) * float3(1.12,.968,.706));
  cleaned=lerp(dot(cleaned,float3(.272,.605,.123)).xxx,cleaned,.817);
  float nearBoost=smoothstep(.028,.38,sourceLuma);
  cleaned*=.864+.245*nearBoost;
  cleaned+=(1.-room70)*max(light,0.)*lerp(float3(.165,.128,.084),float3(.092,.09,.086),_Optics60);
  cleaned+=float3(.0054,.0062,.0061)*(1.-smoothstep(.025,.115,sourceLuma));
  rgb=lerp(rgb,cleaned,nightAV);
  // Let the eye adapt to the footprint of the unlit city beneath the aircraft.
  rgb*=1.+.54*skyHigh*(1.-smoothstep(.02,.37,_Day));
  rgb+=_ForecastSW.w*float3(.44,.535,.68);
  float3 c=max(.0,lens86(rgb,uv)*_Exposure);
  c=c*(2.28*c+.087)/(c*(2.19*c+.577)+.193);
  float key=dot(c,float3(.2126,.7152,.0722));
  c=lerp(key.xxx,c,1.118+_PlayRD*.069);
  float daylight=_Day*_PlayRD;
  c*=lerp(1.,lerp(.81,1.052,smoothstep(.026,.344,key)),daylight);
  c+=daylight*float3(.009,.006,.001)*smoothstep(.11,.64,key);
  c*=lerp(float3(.957,.99,1.069),float3(1.058,1.01,.95),smoothstep(.036,.83,key));
  c*=1.023-.416*dot(uv-.5,uv-.5);
  float3 final=LinearToGammaSpace(saturate(c))+(random(i.pos.xy)-.5)*.00235;
  if(_ArriveCL<1.)final=lerp(tex2D(_Previous,uv).rgb,final,_ArriveCL);
  return float4(final,1.);
 }
 // Present separately so sharpening never feeds back into the history or the HUD.
 float4 presentRD(v2f_img i):SV_Target{
  float2 uv=i.uv,d=abs(_MainTex_TexelSize.xy);
  float3 a=tex2D(_MainTex,uv).rgb;
  float3 b=tex2D(_MainTex,uv+float2(d.x,0)).rgb,c=tex2D(_MainTex,uv-float2(d.x,0)).rgb;
  float3 e=tex2D(_MainTex,uv+float2(0,d.y)).rgb,f=tex2D(_MainTex,uv-float2(0,d.y)).rgb;
  float3 l=min(min(b,c),min(e,f)),h=max(max(b,c),max(e,f));
  float3 edge=a-(b+c+e+f)*.25;
  float3 delta=clamp(edge*lerp(.50,.79,_PlayRD),-.046,.046);
  float3 rgb=clamp(a+delta,min(a,l)-.017,max(a,h)+.017);
  return float4(saturate(rgb),1.);
 }
 ENDCG
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment march
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment glow
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment blur
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment compose
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment temporal
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment presentRD
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment sample86
 ENDCG
 }
 Pass{CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert_img
 #pragma fragment history86
 ENDCG
 }

 }
}
