using UnityEditor.SceneManagement;
using UnityEngine;

namespace Northline.Import
{
    public static class RouteChecks
    {
        // Same opening minute of each all-bot match. Sample travel over half-second windows.
        public static void Measure()
        {
            if(!System.IO.File.Exists(CampusBuilder.ScenePath)) CampusBuilder.Generate();
            EditorSceneManager.OpenScene(CampusBuilder.ScenePath);
            Object.FindAnyObjectByType<CampusTour>().GetComponent<CharacterController>().enabled=false;
            foreach(GameMode mode in System.Enum.GetValues(typeof(GameMode)))
            using(var sim=new MatchSimulation(mode))
            {
                var s=sim.State;
                var last=new Vector3[s.players.Length];
                int requests=0,stalls=0,close=0,samples=0,turns=0;
                var dirs=new Vector3[last.Length];
                s.time=0;
                foreach(var p in s.players) last[p.slot]=p.position;
                for(int i=1;i<=3600 && !s.finished;i++)
                {
                    sim.Step();
                    if(i%30!=0) continue;
                    foreach(var p in s.players)
                    {
                        int k=p.slot;
                        var d=p.position-last[k];last[k]=p.position;
                        var input=sim.Input[k];
                        if(!p.Up || p.safe>0) {dirs[k]=Vector3.zero;continue;}
                        samples++;
                        if(input.x*input.x+input.z*input.z>.25f)
                        {
                            requests++;
                            if(d.magnitude<.22f) stalls++;
                        }
                        if(d.magnitude>.5f && Vector3.Dot(d.normalized,dirs[k])<-.75f) turns++;
                        dirs[k]=d.magnitude>.5f?d.normalized:Vector3.zero;
                        foreach(var q in s.players)
                            if(q.Up && q.Side==p.Side && q.slot>k && (q.position-p.position).sqrMagnitude<.64f)
                            {
                                close++;
                            }
                    }
                }
                Debug.Log($"Northline match sample {mode} live={samples} moving={requests} stalls={stalls} overlaps={close} reversals={turns}");
            }
        }
    }
}
