using System;
using System.IO;
using UnityEngine;
using System.Security.Cryptography;
static class Transport81 {
 internal sealed class Ticket {
  public readonly string path,hash;
  public readonly Vector3 dims;
  readonly int count;
  byte[] bytes;
  double ms;
  string error;
  public Ticket(string digest,Vector3 size,int n){
   hash=digest;dims=size;count=n;
   path=Path.Combine(Application.streamingAssetsPath,"Confluence84",hash+".rgb9");
  }
  public void Read(){
   var sw=System.Diagnostics.Stopwatch.StartNew();
   try{
    using(var fs=File.OpenRead(path)){
     if(fs.Length!=count)throw new InvalidDataException("size");
     var v=new byte[count];int offset=0;
     while(offset<count){int n=fs.Read(v,offset,count-offset);if(n<=0)throw new EndOfStreamException();offset+=n;}
     using(var sha=SHA256.Create()){
      if(BitConverter.ToString(sha.ComputeHash(v)).Replace("-","").ToLowerInvariant()!=hash)throw new InvalidDataException("hash");
     }
     bytes=v;
    }
   }catch(Exception ex){error=ex.Message;}
   ms=sw.Elapsed.TotalMilliseconds;
  }
  public Texture3D Upload(Transform t){
   if(bytes==null){Debug.LogWarning("C85 fallback "+error);return null;}
   var sw=System.Diagnostics.Stopwatch.StartNew();
   Texture3D vol=null;
   try{
    bool native=SystemInfo.SupportsTextureFormat(TextureFormat.RGB9e5Float);
    vol=new Texture3D((int)dims.x,(int)dims.y,(int)dims.z*12,native?TextureFormat.RGB9e5Float:TextureFormat.RGBAHalf,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
    if(native)vol.SetPixelData<byte>(bytes,0);
    else{
     var c=new Color[count/4];
     for(int j=0;j<c.Length;j++){
      uint u=BitConverter.ToUInt32(bytes,4*j);float s=Mathf.Pow(2f,(int)(u>>27)-24);
      c[j]=new Color((u&511)*s,((u>>9)&511)*s,((u>>18)&511)*s,0);
     }
     vol.SetPixels(c);
    }
    vol.Apply(false,true);
    Debug.Log("C85 MITSUBA "+t.name+" bytes="+count+" native="+native+" readMs="+ms+" uploadMs="+sw.Elapsed.TotalMilliseconds);
    return vol;
   }catch(Exception ex){if(vol)UnityEngine.Object.Destroy(vol);Debug.LogWarning("C85 fallback "+ex.Message);return null;}
   finally{bytes=null;}
  }
 }
 public static Ticket MallTicket(){return new Ticket("709192933aec5427852a6aa882f8cd2cc03bf2fe32f579c35f13f9fd3c218d74",new Vector3(17,22,16),287232);}
 public static Ticket Lookup(Transform t){
   if(t.name.Contains("S2T12RS12Games") && (t.position-new Vector3(66.969066f,92.6122f,-270.92181f)).sqrMagnitude<.0025f && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y,180.46958f))<.1f)
 return new Ticket("04896ef1c9e39c14f41dde0c9b78714e09f0bc7b7c1e0ca34f6ebc6b65263df0",new Vector3(19,7,11),70224);
 if(t.name.Contains("S2C15RS26Records") && (t.position-new Vector3(60.537923f,106.0752f,-282.809502f)).sqrMagnitude<.0025f && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y,90.46958f))<.1f)
 return new Ticket("964623f1a69f3ba823faa30e87a0ef376c14f101c2ff926890a1eac5ed03bd6b",new Vector3(11,7,19),70224);
  return null;
 }
}
