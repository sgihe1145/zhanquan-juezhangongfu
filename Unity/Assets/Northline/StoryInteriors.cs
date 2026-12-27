using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Set=Northline.StoryRun.Set;
using Act=Northline.StoryRun.Action;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        const int Glass=0x85b5d2,Steel=0x949da2,Maple=0xb28a5c,Chalk=0xd6d4bf,Signs=0xfeeedd;
        readonly List<Mesh> staticMeshes=new List<Mesh>();
        readonly Dictionary<int,List<CombineInstance>> pieces=new Dictionary<int,List<CombineInstance>>();
        Mesh drum,ball;
        float halfWidth=4;
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> lettering=new List<Vector2>();
        readonly List<int> indices=new List<int>();

        Mesh Shape(PrimitiveType form)
        {
            var g=GameObject.CreatePrimitive(form);
            var mesh=g.GetComponent<MeshFilter>().sharedMesh;
            g.SetActive(false);Object.Destroy(g);return mesh;
        }
        void Add(Mesh shape,Vector3 p,Vector3 size,Quaternion q,int color)
        {
            if(!pieces.TryGetValue(color,out var list))pieces.Add(color,list=new List<CombineInstance>());
            list.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,q,size)});
        }
        void Part(float x,float y,float z,float w,float h,float l,int color,float yaw=0,float roll=0)
        {
            Add(cube,new Vector3(x,y,z),new Vector3(w,h,l),Quaternion.Euler(0,yaw,roll),color);
        }
        void Pipe(Vector3 a,Vector3 b,float width,int color)
        {
            var d=b-a;Add(drum,(a+b)*.5f,new Vector3(width,d.magnitude*.5f,width),Quaternion.FromToRotation(Vector3.up,d),color);
        }
        void Print(int id,Vector3 p,float width,float height,float yaw=0)
        {
            int k=vertices.Count;
            var q=Quaternion.Euler(0,yaw,0);
            float x=id<0?(-id-1)*.5f:id%4*.25f;
            float y=id<0?1:.5f-id/4*.125f;
            for(int r=0;r<2;r++)for(int c=0;c<2;c++)
            {
                vertices.Add(p+q*new Vector3((c-.5f)*width,(.5f-r)*height,0));
                lettering.Add(new Vector2(x+.004f+c*(id<0?.492f:.242f),y-.004f-r*(id<0?.492f:.117f)));
            }
            indices.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});
        }
        void Install(Mesh mesh,int color)
        {
            staticMeshes.Add(mesh);
            var g=new GameObject("Set dressing "+color.ToString("x6"));
            g.transform.SetParent(root.transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=g.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Paint(color,false);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        void Finish()
        {
            foreach(var group in pieces)
            {
                var mesh=new Mesh{name="Batched interior",indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray());
                Install(mesh,group.Key);
            }
            pieces.Clear();
            if(vertices.Count==0)return;
            var signage=new Mesh{name="Campus lettering"};
            signage.SetVertices(vertices);signage.SetUVs(0,lettering);signage.SetTriangles(indices,0);
            signage.RecalculateNormals();Install(signage,Signs);vertices.Clear();indices.Clear();lettering.Clear();
        }
        void Book(float x,float y,float z,float yaw)
        {
            int cover=random.Next(3)==0?Blue:random.Next(2)==0?Green:0x935042;
            Part(x,y,z,.197f,.021f,.265f,Paper,yaw);
            for(int k=-1;k<=1;k+=2)Part(x,y+.012f*k,z,.2f,.003f,.268f,cover,yaw);
            Part(x,y+.0145f,z,.12f,.001f,.047f,Chalk,yaw);
        }
        void Plant(float x,float z,float scale)
        {
            var g=Model("Palm",x,z,Random(-90,90));
            // The original FBX converter left a centimetre-to-metre scale on the mesh.
            // Fit measured geometry so the pot stays on the floor across importer revisions.
            if(g)
            {
                var bounds=g.GetComponentInChildren<Renderer>().bounds;
                float factor=bounds.size.y>.01f?scale*2.54f/bounds.size.y:scale*.01f;
                float sink=(bounds.min.y-g.transform.position.y)*factor;
                g.transform.localScale*=factor;
                g.transform.position-=Vector3.up*sink;
            }
            Pipe(new Vector3(x,0,z),new Vector3(x,.045f,z),.51f*scale,Ink);
        }
        void Window(float x,float z,int sign)
        {
            float inner=x-sign*.28f;
            for(int j=-1;j<=1;j+=2)
            {
                Part(inner,2.12f,z+j*1.18f,.13f,2.1f,.061f,Chalk);
                Part(inner,2.12f+j*.991f,z,.13f,.066f,2.39f,Chalk);
            }
            // Cast-iron radiators, riser, return line and brackets.
            float a=x-sign*.24f;
            for(int i=0;i<13;i++)
            {
                float t=z+(i-6)*.117f;
                Part(a,.557f,t,.161f,.635f,.085f,0xb9b5a9);
                Part(a-sign*.074f,.56f,t,.038f,.56f,.05f,Chalk);
            }
            for(int i=-1;i<=1;i+=2)
                Pipe(new Vector3(a,.55f+.26f*i,z-.98f),new Vector3(a,.55f+.26f*i,z+.94f),.057f,Steel);
            Pipe(new Vector3(a,.067f,z-.93f),new Vector3(a,3.54f,z-.93f),.047f,0xb9b5a9);
            Part(a-sign*.049f,.85f,z-.89f,.063f,.047f,.101f,0x783a34);
            if(room!=Set.Classroom)return;
            for(int i=0;i<6;i++)
            {
                float drape=z+1.04f-i*.065f;
                Part(x-sign*(.425f+i%2*.062f),2.26f,drape,.078f,2.37f,.082f,
                    i%2==0?0x4c6d82:0x7290a3,18);
            }
        }
        void Notice(float x,float z,int label)
        {
            Part(x,1.74f,z,.085f,1.18f,1.31f,Ink);
            Part(x-.05f,1.74f,z,.031f,1.12f,1.25f,Maple);
            Print(label,new Vector3(x-.069f,2.15f,z),.92f,.225f,90);
            for(int i=0;i<3;i++)
            {
                float t=z+.374f*(i-1),y=1.65f+Random(-.105f,.08f);
                Part(x-.072f,y,t,.007f,.507f,.338f,Paper);
                Part(x-.078f,y+.18f,t,.006f,.04f,.24f,Blue);
                for(int l=0;l<8;l++)Part(x-.078f,y+.108f-l*.04f,t,.006f,.008f,Random(.18f,.27f),Metal);
            }
        }
        void Trim(float w,float len)
        {
            halfWidth=w;
            for(float x=-w+.48f;x<w;x+=.6f)Part(x,3.548f,len*.5f,.016f,.026f,len,0x777c7a);
            for(float z=.3f;z<len;z+=.6f)Part(0,3.548f,z,w*2,.026f,.016f,0x777c7a);
            for(int side=-1;side<=1;side+=2)
            {
                if(room==Set.Stairs && side==1)continue;
                Part(side*(w-.064f),3.42f,len*.5f,.26f,.22f,len,Chalk);
                for(float z=1.5f;z<len-.35f;z+=3)
                {
                    if(side<0||room==Set.Bridge)Window(w*side,z,side);
                    else
                    {
                        for(int k=-1;k<=1;k+=2)
                        {
                            Part(w-.232f,1.165f,z+k*.656f,.098f,2.34f,.078f,0x49372d);
                            Part(w-.243f,.571f,z+k*.25f,.031f,.75f,.43f,0x43342d);
                        }
                        Part(w-.23f,2.34f,z,.091f,.085f,1.395f,Wood);
                        Part(w-.28f,1,z-.424f,.037f,.24f,.08f,Steel);
                        Print(room==Set.Office?4:room==Set.Lab?3:0,new Vector3(w-.275f,2.59f,z),.76f,.187f,90);
                        if(z+1.57f<len-.6f)Notice(w-.15f,z+1.48f,room==Set.Lab?9:10);
                    }
                }
            }
            for(int k=-1;k<=1;k+=2)
            {
                Part(.49f*k,1.18f,len-.23f,.944f,2.34f,.073f,0x493f3b);
                Part(.49f*k,1.68f,len-.277f,.654f,.81f,.018f,0x788988);
                Part(.121f*k,1.04f,len-.337f,.034f,.393f,.069f,Steel);
                Part(k*1.02f,1.2f,len-.251f,.082f,2.42f,.122f,Steel);
            }
            Print(room==Set.Bridge?3:room==Set.Lab?4:6,new Vector3(0,2.87f,len-.23f),.87f,.215f);
            if(room==Set.Bridge)
            {
                Plant(1.43f,21.85f,.68f);
                Plant(-1.46f,10.64f,.55f);
                for(int i=0;i<6;i++)Book(Random(-1.15f,.1f),.025f+i*.002f,Random(11.4f,13.51f),i*33);
            }
            if(room==Set.Office)Plant(3.34f,9,.73f);
        }
        void Desks()
        {
            for(int side=-1;side<=1;side+=2)
            {
                float cx=side*2.55f;
                Print(side<0?-1:-2,new Vector3(cx,1.95f,11.689f),2.672f,1.417f);
                for(int k=-1;k<=1;k+=2)
                {
                    Part(cx,1.95f+.73f*k,11.71f,2.76f,.042f,.078f,Steel);
                    Part(cx+1.36f*k,1.95f,11.71f,.045f,1.49f,.081f,Steel);
                }
                Part(cx,1.18f,11.624f,2.78f,.034f,.239f,Maple);
                for(int i=0;i<5;i++)Part(cx+Random(-1,1),1.206f,11.59f,.072f,.014f,.018f,i==0?Amber:Chalk,i*19);
                for(int i=0;i<5;i++)for(int j=0;j<2;j++)
                {
                    float x=side*(1.97f+1.35f*j),z=1.5f+i*1.99f;
                    if((i+j)%3==0)
                    {
                        Book(x,.027f,z-.45f,28);
                        Part(x+.33f,.18f,z+.32f,.42f,.081f,.39f,Maple,26,28);
                        continue;
                    }
                    Book(x,.81f,z-.12f,Random(-38,38));
                    for(int e=-1;e<=1;e+=2)
                    {
                        Part(x+e*.172f,.227f,z-.69f,.028f,.455f,.032f,Metal);
                        Part(x+e*.172f,.442f,z-.986f,.028f,.865f,.032f,Metal);
                    }
                    Part(x,.451f,z-.812f,.435f,.047f,.37f,Maple);
                    Part(x,.796f,z-.985f,.43f,.16f,.035f,Maple);
                }
            }
            for(int i=0;i<14;i++)Book(Random(-1.85f,1.91f),.028f,Random(1f,10.6f),i*36);
            for(int i=0;i<6;i++)
            {
                float z=1.075f+i*1.68f;
                Part(-2.45f,3.41f,z,1.24f,.09f,.42f,Steel);
                for(int k=-1;k<=1;k+=2)Part(-2.45f,3.35f,z+k*.114f,1.19f,.04f,.045f,Chalk);
            }
            // A torn-away strip of the suspended ceiling.
            for(int i=0;i<3;i++)
            {
                float z=4.1f+i*.63f;
                Part(1.6f,3.1f+i*.08f,z,1.14f,.029f,.583f,0x968f81,0,32-i*7);
            }
        }
        void Equipment()
        {
            Print(1,new Vector3(2.77f,2.9f,11.55f),1.09f,.268f,90);
            Print(2,new Vector3(-2.48f,2.82f,6.7f),.85f,.21f,-90);
            for(int s=-1;s<=1;s+=2)
            {
                float z=11.55f+s*1.79f;
                for(int i=0;i<3;i++)
                {
                    float x=3.52f+i*.597f;
                    Add(ball,new Vector3(x,1.34f,z),Vector3.one*.245f,Quaternion.identity,0xa85223);
                    Part(x,1.34f,z-s*.117f,.013f,.16f,.013f,Ink);
                }
                for(int i=0;i<5;i++)Part(4.2f,.127f+i*.2f,z-s*.324f,2.05f,.017f,.021f,Steel);
                for(int i=-1;i<=1;i+=2)Part(4.2f+i*1.1f,1.01f,z-s*.32f,.048f,2.01f,.057f,Metal);
            }
            for(int i=0;i<5;i++)Part(-1.39f,.066f+.143f*i,12.2f+i*.315f,1.27f,.143f,.363f,0x777572,0,4*i);
            for(int i=0;i<24;i++)
            {
                float x=Random(-1.5f,1.52f);
                Part(x,.1f,Random(12.4f,13.7f),Random(.12f,.47f),.15f,.26f,i%2==0?Tile:Wall,i*24,i*43);
            }
        }
        void WetLab()
        {
            for(int i=0;i<5;i++)for(int s=-1;s<=1;s+=2)
            {
                float x=s*2.63f,z=2.3f+i*2.5f;
                for(int k=-1;k<=1;k+=2)
                {
                    Part(x+k*.527f,.47f,z-.632f,1.018f,.787f,.033f,0x406662);
                    Part(x+k*.14f,.64f,z-.678f,.027f,.201f,.055f,Steel);
                }
                Part(x+s*.571f,1.023f,z-.19f,.624f,.02f,.463f,Steel);
                Part(x+s*.571f,1.037f,z-.19f,.572f,.017f,.398f,0x212d34);
                Part(x-s*.517f,1.116f,z-.35f,.49f,.044f,.164f,Maple);
                for(int k=0;k<5;k++)
                {
                    float u=x-s*.517f+(k-2)*.084f;
                    Pipe(new Vector3(u,1.04f,z-.35f),new Vector3(u,1.25f,z-.35f),.04f,k%2==0?0x7faab9:Steel);
                }
                Pipe(new Vector3(x,.08f,z-1.103f),new Vector3(x,.61f,z-1.103f),.065f,Steel);
                Pipe(new Vector3(x,.606f,z-1.103f),new Vector3(x,.665f,z-1.103f),.427f,Wood);
            }
        }
        void Files()
        {
            for(int k=0;k<3;k++)
            {
                float x=k==1?2.55f:-2.53f,z=3.84f+3.06f*k;
                Part(x,.813f,z,1.76f,.089f,.827f,Maple);
                for(int side=-1;side<=1;side+=2)Part(x+side*.737f,.4f,z,.12f,.782f,.725f,Wood);
                Part(x,1.23f,z,.762f,.466f,.087f,Ink);
                Part(x,1.23f,z-.052f,.717f,.427f,.015f,0x364857);
                Part(x,.977f,z,.052f,.288f,.087f,Metal);
                Part(x,.869f,z-.2f,.447f,.021f,.144f,Ink);
                for(int j=0;j<6;j++) Book(x+.602f,.87f+j*.027f,z-.14f,Random(-17,17));
            }
        }
        void Motor()
        {
            for(int k=-1;k<=1;k+=2)
            {
                Part(k*.596f,1.42f,44.825f,1.14f,1.69f,.091f,0x35414a);
                Part(k*.595f,1.69f,44.764f,.93f,.667f,.061f,0x14232d);
                Part(k*.591f,1.69f,44.719f,.897f,.623f,.038f,0x3c515c);
                Part(k*.19f,1.17f,44.726f,.211f,.067f,.067f,Ink);
                Part(k*1.092f,.925f,44.731f,.132f,.357f,.055f,0xa32523);
                Part(k*1.08f,.826f,44.67f,.101f,.07f,.05f,Amber);
                Pipe(new Vector3(k*.91f,.419f,45.61f),new Vector3(k*1.184f,.419f,45.61f),.825f,Ink);
            }
            Part(0,.46f,44.66f,2.52f,.156f,.257f,Ink);
            Part(0,2.375f,45.44f,2.36f,.09f,1.44f,Steel);
            for(int i=0;i<11;i++)Part(-2.42f+i*.304f,.464f,25.946f,.29f,.87f,.058f,0x797775);
            for(int i=0;i<45;i++)
            {
                float x=Random(-2.5f,.71f),z=Random(26,26.78f);
                Add(ball,new Vector3(x,Random(.977f,1.15f),z),new Vector3(.31f,Random(.21f,.497f),.28f),Quaternion.Euler(24,i*19,21),i%2==0?0x38492c:0x617241);
            }
        }
        void Decorate(Set s)
        {
            BuildPerformers(s);
            switch(s)
            {
                case Set.Classroom:Desks();break;
                case Set.Stairs:Equipment();break;
                case Set.Lab:WetLab();break;
                case Set.Office:Files();break;
                case Set.Yard:Motor();break;
            }
            Finish();
            ShadeSet(s,StoryRun.Length(room));
        }
        void ShadeSet(Set s,float length)
        {
            var panorama=Resources.Load<Texture2D>("WinterSky1");
            var tile=Resources.Load<Texture2D>("tile_diff");
            var grime=Resources.Load<Texture2D>("dirty_concrete_diff");
            var signs=Resources.Load<Texture2D>("StorySigns");
            foreach(var pair in palette)
            {
                int key=pair.Key&0xffffff;
                float kind=key==Glass?1:key==Tile && pair.Key==Tile?2:key==Maple||key==Wood?3:key==Signs?4:0;
                var mat=pair.Value;
                mat.SetVector("_Room",new Vector4(halfWidth,kind,length,(s==Set.Yard || s==Set.Track || s==Set.Vault)?1:0));
                mat.SetTexture("_Vista",panorama);
                mat.SetTexture("_SurfaceTex",kind==2?tile:grime);
                if(kind==4)mat.SetTexture("_ClothMap",signs);
            }
            if(s!=Set.Yard && s!=Set.Track)
            {
                var g=new GameObject("Window bounce");g.transform.SetParent(root.transform,false);
                fill=g.AddComponent<UnityEngine.Light>();fill.type=LightType.Point;fill.range=7;fill.intensity=2.3f;
                fill.shadows=LightShadows.None;fill.color=new Color(1,.846f,.69f);
            }
        }
        UnityEngine.Light fill;
        void UpdateSet(StoryRun r,float time,float dt)
        {
            MovePerformers(r,time,dt);
            if(fill)fill.transform.localPosition=new Vector3(-1.52f,2.46f,r.Z+.55f);
            if(companion)
            {
                var p=companion.transform.localPosition;
                Paint(Tile,false).SetVector("_Contact",new Vector4(p.x,p.z,companion.activeSelf?1:0,0));
            }
        }
    }
}
