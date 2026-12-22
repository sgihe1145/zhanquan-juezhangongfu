using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Northline
{
    // One reusable triangle stream for impacts, pressure waves, billows and ballistic sparks.
    internal sealed class ImpactCloud : IDisposable
    {
        const int Max=640;
        float remaining;
        enum Kind { Flame, Smoke, Dust, Wave, Flash, Spark, Stain }
        struct Puff
        {
            public Kind kind;
            public Vector3 origin, velocity;
            public float age, life, radius, seed, alpha;
        }
        readonly Puff[] pool=new Puff[Max];
        readonly List<Vector3> vertices=new List<Vector3>(Max*4);
        readonly List<Vector4> tex=new List<Vector4>(Max*4);
        readonly List<Vector2> modes=new List<Vector2>(Max*4);
        readonly List<int> indices=new List<int>(Max*6);
        readonly System.Random random=new System.Random(961);
        readonly Transform camera;
        readonly Material material;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Texture2D noise;
        readonly Light[] lights=new Light[3];
        readonly float[] clocks={2,2,2};
        int next,lightIndex;
        readonly float floorY;

        static Texture2D Turbulence()
        {
            const int n=256;
            var data=new float[n*n];
            var pixels=new Color32[n*n];
            var rng=new System.Random(15);
            float gain=.67f;
            for(int size=8;size<=256;size*=2,gain*=.54f)
            {
                var field=new float[size*size];
                for(int k=0;k<field.Length;k++) field[k]=(float)rng.NextDouble()-.5f;
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    float u=(float)x*size/n,v=(float)y*size/n;
                    int a=(int)u,b=(int)v,c=(a+1)%size,d=(b+1)%size;
                    float sx=Mathf.SmoothStep(0,1,u-a),sy=Mathf.SmoothStep(0,1,v-b);
                    data[y*n+x]+=gain*Mathf.Lerp(Mathf.Lerp(field[b*size+a],field[b*size+c],sx),
                        Mathf.Lerp(field[d*size+a],field[d*size+c],sx),sy);
                }
            }
            for(int i=0;i<data.Length;i++) pixels[i]=new Color32((byte)(255*Mathf.Clamp01(.5f+data[i])),0,0,255);
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
            texture.SetPixels32(pixels);texture.Apply(true,true);
            return texture;
        }

        public ImpactCloud(Transform parent,Camera view,float floorY=0)
        {
            this.floorY=floorY;
            camera=view.transform;
            noise=Turbulence();
            material=new Material(Resources.Load<Shader>("Plume")){mainTexture=noise};
            var go=new GameObject("Impact cloud");
            go.transform.SetParent(parent,false);
            // Particle vertices are world space in Plume. Keep Unity bounds in that
            // same space when the story stage lives high above the match scene.
            if(floorY!=0)go.transform.position=Vector3.zero;
            mesh=new Mesh{name="Transient debris"};mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.enabled=false;
            for(int i=0;i<lights.Length;i++)
            {
                var l=lights[i]=new GameObject("Blast light").AddComponent<Light>();
                l.transform.SetParent(parent,false);l.type=LightType.Point;l.range=13;l.enabled=false;
            }
        }
        float R(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        void Spawn(Kind kind,Vector3 p,Vector3 v,float size,float life,float delay=0,float alpha=1)
        {
            remaining=Mathf.Max(remaining,life+delay);
            pool[next]=new Puff{kind=kind,origin=p,velocity=v,radius=size,life=life,age=-delay,seed=R(.02f,7),alpha=alpha};
            next=(next+1)%Max;
        }
        // A persistent story fire reuses the impact pool. No collision or match events.
        public void Smoulder(Vector3 p,float width,float age=0)
        {
            Vector3 drift=new Vector3(R(-.5f,.78f),R(1.01f,2.19f),R(-.49f,.49f));
            Spawn(Kind.Smoke,p,drift*width,width*R(.91f,1.49f),4.15f,-age,.86f);
            if(age<.9f)Spawn(Kind.Flame,p+Vector3.up*.24f*width,drift*.61f*width,
                width*R(.57f,1.023f),1.38f,-age,.88f);
        }
        public void Strike(Vector3 p,Vector3 normal)
        {
            p+=normal*.036f;
            for(int j=0;j<4;j++)
            {
                var speed=normal*R(1,4)+new Vector3(R(-2,2),R(0,2),R(-2,2));
                Spawn(Kind.Spark,p,speed,.013f,R(.07f,.17f));
            }
            Spawn(Kind.Dust,p,normal*.34f+Vector3.up*.24f,.28f,.38f,0,.75f);
        }

        public void Detonate(Vector3 p)
        {
            bool full=NorthlineQuality.Mode>0;
            Vector3 floor=new Vector3(p.x,floorY+.047f,p.z);
            if(p.y<floorY+1.6f)
            {
                Spawn(Kind.Stain,floor,Vector3.zero,2.04f,5,0,.77f);
                Spawn(Kind.Wave,floor,Vector3.zero,6.9f,1.04f,.01f,.78f);
                for(int j=0;j<(full?12:7);j++)
                {
                    var v=Quaternion.Euler(0,137.5f*j,0)*Vector3.forward*R(1.4f,4.65f);
                    Spawn(Kind.Dust,floor,v,R(1.45f,2.48f),R(1.46f,2.23f),R(.02f,.08f),.74f);
                }
            }
            for(int j=0;j<(full?10:6);j++)
            {
                var v=Quaternion.Euler(0,j*137.5f,0)*Vector3.forward;
                Spawn(Kind.Flame,p,v*R(.2f,1.36f)+Vector3.up*R(.28f,1.68f),R(1.22f,1.89f),R(.96f,1.56f),R(0,.057f));
                if(j%3!=2) Spawn(Kind.Smoke,p,v*R(.3f,1.36f)+Vector3.up*R(.23f,1.86f),R(1.53f,2.39f),R(2.44f,3.85f),R(.09f,.32f),.88f);
                var jet=(v+Vector3.up*R(.26f,1.61f)).normalized*R(2.7f,4.74f);
                for(int k=1;k<4;k++) Spawn(Kind.Smoke,p,jet*k*.32f,.43f+.09f*k,R(.35f,.75f),.018f*k,.62f);
            }
            Spawn(Kind.Flash,p+Vector3.up*.51f,Vector3.zero,3.5f,.136f);
            for(int j=0;j<(full?100:49);j++)
            {
                var v=new Vector3(R(-1,1),R(.1f,1.48f),R(-1,1)).normalized;
                Spawn(Kind.Spark,p+Vector3.up*.17f,v*R(4,23),R(.009f,.031f),R(.26f,1.21f),R(0,.11f));
            }
            var light=lights[lightIndex];clocks[lightIndex]=0;lightIndex=(lightIndex+1)%lights.Length;
            light.transform.position=p+Vector3.up*.9f;light.enabled=true;
        }
        void Quad(Vector3 center,Vector3 x,Vector3 y, Puff f,float t)
        {
            int index=vertices.Count;
            vertices.Add(center-x-y);vertices.Add(center+x-y);vertices.Add(center+x+y);vertices.Add(center-x+y);
            tex.Add(new Vector4(-1,-1,t,f.seed));tex.Add(new Vector4(1,-1,t,f.seed));
            tex.Add(new Vector4(1,1,t,f.seed));tex.Add(new Vector4(-1,1,t,f.seed));
            var mode=new Vector2((int)f.kind,f.alpha);
            for(int i=0;i<4;i++) modes.Add(mode);
            indices.Add(index);indices.Add(index+2);indices.Add(index+1);
            indices.Add(index);indices.Add(index+3);indices.Add(index+2);
        }

        public void Update(float dt)
        {
            for(int j=0;j<lights.Length;j++)
            {
                var l=lights[j];if(!l.enabled) continue;
                float a=clocks[j];
                l.color=Color.Lerp(new Color(1,.77f,.47f),new Color(1,.29f,.065f),1-Mathf.Exp(-a*12));
                l.intensity=29*Mathf.Exp(-a*24)+10*Mathf.Exp(-a*5);
                clocks[j]+=dt;l.enabled=a<.91f;
            }
            if(remaining<=0){if(renderer.enabled)renderer.enabled=false;return;}
            remaining-=dt;
            vertices.Clear();tex.Clear();modes.Clear();indices.Clear();
            var right=camera.right;var up=camera.up;
            for(int j=0;j<Max;j++)
            {
                ref var f=ref pool[(next+j)%Max];
                if(f.age>=f.life) continue;
                float a=f.age;f.age+=dt;
                if(a<0) continue;
                float t=a/f.life;
                Vector3 pos=f.origin,v=f.velocity,x=right,y=up;
                float size=f.radius;
                switch(f.kind)
                {
                    case Kind.Wave: case Kind.Stain: x=Vector3.right;y=Vector3.forward;break;
                    case Kind.Flash: size*=.48f+.93f*Mathf.Sqrt(t);break;
                    case Kind.Spark:
                        float drag=Mathf.Exp(-a*2.16f);
                        pos+=v*((1-drag)/2.16f)+Vector3.down*6*a*a;
                        if(pos.y<floorY+.02f) continue;
                        var trail=v*drag-Vector3.up*12*a;
                        y=Vector3.ProjectOnPlane(trail,camera.forward);
                        x=Vector3.Cross(y,camera.forward).normalized;
                        y=y.normalized*Mathf.Clamp(y.magnitude*.55f,1,12);
                        break;
                    case Kind.Dust:
                        float wave=1-Mathf.Exp(-a*6.6f);
                        pos+=v*wave+Vector3.up*(.12f+.38f*Mathf.Sin(t*Mathf.PI));
                        size*=.26f+.72f*wave+t*.34f;
                        y*=f.radius>.5f?.22f+.22f*t:.85f;
                        break;
                    default:
                        bool hot=f.kind==Kind.Flame;
                        float growth=1-Mathf.Exp(-a*(hot?11.2f:f.life<1?8:4.1f));
                        pos+=v*growth+Vector3.up*(.18f+a*(hot?1.06f:.23f+.59f*v.y))+new Vector3(.22f,0,-.056f)*a*a;
                        size*=.22f+.8f*growth+t*(hot?.17f:.65f);
                        break;
                }
                Quad(pos,x*size,y*size,f,t);
            }
            renderer.enabled=vertices.Count>0;
            if(!renderer.enabled) return;
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,tex);mesh.SetUVs(1,modes);
            mesh.SetTriangles(indices,0,true);
        }
        public void Dispose(){Object.Destroy(mesh);Object.Destroy(material);Object.Destroy(noise);}
    }
}
