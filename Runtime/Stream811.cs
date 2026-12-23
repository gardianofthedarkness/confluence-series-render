using UnityEngine;
using V=UnityEngine.Vector3;
internal static class Stream811 {
 public static readonly bool enabled=System.Environment.GetEnvironmentVariable("C811_OFF")!="1";
 public static bool fit=enabled && SystemInfo.SupportsVertexAttributeFormat(UnityEngine.Rendering.VertexAttributeFormat.SNorm8,4) && SystemInfo.SupportsVertexAttributeFormat(UnityEngine.Rendering.VertexAttributeFormat.Float16,2);
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=1)] struct Small{public V p;public sbyte nx,ny,nz,nw,tx,ty,tz,tw;public Vector2 uv;public ushort u2,v2;}
 static sbyte B(float f)=>(sbyte)Mathf.RoundToInt(Mathf.Clamp(f,-1,1)*127);
 public static Mesh Pack(Mesh m,V[] v,V[] n,Vector2[] uv,Vector2[] uv2,int[] ix){
  var tan=m.tangents;var bounds=m.bounds;var d=new Small[v.Length];
  for(int i=0;i<d.Length;i++){var t=tan[i];d[i]=new Small{p=v[i],nx=B(n[i].x),ny=B(n[i].y),nz=B(n[i].z),tx=B(t.x),ty=B(t.y),tz=B(t.z),tw=B(t.w),uv=uv[i],u2=uv2==null?(ushort)0:Mathf.FloatToHalf(uv2[i].x),v2=uv2==null?(ushort)0:Mathf.FloatToHalf(uv2[i].y)};}
  m.Clear();
  m.SetVertexBufferParams(d.Length,new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position,UnityEngine.Rendering.VertexAttributeFormat.Float32,3),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal,UnityEngine.Rendering.VertexAttributeFormat.SNorm8,4),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Tangent,UnityEngine.Rendering.VertexAttributeFormat.SNorm8,4),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0,UnityEngine.Rendering.VertexAttributeFormat.Float32,2),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord1,UnityEngine.Rendering.VertexAttributeFormat.Float16,2));
  m.SetVertexBufferData(d,0,0,d.Length);
  if(v.Length<65536){var s=new ushort[ix.Length];for(int i=0;i<s.Length;i++)s[i]=(ushort)ix[i];m.SetIndexBufferParams(s.Length,UnityEngine.Rendering.IndexFormat.UInt16);m.SetIndexBufferData(s,0,0,s.Length);}
  else{m.SetIndexBufferParams(ix.Length,UnityEngine.Rendering.IndexFormat.UInt32);m.SetIndexBufferData(ix,0,0,ix.Length);}
  m.subMeshCount=1;m.SetSubMesh(0,new UnityEngine.Rendering.SubMeshDescriptor(0,ix.Length));m.bounds=bounds;return m;
 }


 public static void Indices(Mesh mesh,int vertices,byte[] data){
  if(data.Length%4!=0)throw new System.IO.InvalidDataException("index bytes");
  int count=data.Length/4;
  if(enabled && vertices<65536 && System.BitConverter.IsLittleEndian){
   for(int j=0;j<count;j++){
    int k=j*4;
    if((data[k+2]|data[k+3])!=0 || (data[k]|(data[k+1]<<8))>=vertices)throw new System.IO.InvalidDataException("mesh index");
    data[j*2]=data[k];data[j*2+1]=data[k+1];
   }
   mesh.SetIndexBufferParams(count,UnityEngine.Rendering.IndexFormat.UInt16);
   mesh.SetIndexBufferData(data,0,0,count*2);
  }else{
   mesh.SetIndexBufferParams(count,UnityEngine.Rendering.IndexFormat.UInt32);
   mesh.SetIndexBufferData(data,0,0,data.Length);
  }
 }

 public static void ColorUpload(Texture2D t){
  if(enabled&&t.width>=128&&t.height>=128&&((t.width|t.height)&3)==0&&SystemInfo.SupportsTextureFormat(TextureFormat.DXT1)&&SystemInfo.SupportsTextureFormat(TextureFormat.DXT5))t.Compress(false);
  t.Apply(false,true);
 }
}
