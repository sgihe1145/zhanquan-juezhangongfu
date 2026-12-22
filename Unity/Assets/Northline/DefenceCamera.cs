using UnityEngine;
using Shot=Northline.StoryRun.Shot;

namespace Northline
{
    internal sealed partial class StoryStage
    {
        Vector3 Local(Transform bone)=>root.transform.InverseTransformPoint(bone.position);

        // Frame the actors above the dialogue panel. Motion is a dolly in the actual
        // 3D set. Holding a line leaves the camera at the end of the move.
        void Frame(Camera view,Vector3 eye,Vector3 focus,float fov,float roll=0)
        {
            Vector3 d=focus-eye;
            d.y-=d.magnitude*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)*.173f;
            view.fieldOfView=fov;
            view.transform.SetPositionAndRotation(root.transform.TransformPoint(eye),
                Quaternion.LookRotation(d)*Quaternion.Euler(0,0,roll));
        }
        void CloseUp(Camera view,Performer actor,Vector3 offset,float fov,float amount)
        {
            // The head pivot is at the base of the skull. Keep the hair inside
            // the letterbox even at the tight end of the move.
            var focus=Local(actor.head)+Vector3.up*.041f;
            var aside=Vector3.Cross(Vector3.up,-offset).normalized*Mathf.Sign(offset.x)*.14f;
            Frame(view,focus+offset*(1-.065f*amount),focus+aside,fov);
        }
        public void DirectDefence(Camera view,StoryRun r,float yaw,float pitch,float clock,float step,float crouch,float flash,float dt)
        {
            var id=r.Now.shot;
            float t=r.Brief?0:r.Time;
            Vehicles(id,t,clock);
            PatrolPlay(r,clock,dt);
            float progress=Ease(t,0,Mathf.Max(1,r.Now.duration));
            var eye=Pos(r.X,1.57f,r.Z);
            var toGate=Pos(3,1.69f,30);
            float bob=Mathf.Sin(step*4.87f);
            float shock=r.Now.sound==StoryRun.Sound.Blast?Mathf.Exp(-1.97f*t):0;
            Show(props[2],false);

            switch(id)
            {
                case Shot.Patrol:
                    Frame(view,Pos(10.64f,1.47f,-8.16f+4*progress),Pos(10.42f,1.25f,.32f+progress*3),53);break;
                case Shot.Tower:
                    Frame(view,Pos(11.2f,1.5f,-4.22f+1.14f*progress),Pos(-13.6f,11.57f,27),38-9*progress);break;
                case Shot.Qu:
                    CloseUp(view,qu,Pos(.654f,.022f,-1.63f),38,progress);break;
                case Shot.Cai:
                    CloseUp(view,cai,Pos(-.771f,.155f,-1.77f),37,progress);break;
                case Shot.Yard:
                    Frame(view,Pos(10.85f-1.71f*progress,2.07f,1.3f),Pos(.25f,1.02f,8.82f),47);break;
                case Shot.Ask:case Shot.Orders:
                    Frame(view,Pos(7.46f,1.52f,5.22f+.16f*progress),LeaderHead(),id==Shot.Ask?46:35);break;
                case Shot.Street:
                    Frame(view,Pos(3.04f,1.58f,28.24f+1.26f*progress),Pos(2.8f,1.032f,35.76f),58);break;
                case Shot.Ambush:
                    // Pull back through the centre of the opening before moving
                    // left. A straight diagonal cuts the iron leaf and Qu's shoulder.
                    float pull=Ease(t,.04f,.79f);
                    Frame(view,Pos(3.12f-1.85f*Ease(t,.24f,.68f),1.44f-.48f*pull,29.3f-2.65f*pull),
                        toGate+Pos(0,-.51f,2.1f),65,-8*pull);break;
                case Shot.Count:
                    Frame(view,Pos(.98f,1.13f,25.69f),Pos(2.96f,.95f,27.61f),66);break;
                case Shot.Covering:
                    CloseUp(view,qu,Pos(.7f,.173f,-1.54f),41,progress);break;
                case Shot.Wounded:
                    Frame(view,Pos(3.05f,1.37f,24.74f),Pos(4.72f,.97f,26.77f),41);break;
                case Shot.Alarm:
                    Frame(view,Pos(1.83f,1.39f,5.52f),Pos(2.14f,1.47f,23.33f),45-5*progress);break;
                case Shot.Gun:
                    Frame(view,Pos(.34f,1.65f,5.11f+.41f*progress),Pos(-2.04f,1.19f,7.41f),44);break;
                case Shot.Shout:
                    CloseUp(view,qu,Pos(-.679f,.043f,-1.55f),39,progress);break;
                case Shot.Quiet:
                    Frame(view,Pos(-.81f,1.33f,5.33f),Pos(1.19f,1.39f,7.55f),43);break;
                case Shot.Rotors:
                    Frame(view,Pos(.19f,1.48f,6.04f),Vector3.Lerp(Pos(-2.85f,1.7f,9),
                        Pos(-1.02f,11.41f,20.01f),Ease(t,.33f,3.89f)),53);break;
                case Shot.Above:
                    Frame(view,Pos(.11f,1.37f,7.24f),setParts["Aircraft"].localPosition-Vector3.forward*.48f,54-5*progress,2);break;
                case Shot.Veteran:
                    float drop=Ease(t,.64f,.93f);
                    var soldier=background[4];
                    var target=soldier.head?Local(soldier.head):Pos(-.48f,1.15f,6.76f);
                    Frame(view,Pos(.58f,1.42f-1.02f*drop,8.21f+.17f*drop),
                        target-Vector3.up*.09f,54+6*drop,9*drop);break;
                case Shot.Blast:
                    Frame(view,Pos(.71f,.32f,6.19f),Pos(-1.36f,1.85f,9.13f),71,12+2*progress);break;
                case Shot.Ring:
                    Frame(view,Pos(.73f,.216f,6.18f),Pos(-1.98f,1.13f+progress,10.68f),73,19-10*progress);break;
                case Shot.Loss:
                    Frame(view,Pos(.44f,1.094f+.228f*progress,7.49f),Pos(-1.06f,.37f,5.96f),48,3);break;
                case Shot.Tracks:
                    Frame(view,Pos(.79f,1.22f+.54f*progress,6.91f),toGate-Vector3.up*.18f,36-8*progress);break;
                case Shot.NoMatch:
                    Frame(view,Pos(.034f,.974f,6.53f),Pos(1.64f,.943f,6.75f),42);break;
                case Shot.Chief:
                    Frame(view,Pos(1.619f,1.33f,5.42f),LeaderHead(),38);break;
                case Shot.Counter:
                    Frame(view,Pos(1.993f,1.15f,6.42f+1.05f*progress),Pos(4.22f,1.14f,13.06f),52-11*progress);break;
                case Shot.Stop:
                    Frame(view,Pos(-.22f,1.72f,6.41f),Pos(3.61f,1.32f,17.73f),36-5*progress);break;
                case Shot.Bayonets:
                    Frame(view,Pos(.37f,1.32f,5.48f),Pos(1.74f,1.32f,3.84f),42);break;
                case Shot.Saved:
                    Frame(view,Pos(.34f,1.06f,3.07f),Local(cai.head)-Vector3.up*.156f,31-9*progress);break;
                case Shot.Basketball:
                    CloseUp(view,qu,Pos(-1.61f,.035f,-1.24f),38,progress);break;
                case Shot.Cornered:
                    Frame(view,Pos(-.49f,1.88f,2.29f),Pos(.82f,1.74f,17.55f),49-6*progress);break;
                case Shot.Breach:
                    Frame(view,Pos(1.75f+.53f*progress,1.17f+.56f*progress,6.59f),
                        Pos(Mathf.Lerp(-14,-6.48f,Ease(t,.65f,3.14f)),1.53f,4.81f),39+9*progress,2);break;
                case Shot.Reply:
                    Frame(view,Pos(-10.42f+progress*1.081f,2.87f,1.15f),Pos(-3.73f,1.94f,10.23f),48-7*progress);break;
                case Shot.Li:case Shot.Fan:
                    bool wave=id==Shot.Li;
                    Vector3 at=Local((wave?li:fan).head)-Vector3.up*(wave?.028f:.101f);
                    Frame(view,at+Pos(1.83f-.18f*progress,.25f,1.72f),at,40);break;
                case Shot.Hit:
                    Frame(view,Pos(1.51f,1.56f,-7.41f),relief+Vector3.up*1.536f,36-4*progress);break;
                case Shot.Jump:
                    Frame(view,Pos(-.79f,1.39f,-2.39f),Pos(-5.88f,2.64f-1.33f*Ease(t,.74f,1.6f),3.26f),44);break;
                case Shot.Wreck:
                    Frame(view,Pos(1.33f,1.44f,-6.55f),Pos(-5.36f,1.62f-progress,2.63f),40-7*progress,4);break;
                case Shot.Pair:
                    Frame(view,Pos(-4.91f,1.38f,-2.13f+.31f*progress),Pos(-5.59f,.91f+.36f*Ease(t,.29f,2.11f),.53f),41);break;
                case Shot.Lift:
                    Frame(view,Pos(-2.73f,1.184f,-.79f),Pos(3.72f,1.11f,-6.67f),24);break;
                case Shot.Hall:
                    Frame(view,Pos(1.42f,.93f,-10.74f-1.41f*progress),Pos(-3.68f,2.04f,2.67f),54,2);break;
                case Shot.Five:
                    Frame(view,Pos(1.47f,1.02f,-8.96f-.25f*progress),Pos(1.43f,.61f,-12.62f),54);break;
                case Shot.Watch:
                    var wrist=Local(li.hand);
                    Frame(view,wrist+Pos(-.45f,.281f,.423f),wrist,39-8*progress);break;
                case Shot.End:break;
                default:
                    // Interactive shots preserve mouse look. Only the struggle and
                    // getting up have a deliberately limited angle of movement.
                    float tilt=0;
                    eye.y+=Mathf.Sin(clock*2.49f)*.008f+bob*.022f-Mathf.SmoothStep(0,1,crouch)*.566f;
                    if(id==Shot.Rise)
                    {
                        float k=Ease(r.Progress,0,r.Now.duration);
                        eye.y=.227f+.978f*k;tilt=23*(1-k);pitch=Mathf.Clamp(pitch,-18,36)-17*k;
                    }
                    if(id==Shot.Grapple)
                    {
                        yaw=Mathf.Clamp(yaw,-16,16);
                        pitch=Mathf.Clamp(pitch,-16,19)-8;
                        tilt=7+Mathf.Sin(clock*21)*1.11f;
                        eye.y-=.251f+.083f*r.Progress;
                        eye.z-=.42f;
                    }
                    if(id==Shot.Salvo || id==Shot.Down)tilt=flash*8;
                    if(id==Shot.Entrance){tilt=2.21f*bob;eye.y-=.16f;}
                    if(id==Shot.Help || id==Shot.Support)
                    {
                        // Follow the lifting motion without taking mouse control.
                        float rise=Ease(r.Progress,0,r.Now.duration);
                        eye.y-=.28f*(1-rise);
                        pitch-=rise*13;
                        if(r.Near)eye-=Quaternion.Euler(0,yaw,0)*Vector3.forward*.19f;
                    }
                    view.fieldOfView=id==Shot.Entrance?74:68;
                    view.transform.SetPositionAndRotation(root.transform.TransformPoint(eye),
                        Quaternion.Euler(pitch-flash*14,yaw,tilt));
                    if(id==Shot.Salvo && !r.Brief)
                    {
                        var prop=props[2];
                        Show(prop,true);
                        prop.position=view.transform.TransformPoint(Pos(.166f,-.21f-.31f*crouch,.491f-.36f*flash));
                        prop.rotation=view.transform.rotation*Quaternion.Euler(43*crouch-4-14*flash,-9,-5-14*crouch);
                    }
                    break;
            }
            if(shock>.001f)view.transform.Rotate(Mathf.Sin(t*41)*shock*6,shock*Mathf.Cos(t*32)*2.21f,shock*7,Space.Self);
            FirstPerson(view,r,clock);
            Ambience(view,id,t,clock,dt,flash);
        }
        void FirstPerson(Camera view,StoryRun r,float clock)
        {
            var shot=r.Now.shot;
            var camera=view.transform;
            var left=setParts["SleeveL"];var right=setParts["SleeveR"];
            bool cover=shot==Shot.Salvo && !r.Brief;
            bool resist=shot==Shot.Grapple;
            bool lifting=(shot==Shot.Help || shot==Shot.Support || shot==Shot.PickUp) && r.Near;
            bool free=shot==Shot.Rise;
            bool hands=cover || resist || lifting || free || shot==Shot.Down;
            Show(left,hands);Show(right,hands);
            if(!hands)return;
            if(cover)
            {
                var prop=props[2];
                left.position=prop.TransformPoint(Pos(-.077f,-.073f,.115f));
                left.rotation=prop.rotation*Quaternion.Euler(-24,22,75);
                right.position=prop.TransformPoint(Pos(.071f,-.125f,-.211f));
                right.rotation=prop.rotation*Quaternion.Euler(-26,-23,-31);
                return;
            }
            float lift=Ease(r.Progress,0,r.Now.duration);
            float strain=.009f*Mathf.Sin(clock*27);
            float depth=resist?.356f:free?.381f:.337f+.092f*lift;
            float level=resist?-.072f+strain-.054f*lift:free?-.108f-.234f*lift:shot==Shot.Down?-.161f:-.24f+lift*.151f;
            float gap=resist?.108f+strain:free?.205f:.166f-.068f*lift;
            float pitch=resist?-27+strain*89:shot==Shot.Down?-34:-16+lift*6;
            left.position=camera.TransformPoint(Pos(-gap,level+strain,depth));
            right.position=camera.TransformPoint(Pos(gap,level+.022f-strain,depth-.038f));
            left.rotation=camera.rotation*Quaternion.Euler(pitch,resist?28:17,-14);
            right.rotation=camera.rotation*Quaternion.Euler(pitch-3,resist?-23:-9,17);
        }
        Vector3 LeaderHead()=>background[3].root.localPosition+Vector3.up*1.424f;
    }
}
