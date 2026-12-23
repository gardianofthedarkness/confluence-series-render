using System;
using System.IO;
using UnityEngine;
static class Bounce89 {
 static readonly float[] times={5f,5.25f,5.5f,5.75f,6f,6.25f,6.5f,7f,8f,9f,10f,11f,12f,13f,14f,15f,16f,16.5f,17.5f,19f};
 static Texture3D tex,sky810,depth810;
 internal static bool active;
 static readonly int enable=Shader.PropertyToID("_Enable89"),pair=Shader.PropertyToID("_Pair89");
 internal static void Load(){
  if(tex)return;
  if(!SystemInfo.SupportsTextureFormat(TextureFormat.RGB9e5Float)||SystemInfo.maxTexture3DSize<1800)
   throw new NotSupportedException("C89 test volume unsupported");
  var data=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Confluence84","solar89.rgb9"));
  using(var sha=System.Security.Cryptography.SHA256.Create()){
   if(data.Length!=151200||BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant()!="931625b24a8d50feda881cdba8b16f35b2964d04267e00b4a11b56f0e2767026")
    throw new InvalidDataException("C89 volume mismatch");
  }
  tex=new Texture3D(7,3,1800,TextureFormat.RGB9e5Float,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  tex.SetPixelData<byte>(data,0);tex.Apply(false,true);
  Shader.SetGlobalTexture("_SunGrid89",tex);
  Shader.SetGlobalFloat("_Bytes89",UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex));
    Shader.SetGlobalVector("_C890",new Vector4(0.00875700765f,0f,-9.99597748f,0f));
  Shader.SetGlobalVector("_X890",new Vector4(1f,0f,6.36034513e-19f,0f));
  Shader.SetGlobalVector("_Z890",new Vector4(6.36034513e-19f,0f,1f,0f));
  Shader.SetGlobalVector("_H890",new Vector4(7.29f,2.65f,4.79f,0f));
  Shader.SetGlobalVector("_C891",new Vector4(10.5982499f,22.5905f,-2.85867955e-07f,0f));
  Shader.SetGlobalVector("_X891",new Vector4(5.05440566e-16f,0f,1f,0f));
  Shader.SetGlobalVector("_Z891",new Vector4(-1f,0f,5.04151543e-16f,0f));
  Shader.SetGlobalVector("_H891",new Vector4(3.80375008f,2.65f,4.89075013f,0f));
  Shader.SetGlobalVector("_C892",new Vector4(4.24174961f,4.627f,-12.1499998f,0f));
  Shader.SetGlobalVector("_X892",new Vector4(1f,0f,6.36034513e-19f,0f));
  Shader.SetGlobalVector("_Z892",new Vector4(6.36034513e-19f,0f,1f,0f));
  Shader.SetGlobalVector("_H892",new Vector4(3.79f,2.65f,2.29f,0f));
  var raw=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Confluence84","daylight.bin"));
  if(raw.Length!=17*5*273*4)throw new InvalidDataException("C810C atlas");
  sky810=new Texture3D(17,5,273,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  sky810.SetPixelData<byte>(raw,0);sky810.Apply(false,true);
  Shader.SetGlobalTexture("_DayGrid810",sky810);
  var shadow=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Confluence84","daydepth.bin"));
  depth810=new Texture3D(256,160,60,TextureFormat.RHalf,false);
  depth810.SetPixelData<byte>(shadow,0);depth810.Apply(false,true);
  Shader.SetGlobalTexture("_Depth810",depth810);
  Debug.Log("C810C depth "+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(depth810));
  Debug.Log("C810C atlas "+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(sky810));
  active=true;
 }
 internal static void Drive(float h,bool day){
  bool ok=active&&day&&tex&&h>=times[0]&&h<=times[times.Length-1];
  Shader.SetGlobalFloat(enable,ok?1:0);
  if(!ok)return;
  int i=0;
  while(i<times.Length-2&&h>times[i+1])++i;
  var tr=Shader.GetGlobalMatrix("_World85");var a=tr.MultiplyVector(Sun88.Axis(times[i]));var b=tr.MultiplyVector(Sun88.Axis(times[i+1]));a.x=-a.x;b.x=-b.x;Shader.SetGlobalVector("_AxisA810",a);Shader.SetGlobalVector("_AxisB810",b);  Shader.SetGlobalVector("_SolarPair810",new Vector4(i/4,i%4,(i+1)/4,(i+1)%4));
  Shader.SetGlobalVector(pair,new Vector4(i*18,Mathf.InverseLerp(times[i],times[i+1],h),0,0));
 }
 internal static void Stop(){
  active=false;Shader.SetGlobalFloat(enable,0);
  Shader.SetGlobalTexture("_SunGrid89",null);
  if(tex)UnityEngine.Object.Destroy(tex);
  tex=null;Shader.SetGlobalFloat("_Mix810",0);Shader.SetGlobalTexture("_DayGrid810",null);if(sky810)UnityEngine.Object.Destroy(sky810);sky810=null;Shader.SetGlobalTexture("_Depth810",null);if(depth810)UnityEngine.Object.Destroy(depth810);depth810=null;
 }
}
