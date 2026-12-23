using UnityEngine;
// Solar time in hours, east +X, north +Z. The simulation owns the clock.
// Fixed solar hour for repeatable controls, or advance continuously with the game.
public static class Sun88 {
 static float anchor, start, speed;
 public static bool Enabled {get;private set;}
 public static float Latitude=35.68f;
 public static int DayOfYear=172;
 public static float Hour=>Mathf.Repeat(anchor+(Time.time-start)*speed/3600f,24f);
 public static void SetClock(float solarHour,float gameSecondsPerSecond=0){
  anchor=solarHour;start=Time.time;speed=gameSecondsPerSecond;Enabled=true;
 }
 public static void Stop(){Bounce89.Stop();Enabled=false;Shader.SetGlobalFloat("_Solar88",0);}
 public static Vector3 Axis(float hour){
  float phi=Latitude*Mathf.Deg2Rad;
  float d=23.44f*Mathf.Deg2Rad*Mathf.Sin(2*Mathf.PI*(DayOfYear-81)/365f);
  float h=(hour-12)*15*Mathf.Deg2Rad;
  float y=Mathf.Sin(phi)*Mathf.Sin(d)+Mathf.Cos(phi)*Mathf.Cos(d)*Mathf.Cos(h);
  float z=Mathf.Cos(phi)*Mathf.Sin(d)-Mathf.Sin(phi)*Mathf.Cos(d)*Mathf.Cos(h);
  return new Vector3(-Mathf.Cos(d)*Mathf.Sin(h),y,z).normalized;
 }
 public static void Drive(ref Vector3 axis,bool night){
  Bounce89.Drive(Hour,Enabled&&!night);if(!Enabled){Shader.SetGlobalFloat("_Solar88",0);return;}
  var dir=Axis(Hour);
  if(!night&&dir.y>0)axis=dir;
  float altitude=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(dir.y/.16f));
  Shader.SetGlobalFloat("_Solar88",1);
  Shader.SetGlobalFloat("_Elevation88",night?0:altitude);
 }
}
