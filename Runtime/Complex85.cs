using UnityEngine;
static class Complex85 {
 static Texture3D tex;
 static Transport81.Ticket ticket;
 static System.Threading.Tasks.Task read;
 static Transform host;
 static Matrix4x4 world;
 static void Clear(){
  Shader.SetGlobalFloat("_Live85",0);Shader.SetGlobalTexture("_Mall85",null);
  if(tex)Object.Destroy(tex);
  tex=null;ticket=null;host=null;read=null;
 }
 public static void Mount(GameObject root,string id,Vector3 pos,float yaw){
  if(id!="S2Seikan15")return;
  Debug.Log("C85 MOUNT "+root.name+" "+root.transform.position+" "+root.transform.eulerAngles+" "+pos+" "+yaw);
  if((pos-new Vector3(71.03932f,83.4847f,-282.89557f)).sqrMagnitude>=.0025f||Mathf.Abs(Mathf.DeltaAngle(yaw,180.46958f))>=.1f)return;
  Clear();host=root.transform;
  world=Matrix4x4.TRS(pos,Quaternion.Euler(0,yaw,0),Vector3.one).inverse;
  ticket=Transport81.MallTicket();
  read=System.Threading.Tasks.Task.Run(ticket.Read);
 }
 public static void Tick(){
  if(ticket==null)return;
  if(!host){Clear();return;}
  if(read==null||!read.IsCompleted)return;
  read=null;tex=ticket.Upload(host);
  if(!tex)return;
  Shader.SetGlobalMatrix("_World85",world);
  Shader.SetGlobalTexture("_Mall85",tex);
  Shader.SetGlobalFloat("_Live85",1);
  Debug.Log("C85 ACTIVE "+host.name);
 }
}
