using UnityEngine;
using UnityEngine.Rendering;
using static Northline.FieldUI;
using Object=UnityEngine.Object;

namespace Northline
{
    // The gallery borrows the story camera. It is entered only from the chapter
    // cover, before any stage, checkpoint or gameplay character has been created.
    internal sealed class StoryGallery : System.IDisposable
    {
        readonly StoryWardrobe wardrobe=new StoryWardrobe();
        readonly Camera camera;
        readonly Vector3 position;
        readonly Quaternion rotation;
        readonly float far,lens;
        readonly CameraClearFlags clear;
        readonly int mask;
        readonly GameObject root,backdrop;
        readonly Material studio;
        readonly AnimationClip[] poses=new AnimationClip[3];
        static readonly string[] ClipNames={"Rest","Walk","Run"};
        static readonly string[] Labels={"站立","行走","跑步"};
        float elapsed,turn;
        public int Index { get; private set; }
        public GameObject Model { get; private set; }
        public bool CloseUp { get; private set; }=true;
        public int Motion { get; private set; }
        public string PoseLabel=>Labels[Motion];

        public StoryGallery(Camera view,int layers)
        {
            camera=view;
            position=view.transform.position;
            rotation=view.transform.rotation;
            far=view.farClipPlane; lens=view.fieldOfView;
            mask=view.cullingMask; clear=view.clearFlags;
            root=new GameObject("Cast studio");
            root.transform.position=Vector3.up*1500;
            backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name="Sweep";
            backdrop.transform.SetParent(root.transform,false);
            Object.Destroy(backdrop.GetComponent<Collider>());
            var render=backdrop.GetComponent<Renderer>();
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=false;
            studio=new Material(Resources.Load<Shader>("StoryCharacter"));
            studio.EnableKeyword("CAST_STUDIO");
            render.sharedMaterial=studio;
            view.cullingMask=layers;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.farClipPlane=9;
        }

        public void Select(int index)
        {
            var roles=StoryRoster.Roles;
            Index=(index+roles.Length)%roles.Length;
            var role=roles[Index];
            if(Model){ Model.SetActive(false);Object.Destroy(Model); }
            Model=Object.Instantiate(Resources.Load<GameObject>(role.resource),root.transform,false);
            Model.transform.localScale=Vector3.one*role.scale;
            foreach(var animator in Model.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var player in Model.GetComponentsInChildren<Animation>(true))player.enabled=false;
            foreach(var skin in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen=true;
                skin.shadowCastingMode=ShadowCastingMode.Off;
            }
            wardrobe.Fit(Model);
            System.Array.Clear(poses,0,poses.Length);
            foreach(var clip in Resources.LoadAll<AnimationClip>(role.resource))
            {
                int i=System.Array.IndexOf(ClipNames,clip.name);
                if(i>=0)poses[i]=clip;
            }
            if(System.Array.Exists(poses,clip=>!clip))
                throw new System.InvalidOperationException("Incomplete story motion set in "+role.resource);
            elapsed=0;
            turn=-9;
            Tick(0,0);
        }
        public void Zoom(){ CloseUp=!CloseUp;Tick(0,0); }
        public void NextMotion()
        {
            Motion=(Motion+1)%poses.Length;
            if(Motion!=0)CloseUp=false;
            elapsed=0;Tick(0,0);
        }

        public void Tick(float dt,float degrees)
        {
            turn=Mathf.Repeat(turn+degrees+180,360)-180;
            var clip=poses[Motion];
            elapsed=Mathf.Repeat(elapsed+dt,clip.length);
            clip.SampleAnimation(Model,elapsed);
            float scale=StoryRoster.Roles[Index].scale;
            // Match the physical heights at full length. Frame faces consistently
            // in close-up, with enough room for head bob during the stride.
            float span=CloseUp?(Motion==0?.721f:.89f)*scale:2.51f;
            float focus=CloseUp?(Motion==0?1.545f:1.46f)*scale:.83f;
            float distance=CloseUp?1.98f:3.58f;
            float aspect=camera.aspect;
            float uiWidth=Mathf.Max(1280,720*aspect);
            float offset=span*aspect*(168/uiWidth);
            var eye=new Vector3(-offset,focus,-distance);
            camera.transform.SetPositionAndRotation(root.transform.position+eye,Quaternion.identity);
            camera.fieldOfView=2*Mathf.Atan(span*.5f/distance)*Mathf.Rad2Deg;
            Model.transform.localRotation=Quaternion.Euler(0,180+turn+Mathf.Atan2(offset,distance)*Mathf.Rad2Deg,0);
            backdrop.transform.localPosition=eye+Vector3.forward*6;
            float size=span*6.03f/distance;
            backdrop.transform.localScale=new Vector3(size*aspect,size,1);
            studio.SetVector("_Studio",new Vector4(.5f+168/uiWidth,.5f-focus/span,aspect,span));
        }

        public void Dispose()
        {
            root.SetActive(false);
            Object.Destroy(root);
            Object.Destroy(studio);
            wardrobe.Dispose();
            camera.transform.SetPositionAndRotation(position,rotation);
            camera.farClipPlane=far;camera.fieldOfView=lens;
            camera.clearFlags=clear;camera.cullingMask=mask;
        }
    }

    public sealed partial class CampusTour
    {
        void OpenGallery()
        {
            if(!story.cover || story.gallery!=null)return;
            story.gallery=new StoryGallery(view,story.mask);
            story.gallery.Select(3);
        }

        void CloseGallery()
        {
            story.gallery?.Dispose();
            story.gallery=null;
        }

        void GalleryGui(float w,float h)
        {
            var gallery=story.gallery;
            var roles=StoryRoster.Roles;
            float top=(h-720)*.5f;
            RectAt(0,0,336,h,Night);
            RectAt(32,top+39,46,3,Amber);
            TextAt(32,top+50,21,Color.white,"剧情人物");
            TextAt(194,top+51,14,Ice,"←   切换   →",108,TextAnchor.MiddleRight);
            for(int i=0;i<roles.Length;i++)
            {
                float y=top+100+i*65;
                bool chosen=i==gallery.Index;
                var hit=new Rect(32,y,272,58);
                bool hover=hit.Contains(Event.current.mousePosition);
                Panel(hit,chosen?Amber:hover?new Color(.13f,.23f,.30f):new Color(.061f,.095f,.128f));
                if(story.cast)GUI.DrawTextureWithTexCoords(new Rect(38,y+4,50,50),story.cast,StoryRoster.Portrait(i));
                TextAt(106,y+14,18,chosen?Night:Color.white,roles[i].name,135);
                TextAt(249,y+14,13,chosen?Night:Pale,"0"+(i+1),39,TextAnchor.MiddleRight);
                if(MobilePad.ButtonAt(hit,GUIContent.none,GUIStyle.none) && !chosen)gallery.Select(i);
            }
            if(MenuAction(32,top+643,272,44,"返回章节","Esc")){CloseGallery();return;}
            var role=roles[gallery.Index];
            TextAt(382,top+35,14,Ice,"人物档案     /     0"+(gallery.Index+1)+"    ·    08",288);
            TextAt(380,top+71,39,Color.white,role.name,255);
            TextAt(w-325,top+35,15,Pale,"按住鼠标拖动或用 A / D 旋转",288,TextAnchor.MiddleRight);
            float center=(w+336)*.5f;
            if(MenuAction(center-236,h-76,226,44,gallery.CloseUp?"查看全身":"查看近景","空格"))gallery.Zoom();
            if(MenuAction(center+2,h-76,226,44,"动作   /   "+gallery.PoseLabel,"R"))gallery.NextMotion();
        }
    }
}
