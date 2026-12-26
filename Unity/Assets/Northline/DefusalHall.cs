using System;
using System.Collections.Generic;
using UnityEngine;

namespace Northline
{
    // A self-contained arena, deliberately outside the campus collision and render bounds.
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
        public static readonly List<Block> Parts=Plan();
        static List<Block> Plan()
        {
            var parts=new List<Block>();
            Action<int,float,float,float,float,float,float> box=(m,x,y,z,w,h,d)=>
                parts.Add(new Block{pos=At(x,y,z),size=new Vector3(w,h,d),finish=m});
            box(0,6,-.25f,0,30,.5f,60);
            box(0,-18,-.25f,0,6,.5f,60);
            box(0,-12,-.25f,0,6,.5f,16);
            box(3,0,-6.26f,0,42,.52f,16);
            foreach(int dir in new[]{-1,1})
            {
                box(0,-12,-.25f,26*dir,6,.5f,8);
                box(1,21.25f*dir,dir>0?-1.75f:2,0,.5f,dir>0?8.5f:17,61);
                box(1,0,5,30.25f*dir,42,10,.5f);
                box(4,6,-3.1f,8.25f*dir,30,6,.5f);
                box(4,-18,-3.1f,8.25f*dir,6,6,.5f);
                foreach(float x in new[]{-15.18f,-8.82f})
                    box(4,x,-1.52f,15*dir,.36f,9.2f,14);
                box(4,-12,1.52f,7.8f*dir,6.7f,3.04f,.4f);
                box(4,-12,-1.33f,7.8f*dir,6,1.98f,.4f);
                float angle=-dir*Mathf.Atan2(6,14)*Mathf.Rad2Deg;
                var rotation=Quaternion.Euler(angle,0,0);
                parts.Add(new Block{pos=At(-12,-3,15*dir)-rotation*Vector3.up*.2f,
                    tilt=angle,size=new Vector3(6,.4f,Mathf.Sqrt(232)),finish=2});
                box(1,0,1.8f,19*dir,8,3.6f,1);
                box(5,6.5f,1.1f,12*dir,3,2.2f,4);
                box(5,6.5f,.46f,14.24f*dir,1.48f,.92f,.62f);
                box(5,2.7f,-5.54f,7*dir,.62f,.92f,1.98f);
                box(5,-2.05f*dir,.27f,19.76f*dir,2,.54f,.52f);
                box(4,-6.36f,-4.11f,7.77f*dir,4,3.78f,.44f);
                box(5,16,.65f,9*dir,3,1.3f,2);
                box(1,1.1f,1.64f,6*dir,1.2f,3.28f,7);
                box(5,-4,.73f,14*dir,3,1.46f,2);
                box(5,-18,1,3.8f*dir,2,2,3);
                box(5,11,.57f,17*dir,3.2f,1.14f,1);
                box(5,19,1.15f,13*dir,3,2.3f,1.1f);
                box(5,-17.5f,.62f,17*dir,2,1.24f,1);
                box(5,7,.62f,6*dir,2,1.24f,1);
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

        // Separate cells for the same X,Z at different elevations. The two slopes are the
        // only layer transitions. Solid footprints come from the same table as physics.
        const int Width=43, Layer=Width*61, Count=Layer*2;
        readonly Vector3[] point=new Vector3[Count];
        readonly bool[] free=new bool[Count];
        readonly int[] queue=new int[Count],goals=new int[6];
        readonly int[][] dist=new int[6][];
        static readonly int[] Steps={1,-1,Width,-Width};
        static int Key(int x,int z,int layer)=>x+21+(z+30)*Width+layer*Layer;
        public void BuildPaths()
        {
            for(int floor=0;floor<2;floor++)for(int z=-29;z<=29;z++)for(int x=-20;x<=20;x++)
            {
                bool shaft=x>=-14 && x<=-10 && Math.Abs(z)>=8 && Math.Abs(z)<22;
                if(floor==0 && shaft && Math.Abs(z)<22 || floor==1 && !shaft && Math.Abs(z)>=8)continue;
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
            int x=Mathf.Clamp(Mathf.RoundToInt(p.x-Origin),-20,20),z=Mathf.Clamp(Mathf.RoundToInt(p.z),-29,29);
            float best=1e6f;int result=-1;
            for(int layer=0;layer<2;layer++)
                for(int i=Math.Max(-20,x-3);i<=Math.Min(20,x+3);i++)
                    for(int j=Math.Max(-29,z-3);j<=Math.Min(29,z+3);j++)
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
            if(pos.x>=Origin-14 && pos.x<=Origin-10)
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
            return k==goal?to:best;
        }
    }
}
