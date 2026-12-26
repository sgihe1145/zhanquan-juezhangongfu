using System;
using System.Collections.Generic;
using UnityEngine;

namespace Northline
{
    // Offset the district visuals for one match, leaving the original colliders in place.
    public sealed class DefusalHall : IDisposable
    {
        public const int Origin=600;
        public static Vector3 At(float x,float y,float z)=>new Vector3(Origin+x,y,z);
        public static float Ramp(float z)=>Mathf.Clamp((Mathf.Abs(z)-22)*6/14,-6,0);
        public static bool Below(Vector3 v)=>v.y< -3;
        public struct Block
        {
            public Vector3 pos,size;
            public float tilt;
            public int finish;
        }
        // 0 floor, 1 concrete, 2 ramp, 3 service floor, 4 bulkhead, 5 cases, 6 gallery.
        public static readonly int[] Shafts={-12,23};
        static bool InShaft(float x)=>Mathf.Abs(x-Shafts[0])<=2 || Mathf.Abs(x-Shafts[1])<=2;
        public static readonly List<Block> Parts=Plan();
        static List<Block> Plan()
        {
            var parts=new List<Block>();
            Action<int,float,float,float,float,float,float> box=(m,x,y,z,w,h,d)=>
                parts.Add(new Block{pos=At(x,y,z),size=new Vector3(w,h,d),finish=m});
            // The sports surface is the district mesh. The walkable slab is split
            // around all four portals, which also drive the editor's mesh cuts.
            box(0,-24.5f,-.25f,0,19,.5f,56);
            box(0,5.5f,-.25f,0,29,.5f,56);
            box(0,28,-.25f,0,4,.5f,56);
            foreach(int cx in Shafts)box(0,cx,-.25f,0,6,.5f,16);
            box(3,3,-6.26f,0,48,.52f,16);
            box(1,-31,4,0,6,8,14);
            box(5,-21.75f,.98f,0,1.35f,1.96f,3.2f);
            // District sports fixtures: table, uprights and crossbar.
            box(5,3,.52f,-14.5f,2.74f,1.04f,1.52f);
            foreach(float z in new[]{-13.1f,4.45f})
            {
                box(5,6.4f,1.8f,z,.28f,3.6f,.28f);
                box(5,6.4f,.145f,z+(z<0?-.45f:.45f),1,.29f,1.55f);
                box(5,6.4f,3.4f,z+(z<0?1.8f:-1.8f),1.82f,1.07f,.1f);
            }
            foreach(float x in new[]{4.9f,7.9f})box(5,x,1,-14.3f,.11f,2,.11f);
            box(5,6.4f,2,-14.3f,3,.11f,.11f);
            box(5,19,1.8f,27.7f,.22f,3.6f,.22f);
            box(4,22.5f,-4.76f,0,5.53f,2.48f,1.34f);
            box(4,17,-1.43f,0,.83f,1.84f,6.32f);
            foreach(int dir in new[]{-1,1})
            {
                box(1,-2+32.17f*dir,1.26f,0,.34f,2.52f,56.4f);
                box(1,-2,1.26f,28.17f*dir,64,2.52f,.34f);
                box(4,3+24.25f*dir,-3,0,.5f,6,16);
                box(4,5.5f,-3.1f,8.25f*dir,29,6,.5f);
                box(4,-18,-3.1f,8.25f*dir,6,6,.5f);
                box(4,26.5f,-3.1f,8.25f*dir,1,6,.5f);
                box(4,17,-3.25f,5.58f*dir,.64f,5.5f,4.84f);
                foreach(int cx in Shafts)
                {
                    box(0,cx,-.25f,25*dir,6,.5f,6);
                    foreach(float dx in new[]{-3.18f,3.18f})
                        box(4,cx+dx,-2.45f,15*dir,.36f,7.3f,14);
                    box(4,cx,-.56f,7.8f*dir,6.7f,3.52f,.4f);
                    float angle=-dir*Mathf.Atan2(6,14)*Mathf.Rad2Deg;
                    var rotation=Quaternion.Euler(angle,0,0);
                    parts.Add(new Block{pos=At(cx,-3,15*dir)-rotation*Vector3.up*.2f,
                        tilt=angle,size=new Vector3(6,.4f,Mathf.Sqrt(232)),finish=2});
                }
                box(5,-27.8f,.545f,5*dir,.68f,1.09f,2.6f);
                box(5,-28.43f,.585f,21*dir,3.48f,1.17f,.72f);
                box(5,-22,.67f,20*dir,3,1.35f,.6f);
                box(5,-25,1.12f,5*dir,1.56f,2.24f,2);
                box(1,0,1.8f,19*dir,8,3.6f,1);
                box(5,-24,1.1f,12*dir,3,2.2f,4);
                box(5,-24,.46f,14.24f*dir,1.48f,.92f,.62f);
                box(5,2.7f,-5.54f,7*dir,.62f,.92f,1.98f);
                box(5,-2.05f*dir,.27f,19.76f*dir,2,.54f,.52f);
                box(4,-6.36f,-4.11f,7.77f*dir,4,3.78f,.44f);
                box(5,16,.65f,9*dir,3,1.3f,2);
                box(1,1.1f,1.64f,6*dir,1.2f,3.28f,7);
                box(5,-4,.73f,14*dir,3,1.46f,2);
                box(5,-18,1,3.8f*dir,2,2,3);
                box(5,11,.57f,17*dir,3.2f,1.14f,1);
                box(5,17.65f,1.15f,13*dir,3,2.3f,1.1f);
                box(5,-17.5f,.62f,17*dir,2,1.24f,1);
                box(5,9,.62f,6*dir,2,1.24f,1);
                box(5,-2,-5.2f,4.8f*dir,3,1.6f,2.2f);
                box(4,4,-3.25f,4*dir,1.2f,5.5f,1.2f);
                box(5,12,-5,3*dir,3,2,2);
            }
            box(5,16,1.17f,0,2,2.34f,3);
            box(5,5,.7f,0,2,1.4f,2);
            // The breach under the broken lintel is open to both players and bots.
            box(1,-5.4f,1.55f,0,2.2f,3.1f,1);
            box(1,-.6f,1.55f,0,2.2f,3.1f,1);
            box(1,-3,2.93f,0,2.6f,.34f,1);
            box(4,-13,-4.45f,0,4,3.1f,1.5f);
            return parts;
        }
        readonly GameObject root;
        public DefusalHall()
        {
            root=new GameObject("Relay hall | physics");
            foreach(var b in Parts)
            {
                var go=new GameObject("Panel");
                go.transform.SetParent(root.transform,false);
                go.transform.SetPositionAndRotation(b.pos,Quaternion.Euler(b.tilt,0,0));
                go.AddComponent<BoxCollider>().size=b.size;
            }
            Physics.SyncTransforms();
        }
        public void Dispose()
        {
            root.SetActive(false);
            if(Application.isPlaying)UnityEngine.Object.Destroy(root);else UnityEngine.Object.DestroyImmediate(root);
        }

        // Separate cells for the same X,Z at different elevations. The four slopes are the
        // only layer transitions. Solid footprints come from the same table as physics.
        const int Width=65, Layer=Width*57, Count=Layer*2;
        readonly Vector3[] point=new Vector3[Count];
        readonly bool[] free=new bool[Count];
        readonly int[] queue=new int[Count],goals=new int[7];
        readonly int[][] dist=new int[7][];
        static readonly int[] Steps={1,-1,Width,-Width};
        static int Key(int x,int z,int layer)=>x+34+(z+28)*Width+layer*Layer;
        public void BuildPaths()
        {
            for(int floor=0;floor<2;floor++)for(int z=-27;z<=27;z++)for(int x=-33;x<=29;x++)
            {
                bool shaft=InShaft(x) && Math.Abs(z)>=8 && Math.Abs(z)<22;
                if(floor==0 && shaft || floor==1 && !shaft && (Math.Abs(z)>=8 || x< -20 || x>26))continue;
                int key=Key(x,z,floor);
                var pos=point[key]=At(x,floor==0?0:shaft?Ramp(z):-6,z);
                bool ok=true;
                foreach(var b in Parts)
                {
                    if(b.finish==2 || b.pos.y+b.size.y*.5f<=pos.y+.05f ||
                       b.pos.y-b.size.y*.5f>=pos.y+1.9f)continue;
                    if(Mathf.Abs(b.pos.x-pos.x)<b.size.x*.5f+.49f &&
                       Mathf.Abs(b.pos.z-z)<b.size.z*.5f+.49f){ok=false;break;}
                }
                free[key]=ok;
            }
        }
        int Cell(Vector3 p)
        {
            int x=Mathf.Clamp(Mathf.RoundToInt(p.x-Origin),-33,29),z=Mathf.Clamp(Mathf.RoundToInt(p.z),-27,27);
            float best=1e6f;int result=-1;
            for(int layer=0;layer<2;layer++)
                for(int i=Math.Max(-33,x-3);i<=Math.Min(29,x+3);i++)
                    for(int j=Math.Max(-27,z-3);j<=Math.Min(27,z+3);j++)
                    {
                        int key=Key(i,j,layer);
                        if(!free[key])continue;
                        float d=(point[key]-p).sqrMagnitude;
                        if(d<best){result=key;best=d;}
                    }
            return result;
        }
        // Each ramp joins the upper walkway at |z|=22. Cross the seam in one step.
        int Neighbour(int k,int n)
        {
            var pos=point[k];
            int next=k+Steps[n];
            if(InShaft(pos.x-Origin))
            {
                if(k<Layer && Math.Abs(pos.z)==22 && Steps[n]==-Math.Sign(pos.z)*Width)next+=Layer;
                else if(k>=Layer && Math.Abs(pos.z)==21 && Steps[n]==Math.Sign(pos.z)*Width)next-=Layer;
            }
            return next;
        }
        int Field(int slot,Vector3 target)
        {
            int goal=Cell(target);
            if(goal<0)return -1;
            if(dist[slot]!=null && goals[slot]==goal)return goal;
            goals[slot]=goal;
            var values=dist[slot]??(dist[slot]=new int[Count]);
            Array.Clear(values,0,Count);values[goal]=1;
            int start=0,end=1;queue[0]=goal;
            while(start<end)
            {
                int at=queue[start++];
                for(int i=0;i<4;i++)
                {
                    int next=Neighbour(at,i);
                    if(!free[next] || values[next]!=0 || Mathf.Abs(point[next].y-point[at].y)>.55f)continue;
                    values[next]=values[at]+1;queue[end++]=next;
                }
            }
            return goal;
        }
        public int Distance(int slot,Vector3 from,Vector3 to)
        {
            int k=Cell(from);return k<0 || Field(slot,to)<0?0:dist[slot][k];
        }
        public Vector3 Recenter(Vector3 position)
        {
            int k=Cell(position);
            return k<0?position:point[k];
        }
        public Vector3 Toward(int slot,Vector3 from,Vector3 to)
        {
            int k=Cell(from),goal=Field(slot,to);
            if(k<0 || goal<0 || dist[slot][k]==0)return from;
            Vector3 best=point[k];
            for(int step=0;step<5 && k!=goal;step++)
            {
                int pick=k;
                for(int i=0;i<4;i++)
                {
                    int next=Neighbour(k,(i+slot)%4);
                    if(free[next] && dist[slot][next]>0 && dist[slot][next]<dist[slot][pick] &&
                       Mathf.Abs(point[k].y-point[next].y)<.55f)pick=next;
                }
                if(pick==k)break;
                var d=point[pick]-from;d.y=0;
                if(step>0 && Physics.SphereCast(from+Vector3.up*1.1f,.42f,d.normalized,out _,d.magnitude,1,QueryTriggerInteraction.Ignore))break;
                best=point[pick];k=pick;
            }
            // Offset support positions may fall inside a static prop. Stop at the
            // reachable cell in that case, instead of steering into a wall.
            return k==goal && (point[k]-to).sqrMagnitude<.64f?to:best;
        }
    }
}
