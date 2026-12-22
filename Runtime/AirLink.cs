using UnityEngine;
public sealed partial class MeridianLive {
 public static System.Action<RenderTexture> skyHudSW;
 Material airCL;
 RenderTexture steadyCL,previousCL;
 public static bool bypassCL;
 static bool waitingCL;
 static float releasedCL;
 public static bool loadingCL{
  get=>waitingCL;
  set{if(waitingCL&&!value)releasedCL=Time.realtimeSinceStartup;waitingCL=value;}
 }
 bool heldCL;
 float adaptedAS=-1,lastTimeAS;int frameAS=-1;
 float MeterAS(float target){
  float stamp=Time.unscaledTime;
  if(siteCL>0){adaptedAS=-1;return target;}
  if(frameAS!=Time.frameCount){
   float dt=stamp-lastTimeAS;
   if(dt>.5f||adaptedAS<0)adaptedAS=target;
   else adaptedAS=Mathf.Lerp(adaptedAS,target,1-Mathf.Exp(-Mathf.Min(.0667f,dt)*(target>adaptedAS?3.8f:6.7f)));
   lastTimeAS=stamp;frameAS=Time.frameCount;
  }
  return adaptedAS<0?target:adaptedAS;
 }
 public static float siteCL,hazeCL,altitudeBlendLight;
 int roomCL=-65535;
 float swapCL=-10;
 public static int insideCL=-1;
 public static float transitionCL=-10;
 public static void RoomChangedCL(int next){
  if(next==insideCL)return;
  transitionCL=Time.realtimeSinceStartup;insideCL=next;
 }
 void LightLink(RenderTexture input,RenderTexture output){
  if(bypassCL){Graphics.Blit(input,output);return;}
  if(!airCL){
   airCL=new Material(Optics04S5.Get("AirLink",Resources.Load<Shader>("AirLink")));
   if(!airCL.shader.isSupported)throw new System.InvalidOperationException("AirLink unsupported");
   Debug.Log("LINK AIR Confluence color, glow, half-resolution 24-sample shadow shafts, depth resolve, Meridian AO");
  }
  if(!steadyCL||steadyCL.width!=w||steadyCL.height!=h){
   if(steadyCL){Destroy(steadyCL);Destroy(previousCL);}
   steadyCL=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
   previousCL=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
   roomCL=-65535;swapCL=-10;
  }
  // Keep the previous frame during study loading. Progress and back controls remain live.
  if(loadingCL&&roomCL!=-65535){
   heldCL=true;Graphics.Blit(steadyCL,output);return;
  }
  if(heldCL){
   Graphics.Blit(steadyCL,previousCL);heldCL=false;swapCL=releasedCL;
  }
  if(roomCL!=insideCL){
   if(roomCL!=-65535){Graphics.Blit(steadyCL,previousCL);swapCL=transitionCL;}
   roomCL=insideCL;
  }
  var mist=RenderTexture.GetTemporary(w/2,h/2,0,RenderTextureFormat.ARGBHalf);
  var glow=RenderTexture.GetTemporary(w/4,h/4,0,RenderTextureFormat.ARGBHalf);
  var soft=RenderTexture.GetTemporary(w/4,h/4,0,RenderTextureFormat.ARGBHalf);
  try{
   mist.filterMode=glow.filterMode=soft.filterMode=FilterMode.Bilinear;
   var m=airCL;float t=Mathf.Tan(.5f*cam.fieldOfView*Mathf.Deg2Rad);
   m.SetVector("_Frustum",new Vector4(t*cam.aspect,t,w,h));
   Room54.Bind60(m,cam);m.SetFloat("_Room60",Room54.Weight(cam.transform.position));m.SetVector("_Eye",cam.transform.position);m.SetVector("_CX",cam.transform.right);m.SetVector("_CY",cam.transform.up);m.SetVector("_CZ",cam.transform.forward);
   m.SetTexture("_Shape",graph["Geometry"]);m.SetVector("_Jitter",jitterRD);
   float sun=Mathf.Clamp01(Shader.GetGlobalFloat("_Day"));
   float freeLight=siteCL>0?altitudeBlendLight:1;float sky=insideCL>=0?0:freeLight*Shader.GetGlobalVector("_BlueHub").w*(1-sun)*Mathf.Lerp(.24f,1f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,150,cam.transform.position.y-Shader.GetGlobalVector("_MeasuredAir").y)));
   m.SetFloat("_SkyRD",sky);
   m.SetFloat("_PlayRD",freeLight);
   m.SetFloat("_Exposure",MeterAS(Mathf.Lerp(siteCL,insideCL>=0?1.59f:Mathf.Lerp(1.29f,1.42f,sun),freeLight)));
   m.SetFloat("_Fog",Mathf.Lerp(hazeCL,insideCL>=0?.0031f:.0058f,freeLight));
   var terrainSun=Shader.GetGlobalVector("_MeasuredAir");
   float elevSun=cam.transform.position.y-terrainSun.y;
   AtmosphereS5(m,sun,elevSun);
   if(terrainSun.x>.5f&&weatherS5==0&&insideCL<0){
    float layer=Mathf.Clamp01(sun/.88f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,79,elevSun)));
    m.SetFloat("_Fog",Mathf.Lerp(m.GetFloat("_Fog"),.0074f,layer));
    m.SetFloat("_Exposure",Mathf.Lerp(m.GetFloat("_Exposure"),1.02f,layer));
   }
   if(terrainSun.x>.5f&&weatherS5==0&&insideCL<0){
    float mix24=Shader.GetGlobalFloat("_MarketMix");
    m.SetFloat("_Fog",Mathf.Lerp(m.GetFloat("_Fog"),hazeCL,mix24));
    m.SetFloat("_Exposure",Mathf.Lerp(m.GetFloat("_Exposure"),siteCL,mix24));
   }
   if(ProfileS5R05.Enabled)m.SetFloat("_Exposure",m.GetFloat("_Exposure")*ProfileS5R05.config.exposure);
   m.SetFloat("_LayerMode",ProfileS5R05.layer);m.SetTexture("_Previous",previousCL);
   m.SetFloat("_ArriveCL",Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.realtimeSinceStartup-swapCL)/.23f)));
   Measure86(input,m);Graphics.Blit(input,mist,m,0);Graphics.Blit(input,glow,m,1);Spread87(glow,m);float blend60=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.23f,.73f,sun));bool lens60=blend60>0f;
   m.SetFloat("_Optics60",blend60);
   m.SetFloat("_Vertical60",0);m.SetFloat("_Split70",0);
    bool two70=blend60>=1f&&Room54.Weight(cam.transform.position)>.01f;
    if(two70){
     var wing=RenderTexture.GetTemporary(w/4,h/4,0,RenderTextureFormat.ARGBHalf);
     try{
      m.SetFloat("_Split70",1);Graphics.Blit(glow,soft,m,2);
      m.SetFloat("_Split70",-1);Graphics.Blit(glow,wing,m,2);
      m.SetTexture("_Wing70",wing);m.SetFloat("_Split70",2);m.SetFloat("_Vertical60",1);Graphics.Blit(soft,glow,m,2);
     }finally{m.SetTexture("_Wing70",null);m.SetFloat("_Split70",0);RenderTexture.ReleaseTemporary(wing);}
    }else Graphics.Blit(glow,soft,m,2);
   if(lens60&&!two70){
     if(blend60<1f){
      var old60=RenderTexture.GetTemporary(w/4,h/4,0,RenderTextureFormat.ARGBHalf);
      try{
       m.SetFloat("_Optics60",0);Graphics.Blit(glow,old60,m,2);
       m.SetFloat("_Optics60",blend60);m.SetTexture("_Old60",old60);
       m.SetFloat("_Vertical60",1);Graphics.Blit(soft,glow,m,2);
      }finally{m.SetTexture("_Old60",null);RenderTexture.ReleaseTemporary(old60);}
     }else{m.SetFloat("_Vertical60",1);Graphics.Blit(soft,glow,m,2);}
    }
   m.SetTexture("_Mist",mist);m.SetTexture("_LightBlur",lens60?glow:soft);
   Graphics.Blit(input,steadyCL,m,3);
   ResolveRD(output);
   ProfileS5R05.Pass(m.GetFloat("_Exposure"),m.GetFloat("_Fog"),activeRD);
   skyHudSW?.Invoke(output);
  }finally{
   RenderTexture.ReleaseTemporary(soft);RenderTexture.ReleaseTemporary(glow);RenderTexture.ReleaseTemporary(mist);
  }
 }
 public static bool active87,testSun87,freeze87;
 public static void Set87(bool on){
  active87=on;
  Shader.SetGlobalFloat("_Run87",on?1:0);
 }
 RenderTexture halo87;
 void Spread87(RenderTexture glow,Material m){
  if(!active87)return;
  if(!halo87||halo87.width!=glow.width||halo87.height!=glow.height||!halo87.IsCreated()){
   if(halo87){halo87.Release();Destroy(halo87);}
   halo87=Make86(glow.width,glow.height);halo87.filterMode=FilterMode.Trilinear;
  }
  Graphics.Blit(glow,halo87);halo87.GenerateMips();m.SetTexture("_Spread87",halo87);
 }
 public static bool active86;
 public static float step86;
 public static void Set86(bool on){active86=on;Shader.SetGlobalFloat("_AdaptPane86",on?1f:0f);}
 public static RenderTexture debug86;
 RenderTexture log86,eye86,next86;
 int frame86=-1;
 bool fresh86=true;
 void Free86(){if(halo87){halo87.Release();Destroy(halo87);halo87=null;}
  if(debug86==eye86||debug86==next86)debug86=null;
  foreach(var t in new[]{log86,eye86,next86})if(t){t.Release();Destroy(t);}
  log86=eye86=next86=null;fresh86=true;
 }
 RenderTexture Make86(int x,int y){
  var rt=new RenderTexture(x,y,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
   useMipMap=x>1,autoGenerateMips=false,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  rt.Create();return rt;
 }
 void Measure86(RenderTexture src,Material m){
  m.SetFloat("_Gain86",0);
  if(!active86){fresh86=true;return;}
  if(!log86||!log86.IsCreated()||!eye86.IsCreated()||!next86.IsCreated()){
   Free86();log86=Make86(64,32);eye86=Make86(1,1);next86=Make86(1,1);
   Debug.Log("C86 HDR "+src.format+" "+src.width+"x"+src.height);
  }
  if((frame86!=Time.frameCount&&!freeze87)||fresh86){
   frame86=Time.frameCount;
   Graphics.Blit(src,log86,m,6);log86.GenerateMips();
   m.SetFloat("_Elapsed86",fresh86?-1:step86>0?step86:Mathf.Min(.125f,Time.unscaledDeltaTime));
   m.SetTexture("_Prior86",fresh86?Texture2D.blackTexture:(Texture)eye86);
   Graphics.Blit(log86,next86,m,7);
   var swap=eye86;eye86=next86;next86=swap;fresh86=false;
  }
  debug86=eye86;m.SetTexture("_Map86",log86);m.SetTexture("_Eye86",eye86);m.SetFloat("_Gain86",1);
 }

 void FreeLink(){Free86();ForgetRD();if(steadyCL)Destroy(steadyCL);if(previousCL)Destroy(previousCL);if(airCL)Destroy(airCL);}
}
