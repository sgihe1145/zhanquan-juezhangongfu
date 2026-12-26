using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Northline
{
    // The static set is authored in local metres. Shared materials use an offline
    // visibility atlas. Updating six contact shadows doesn't require another camera.
    sealed class HallArt
    {
        readonly GameObject root;
        readonly DefusalSurface campus;
        readonly List<Material> paint=new List<Material>();
        readonly Transform beacon;
        readonly AudioSource score;
        int shots;
        float duck;
        readonly Material shell,indicator;
        readonly Vector4[] feet=new Vector4[6];
        public HallArt()
        {
            root=Object.Instantiate(Resources.Load<GameObject>("AutumnYard"));
            root.name="Second courtyard | shelter";
            root.transform.position=DefusalHall.At(0,0,0);
            Material standard=new Material(Resources.Load<Shader>("RelayHall"));
            paint.Add(standard);
            string[] slots={"_LightField","_Type","_Dirt","_Crack","_Stone","_Brick","_Rust","_Peel","_Grain"};
            string[] sources={"YardLight","YardType","dirty_concrete_diff","Yard5_diff","Yard4_diff",
                "painted_worn_brick_diff","rusty_painted_metal_diff","peeling_painted_wall_diff","Yard4_nor_gl"};
            for(int i=0;i<slots.Length;i++)
            {
                var texture=Resources.Load<Texture2D>(sources[i]);
                if(!texture)throw new System.IO.InvalidDataException("Missing yard material "+sources[i]);
                standard.SetTexture(slots[i],texture);
            }
            int scanned=0;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material material=standard;
                if(renderer.name.StartsWith("Salvage",System.StringComparison.Ordinal))
                {
                    var id=renderer.name.Substring(7,1);
                    material=new Material(standard);paint.Add(material);scanned++;
                    material.SetTexture("_Scan",Resources.Load<Texture2D>("Yard"+id+"_diff"));
                    material.SetTexture("_ARM",Resources.Load<Texture2D>("Yard"+id+"_arm"));
                    material.SetTexture("_Detail",Resources.Load<Texture2D>("Yard"+id+"_nor_gl"));
                }
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            if(scanned!=4)throw new System.IO.InvalidDataException("Yard prop groups "+scanned);
            beacon=new GameObject("Objective").transform;
            beacon.SetParent(root.transform,false);
            shell=new Material(standard);indicator=new Material(standard);
            shell.SetColor("_Case",new Color(.12f,.14f,.125f,1));
            indicator.SetColor("_Case",new Color(1,.29f,.03f,1));
            Part(.56f,.24f,.39f,0,.12f,0,shell);
            Part(.16f,.03f,.1f,0,.24f,0,indicator);
            for(int s=-1;s<=1;s+=2)Part(.03f,.263f,.411f,.19f*s,.13f,0,shell);
            campus=GameObject.Find("旧城校区").GetComponent<DefusalSurface>();
            if(!campus)throw new System.IO.InvalidDataException("Regenerate WinterCourt with CampusBuilder.Generate");
            campus.Enter(Resources.Load<Texture2D>("YardShade"));
            score=root.AddComponent<AudioSource>();
            score.clip=Resources.Load<AudioClip>("October");
            if(!score.clip)throw new System.IO.InvalidDataException("Missing October soundtrack");
            score.loop=true;score.spatialBlend=0;score.volume=0;score.priority=150;
            score.Play();
        }
        void Part(float w,float h,float d,float x,float y,float z,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(beacon,false);
            part.transform.localPosition=new Vector3(x,y,z);
            part.transform.localScale=new Vector3(w,h,d);
            part.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        public void Update(MatchState s)
        {
            foreach(var p in s.players)
                feet[p.slot]=new Vector4(p.position.x-DefusalHall.Origin,p.position.y,p.position.z,p.Up?1:0);
            foreach(var mat in paint)mat.SetVectorArray("_Feet",feet);
            var r=s.mission;
            // A single continuous motif, with a quick dip for shots and a slow release.
            int total=0;
            foreach(var p in s.players)total+=p.shots;
            float dt=Time.unscaledDeltaTime;
            duck=total!=shots?1.1f:Mathf.Max(0,duck-dt);
            shots=total;
            float level=r.phase==DefusalRound.Phase.Buy || r.phase==DefusalRound.Phase.Result?.34f:
                r.phase==DefusalRound.Phase.Armed || r.left<=20?.16f:.092f;
            if(duck>0 || r.worker>=0)level=.038f;
            score.volume=Mathf.MoveTowards(score.volume,level,dt*(score.volume>level?1.65f:.18f));
            bool show=r.carrier<0 && (r.phase==DefusalRound.Phase.Live || r.phase==DefusalRound.Phase.Armed);
            if(show!=beacon.gameObject.activeSelf)beacon.gameObject.SetActive(show);
            if(show)beacon.position=r.device;
        }
        public void Dispose()
        {
            root.SetActive(false);Object.Destroy(root);
            if(campus)campus.Leave();
            foreach(var m in paint)Object.Destroy(m);
            Object.Destroy(shell);Object.Destroy(indicator);
        }
    }
}
