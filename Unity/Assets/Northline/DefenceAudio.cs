using UnityEngine;
using Shot=Northline.StoryRun.Shot;
using Sound=Northline.StoryRun.Sound;

namespace Northline
{
    public sealed partial class CampusTour
    {
        // A moving sound bed rather than a score. Cut it entirely at the shock and
        // in the final hall. Only the watch is audible over the last line.
        void DefenceCue(Playback s,StoryRun.Beat b)
        {
            var id=b.shot;
            if(id==Shot.Ring || id==Shot.Five || id==Shot.Hall || id==Shot.Watch || id==Shot.End)
                s.fx.Stop();
            var background=id>=Shot.Rise && id<Shot.Hall?"Fire":"Wind";
            if(s.score.clip!=s.clips[background])
            {
                s.score.clip=s.clips[background];
                if(!s.silent)s.score.Play();
            }
            string engine=id>=Shot.Rotors && id<=Shot.Blast?"Rotor":
                id>=Shot.Tracks && id<=Shot.Hit?"Tracks":id==Shot.Watch?"Alarm":null;
            if(engine==null)s.motor.Stop();
            else if(s.motor.clip!=s.clips[engine] || !s.motor.isPlaying)
            {
                s.motor.clip=s.clips[engine];s.motor.volume=.04f;
                if(!s.silent)s.motor.Play();
            }
            DefenceMix(s,0);
        }

        static float FadeSound(float current,float target,float dt)=>Mathf.MoveTowards(current,target,dt*1.6f);
        void DefenceMix(Playback s,float dt)
        {
            var r=s.run;var id=r.Now.shot;
            bool mute=id==Shot.Ring || id>=Shot.Five;
            float bg=mute?0:id==Shot.Hall?.055f:id<Shot.Gate?.45f:.27f;
            float pulse=mute || id<Shot.Gate || id>=Shot.Hall?0:
                id==Shot.Grapple?.61f:id==Shot.Rise?.52f:id>=Shot.Breach?.32f:.21f;
            if(!mute)pulse+=.29f*r.Alert;
            float motor=id==Shot.Watch?.51f:id==Shot.Rotors?.15f+.36f*Mathf.Clamp01(r.Time/3.1f):
                id<=Shot.Blast?.62f:id>=Shot.Breach?.43f:.28f;
            s.score.volume=mute||dt==0?bg:FadeSound(s.score.volume,bg,dt);
            s.pulse.volume=mute||dt==0?pulse:FadeSound(s.pulse.volume,pulse,dt);
            s.motor.volume=FadeSound(s.motor.volume,motor,dt);
            s.motor.pitch=id==Shot.Watch?1:id==Shot.Rotors?.88f+.12f*Mathf.Clamp01(r.Time/4):
                id==Shot.Breach?1.32f:1;
            if(dt<=0 || r.Brief)return;
            // Trigger on the crossing, including frames slower than the edit point.
            float t=r.Time;
            if(id==Shot.Reply || id==Shot.Blast)
            {
                if(t>=.38f && t-dt<.38f)Cue(Sound.Rumble,.78f);
                if(t>=2.55f && t-dt<2.55f)Cue(Sound.Blast,.64f);
            }
            if(id==Shot.Breach && t>=.84f && t-dt<.84f)Cue(Sound.Rumble,.77f);
            if(id==Shot.Hall && t>=1.12f && t-dt<1.12f)Cue(Sound.Rumble,.29f);
            if(id==Shot.Salvo && s.soundGap<=0 && (r.WantsLow || r.Low))
            {
                s.soundGap=.85f;Cue(Sound.Crack,.35f);
            }
        }
    }
}
