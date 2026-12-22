using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
// Static shell transfer. Unity API objects stay on main thread.
sealed class Field70 : MonoBehaviour {

 public readonly List<MeshRenderer> glass=new List<MeshRenderer>();
 public static int mode;
 public static Field70 selected;
 public static void Depth(Camera sun,Shader depth){
  int saved=sun.cullingMask;
  var hidden=new List<MeshRenderer>();
  var moved=new List<GameObject>();var layers=new List<int>();
  try{
   if(mode!=1){
    foreach(var f in active)if(f && f.field && (mode!=2 || f==selected)){
     foreach(var r in f.glass)if(r && r.enabled && r.gameObject.activeInHierarchy){
      hidden.Add(r);r.enabled=false;
     }
    }
   }
   if(mode==3&&selected){
    foreach(var r in selected.GetComponentsInChildren<MeshRenderer>()){
     if(!r.enabled || r.gameObject.layer==30)continue;
     moved.Add(r.gameObject);layers.Add(r.gameObject.layer);
    }
    foreach(var obj in moved)obj.layer=30;
    sun.cullingMask=1<<30;
   }
   if(mode==4)sun.cullingMask=0;
   sun.RenderWithShader(depth,"");
  }finally{
   sun.cullingMask=saved;
   for(int i=0;i<moved.Count;i++)moved[i].layer=layers[i];
   foreach(var r in hidden)r.enabled=true;
  }
 }
 public static void Inspect(Camera cam,RenderTexture rt,Texture2D image,string name){
  float d=10000;selected=null;
  foreach(var f in active)if(f&&f.field&&f.isActiveAndEnabled){
   float z=f.box.SqrDistance(f.transform.InverseTransformPoint(cam.transform.position));
   if(z<d){d=z;selected=f;}
  }
  if(!selected)return;
  string dir=System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("RESULT_Q53"),"diagnostics");
  System.IO.Directory.CreateDirectory(dir);
  Debug.Log("SUN71 "+name+" "+selected.name+" glass="+selected.glass.Count+" direction="+Shader.GetGlobalVector("_KeyDir")+" sky="+Shader.GetGlobalFloat("_SkySoft")+" near="+Shader.GetGlobalFloat("_StreetNear")+" tier="+Shader.GetGlobalVector("_MapLayer"));
  bool old=MeridianLive.bypassCL;var prev=RenderTexture.active;
  try{
   MeridianLive.bypassCL=true;
   for(int k=1;k<=4;k++){
    mode=k;Shader.SetGlobalFloat("_Inspect71",1);
    cam.Render();RenderTexture.active=rt;
    image.ReadPixels(new Rect(0,0,1680,720),0,0,false);
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+"-"+k+".png"),image.EncodeToPNG());
   }
  }finally{
   Shader.SetGlobalFloat("_Inspect71",0);mode=0;selected=null;MeridianLive.bypassCL=old;RenderTexture.active=prev;
   cam.Render();
  }
 }
 public struct Emitter { public V center,extent; public float flux; }
 public Bounds box;
 public readonly List<Emitter> lights=new List<Emitter>();
 public readonly List<Bounds> panes=new List<Bounds>(), blockers=new List<Bounds>();
 public readonly List<MeshRenderer> parts=new List<MeshRenderer>();
 static readonly List<Field70> active=new List<Field70>();
 Texture3D field;
 int nx,ny,nz,exact,rays;
 V step;
 Color[] values;
 bool[] done;
 int Index(int x,int y,int z)=>x+nx*(y+ny*z);
 float Open(V a,V b){
  V delta=b-a; float distance=delta.magnitude;
  if(distance<.1f)return 1;
  foreach(var block in blockers){
   V lo=block.min-a,hi=block.max-a;
   float enter=0,exit=1;
   for(int i=0;i<3;i++){
    float d=delta[i],l=lo[i],h=hi[i];
    if(d<.00001f&&d>-.00001f){if(l>0||h<0){exit=-1;break;}continue;}
    float first=(d>0?l:h)/d,last=(d>0?h:l)/d;
    if(first>enter)enter=first;if(last<exit)exit=last;
    if(exit<enter)break;
   }
   if(enter<=exit&&enter*distance>.025f&&exit<1&&enter*distance<distance-.04f)return .08f;
  }
  return 1;
 }
 Color Sample(int x,int y,int z){
  int index=Index(x,y,z);
  if(done[index])return values[index];
  done[index]=true;exact++;
  V a=box.min+V.Scale(new V(x,y,z),step);float flux=0,sky=0;V dir=V.zero;
  foreach(var l in lights){
   if((l.center-a).sqrMagnitude>144)continue;
   for(int t=-1;t<=1;t++){
    V b=l.center+t*l.extent,d=b-a;
    float q=l.flux*Open(a,b)/(3f*(1f+.31f*d.sqrMagnitude));rays++;
    flux+=q;dir+=d.normalized*q;
   }
  }
  foreach(var w in panes){
   V b=V.Lerp(V.Max(w.min,V.Min(w.max,a)),w.center,.23f);
   float v=Open(a,b)/(1+.18f*(b-a).sqrMagnitude);rays++;
   sky=Mathf.Max(sky,v);
  }
  dir/=Mathf.Max(.01f,flux);
  return values[index]=new Color(.5f+.5f*dir.x,.5f+.5f*dir.z,flux/(1+flux),sky);
 }
 static int Grid(float length,int cap)=>2*Mathf.Clamp(Mathf.CeilToInt(length/1.25f),2,cap)+1;
 static float Gap(Color a,Color b)=>Mathf.Abs(a.b-b.b)+Mathf.Abs(a.a-b.a)+.25f*(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g));
 static Field70 working;
 System.Threading.Tasks.Task<Color32[]> job;
 double computeMs;
 Transport81.Ticket ticket84;Color32[] Calculate(){ticket84?.Read();
  var watch=System.Diagnostics.Stopwatch.StartNew();
  exact=rays=0;
  nx=Grid(box.size.x,12);ny=Grid(box.size.y,5);nz=Grid(box.size.z,12);
  step=new V(box.size.x/(nx-1),box.size.y/(ny-1),box.size.z/(nz-1));
  int count=nx*ny*nz;
  values=new Color[count];done=new bool[count];
  // Evaluate coarse corners, test cell centers and refine high gradients. Shared nodes have one value.
  var c=new Color[8];
  for(int z=0;z<nz-1;z+=2)for(int y=0;y<ny-1;y+=2)for(int x=0;x<nx-1;x+=2){
   Color avg=Color.clear;
   for(int k=0;k<8;k++){c[k]=Sample(x+(k&1)*2,y+(k&2),z+((k&4)>>1));avg+=c[k]*.125f;}
   bool refine=Gap(avg,Sample(x+1,y+1,z+1))>.065f;
   for(int k=0;k<8;k++)if(Gap(avg,c[k])>.23f)refine=true;
   for(int w=0;w<=2;w++)for(int v=0;v<=2;v++)for(int u=0;u<=2;u++){
    int j=Index(x+u,y+v,z+w);if(done[j])continue;
    if(refine){Sample(x+u,y+v,z+w);continue;}
    float s=u*.5f,t=v*.5f;
    values[j]=Color.Lerp(Color.Lerp(Color.Lerp(c[0],c[1],s),Color.Lerp(c[2],c[3],s),t),Color.Lerp(Color.Lerp(c[4],c[5],s),Color.Lerp(c[6],c[7],s),t),w*.5f);
   }
  }
  // Low frequency, one-ring diffuse proxy kept separate from sky transmission.
  var data=new Color32[count];
  for(int z=0;z<nz;z++)for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){
   int j=Index(x,y,z);var v=values[j];
   if(x*y*z>0&&x<nx-1&&y<ny-1&&z<nz-1)v.b=.76f*v.b+.04f*(values[j+1].b+values[j-1].b+values[j+nx].b+values[j-nx].b+values[j+nx*ny].b+values[j-nx*ny].b);
   data[j]=v;
  }
  computeMs=watch.Elapsed.TotalMilliseconds;return data;
 }
 void Upload(Color32[] data){
  var watch=System.Diagnostics.Stopwatch.StartNew();
  field=new Texture3D(nx,ny,nz,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  field.SetPixels32(data);field.Apply(false,true);values=null;done=null;
  Bind(true);
  if(panes.Count>0)Debug.Log("APERTURE70 "+name+" "+panes[0]+" localSun="+transform.InverseTransformDirection(Shader.GetGlobalVector("_KeyDir")));
  Debug.Log("FIELD70 "+name+" parts="+parts.Count+" bulbs="+lights.Count+" panes="+panes.Count+" walls="+blockers.Count+" samples="+exact+"/"+data.Length+" rays="+rays+" worker="+computeMs+" main="+watch.Elapsed.TotalMilliseconds);
 }
 void Window(MaterialPropertyBlock mp,Bounds b, string key){
  V q=b.center-box.min;
  mp.SetVector(key,new Vector4((q.x/step.x+.5f)/nx,(q.y/step.y+.5f)/ny,(q.z/step.z+.5f)/nz,b.size.x>b.size.z?b.extents.x/(step.x*nx):-b.extents.z/(step.z*nz)));
  mp.SetFloat(key+"H",b.extents.y/(step.y*ny));
 }
 Texture3D vol81;Vector3 dim81;
 void Bind(bool on){
  if(on&&!vol81&&ticket84!=null){dim81=ticket84.dims;vol81=ticket84.Upload(transform);}
  if(!on&&vol81){Destroy(vol81);vol81=null;}
  var mp=new MaterialPropertyBlock();var mat=transform.worldToLocalMatrix;
  foreach(var pane83 in glass)if(pane83){
   pane83.GetPropertyBlock(mp);
   mp.SetVector("_Pane83",on&&vol81?new Vector4((dim81.x+1)*.25f,1.65f,(dim81.z+1)*.25f,1):Vector4.zero);
   mp.SetVector("_Eye83",transform.position+Vector3.up*1.55f);
   mp.SetVector("_Side83",transform.right);mp.SetVector("_Front83",transform.forward);
   pane83.SetPropertyBlock(mp);
   if(on&&vol81)Debug.Log("WINDOW83 "+name+" "+pane83.name+" center="+pane83.bounds.center);
  }


  foreach(var r in parts)if(r){
   r.GetPropertyBlock(mp);mp.SetFloat("_Use70",on?1:0);
   mp.SetVector("_Dim81",on&&vol81?dim81:Vector3.zero);
   if(on&&vol81){
    mp.SetTexture("_Transport81",vol81);
    mp.SetVector("_X81",mat.GetRow(0));mp.SetVector("_Y81",mat.GetRow(1));mp.SetVector("_Z81",mat.GetRow(2));
   }
   if(on){
    mp.SetTexture("_Field70",field);
    Window(mp,panes.Count>0?panes[0]:default,"_PaneA70");
    Window(mp,panes.Count>1?panes[1]:default,"_PaneB70");
    for(int i=0;i<3;i++){
     int dim=i==0?nx:i==1?ny:nz;
     Vector4 row=mat.GetRow(i);row.w-=box.min[i];row/=step[i]*dim;row.w+=.5f/dim;
     mp.SetVector(i==0?"_U70":i==1?"_V70":"_W70",row);
    }
   }
   r.SetPropertyBlock(mp);
  }
 }
 public static void Sight83(Camera cam,RenderTexture rt,Texture2D image,string name){
  if(name!="frame0"&&name!="frame3")return;
  Field70 sel=null;
  foreach(var f in active)if(f&&f.vol81&&f.isActiveAndEnabled&&f.box.Contains(f.transform.InverseTransformPoint(cam.transform.position))){sel=f;break;}
  if(!sel)return;
  var prev=RenderTexture.active;
  string dir=System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("RESULT_Q53"),"windows");
  System.IO.Directory.CreateDirectory(dir);
  var saved=cam.transform.position;
  var rot=cam.transform.rotation;
  var hidden=new List<MeshRenderer>();
  void snap(string id){
   cam.Render();RenderTexture.active=rt;
   image.ReadPixels(new Rect(0,0,1680,720),0,0,false);
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+"-"+id+".png"),image.EncodeToPNG());
  }
  try{
   foreach(var r in sel.glass)if(r&&r.enabled){hidden.Add(r);r.enabled=false;}
   snap("bare");foreach(var r in hidden)r.enabled=true;
   if(name=="frame0"){
    var p=sel.panes[0];var dir83=p.size.x>p.size.z?Vector3.forward:Vector3.right;
    if(Vector3.Dot(dir83,p.center)<0)dir83=-dir83;
    for(int j=0;j<5;j++){
     var at=sel.transform.TransformPoint(p.center+Vector3.up*.07f+dir83*(-1.5f+j*.74f));
     cam.transform.SetPositionAndRotation(at,sel.transform.rotation*Quaternion.LookRotation(dir83));
     snap("cross"+j);
    }
   }
  }finally{
   foreach(var r in hidden)if(r)r.enabled=true;
   cam.transform.SetPositionAndRotation(saved,rot);RenderTexture.active=prev;cam.Render();
  }
 }


 public void Register(){active.Add(this);}
 void OnDestroy(){if(vol81)Destroy(vol81);active.Remove(this);if(field)Destroy(field);}
 static int last=-1;
 public static void UpdateNear(Camera cam){
  if(mode!=0||Time.frameCount==last||!SystemInfo.supports3DTextures)return;last=Time.frameCount;
  if(working){
   if(!working.job.IsCompleted)return;
   var f0=working; working=null;
   if(f0.job.IsFaulted){Debug.LogException(f0.job.Exception);active.Remove(f0);return;}
   if(f0.isActiveAndEnabled && f0.box.SqrDistance(f0.transform.InverseTransformPoint(cam.transform.position))<=900)
     f0.Upload(f0.job.Result);
   f0.ticket84=null;f0.job=null;
  }
  Field70 best=null;float min=400;int live=0;
  Field70 far=null;float farD=0;
  foreach(var f in active){
   if(!f)continue;
   float d=f.isActiveAndEnabled?f.box.SqrDistance(f.transform.InverseTransformPoint(cam.transform.position)):9999;
   if(f.field){
    if(d>900){f.Bind(false);Destroy(f.field);f.field=null;}
    else {live++;if(d>farD){farD=d;far=f;}}
   }else if(d<min){min=d;best=f;}
  }
  if(best&&live>=12&&far&&min+9<farD){far.Bind(false);Destroy(far.field);far.field=null;live--;}
  if(best&&live<12){working=best;best.ticket84=Transport81.Lookup(best.transform);best.job=System.Threading.Tasks.Task.Run(best.Calculate);}
 }
}
