using UnityEngine;

// Keep the dialogue overlay crisp by applying optics to the 3D camera only.
[RequireComponent(typeof(Camera))]
public sealed class CinematicLens : MonoBehaviour {
    public bool cinema = true, gallery, portrait, streamOnly;
    public UnityEngine.Rendering.CommandBuffer streetCasters;
    public void BeginStreetSun(){ streetCasters.Clear(); streetCasters.SetRenderTarget(map); }
    public Vector3 center;
    public Vector3 lightAxis=new Vector3(-.59f,.86f,-.47f).normalized;
    public bool sunlit;
    public float focusDistance = 4.6f;
    Camera view, sun, bounce;
    Material grade;
    Shader depth;
    RenderTexture map, district, reflection, outerRD;
    Vector3 outerAnchorRD,outerLightRD;
    int dueRD=-1,previousMaskRD;
    void DistantRD(){
        var anchor=center;
        float baseSun=measuredSun?Shader.GetGlobalVector("_MeasuredAir").y:0;
        anchor.y=baseSun+Mathf.Clamp(anchor.y-baseSun,0,62)+14;
        if(!outerRD)outerRD=Target(1536,1536,RenderTextureFormat.RFloat);
        if(Time.frameCount>=dueRD||(anchor-outerAnchorRD).sqrMagnitude>196f||
          (lightAxis-outerLightRD).sqrMagnitude>.00002f||sun.cullingMask!=previousMaskRD){
            ProjectSun(outerRD,anchor,216,395,450,true,true);
            dueRD=Time.frameCount+43;outerAnchorRD=anchor;outerLightRD=lightAxis;
            previousMaskRD=sun.cullingMask;
            if(!loggedRD){Debug.Log("RADIANCE CASCADES 20 94 216");loggedRD=true;}
        }
    }
    bool loggedRD;
    int midFrameRD=-1,lastLayerRD,midMaskRD;
    Vector3 midFocusRD,midAxisRD;
    public int midDrawsRD,midHitsRD;
    void DistrictRD(){
        int layer=MeridianLive.insideCL;
        // Reuse only the snapped middle map. The moving actor and vegetation still render every frame up close.
        if(Time.frameCount>=midFrameRD||layer!=lastLayerRD||midMaskRD!=sun.cullingMask||
           (midFocusRD-center).sqrMagnitude>2.25f||(lightAxis-midAxisRD).sqrMagnitude>.000001f){
            ProjectSun(district,center+Vector3.up*9,94,230,310,true);
            midFrameRD=Time.frameCount+6;midFocusRD=center;midAxisRD=lightAxis;
            midMaskRD=sun.cullingMask;lastLayerRD=layer;midDrawsRD++;
        }else midHitsRD++;
    }
    Texture2D noise;
    const int pavement = 9, sky = 10, source = 11;
    static Camera Aux(string name) {
        Camera c = new GameObject(name).AddComponent<Camera>();
        c.enabled = false;
        c.useOcclusionCulling = false;
        c.allowMSAA = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        return c;
    }
    static RenderTexture Target(int w,int h,RenderTextureFormat fmt,bool mips=false) {
        var t = new RenderTexture(w,h,24,fmt,RenderTextureReadWrite.Linear);
        t.wrapMode = TextureWrapMode.Clamp;
        t.useMipMap=mips;
        t.autoGenerateMips=mips;
        t.filterMode = mips?FilterMode.Trilinear:FilterMode.Bilinear;
        t.Create();
        return t;
    }
    void Awake() {
        view=GetComponent<Camera>();
        grade=new Material(Shader.Find("Seven/Lens"));
        depth=Shader.Find("Seven/SunDepth");
        sun=Aux("Soft key | shadow projection");
        sun.orthographic=true;
        sun.aspect=1;
        sun.nearClipPlane=.01f;
        sun.farClipPlane=19;
        sun.backgroundColor=Color.white;
        sun.cullingMask=~((1<<pavement)|(1<<sky)|(1<<source));
        map=Target(1536,1536,RenderTextureFormat.RFloat);
        district=Target(2048,2048,RenderTextureFormat.RFloat);
        sun.targetTexture=map;
        bounce=Aux("Ground | reflection");
        bounce.backgroundColor=new Color(.14f,.23f,.39f);
        bounce.cullingMask=~(1<<pavement);
        reflection=Target(768,432,RenderTextureFormat.ARGBHalf,true);
        bounce.targetTexture=reflection;
        var rng=new System.Random(1973);
        noise=new Texture2D(256,256,TextureFormat.RGBA32,true,true);
        var px=new Color32[256*256];
        for(int i=0;i<px.Length;i++)px[i]=new Color32((byte)rng.Next(256),(byte)rng.Next(256),(byte)rng.Next(256),255);
        noise.SetPixels32(px);
        noise.Apply(true,true);
        noise.wrapMode=TextureWrapMode.Repeat;
        noise.filterMode=FilterMode.Trilinear;
        Shader.SetGlobalTexture("_GrainMap",noise);
        view.depthTextureMode=DepthTextureMode.Depth;
        view.allowHDR=true;
    }
    // Use the existing mipmapped target only for outdoor near-ground wet frames.
    public UnityEngine.Rendering.CommandBuffer pavementObjects,plantObjectsEG;
    public bool streetExterior,measuredSun;
    public int streetMirrors;
    void WetStreet() {
        Shader.SetGlobalFloat("_WetStreetActive",0);
        var eye=view.transform.position;
        var rain=Shader.GetGlobalVector("_RainFrame");
        if(!streetExterior||!cinema||!reflection||!reflection.IsCreated()||eye.y<.20f||eye.y>9.6f||
           Shader.GetGlobalVector("_CityDesign").z<.01f||rain.y<=.02f||(rain.w>.5f&&rain.w<2.5f)||
           view.transform.forward.y>.38f||Shader.GetGlobalFloat("_ViewProof")>.5f)return;
        var turn=Matrix4x4.Scale(new Vector3(1,-1,1));
        var reflected=eye;reflected.y=-eye.y;
        bounce.transform.SetPositionAndRotation(reflected,Quaternion.LookRotation(turn.MultiplyVector(view.transform.forward),Vector3.up));
        bounce.worldToCameraMatrix=view.worldToCameraMatrix*turn;
        bounce.backgroundColor=Color.Lerp(new Color(.08f,.125f,.27f),new Color(.48f,.68f,.82f),Shader.GetGlobalFloat("_Day"));
        bounce.nearClipPlane=.048f;bounce.farClipPlane=Mathf.Min(view.farClipPlane,136);
        bounce.aspect=view.aspect;bounce.fieldOfView=view.fieldOfView;
        bounce.ResetProjectionMatrix();
        Vector3 p=bounce.worldToCameraMatrix.MultiplyPoint(new Vector3(0,.065f,0));
        Vector3 n=bounce.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
        bounce.projectionMatrix=bounce.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,p)));
        bool previous=GL.invertCulling;
        Shader.SetGlobalTexture("_WetStreetImage",Texture2D.blackTexture);
        try{
            if(plantObjectsEG!=null)bounce.AddCommandBuffer(UnityEngine.Rendering.CameraEvent.AfterForwardOpaque,plantObjectsEG);
            if(pavementObjects!=null)bounce.AddCommandBuffer(UnityEngine.Rendering.CameraEvent.BeforeForwardOpaque,pavementObjects);
            GL.invertCulling=!previous;
            bounce.Render();
        }finally{
            GL.invertCulling=previous;
            if(plantObjectsEG!=null)bounce.RemoveCommandBuffer(UnityEngine.Rendering.CameraEvent.AfterForwardOpaque,plantObjectsEG);
            if(pavementObjects!=null)bounce.RemoveCommandBuffer(UnityEngine.Rendering.CameraEvent.BeforeForwardOpaque,pavementObjects);
        }
        Shader.SetGlobalMatrix("_WetStreetVP",view.projectionMatrix*view.worldToCameraMatrix);
        Shader.SetGlobalTexture("_WetStreetImage",reflection);
        Shader.SetGlobalFloat("_WetStreetActive",1);streetMirrors++;
    }
    void OnPreCull() {
        if(streamOnly){
            sun.cullingMask=~((1<<pavement)|(1<<sky)|(1<<source)|(opaqueTestRD?0:(1<<12)|(1<<4)));
            if(measuredSun)sun.cullingMask=view.cullingMask&~(1<<26);
            Shader.SetGlobalFloat("_Studio",0);
            Shader.SetGlobalFloat("_StreetSun",sunlit?1:0);
            Shader.SetGlobalFloat("_StreetNear",0);
            var tier=Shader.GetGlobalVector("_MapLayer");
            if(sunlit){
                DistantRD();DistrictRD();
                if(tier.z>.5f){
                    Vector3 close=view.transform.position+Vector3.ProjectOnPlane(view.transform.forward,Vector3.up)*5;
                    ProjectSun(map,close,20,235,285,false);
                    // RenderWithShader omits instanced batches that are submitted to the main camera.
                    // Merge them into the same linear light-distance target by minimum blending.
                    if(tier.z>1.5f&&streetCasters!=null&&Field70.mode<3){
                        Graphics.ExecuteCommandBuffer(streetCasters);
                    }
                    Shader.SetGlobalFloat("_StreetNear",1);
                }
            }
            prepareRD?.Invoke();
            WetStreet();
            return;
        }
        Shader.SetGlobalFloat("_Cinema",cinema?1:0);
        Shader.SetGlobalFloat("_Studio",gallery?1:0);
        Shader.SetGlobalFloat("_MirrorPass",0);
        if(!cinema)return;
        var key=lightAxis;
        Shader.SetGlobalVector("_KeyDir",key);
        // The wide map includes rooflines. The snapped close map keeps hands and faces sharp.
        Shader.SetGlobalFloat("_UrbanShadows",sunlit?1:0);
        Vector3 focus=center+Vector3.up*.96f;
        if(sunlit) {
            Vector3 districtFocus=Mathf.Abs(center.x)>380?new Vector3(center.x,24,center.z):new Vector3(0,18,14);
            ProjectSun(district,districtFocus,Mathf.Abs(center.x)>380?119:90,Mathf.Abs(center.x)>380?210:115,Mathf.Abs(center.x)>380?190:78,true);
        }
        ProjectSun(map,focus,gallery?2.4f:6.3f,sunlit?100:9,
            sunlit?Mathf.Max(78,center.y+4):center.y+3.95f,false);
        Shader.SetGlobalTexture("_FloorImage",Texture2D.blackTexture);
        if(gallery||center.y>5f)return;
        var flip=Matrix4x4.Scale(new Vector3(1,-1,1));
        bounce.transform.position=flip.MultiplyPoint(view.transform.position);
        bounce.transform.rotation=Quaternion.LookRotation(flip.MultiplyVector(view.transform.forward),Vector3.up);
        bounce.worldToCameraMatrix=view.worldToCameraMatrix*flip;
        bounce.nearClipPlane=view.nearClipPlane;
        bounce.farClipPlane=view.farClipPlane;
        bounce.projectionMatrix=view.projectionMatrix;
        Shader.SetGlobalMatrix("_FloorVP",view.projectionMatrix*view.worldToCameraMatrix);
        Shader.SetGlobalFloat("_MirrorPass",1);
        bool previous=GL.invertCulling;
        try {
            GL.invertCulling=!previous;
            bounce.Render();
        } finally {
            GL.invertCulling=previous;
            Shader.SetGlobalFloat("_MirrorPass",0);
        }
        Shader.SetGlobalTexture("_FloorImage",reflection);
    }
    void ProjectSun(RenderTexture buffer,Vector3 origin,float radius,float depthRange,float roof,bool wide,bool distant=false) {
        Quaternion turn=Quaternion.LookRotation(-lightAxis,Vector3.up);
        Vector3 local=Quaternion.Inverse(turn)*origin;
        float pixel=radius*2/buffer.width;
        local.x=Mathf.Round(local.x/pixel)*pixel;
        local.y=Mathf.Round(local.y/pixel)*pixel;
        sun.targetTexture=buffer;
        sun.orthographicSize=radius;
        sun.farClipPlane=2*depthRange+1;
        sun.transform.SetPositionAndRotation(turn*local+lightAxis*depthRange,turn);
        Shader.SetGlobalFloat("_RoofCut",roof);
        Shader.SetGlobalMatrix(distant?"_DistantVP":wide?"_DistrictVP":"_SunVP",sun.projectionMatrix*sun.worldToCameraMatrix);
        Shader.SetGlobalVector(distant?"_DistantPos":wide?"_DistrictPos":"_SunPos",sun.transform.position);
        sun.backgroundColor=Color.white*1000;
        if(!wide&&!distant)Field70.Depth(sun,depth);else sun.RenderWithShader(depth,"");
        Shader.SetGlobalTexture(distant?"_DistantDepth":wide?"_DistrictDepth":"_ShadeMap",buffer);
    }
    static RenderTexture Buffer(int w,int h) {
        var t=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
        t.filterMode=FilterMode.Bilinear;
        t.wrapMode=TextureWrapMode.Clamp;
        return t;
    }
    public System.Action prepareRD;
    public bool liveColorRD,oldGradeRD,opaqueTestRD;
    void OnRenderImage(RenderTexture src,RenderTexture dst) {
        if(streamOnly&&liveColorRD&&!oldGradeRD){Graphics.Blit(src,dst);return;}
        if(!cinema||!grade.shader.isSupported){Graphics.Blit(src,dst);return;}
        int w=src.width,h=src.height;
        var half=Buffer(w/2,h/2);
        var small=Buffer(w/4,h/4);
        var soft=Buffer(w/8,h/8);
        var haze=Buffer(w/16,h/16);
        var softened=Buffer(w/2,h/2);
        Graphics.Blit(src,softened,grade,1);
        grade.SetTexture("_Softened",softened);
        float skyWeight=streamOnly && Shader.GetGlobalFloat("_ViewProof")<.5f && Shader.GetGlobalVector("_MapLayer").w<=0f ?
            Shader.GetGlobalVector("_BlueHub").w*Mathf.Clamp01(1f-Shader.GetGlobalFloat("_Day"))*
            Mathf.Lerp(.26f,1f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,140,view.transform.position.y))) : 0f;
        grade.SetFloat("_BlueExposure",skyWeight);
        Graphics.Blit(src,half,grade,0);
        Graphics.Blit(half,small,grade,1);
        Graphics.Blit(small,soft,grade,1);
        Graphics.Blit(soft,haze,grade,1);
        grade.SetTexture("_Bloom",half);
        grade.SetTexture("_Glow",soft);
        grade.SetTexture("_Haze",haze);
        grade.SetFloat("_Portrait",portrait?1:0);
        grade.SetFloat("_Focus",focusDistance);
        Graphics.Blit(src,dst,grade,2);
        RenderTexture.ReleaseTemporary(half);
        RenderTexture.ReleaseTemporary(small);
        RenderTexture.ReleaseTemporary(soft);
        RenderTexture.ReleaseTemporary(haze);
        RenderTexture.ReleaseTemporary(softened);
    }
    void OnDestroy() {
        if(sun)Destroy(sun.gameObject);
        if(bounce)Destroy(bounce.gameObject);
        if(map)map.Release();
        if(district)district.Release();if(outerRD){outerRD.Release();Destroy(outerRD);}
        if(reflection)reflection.Release();
        Destroy(noise);Destroy(grade);
    }
}
