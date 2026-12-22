// Near receivers use the close projection. District and skyline continue through the original path.
// Unlike screen-space AO the same field is present before the opposing wall is visible.
sampler3D _StreetVolume;sampler2D _ShadeMap;
float4 _MapLayer;
float _StreetNear;
float3 _SunPos;
float4x4 _SunVP;
float _Solar88,_Elevation88;
float mapVisibility(float3 p,float3 n,float d,float coarse){
 float outputShadow=coarse;
 UNITY_BRANCH if(_StreetNear>.5&&_MapLayer.z>.5&&d<27.){
  float3 q=p+n*.031;
  float2 uv=mul(_SunVP,float4(q,1.)).xy*.5+.5;
  float edge=max(abs(uv.x-.5),abs(uv.y-.5));
  float weight=(1.-smoothstep(.36,.488,edge))*(1.-smoothstep(15.,27.,d));
  UNITY_BRANCH if(weight>.0001){
   float slope=1.-saturate(dot(_KeyDir,n));
   float depth=dot(_SunPos-q,_KeyDir)-.027-.036*slope;
   float sum=0.;
   [unroll] for(int i=0;i<9;i++){
    float2 delta=float2(i%3,i/3)-1.;
    float caster=tex2Dlod(_ShadeMap,float4(uv+delta*(1.38/1536.),0.,0.)).r;
    sum+=smoothstep(depth-.038,depth+.038,caster);
   }
   outputShadow=lerp(coarse,lerp(.11+.89*sum/9.,sum/9.,_Solar88),weight);
  }
 }
 return outputShadow;
}
float4 mapLighting(float3 p,float3 n,float d){
 float4 probe=0.;
 UNITY_BRANCH if((_MapLayer.x+_MapLayer.y)>.0&&d<248.&&p.y<269.){
  float3 q=p+n*float3(1.82,.18,1.82);
  float h=2.*log2(1.+max(0.,q.y)/3.);
  float3 uvw=float3(q.xz/2304.+.5,(h+.5)/14.);
  float edge=max(abs(q.x),abs(q.z));
  probe=tex3Dlod(_StreetVolume,float4(uvw,0))*(1.-smoothstep(145.,248.,d))*(1.-smoothstep(1116.,1151.,edge));
 }
 return probe;
}
float4 _CityStamp;
sampler2D _ContactMask;
float groundFocus(float3 p){
 float2 local=abs(p.xz-_CityStamp.xy);
 return _CityStamp.w*step(2.5,_MapLayer.z)*(1.-smoothstep(16.,23.,max(local.x,local.y)));
}
float footprintShade(float3 p,float3 n){
 float focused=groundFocus(p);
 float shade=0.;
 UNITY_BRANCH if(focused>.001&&p.y<.53&&n.y>.82){
  float2 uv=(p.xz-_CityStamp.xy)*_CityStamp.z+.5;
  float s=tex2Dlod(_ContactMask,float4(uv,0.,0.)).r*.36;
  [unroll]for(int j=0;j<4;j++){
   float2 q=float2(j%2,j/2)-.5;
   s+=tex2Dlod(_ContactMask,float4(uv+q*(2.28/512.),0.,0.)).r*.16;
  }
  shade=s*focused*(1.-smoothstep(.23,.53,p.y));
 }
 return 1.-.47*shade;
}
