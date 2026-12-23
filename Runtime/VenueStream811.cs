using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class City {
 // Keep all venue shells and their collision resident. Small children keep only
 // their placement transforms outside the preload band. Same registry as C8.
 sealed class Child811{
  public Transform parent; public V pos; public Q rot; public string id;
  public float scale; public GameObject live; public bool market;
 }
 readonly List<Child811> children811=new List<Child811>();
 readonly HashSet<string> pending811=new HashSet<string>();
 void Plan811(Transform parent,string id,V pos,Q rot,float scale,bool market){
  children811.Add(new Child811{parent=parent,id=id,pos=pos,rot=rot,scale=scale,market=market});
 }
 void Attach811(Child811 p){
  var before=stock08.casterMapsLight;
  stock08.casterMapsLight=p.market;
  try {
   var obj=stock08.Spawn(stock08.parts[p.id],p.pos,p.rot,false,true);
   obj.transform.localScale=V.one*p.scale;obj.transform.SetParent(p.parent,true);
   p.live=obj;
   if(!p.id.StartsWith("VG")&&!p.id.StartsWith("TE")){
    foreach(var m in obj.GetComponentsInChildren<MeshFilter>(true)){
     if(!m.sharedMesh||m.sharedMesh.vertexCount<3||m.GetComponent<Renderer>().sharedMaterial.renderQueue>=2900)continue;
     var col=new GameObject("Atlas surface "+p.id);col.layer=25;col.transform.SetParent(m.transform,false);
     col.AddComponent<MeshCollider>().sharedMesh=m.sharedMesh;
    }
   }
  }finally{stock08.casterMapsLight=before;}
 }
 int last811=-1;V lastEye811,lead811;
 void StreamChildren811(V eye){
  if(stock08==null||children811.Count==0||Time.frameCount==last811)return;
  last811=Time.frameCount;
  stock08.BeginDemandDP();
  pending811.Clear();
  Child811 first=null;
  float best=470*470;bool sweep=false;
  // Keep a short predictive lead for fast fly-throughs. Only prefetch
  // approaching venues, never attach an entire group on a distance crossing.
  V delta=eye-lastEye811;lastEye811=eye;
  if(delta.sqrMagnitude>.0001f)lead811=V.ClampMagnitude(delta*50,215);
  else lead811*=.94f;
  foreach(var p in children811){
   float d=(p.pos-eye).sqrMagnitude;
   if(p.live&&d>340*340&&(p.pos-eye-lead811).sqrMagnitude>315*315){
    stock08.Retire(p.id,p.live);p.live=null;sweep=true;
   }
   if(d>260*260&&(d>470*470||(p.pos-eye-lead811).sqrMagnitude>260*260))continue;
   stock08.WantDP(p.id);pending811.Add(p.id);
   if(p.live)continue;
   if(d<8*8&&stock08.InFlightFR=="-"&&!mtFlight){Attach811(p);continue;}
   if(d<best){best=d;first=p;}
  }
  stock08.TrimDP(pending811);
  if(first!=null){
   var entry=stock08.parts[first.id];
   if(stock08.Loaded(first.id)||(stock08.InFlightFR=="-"&&stock08.Large811(entry)))Attach811(first);
   else if(stock08.InFlightFR=="-"&&stock08.ReadyDP(entry))stock08.StartFR(entry);
  }
  stock08.AdvanceFR();
  if(sweep)stock08.Sweep(true);
 }
}