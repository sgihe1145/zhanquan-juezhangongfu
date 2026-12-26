using System;
using UnityEngine;

namespace Northline
{
    // Gameplay tuning in MatchState.Weapons order. All state changes run on the host's simulation tick.
    public static class WeaponHandling
    {
        readonly struct Profile
        {
            internal readonly float walk, run, aimed, hip, sight, moving, climb, side, recovery, bloom;
            internal Profile(float walk,float run,float aimed,float hip,float sight,float moving,
                             float climb,float side,float recovery,float bloom)
            {
                this.walk=walk; this.run=run; this.aimed=aimed;
                this.hip=hip; this.sight=sight; this.moving=moving;
                this.climb=climb; this.side=side; this.recovery=recovery; this.bloom=bloom;
            }
        }

        static readonly Profile[] profiles = {
            // walk, sprint, ADS speed, hip/ADS half-angle, motion penalty, up, side, recovery, bloom
            new Profile(4.8f, 7.5f, 2.6f, .55f,.09f, 2.1f, 1.65f,.52f,3.7f,.30f), // AK
            new Profile(5.4f, 8.3f, 3.5f, .49f,.14f, 1.4f,  .89f,.36f,5.3f,.19f), // MP9
            new Profile(4.1f, 6.5f, 1.7f, 2.6f,.02f, 4.0f, 3.20f,.72f,4.4f,.68f), // AWP
            new Profile(5.6f, 8.6f, 3.8f, .52f,.12f, 1.5f, 1.40f,.39f,7.7f,.28f), // sidearm
            new Profile(4.6f, 7.2f, 2.5f, .52f,.08f, 1.9f, 1.21f,.36f,4.6f,.24f)  // support
        };

        internal static void Reset(Member p)
        {
            p.kickUp=p.kickSide=p.bloom=p.focus=0;
        }

        public static float Advance(Member p,Controls input,float dt)
        {
            if(p.blade)
                return p.slash>0?4.5f:input.sprint?9.35f:6.05f;
            var a=profiles[p.weapon];
            float decay=Mathf.Exp(-a.recovery*dt);
            p.kickUp*=decay;
            p.kickSide*=decay;
            p.bloom=Mathf.MoveTowards(p.bloom,0,dt*1.5f);
            bool aiming=input.aim && p.reload<=0 && p.swap<=0 && p.toss<=0 && !input.holdGrenade && !input.grenade;
            p.focus=Mathf.MoveTowards(p.focus,aiming ? 1 : 0,dt*6);
            float speed=Mathf.Lerp(input.sprint && !aiming ? a.run : a.walk,a.aimed,p.focus);
            return p.reload>0 ? speed*.84f : speed;
        }

        internal static float Running(Member p)
        {
            var a=profiles[p.weapon];
            return Mathf.Clamp01((p.speed-a.walk)/(a.run-a.walk));
        }

        // The HUD and the actual shot sample this same cone, based on measured displacement.
        public static float Cone(Member p)
        {
            var a=profiles[p.weapon];
            float move=Mathf.Clamp01(p.speed/a.run);
            float stationary=Mathf.Lerp(a.hip,a.sight,p.focus);
            float motion=a.moving*(move*move+.8f*Running(p))*(1-.38f*p.focus);
            return stationary+motion+p.bloom*(1.65f-.95f*p.focus)+(p.airborne ? 3.2f : 0);
        }

        internal static Vector3 Fire(Member p,System.Random dice)
        {
            var orientation=Quaternion.Euler(p.pitch-p.kickUp,p.yaw+p.kickSide,0);
            // Uniform area on the disc. A shot affects the next shot, never its own direction.
            double angle=dice.NextDouble()*Math.PI*2;
            float r=(float)(Math.Sqrt(dice.NextDouble())*Math.Tan(Cone(p)/Mathf.Rad2Deg));
            var local=new Vector3(r*(float)Math.Cos(angle),r*(float)Math.Sin(angle),1);
            var a=profiles[p.weapon];
            float scale=(1-.34f*p.focus)*(1+.25f*Running(p)+.18f*p.bloom);
            p.kickUp=Mathf.Min(8,p.kickUp+a.climb*scale);
            p.kickSide=Mathf.Clamp(p.kickSide+a.side*scale*((float)dice.NextDouble()*2-1),-3,3);
            p.bloom=Mathf.Min(1,p.bloom+a.bloom);
            return orientation*local.normalized;
        }
    }
}
