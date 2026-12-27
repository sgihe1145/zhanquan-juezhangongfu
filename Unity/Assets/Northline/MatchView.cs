using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Northline
{
    public sealed class MatchView : IDisposable
    {
        public static readonly Color Blue=new Color(.35f,.79f,1), Orange=new Color(1,.57f,.27f);
        public static Color Team(int side) => side==0?Blue:side==1?Orange:Color.white;
        // First-person rigs are the CS2 models (AK47, MP9, AWP, Glock18). Units are metres, +Z is the muzzle, scale 1.
        static readonly string[] ViewModels={"AK47","MP9","AWP","Glock18","HK416"};
        static readonly float[] Zoom={53f,57f,22f,50f,52f};
        // Camera-space hip offset / turn, and the ADS offset that puts the iron sight (scope centre) on the screen centre.
        static readonly Vector3[] HipPos={
            new Vector3(.190f,-.200f,.170f), new Vector3(.160f,-.240f,.250f),
            new Vector3(.190f,-.360f,.260f), new Vector3(.100f,-.160f,.220f), new Vector3(-.01f,-.112f,.036f)};
        static readonly Vector3[] HipRot={
            new Vector3(.8f,-1.5f,0f), new Vector3(.8f,-1.4f,0f),
            new Vector3(.8f,-1.4f,0f), new Vector3(.4f,-1.2f,0f),new Vector3(.4f,-1f,1f)};
        static readonly Vector3[] AimPos={
            new Vector3(0f,-.160f,.160f), new Vector3(0f,-.1233f,.235f),
            new Vector3(0f,-.300f,.100f), new Vector3(0f,-.101f,.183f),new Vector3(-.0895f,-.05f,.036f)};
        // Model-space muzzle tip and ejection port.
        static readonly Vector3[] Muzzle={
            new Vector3(-.005f,.082f,.660f), new Vector3(.001f,.062f,.330f),
            new Vector3(0f,.190f,1.100f), new Vector3(0f,.040f,.158f),new Vector3(.218f,.03f,1.68f)};
        static readonly Vector3[] Eject={
            new Vector3(.022f,.070f,.200f), new Vector3(.028f,.110f,.100f),
            new Vector3(.035f,.245f,.200f), new Vector3(.018f,.060f,.045f),new Vector3(.27f,.04f,.83f)};
        // Visual kick is separate from the simulation angles.
        static readonly float[] KickRot={1.8f,1.1f,5.5f,1.7f,1.4f};
        static readonly float[] KickBack={.045f,.026f,.095f,.022f,.034f};
        static readonly float[] FlashSize={.22f,.16f,.32f,.15f,.18f};
        static readonly float[] DrawDrop={.22f,.17f,.26f,.12f,.17f};
        readonly GameObject root=new GameObject("Match view");
        readonly HallArt hallArt;
        internal bool UsesStudent {get;private set;}
        readonly float originalFar;
        internal int watch=-1;
        int lastPulse=-1;
        DefusalRound.Phase lastPhase;
        readonly Camera camera;
        readonly int local;
        readonly bool armed;
        readonly GameObject[] rigs,models,held;
        readonly Arm[] left,right;
        readonly Dictionary<string,AnimationClip> clips=new Dictionary<string,AnimationClip>();
        readonly AnimationClip rifle,fallback;
        readonly GameObject[] view=new GameObject[5];
        readonly AnimationClip[] viewClips=new AnimationClip[10]; // 0..4 shoot, 5..9 reload
        readonly float[] kickDur=new float[5];
        readonly LineRenderer[] rings=new LineRenderer[3],poles=new LineRenderer[2],flags=new LineRenderer[2];
        readonly Material[] signals=new Material[3];
        readonly AudioSource audio;
        readonly AudioClip report,notice,latch,step,hit,cloth;
        readonly int[] shots;
        readonly RunnerMotion[] motion;
        readonly float[] poseAge;
        readonly Plane[] cameraPlanes=new Plane[6];
        readonly bool[] atRest=new bool[5];
        bool updateAll;
        float projectedScale;
        readonly GameObject[] bombs=new GameObject[4];
        // First-person feel: recoil spring, muzzle flash light + quad, shell casings, tracers.
        readonly Light muzzleLight;
        readonly Texture2D glowTex;
        readonly Material flashMat,brassMat,tracerMat;
        readonly GameObject flashQuad;
        readonly Transform[] shells=new Transform[10];
        readonly Vector3[] shellVel=new Vector3[10];
        readonly float[] shellSpin=new float[10],shellLife=new float[10];
        int shellNext;
        readonly LineRenderer[] tracers=new LineRenderer[4];
        readonly float[] tracerLife=new float[4];
        int tracerNext;
        GameObject frag;
        float raise;
        int viewWeapon=-1;
        BladeArt knives;
        GameObject firstKnife;
        readonly GameObject[] remoteKnives=new GameObject[12],groundItems=new GameObject[12];
        readonly int[] groundCodes=new int[12];
        float lastSwing;
        BladeArt Blades=>knives??(knives=new BladeArt());
        float switchLeft,drawLeft=.8f,kickLeft,ads,phase,soundStep,lastLoad;
        float shotAge=5, kickWeight, kickSide, roll, sprint, blastShake, lensKick, inspect;
        readonly ImpactCloud cloud;
        readonly AudioClip[] bank=new AudioClip[6];
        readonly AudioSource[] voices=new AudioSource[12];
        int voice;
        readonly float[] decay={22,28,15,26,25};
        void Sound(int clip,float volume,float pan=0)
        {
            if(clip==4) clip=5;
            else if(clip==-1) clip=4;
            var src=voices[voice++%voices.Length];
            src.pitch=UnityEngine.Random.Range(.963f,1.036f);
            src.panStereo=pan;
            src.clip=bank[clip]?bank[clip]:report;
            src.volume=volume;
            src.Play();
        }
        float swayYaw,swayPitch,prevYaw,prevPitch;
        Vector3 muzzlePoint,ejectPoint;
        bool haveLook;
        Material bombMat;
        int lastBlasts;
        int lastHits,lastEvent,received;
        bool first=true;
        Vector3 eye;
        internal Vector3 RenderedPosition(Member p)=>rigs[p.slot].transform.position;
        internal float DamageTime {get;private set;}
        public float HitTime {get;private set;}
        public float DownTime {get;private set;}
        public float Ads => ads;
        public int ViewWeapon => viewWeapon;
        internal void HideEquipmentForPhoto()
        {
            // Equipment() restores the camera-mounted model on the next first-person frame.
            if(viewWeapon>=0) view[viewWeapon].SetActive(false);
            if(frag) frag.SetActive(false);
            if(firstKnife)firstKnife.SetActive(false);
        }
        static GameObject Model(string id,Transform parent)
        {
            var obj=Object.Instantiate(Resources.Load<GameObject>(id),parent,false);
            // Student is a skin without its own clips. Unity Player requires an Animator
            // at this exact root when sampling the non-legacy Soldier clips.
            if(id=="Student" && !obj.TryGetComponent<Animator>(out _))obj.AddComponent<Animator>();
            foreach(var animator in obj.GetComponentsInChildren<Animator>()) animator.enabled=false;
            foreach(var animation in obj.GetComponentsInChildren<Animation>()) animation.enabled=false;
            foreach(var renderer in obj.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(id!="Student"){renderer.updateWhenOffscreen=true;continue;}
                // Include arms and head even when the rig is lying down. Bounds are in
                // root-bone space (the imported skeleton may use centimetres).
                var basis=renderer.rootBone?renderer.rootBone:renderer.transform;
                var scale=basis.lossyScale;
                float unit=Mathf.Max(.0001f,Mathf.Min(Mathf.Abs(scale.x),Mathf.Min(Mathf.Abs(scale.y),Mathf.Abs(scale.z))));
                renderer.updateWhenOffscreen=false;
                renderer.localBounds=new Bounds(basis.InverseTransformPoint(obj.transform.position+Vector3.up*.93f),Vector3.one*(3.7f/unit));
            }
            return obj;
        }
        sealed class Arm
        {
            Transform shoulder,elbow,wrist;
            public Arm(GameObject obj,string side)
            {
                string full=side=="L"?"Left":"Right";
                foreach(var t in obj.GetComponentsInChildren<Transform>())
                {
                    if(t.name=="Arm"+side || t.name=="mixamorig:"+full+"Arm") shoulder=t;
                    if(t.name=="Forearm"+side || t.name=="mixamorig:"+full+"ForeArm") elbow=t;
                    if(t.name=="Hand"+side || t.name=="mixamorig:"+full+"Hand") wrist=t;
                }
            }
            public void Reach(Vector3 target,Vector3 bend)
            {
                if(!shoulder || !elbow || !wrist) return;
                var origin=shoulder.position;
                float a=Vector3.Distance(origin,elbow.position), b=Vector3.Distance(wrist.position,elbow.position);
                if(a<.001f || b<.001f || (target-origin).sqrMagnitude<.0001f)return;
                var axis=(target-origin).normalized;
                float d=Mathf.Clamp(Vector3.Distance(target,origin),Mathf.Abs(a-b)+.002f,a+b-.002f);
                target=origin+axis*d;
                float h=(a*a-b*b+d*d)/(2*d);
                var pole=Vector3.ProjectOnPlane(bend,axis);
                if(pole.sqrMagnitude<.001f)pole=Vector3.ProjectOnPlane(Vector3.up,axis);
                Vector3 point=origin+axis*h+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-h*h));
                shoulder.rotation=Quaternion.FromToRotation(elbow.position-origin,point-origin)*shoulder.rotation;
                elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,target-elbow.position)*elbow.rotation;
            }
        }
        static void Tint(GameObject obj,int side)
        {
            var block=new MaterialPropertyBlock();
            foreach(var r in obj.GetComponentsInChildren<Renderer>())
            {
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var mat=materials[i];
                    Color c=Team(side);
                    switch(mat.name)
                    {
                        case "Warmup": case "shell": c=side==0?new Color(.17f,.38f,.58f):new Color(.8f,.34f,.13f);break;
                        case "stripe":break;
                        case "Line":c=Color.white;break;
                        case "VanguardBodyMat":c=side==0?new Color(.62f,.82f,1f):new Color(1f,.78f,.55f);break;
                        case "Vanguard_VisorMat":c=Team(side);break;
                        default:continue;
                    }
                    block.SetColor("baseColorFactor",c);
                    block.SetColor("_BaseColor",c);
                    r.SetPropertyBlock(block,i);
                }
            }
        }
        LineRenderer Line(int side,float width,int count)
        {
            var line=new GameObject("Objective").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform,false);
            line.sharedMaterial=signals[side];
            line.widthMultiplier=width;
            line.positionCount=count;
            line.shadowCastingMode=ShadowCastingMode.Off;
            return line;
        }
        static Texture2D Glow()
        {
            int n=48;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var px=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float dx=(x+.5f)/n*2-1,dy=(y+.5f)/n*2-1;
                float angle=Mathf.Atan2(dy,dx);
                float radius=Mathf.Sqrt(dx*dx+dy*dy);
                float noise=Mathf.PerlinNoise(dx*5+12,dy*5+7)-.5f;
                float a=Mathf.Clamp01(1-radius/(.53f+.17f*Mathf.Cos(angle*5)+.108f*Mathf.Sin(angle*13)+noise*.49f));
                a=a*a*(3-2*a);
                px[y*n+x]=new Color32(255,(byte)(250*a),(byte)(225*a),(byte)(255*a));
            }
            tex.SetPixels32(px);tex.wrapMode=TextureWrapMode.Clamp;tex.Apply();
            return tex;
        }
        Light AddLight(string name,Color color,float range)
        {
            var go=new GameObject(name);
            go.transform.SetParent(root.transform,false);
            var l=go.AddComponent<Light>();
            l.type=LightType.Point;l.color=color;l.range=range;l.intensity=0;l.shadows=LightShadows.None;
            return l;
        }
        public MatchView(Camera view,MatchState state,int slot)
        {
            originalFar=view.farClipPlane;
            if(state.Defuse)
            {
                hallArt=new HallArt();
                if(MobilePad.Active)view.farClipPlane=Mathf.Min(originalFar,175);
            }
            camera=view;local=slot;armed=!state.Sport;
            int n=state.players.Length;
            models=new GameObject[n];rigs=new GameObject[n];held=new GameObject[n];
            left=new Arm[n];right=new Arm[n];shots=new int[n];
            motion=new RunnerMotion[n];poseAge=new float[n];
            lastHits=state.players[slot].hits;
            received=state.players[slot].received;
            lastEvent=state.eventCount;
            audio=root.AddComponent<AudioSource>();
            report=Resources.Load<AudioClip>("report");notice=Resources.Load<AudioClip>("notice");
            step=Resources.Load<AudioClip>("pave");latch=Resources.Load<AudioClip>("latch");hit=Resources.Load<AudioClip>("absorb");
            cloth=Resources.Load<AudioClip>("cloth");
            for(int i=0;i<3;i++) signals[i]=new Material(Resources.Load<Shader>("Signal")){color=Team(i)};
            bombMat=new Material(Resources.Load<Shader>("Signal")){color=new Color(.14f,.17f,.13f,.96f)};
            cloud=new ImpactCloud(root.transform,camera);
            lastBlasts=state.blasts;
            for(int i=0;i<bank.Length;i++) bank[i]=Resources.Load<AudioClip>("Impact"+i);
            for(int i=0;i<voices.Length;i++) {voices[i]=root.AddComponent<AudioSource>();voices[i].playOnAwake=false;}
            for(int i=0;i<bombs.Length;i++)
            {
                var b=bombs[i]=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(b.GetComponent<Collider>());
                b.name="Grenade "+i;b.transform.SetParent(root.transform,false);
                b.transform.localScale=Vector3.one*.11f;
                b.GetComponent<Renderer>().sharedMaterial=bombMat;
                b.SetActive(false);
            }
            // First-person effects.
            muzzleLight=AddLight("Muzzle light",new Color(1,.82f,.6f),2.3f);
            glowTex=Glow();
            flashMat=new Material(Resources.Load<Shader>("Glow")){mainTexture=glowTex};
            flashQuad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(flashQuad.GetComponent<Collider>());
            flashQuad.name="Muzzle flash";flashQuad.transform.SetParent(root.transform,false);
            flashQuad.GetComponent<Renderer>().sharedMaterial=flashMat;
            flashQuad.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            flashQuad.SetActive(false);
            brassMat=new Material(Resources.Load<Shader>("Casing"));
            for(int i=0;i<shells.Length;i++)
            {
                var s=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(s.GetComponent<Collider>());
                s.name="Casing "+i;s.transform.SetParent(root.transform,false);
                s.transform.localScale=new Vector3(.011f,.019f,.011f);
                var r=s.GetComponent<Renderer>();r.sharedMaterial=brassMat;r.shadowCastingMode=ShadowCastingMode.Off;
                shells[i]=s.transform;s.SetActive(false);
            }
            tracerMat=new Material(Resources.Load<Shader>("Glow")){color=new Color(1,.9f,.65f,1f)};
            for(int i=0;i<tracers.Length;i++)
            {
                var lr=new GameObject("Tracer "+i).AddComponent<LineRenderer>();
                lr.transform.SetParent(root.transform,false);
                lr.sharedMaterial=tracerMat;lr.positionCount=2;lr.widthMultiplier=.014f;
                lr.shadowCastingMode=ShadowCastingMode.Off;lr.enabled=false;
                tracers[i]=lr;
            }
            for(int i=0;i<(state.Defuse?0:state.Sport?2:3);i++)
            {
                Vector3 center=state.Sport?MatchState.Bases[i]:MatchState.Nodes[i];
                var line=rings[i]=Line(state.Sport?i:2,.14f,96);
                line.loop=true;
                for(int j=0;j<96;j++)
                    line.SetPosition(j,center+Vector3.up*.14f+Quaternion.Euler(0,j*3.75f,0)*Vector3.forward*(state.Sport?2.8f:MatchState.CaptureRadius));
                if(!state.Sport) continue;
                poles[i]=Line(2,.045f,2);flags[i]=Line(i,.57f,9);
            }
            // The student skin shares the Soldier bone paths. Keep only one copy of the clips.
            bool soldier=Resources.Load<GameObject>("Soldier");
            bool student=soldier && Resources.Load<GameObject>("Student");
            UsesStudent=student;
            string suit=student?"Student":state.Sport?"Varsity":soldier?"Soldier":"Courier";
            foreach(var clip in Resources.LoadAll<AnimationClip>(student?"Soldier":suit)) clips[clip.name]=clip;
            foreach(var clip in clips.Values) { fallback=clip; break; }
            if(armed) rifle=Resources.LoadAll<AnimationClip>("HK416")[0];
            foreach(var p in state.players)
            {
                int i=p.slot;if(i==slot) continue;
                var t=(rigs[i]=new GameObject("Player "+i)).transform;
                t.SetParent(root.transform,false);
                var model=models[i]=Model(suit,t);
                // Student and Soldier face -Z. Keep its bind pose correction off the weapon root.
                if(student || suit=="Soldier") model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
                Tint(model,p.Side);
                clips.TryGetValue("Air",out var air);
                motion[i]=new RunnerMotion(model,i,Clip("Rest"),Clip("Walk"),Clip("Run"),air);
                if(state.Sport) continue;
                left[i]=new Arm(model,"L");right[i]=new Arm(model,"R");
                var gun=held[i]=Model("HK416",t);
                gun.transform.localScale=Vector3.one*.411f;
                rifle.SampleAnimation(gun,2.04f);
                foreach(var r in gun.GetComponentsInChildren<Renderer>())
                    if(r.name=="Object_51" || r.sharedMaterial.name=="TEXTURA") r.enabled=false;
            }
        }
        void Body(int i,Member p,float dt,float lerp)
        {
            bool visible=!p.staging;
            if(rigs[i].activeSelf!=visible) rigs[i].SetActive(visible);
            if(!visible) return;
            Transform t=rigs[i].transform;
            bool down=!p.Up;
            Vector3 pos=p.position+(down?Vector3.up*.33f:Vector3.zero);
            bool snap=first || (pos-t.position).sqrMagnitude>9;
            t.position=snap?pos:Vector3.Lerp(t.position,pos,lerp);
            var facing=Quaternion.Euler(down?-86:0,p.yaw,0);
            t.rotation=snap?facing:Quaternion.Slerp(t.rotation,facing,1-Mathf.Exp(-dt*(down?13:21)));
            // The root, collision, aim and simulation stay full rate. Only resample the
            // skeleton less often when it is far away or well outside the view.
            poseAge[i]+=dt;
            if(!snap && !down && !updateAll && !p.airborne && p.stance==0 && p.reload<=0)
            {
                Vector3 delta=t.position-eye;
                float interval=0;
                if(delta.sqrMagnitude>100 && !GeometryUtility.TestPlanesAABB(cameraPlanes,
                    new Bounds(t.position+Vector3.up,Vector3.one*4)))
                    interval=MobilePad.Active?.13f:delta.sqrMagnitude>900?.083f:.033f;
                else if(delta.sqrMagnitude>projectedScale*projectedScale)interval=MobilePad.Active?1f/18:1f/30;
                if(poseAge[i]+.0001f<interval && (!held[i] || held[i].activeSelf!=p.blade))return;
            }
            motion[i].Pose(p,t.eulerAngles.y,poseAge[i],snap);
            poseAge[i]=0;
            if(!held[i]) return;
            bool firearm=!down && !p.blade;
            if(held[i].activeSelf!=firearm)held[i].SetActive(firearm);
            if(remoteKnives[i])remoteKnives[i].SetActive(!down && p.blade && !p.holding);
            if(down)return;
            if(p.blade)
            {
                if(p.holding)return;
                if(!remoteKnives[i])remoteKnives[i]=Blades.Create(t);
                float cut=Mathf.Sin(Mathf.PI*p.slash/.36f);
                var blade=remoteKnives[i].transform;
                blade.localPosition=new Vector3(.275f-.32f*cut,1.14f-.46f*p.Low+.12f*cut,.39f+.13f*cut);
                blade.localRotation=Quaternion.Euler(-15,-20-47*cut,24);
                right[i].Reach(blade.TransformPoint(0,0,-.073f),t.TransformDirection(.67f,-1,.1f));
                left[i].Reach(t.TransformPoint(-.21f,1.15f-.46f*p.Low,.32f),t.TransformDirection(-.76f,-1,.1f));
                return;
            }
            float load=MatchState.Load[Mathf.Clamp(p.weapon,0,4)];
            float dip=Mathf.Sin(Mathf.PI*Mathf.Clamp01(p.reload/load));
            var weapon=held[i].transform;
            weapon.localPosition=new Vector3(.019f,1.361f-.074f*dip-.506f*p.Low,.16f+.075f*p.Low);
            weapon.localRotation=Quaternion.Euler(7.73f+24*dip+Mathf.Clamp(p.pitch,-30,32),0,6.3f*dip);
            // The left hand supports the fore-end, the right stays at the rear grip.
            left[i].Reach(weapon.TransformPoint(.085f,-.088f,.86f),t.TransformDirection(-.81f,-1,.14f));
            right[i].Reach(weapon.TransformPoint(.241f,-.247f,.298f),t.TransformDirection(.81f,-1,.14f));
        }
        AnimationClip Clip(string state)
        {
            if(clips.TryGetValue(state,out var hit)) return hit;
            string alt=state=="Rest"?"Idle":state=="Air"?"Walk":state;
            if(clips.TryGetValue(alt,out hit)) return hit;
            return fallback;
        }
        void BuildView(int w)
        {
            view[w]=LoadViewRig(w,camera.transform,out viewClips[w],out viewClips[w+5]);
            kickDur[w]=Mathf.Max(.08f,viewClips[w]?viewClips[w].length:0);
        }
        internal static Vector3 Hip(int w)=>HipPos[w];
        internal static GameObject LoadViewRig(int w,Transform parent,out AnimationClip shot,out AnimationClip reload)
        {
            shot=reload=null;
            var rig=Model(ViewModels[w],parent);
            rig.name="View "+ViewModels[w];
            rig.transform.localScale=Vector3.one*(w==4?.41f:1f);
            foreach(var r in rig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode=ShadowCastingMode.Off;
            // CS2 models carry two meshes: body_legacy (first-person material) and body_hd (world LOD). Keep the legacy one only.
            foreach(var t in rig.GetComponentsInChildren<Transform>(true))
                if(t.name.ToLowerInvariant().Contains("body_hd")) t.gameObject.SetActive(false);
            var found=Resources.LoadAll<AnimationClip>(ViewModels[w]);
            float kd=0;
            foreach(var c in found)
            {
                string n=c.name.ToLowerInvariant();
                if(n.EndsWith("reload")) reload=c;
                else if(n.EndsWith("shoot") && c.length>kd) { shot=c; kd=c.length; }
            }
            rig.SetActive(false);return rig;
        }
        void EjectShell(int w)
        {
            int i=shellNext;shellNext=(shellNext+1)%shells.Length;
            var s=shells[i];s.gameObject.SetActive(true);
            var t=camera.transform;
            s.position=ejectPoint;
            s.localScale=new Vector3(.008f,w==2?.026f:w==0?.018f:.0095f,.008f);
            shellVel[i]=t.right*UnityEngine.Random.Range(.9f,1.5f)+t.up*UnityEngine.Random.Range(.5f,1f)+t.forward*UnityEngine.Random.Range(.1f,.4f);
            shellSpin[i]=UnityEngine.Random.Range(540f,900f);
            shellLife[i]=.7f;
            s.rotation=UnityEngine.Random.rotation;
        }
        void FireTracer(Vector3 end)
        {
            int i=tracerNext;tracerNext=(tracerNext+1)%tracers.Length;
            var lr=tracers[i];lr.enabled=true;tracerLife[i]=.055f;
            lr.SetPosition(0,muzzlePoint);lr.SetPosition(1,end);
        }
        void UpdateEffects(float dt,Member me)
        {
            int vw=Mathf.Clamp(viewWeapon,0,4);
            bool scoped=vw==2 && ads>=.87f;
            float pulse=Mathf.Clamp01(1-shotAge/(vw==2?.061f:.037f));
            bool flashOn=pulse>0 && me.Up && armed && !scoped;
            muzzleLight.intensity=flashOn?4.7f*pulse:0f;
            if(flashOn) muzzleLight.transform.position=muzzlePoint;
            if(flashQuad.activeSelf!=flashOn) flashQuad.SetActive(flashOn);
            if(flashOn)
            {
                float s=FlashSize[vw]*(.61f+.69f*pulse)*(1-.48f*ads);
                flashQuad.transform.position=muzzlePoint;
                flashQuad.transform.rotation=camera.transform.rotation*Quaternion.Euler(0,0,UnityEngine.Random.Range(0,360f));
                flashQuad.transform.localScale=new Vector3(s,s,s);
                flashMat.SetColor("_Color",new Color(4.2f,2.14f,.67f,pulse));
            }
            for(int i=0;i<shells.Length;i++)
            {
                if(shellLife[i]<=0) continue;
                shellLife[i]-=dt;
                if(shellLife[i]<=0){shells[i].gameObject.SetActive(false);continue;}
                shellVel[i].y-=9.8f*dt;
                shells[i].position+=shellVel[i]*dt;
                shells[i].Rotate(shellSpin[i]*dt,shellSpin[i]*.37f*dt,0,Space.Self);
            }
            for(int i=0;i<tracers.Length;i++)
            {
                if(tracerLife[i]<=0) continue;
                tracerLife[i]-=dt;
                if(tracerLife[i]<=0){tracers[i].enabled=false;continue;}
                tracerMat.SetColor("_Color",new Color(1,.9f,.65f,Mathf.Clamp01(tracerLife[i]/.055f)));
            }
        }
        void GroundWeapons(DefusalRound round)
        {
            for(int i=0;i<groundCodes.Length;i++)
            {
                var item=round.loose[i];
                if(item.id!=groundCodes[i])
                {
                    if(groundItems[i])Object.Destroy(groundItems[i]);
                    groundCodes[i]=item.id;
                    if(item.id==0)continue;
                    var obj=groundItems[i]=new GameObject("Dropped "+ViewModels[item.id-1]);
                    obj.transform.SetParent(root.transform,false);
                    var gun=Model(ViewModels[item.id-1],obj.transform);
                    if(item.id==5)rifle.SampleAnimation(gun,2.04f);
                    gun.transform.localScale=Vector3.one*(item.id==5?.411f:1);
                    gun.transform.localRotation=Quaternion.Euler(0,0,90);
                    Bounds bounds=default;bool found=false;
                    foreach(var renderer in gun.GetComponentsInChildren<Renderer>())
                    {
                        if(renderer.name=="Object_51" || renderer.name.ToLowerInvariant().Contains("body_hd") ||
                            renderer.sharedMaterial && renderer.sharedMaterial.name=="TEXTURA")
                        {renderer.enabled=false;continue;}
                        if(!found)bounds=renderer.bounds;else bounds.Encapsulate(renderer.bounds);
                        found=true;
                    }
                    gun.transform.localPosition=new Vector3(-bounds.center.x,.056f-bounds.min.y,-bounds.center.z);
                    obj.transform.localRotation=Quaternion.Euler(0,52,0);
                }
                if(item.id!=0)groundItems[i].transform.position=item.pos;
            }
        }
        void Equipment(Member p,float dt,bool examine,bool fired)
        {
            if(firstKnife && (!p.Up || !p.blade || p.holding))
            {
                if(firstKnife.activeSelf)switchLeft=.28f;
                firstKnife.SetActive(false);
            }
            if(p.blade && p.Up && !p.holding)
            {
                if(viewWeapon>=0)view[viewWeapon].SetActive(false);
                if(frag)frag.SetActive(false);
                if(!firstKnife)firstKnife=Blades.Create(camera.transform);
                firstKnife.SetActive(true);
                if(p.slash>lastSwing && cloth)audio.PlayOneShot(cloth,.72f);
                lastSwing=p.slash;
                switchLeft=kickLeft=ads=raise=lastLoad=0;
                shotAge=5;
                inspect=Mathf.MoveTowards(inspect,examine && p.slash<=0?1:0,dt*4);
                sprint=Mathf.Lerp(sprint,Mathf.Clamp01(p.speed/9.35f),1-Mathf.Exp(-9*dt));
                float arc=Mathf.Sin(Mathf.PI*p.slash/.36f),lift=Mathf.Clamp01(p.swap/.28f);
                firstKnife.transform.localPosition=new Vector3(.159f-.236f*arc+.012f*sprint*Mathf.Sin(phase),
                    -.133f+.056f*arc-.143f*lift+.008f*sprint*Mathf.Cos(2*phase)+.049f*inspect,.254f+.064f*arc);
                firstKnife.transform.localRotation=Quaternion.Euler(-27+arc*30+lift*35,-35-35*arc-inspect*29,12-48*arc+29*inspect);
                return;
            }
            int w=Mathf.Clamp(p.weapon,0,4);
            if(w!=viewWeapon)
            {
                if(viewWeapon>=0) view[viewWeapon].SetActive(false);
                if(view[w]==null) BuildView(w);
                viewWeapon=w;view[w].SetActive(true);
                switchLeft=.34f;inspect=0;kickLeft=0;shotAge=5;kickWeight=0;
                if(cloth) audio.PlayOneShot(cloth,.4f);
            }
            var rig=view[w];
            if(p.holding && p.Up)
            {
                if(!frag)
                {
                    frag=Model("Frag",camera.transform);
                    frag.transform.localScale=Vector3.one*.0105f;
                    foreach(var r in frag.GetComponentsInChildren<Renderer>()) r.shadowCastingMode=ShadowCastingMode.Off;
                }
                if(raise<=0) audio.PlayOneShot(latch,.47f);
                raise=Mathf.MoveTowards(raise,1,dt*7f);
                frag.SetActive(true);
                frag.transform.localPosition=new Vector3(.134f+.005f*Mathf.Sin(phase),-.128f-.14f*Mathf.Pow(1-raise,2)+.004f*Mathf.Cos(phase*2),.294f);
                frag.transform.localRotation=Quaternion.Euler(-6,-32,15+12*(1-raise))*Quaternion.Euler(-90,0,0);
            }
            else if(frag && frag.activeSelf)
            {
                frag.SetActive(false);raise=0;
                if(p.toss>0) audio.PlayOneShot(cloth,.65f);
            }
            bool show=p.Up && !p.holding && !(w==2 && ads>=.87f);
            if(rig.activeSelf!=show) rig.SetActive(show);
            if(!p.Up) return;
            switchLeft=Mathf.Max(0,switchLeft-dt);
            drawLeft=Mathf.Max(0,drawLeft-dt);
            float kd=Mathf.Max(.08f,kickDur[w]);
            kickLeft=Mathf.Max(0,kickLeft-dt);
            inspect=Mathf.MoveTowards(inspect,examine && !fired && p.reload<=0 && ads<.05f && shotAge>.35f?1:0,dt*5);
            float load=MatchState.Load[w];
            if(p.reload>lastLoad)
            {
                audio.PlayOneShot(latch,.46f);
                audio.PlayOneShot(cloth,.3f);
            }
            else if(lastLoad>.4f && p.reload<=.4f) audio.PlayOneShot(latch,.4f);
            lastLoad=p.reload;
            if(fired)
            {
                kickLeft=kd;
                shotAge=0;
                kickSide=UnityEngine.Random.Range(-1f,1f);
                kickWeight=Mathf.Min(1.28f,.95f+p.bloom*.32f);
            }
            // Animate: reload clip while reloading, shoot clip for the kick (bolt / slide / magazine), rest frame otherwise.
            bool idle=p.reload<=0 && (w==4?shotAge>=.123f:kickLeft<=0);
            if(!idle || !atRest[w])
            {
                if(w==4)
                {
                    float stamp=p.reload>0?Mathf.Lerp(8.31f,14.53f,1-p.reload/load):
                        shotAge<.123f?Mathf.Lerp(22.05f,22.48f,shotAge/.123f):2.04f;
                    rifle.SampleAnimation(rig,stamp);
                }
                else if(p.reload>0 && viewClips[w+5])
                {
                    float u=Mathf.Clamp01(1-p.reload/load);
                    viewClips[w+5].SampleAnimation(rig,u*viewClips[w+5].length);
                }
                else if(kickLeft>0 && viewClips[w])
                    viewClips[w].SampleAnimation(rig,Mathf.Clamp01(1-kickLeft/kd)*viewClips[w].length);
                else if(viewClips[w]) viewClips[w].SampleAnimation(rig,0f);
                atRest[w]=idle;
            }
            float sight=Mathf.SmoothStep(0,1,ads);
            float free=1-sight;
            float walk=p.speed/9f*free;
            float sway=Mathf.Sin(phase)*walk;
            float bob=Mathf.Cos(phase*2)*walk;
            // Kick immediately, then settle past the resting pose independently of the bolt clip.
            float a=shotAge*decay[w];
            float kick=kickWeight*((.76f+1.32f*a)*Mathf.Exp(-a)-.125f*Mathf.Exp(-Mathf.Pow(a-3.95f,2)));
            sprint=Mathf.Lerp(sprint,WeaponHandling.Running(p)*free*Mathf.Clamp01((shotAge-.14f)*5),1-Mathf.Exp(-10*dt));
            Vector3 pos=Vector3.Lerp(HipPos[w],AimPos[w],sight);
            pos+=new Vector3(.007f*sway,.005f*bob,0f)*free;
            pos.z-=KickBack[w]*kick*(1-.36f*sight);
            pos.x+=kickSide*kick*.008f-inspect*.03f;
            pos.y+=.009f*kick-.035f*sprint+.025f*inspect;
            Vector3 rot=Vector3.Lerp(HipRot[w],Vector3.zero,sight);
            rot.x-=KickRot[w]*1.75f*kick*(1-.72f*sight);
            rot.x+=sprint*5.1f+inspect*3;
            rot.y+=kickSide*kick*.92f-sprint*5-inspect*23;
            rot.z+=sway*.81f+kick*(kickSide*1.04f+1.32f)+sprint*6-inspect*24;
            float draw=Mathf.Clamp01(drawLeft/.8f);
            pos.y-=DrawDrop[w]*draw*draw;
            rot.x+=draw*draw*22f;
            float dip=Mathf.Pow(switchLeft/.34f,2)+Mathf.Pow(Mathf.Clamp01(p.toss/.61f),2);
            if(dip>0.0001f)
            {
                pos.y-=dip*.16f;
                rot.x+=dip*20f;
            }
            rig.transform.localPosition=pos;
            rig.transform.localRotation=Quaternion.Euler(rot)*Quaternion.Euler(swayPitch,swayYaw,swayYaw*1.4f);
            muzzlePoint=rig.transform.TransformPoint(Muzzle[w]);
            ejectPoint=rig.transform.TransformPoint(Eject[w]);
            if(fired && show)
            {
                EjectShell(w);
                if(p.shotEnd!=Vector3.zero && Vector3.Dot(p.shotEnd-muzzlePoint,camera.transform.forward)>0)
                    FireTracer(p.shotEnd);
                if(p.surfaceNormal.sqrMagnitude>.2f) cloud.Strike(p.shotEnd,p.surfaceNormal);
            }
        }
        public void Draw(MatchState s,float dt,float yaw,float pitch,bool aim,bool examine,bool guest)
        {
            var me=s.players[local];
            float smooth=first || !guest?1:1-Mathf.Exp(-dt*26);
            Vector3 target=me.position+Vector3.up*(me.Up?me.EyeHeight:.57f);
            eye=first || (target-eye).sqrMagnitude>4?target:Vector3.Lerp(eye,target,
                !me.Up || Mathf.Abs(eye.y-target.y)>.15f && !me.airborne?1-Mathf.Exp(-dt*12):smooth);
            phase+=dt*me.speed*1.25f;
            if(me.speed>1 && me.Up && me.position.y<.6f && (soundStep-=dt)<=0)
            {audio.PlayOneShot(step,.21f);soundStep=me.speed>6?.31f:.44f;}
            HitTime-=dt;DownTime-=dt;DamageTime-=dt;
            if(me.staging || me.lastAttacker<0)DamageTime=0;
            if(me.hits!=lastHits){audio.PlayOneShot(hit,.32f);HitTime=MobilePad.Active?.39f:.18f;lastHits=me.hits;}
            if(received!=me.received){received=me.received;DamageTime=1.05f;audio.PlayOneShot(me.Up?cloth:hit,me.Up?.45f:.67f);}
            for(int j=Mathf.Max(lastEvent,s.eventCount-s.events.Length);j<s.eventCount;j++)
            {
                var e=s.events[j%s.events.Length];
                if(e.attacker!=local) continue;
                if(e.outcome!=MatchState.Outcome.Eliminated) DownTime=MobilePad.Active?.55f:.33f;
                audio.PlayOneShot(e.outcome==MatchState.Outcome.Eliminated?notice:latch,.43f);
            }
            lastEvent=s.eventCount;
            // Look sway: the viewmodel lags slightly behind fast mouse turns.
            if(!haveLook){prevYaw=yaw;prevPitch=pitch;haveLook=true;}
            float dy=Mathf.DeltaAngle(prevYaw,yaw),dp=pitch-prevPitch;
            prevYaw=yaw;prevPitch=pitch;
            float span=Mathf.Max(.0001f,dt);
            swayYaw=Mathf.Lerp(swayYaw,Mathf.Clamp(-dy/span*.0007f,-.03f,.03f),1-Mathf.Exp(-dt*10));
            swayPitch=Mathf.Lerp(swayPitch,Mathf.Clamp(dp/span*.0007f,-.03f,.03f),1-Mathf.Exp(-dt*10));
            int wq=Mathf.Clamp(me.weapon,0,4);
            bool ready=aim && !me.blade && !me.holding && !s.Sport && me.Up && me.reload<=0 && switchLeft<=0 && drawLeft<=0 && me.toss<=0;
            ads=Mathf.MoveTowards(ads,ready?1:0,dt*6);
            bool fired=armed && me.Up && me.shots!=shots[local];
            shotAge+=dt;
            roll*=Mathf.Exp(-dt*18);lensKick*=Mathf.Exp(-dt*19);
            blastShake*=Mathf.Exp(-dt*8.6f);
            if(s.blasts!=lastBlasts)
            {
                var history=s.blastHistory;
                int count=history==null?0:history.Length;
                for(int j=Mathf.Max(lastBlasts,s.blasts-Mathf.Max(1,count));j<s.blasts;j++)
                {
                    Vector3 origin=count>0?history[j%count]:s.blastPos;
                    cloud.Detonate(origin);
                    var offset=origin-eye;
                    float d=offset.magnitude;
                    blastShake=Mathf.Max(blastShake,Mathf.Clamp01(1-d/24f));
                    Sound(-1,.92f/(1+.022f*d),Vector3.Dot(camera.transform.right,offset.normalized)*.6f);
                }
                lastBlasts=s.blasts;
            }
            if(fired)
            {
                roll=-me.kickSide*.82f;
                lensKick=(wq==2?1.75f:.79f)*(1-.34f*me.focus);
                if(wq==2) ads=Mathf.Min(ads,.1f);
            }
            camera.fieldOfView=Mathf.Lerp(70+sprint*3.8f,Zoom[wq],ads)+lensKick;
            float shake=blastShake*blastShake;
            camera.transform.SetPositionAndRotation(eye,Quaternion.Euler(pitch-me.kickUp+shake*1.22f*Mathf.Cos(s.time*65),
                yaw+me.kickSide,roll+shake*1.4f*Mathf.Sin(s.time*46)));
            if(s.Defuse)
            {
                hallArt.Update(s);
                GroundWeapons(s.mission);
                var round=s.mission;
                if(lastPhase!=round.phase)
                {
                    lastPhase=round.phase;lastPulse=-1;
                    if(lastPhase==DefusalRound.Phase.Live || lastPhase==DefusalRound.Phase.Result)
                        audio.PlayOneShot(notice,.4f);
                }
                if(lastPhase==DefusalRound.Phase.Armed)
                {
                    int pulse=Mathf.CeilToInt(round.left*2);
                    if(pulse!=lastPulse && (round.left<6 || pulse%2==0 && (round.left<15 || pulse%4==0)))
                        audio.PlayOneShot(notice,Mathf.Lerp(.3f,.09f,Vector3.Distance(eye,round.device)/32));
                    lastPulse=pulse;
                }
                watch=-1;
                if(!me.Up)foreach(var ally in s.players)
                {
                    if(ally.Side!=me.Side || !ally.Up)continue;
                    watch=ally.slot;
                    camera.transform.SetPositionAndRotation(ally.position+Vector3.up*ally.EyeHeight,
                        Quaternion.Euler(ally.pitch-ally.kickUp,ally.yaw+ally.kickSide,0));
                    break;
                }
            }
            if(armed) Equipment(me,dt,examine,fired);
            UpdateEffects(dt,me);
            cloud.Update(dt);
            updateAll=me.staging;
            GeometryUtility.CalculateFrustumPlanes(camera,cameraPlanes);
            projectedScale=48f*Mathf.Max(1,70f/camera.fieldOfView);
            foreach(var p in s.players)
            {
                if(p.slot!=local)
                {
                    if(p.slot==watch || me.staging && p.Side!=me.Side) rigs[p.slot].SetActive(false);
                    else Body(p.slot,p,dt,smooth);
                }
                if(p.shots==shots[p.slot]) continue;
                shots[p.slot]=p.shots;
                float volume=p.slot==local?.54f:.26f/(1+.12f*Vector3.Distance(me.position,p.position));
                if(!first && volume>.018f)
                {
                    if(s.Sport) audio.PlayOneShot(notice,volume);
                    else if(p.slot==local) Sound(wq,wq==1?.51f:.65f);
                    else Sound(Mathf.Clamp(p.weapon,0,4),volume,Vector3.Dot(camera.transform.right,(p.position-me.position).normalized)*.8f);
                }
            }
            int liveNades=Mathf.Min(s.nades.Length,bombs.Length);
            for(int i=0;i<bombs.Length;i++)
            {
                bool live=i<liveNades;
                if(bombs[i].activeSelf!=live) bombs[i].SetActive(live);
                if(live){bombs[i].transform.position=s.nades[i];bombs[i].transform.Rotate(140*dt,90*dt,60*dt,Space.Self);}
            }
            first=false;
            for(int i=0;i<(s.Defuse?0:s.Sport?2:3);i++)
            {
                if(!s.Sport)
                {
                    rings[i].enabled=!s.Assault || i==s.stage;
                    rings[i].sharedMaterial=signals[s.owner[i]<0?2:s.owner[i]];
                    continue;
                }
                var f=s.flags[i];
                bool hide=s.holder[i]==local;
                poles[i].enabled=flags[i].enabled=!hide;
                if(hide) continue;
                poles[i].SetPosition(0,f);poles[i].SetPosition(1,f+Vector3.up*2.56f);
                for(int j=0;j<9;j++) flags[i].SetPosition(j,f+new Vector3(j*.127f,2.25f-.014f*j,.09f*Mathf.Sin(s.time*5-j)));
            }
        }
        public void Dispose()
        {
            if(hallArt!=null && MobilePad.Active && camera)camera.farClipPlane=originalFar;
            hallArt?.Dispose();
            if(firstKnife)Object.Destroy(firstKnife);
            knives?.Dispose();
            if(frag) Object.Destroy(frag);
            foreach(var rig in view) if(rig) Object.Destroy(rig);
            root.SetActive(false);Object.Destroy(root);
            if(glowTex) Object.Destroy(glowTex);
            if(flashMat) Object.Destroy(flashMat);
            if(brassMat) Object.Destroy(brassMat);
            if(tracerMat) Object.Destroy(tracerMat);
            foreach(var material in signals) Object.Destroy(material);
            if(bombMat) Object.Destroy(bombMat);
            cloud.Dispose();
        }
    }
}
