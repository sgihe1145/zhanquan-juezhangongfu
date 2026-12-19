using System;
using UnityEngine;

namespace Northline
{
    // Shared distance fields for fixed objectives. Distances are in one metre cells.
    public sealed class CampusRoutes
    {
        const int W=116, H=221, Size=W*H;
        readonly bool[] blocked=new bool[Size];
        readonly int[][] fields=new int[7][];
        readonly Vector3[] targets=new Vector3[7];
        readonly int[] queue=new int[Size];
        readonly int[] offsets={-1,1,W,-W};
        static int Key(int x,int z) => x+64 + W*(z+66);
        static Vector3 Centre(int k) => new Vector3(k%W-64,0,k/W-66);

        public CampusRoutes(BoxCollider[] geometry)
        {
            for(int k=0;k<Size;k++) blocked[k]=k%W==0 || k%W==W-1 || k<W || k>=Size-W;
            foreach (var box in geometry)
            {
                var b=box.bounds;
                if (b.max.y<.08f || b.min.y>1.78f) continue;
                Vector3 half=box.size*.5f+new Vector3(.73f,0,.73f);
                Quaternion inv=Quaternion.Inverse(Quaternion.Euler(0,box.transform.eulerAngles.y,0));
                for (int z=Mathf.Max(-65,Mathf.FloorToInt(b.min.z)-2); z<=Mathf.Min(153,Mathf.CeilToInt(b.max.z)+2); z++)
                    for(int x=Mathf.Max(-63,Mathf.FloorToInt(b.min.x)-2);x<=Mathf.Min(50,Mathf.CeilToInt(b.max.x)+2);x++)
                    {
                        Vector3 delta=inv*(new Vector3(x,0,z)-b.center);
                        if (Mathf.Abs(delta.x)<half.x && Mathf.Abs(delta.z)<half.z) blocked[Key(x,z)]=true;
                    }
            }
            for(int i=0;i<5;i++) SetTarget(i,i<3?MatchState.Nodes[i]:MatchState.Bases[i-3]);
        }

        int Cell(Vector3 point)
        {
            int x=Mathf.Clamp(Mathf.RoundToInt(point.x),-63,50), z=Mathf.Clamp(Mathf.RoundToInt(point.z),-65,153);
            for(int r=0;r<=10;r++)
            {
                float nearest=float.MaxValue;
                int result=-1;
                for(int i=Math.Max(-63,x-r);i<=Math.Min(50,x+r);i++)
                    for(int j=Math.Max(-65,z-r);j<=Math.Min(153,z+r);j++)
                    {
                        int key=Key(i,j);
                        if(blocked[key]) continue;
                        float d=(Centre(key)-point).sqrMagnitude;
                        if(d<nearest){nearest=d;result=key;}
                    }
                if(result!=-1) return result;
            }
            return -1;
        }

        // Slots 5 and 6 track flags in transit. All pursuers share each field.
        public void SetTarget(int slot,Vector3 target)
        {
            if(fields[slot]!=null && (targets[slot]-target).sqrMagnitude<9) return;
            targets[slot]=target;
            int[] cost=fields[slot]??(fields[slot]=new int[Size]);
            Array.Clear(cost,0,Size);
            int start=Cell(target);
            if(start<0) throw new InvalidOperationException("No walkable objective cell");
            queue[0]=start;
            cost[start]=1;
            int count=1;
            for(int i=0;i<count;i++)
            {
                int here=queue[i];
                foreach(int d in offsets)
                {
                    int n=here+d;
                    if (blocked[n] || cost[n]!=0) continue;
                    cost[n]=cost[here]+1;
                    queue[count++]=n;
                }
            }
        }

        public bool Reachable(Vector3 point,int goal)
        {
            int start=Cell(point);
            return start>=0 && fields[goal][start]>0;
        }

        public static bool Walkable(Vector3 a,Vector3 b)
        {
            Vector3 delta=b-a;
            delta.y=0;
            float distance=delta.magnitude;
            return distance<.015f || !Physics.CapsuleCast(a+Vector3.up*.46f,a+Vector3.up*1.43f,.365f,
                delta/distance,distance,1,QueryTriggerInteraction.Ignore);
        }

        public Vector3 Next(Vector3 point,int goal,bool recovery=false)
        {
            int start=Cell(point);
            var field=fields[goal];
            Vector3 target=targets[goal];
            if(start<0 || field[start]==0) return point;
            if(!recovery && (point-target).sqrMagnitude<225 && Walkable(point,target)) return target;
            if(recovery && (Centre(start)-point).sqrMagnitude>.52f) return Centre(start);
            int best=start,limit=recovery?1:7;
            // Advance down the field, favouring the diagonal through open space.
            for(int i=0;i<limit;i++)
            {
                int next=best;
                float nearest=float.MaxValue;
                foreach(int d in offsets)
                {
                    int n=best+d;
                    if(field[n]==0 || field[n]>=field[best]) continue;
                    float dist=(Centre(n)-target).sqrMagnitude;
                    if(dist<nearest){nearest=dist;next=n;}
                }
                if (next==best) break;
                if(i>0 && !Walkable(point,Centre(next))) break;
                best=next;
            }
            return Centre(best);
        }
    }
}
