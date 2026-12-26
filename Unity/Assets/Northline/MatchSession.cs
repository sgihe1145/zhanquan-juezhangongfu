using System.Diagnostics;
using System.IO;
using UnityEngine;
using PadKey=Northline.MobilePad.Key;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Northline
{
    // Drives one match: human input -> MatchSimulation -> MatchView -> HUD.
    // Run with "-northline-bench <seconds>" for an automated all-bot benchmark.
    // Online matches are driven by MatchRoom (host simulates, guests submit controls).
    public sealed partial class MatchSession : MonoBehaviour
    {
        Camera view;
        Font font;
        CampusTour tour;
        GameMode mode;
        bool bench;
        bool feedbackTest;
        bool reel;
        int reelFrame, reelShots, reelBlasts;
        int feedbackFrame;
        float benchSeconds = 20f;
        double benchStart;
        MatchSimulation sim;
        MatchView drawing;
        MatchRoom room;
        int local;
        float yaw, pitch, accumulator, elapsed;
        int frames, fpsFrames, ticks;
        float fpsWindow, fpsMin = 999f, simMs, drawMs, worstSimMs;
        bool paused, aim, examine, shot1, shot2, photo;
        int hudFrame=-1;
        int photoIndex; float photoNext;
        // "-northline-bench 18 -northline-vm": paused showcase that cycles the four viewmodels (hip + ADS) and captures them.
        public static bool ViewModelTest;
        bool vmAim; int vmWindow = -1; readonly bool[] vmShot = new bool[8], vmFired = new bool[8], vmKickShot = new bool[8];
        static Texture2D scopeMask;
        GUIStyle label;
        float qualityToast;
        string qualityText = "";
        readonly Stopwatch clock = new Stopwatch();
        string shotPrefix;

        public void Begin(Camera camera, Font uiFont, CampusTour owner, GameMode gameMode, bool benchmark, float seconds, bool photoMode = false, int side = 0)
        {
            view = camera; font = uiFont; tour = owner; mode = gameMode; bench = benchmark; benchSeconds = seconds;
            photo = photoMode; photoNext = 9.5f;
            local = side;
            QualitySettings.vSyncCount = bench ? 0 : 1;
            Application.targetFrameRate = bench ? -1 : 144;
            if(MobilePad.Active)NorthlineQuality.MobileFrameRate(false);
            sim = new MatchSimulation(mode,System.Environment.TickCount);
            reel=bench && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-northline-reel")>=0;
            if(reel)
            {
                Time.captureFramerate=30;
                sim.State.time=1;
                foreach(var p in sim.State.players){sim.Human[p.slot]=true;sim.Input[p.slot].yaw=p.yaw;}
            }
            feedbackTest=bench && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-northline-feedback")>=0;
            if(feedbackTest)
            {
                sim.State.time=1;
                foreach(var p in sim.State.players){sim.Human[p.slot]=true;sim.Input[p.slot].yaw=p.yaw;p.safe=0;}
            }
            deploymentTest=bench && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-northline-deploy")>=0;
            if (!bench || deploymentTest) sim.BeginDeployment(local);
            yaw = sim.State.players[local].yaw;
            drawing = new MatchView(view, sim.State, local);
            if (bench && ViewModelTest) { paused = true; photoNext = 9999f; shotPrefix = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "nlbench")); }
            if (bench)
            {
                shotPrefix = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "nlbench"));
                benchStart=Time.realtimeSinceStartupAsDouble;
                UnityEngine.Debug.Log($"NLBENCH start mode={mode} res={Screen.width}x{Screen.height} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceVersion} vsync={QualitySettings.vSyncCount} seconds={benchSeconds}");
            }
            SyncDeployment(sim.State);
        }

        public void BeginOnline(Camera camera, Font uiFont, CampusTour owner, MatchRoom joined)
        {
            view = camera; font = uiFont; tour = owner; room = joined; bench = false;
            mode = room.Mode; local = room.Slot; online = true;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 144;
            if(MobilePad.Active)NorthlineQuality.MobileFrameRate(false);
            sim = room.Hosting ? room.Simulation : null;
            if(!room.Hosting && room.State.Defuse)guestHall=new DefusalHall();
            yaw = room.State.players[local].yaw; pitch = 0f;
            drawing = new MatchView(view, room.State, local);
            SyncDeployment(room.State);
        }
        bool online;

        void TogglePause()
        {
            paused = !paused;
            grenadeKey=false;
            if(MobilePad.Active)aim=examine=false;
            SetCursor();
        }

        public void Exit()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            guestHall?.Dispose();guestHall=null;
            if (drawing != null) { drawing.Dispose(); drawing = null; }
            if (room != null) { room.Dispose(); room = null; sim = null; }
            else if (sim != null) { sim.Dispose(); sim = null; }
            if (tour != null) tour.ReturnFromMatch();
            Destroy(this);
        }

        bool crouchLatch;
        void ReadInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if(MobilePad.Active){ReadTouch();return;}
            if (kb == null) return;
            var mouse = Mouse.current;
            var c = new Controls();
            MatchState s=online?room.State:sim.State;
            Member me=s.players[local];
            if(kb.escapeKey.wasPressedThisFrame){TogglePause();return;}
            if(s.Defuse && RoundKeys(s,kb))return;
            if(me.staging || onMap){crouchLatch=false;MapKeys(s,kb);return;}
            if(dive>0) return;
            int wp = Mathf.Clamp(me.weapon,0,4);
            if (mouse != null)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * .135f;
                pitch = Mathf.Clamp(pitch - d.y * .135f, -80f, 80f);
                c.swap = Mathf.Abs(mouse.scroll.ReadValue().y) > .01f;
            }
            c.pressed=Bindings.Down("Mouse1");
            c.fire=!me.blade && !MatchState.Semi[wp] && Bindings.Held("Mouse1");
            aim=Bindings.Held("Mouse2");
            float ax = (Bindings.Held("D") ? 1 : 0) - (Bindings.Held("A") ? 1 : 0);
            float az = (Bindings.Held("W") ? 1 : 0) - (Bindings.Held("S") ? 1 : 0);
            Vector3 world = Quaternion.Euler(0, yaw, 0) * new Vector3(ax, 0, az);
            if (world.sqrMagnitude > 1) world.Normalize();
            // Send raw look angles. Only the simulation applies recoil.
            c.x = world.x; c.z = world.z; c.yaw = yaw; c.pitch = pitch;
            c.sprint = Bindings.Held("LeftShift") || (kb.rightShiftKey.isPressed && Bindings.BothShift);
            if(!me.Up)crouchLatch=false;
            else if(Bindings.Down("C"))crouchLatch=!crouchLatch;
            c.crouch=me.Up && (crouchLatch || Bindings.Held("LeftCtrl"));
            c.aid = Bindings.Held("E");
            c.jump = Bindings.Down("Space");
            c.reload = Bindings.Down("R");
            c.kit = Bindings.Down("X");
            c.mark = Bindings.Down("Q");
            c.request = Bindings.Down("H");
            c.swap |= Bindings.Down("V");
            if(!Application.isFocused || s.Sport || !me.Up || s.time<0) grenadeKey=false;
            else
            {
                if(Bindings.Down("G") && me.grenades>0 && me.swap<=0 && me.toss<=0 && me.burst<=0) grenadeKey=true;
                c.grenade=grenadeKey && Bindings.Released("G");
                c.holdGrenade=grenadeKey && Bindings.Held("G");
                grenadeKey=c.holdGrenade;
                if(c.grenade || c.holdGrenade){aim=false;c.swap=c.fire=c.pressed=false;}
            }
            for (int i = 0; i < 4; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { c.role = i + 1; break; }
            c.knife=Bindings.Down("T") || s.Defuse && kb.digit3Key.wasPressedThisFrame;
            c.drop=Bindings.Down("J");
            if(me.blade || c.knife)aim=false;
            c.aim = aim && !s.Sport;
            examine = Bindings.Held("F");
            if (room != null) room.Submit(c);
            else sim.Input[local].Append(c);
#endif
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused && MobilePad.Active)
            {
                MobilePad.Reset();grenadeKey=aim=examine=false;
                if(!paused && !bench && drawing!=null)TogglePause();
            }
        }
        void ReadTouch()
        {
            var state=online?room.State:sim.State;
            var actor=state.players[local];
            if(MobilePad.Down(PadKey.Pause)){TogglePause();return;}
            if(state.Defuse)
            {
                table=MobilePad.Held(PadKey.Table);
                if(!actor.Up || state.mission.phase==DefusalRound.Phase.Buy || state.mission.phase==DefusalRound.Phase.Result)
                {crouchLatch=aim=grenadeKey=examine=false;return;}
            }
            if(actor.staging || onMap || dive>0){crouchLatch=false;return;}
            if(!actor.Up)crouchLatch=aim=false;
            else if(MobilePad.Down(PadKey.Crouch))crouchLatch=!crouchLatch;
            if(MobilePad.Down(PadKey.Aim))aim=!aim;
            if(actor.blade || MobilePad.Down(PadKey.Knife) || state.Sport || MobilePad.Down(PadKey.Swap) || MobilePad.Down(PadKey.Reload))aim=false;
            examine=MobilePad.Held(PadKey.Inspect);
            float factor=aim?(actor.weapon==2?.35f:.65f):1;
            yaw+=MobilePad.Look.x*factor;
            pitch=Mathf.Clamp(pitch-MobilePad.Look.y*factor,-80,80);
            var move=Quaternion.Euler(0,yaw,0)*new Vector3(MobilePad.Move.x,0,MobilePad.Move.y);
            var c=new Controls{x=move.x,z=move.z,yaw=yaw,pitch=pitch,aim=aim,crouch=crouchLatch,
                sprint=MobilePad.Sprint && !aim && !MobilePad.Held(PadKey.Fire),jump=MobilePad.Down(PadKey.Jump),
                pressed=MobilePad.Down(PadKey.Fire),fire=!actor.blade && MobilePad.Held(PadKey.Fire) && !MatchState.Semi[actor.weapon],
                knife=MobilePad.Down(PadKey.Knife),drop=MobilePad.Down(PadKey.Drop),aid=MobilePad.Held(PadKey.Aid),kit=MobilePad.Down(PadKey.Kit),swap=MobilePad.Down(PadKey.Swap),
                reload=MobilePad.Down(PadKey.Reload),request=MobilePad.Down(PadKey.Request),mark=MobilePad.Down(PadKey.Mark)};
            if(MobilePad.Down(PadKey.Role))c.role=(actor.nextRole+1)%4+1;
            if(!actor.Up || state.Sport || state.time<0)grenadeKey=false;
            else
            {
                if(MobilePad.Down(PadKey.Grenade) && actor.grenades>0 && actor.swap<=0 && actor.toss<=0 && actor.burst<=0)grenadeKey=true;
                c.grenade=grenadeKey && MobilePad.Up(PadKey.Grenade);
                c.holdGrenade=grenadeKey && MobilePad.Held(PadKey.Grenade);
                grenadeKey=c.holdGrenade;
                if(c.grenade || c.holdGrenade)aim=c.aim=c.swap=c.pressed=c.fire=false;
            }
            if(online)room.Submit(c);else sim.Input[local].Append(c);
        }

        void CycleQuality()
        {
            NorthlineQuality.Next();
            qualityText = "画质：" + NorthlineQuality.Names[NorthlineQuality.Mode];
            qualityToast = 2f;
        }

        void UpdateOnline()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (room == null) return;
            try { room.Pump(dt); }
            catch (System.Exception) { Exit(); return; }
            var st = room.State;
            if (st == null) { Exit(); return; }
            elapsed += dt; frames++;
            SyncDeployment(st);
            if (qualityToast > 0) qualityToast -= dt;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) CycleQuality();
            if (paused)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) TogglePause();
                else if (kb != null && kb.digit0Key.wasPressedThisFrame) { Exit(); return; }
            }
            else if (st.finished)
            {
                if (kb != null && kb.enterKey.wasPressedThisFrame) { Exit(); return; }
            }
            else if (kb != null && kb.escapeKey.wasPressedThisFrame) TogglePause();
            else ReadInput();
#endif
            if (paused && !st.finished) room.Submit(new Controls{yaw=yaw,pitch=pitch});
            if (!st.finished && room.Hosting && sim != null)
            {
                accumulator += dt;
                int steps = 0;
                while (accumulator >= MatchSimulation.Tick && steps < 4)
                {
                    clock.Restart(); sim.Step(); clock.Stop();
                    float ms = (float)clock.Elapsed.TotalMilliseconds;
                    simMs += ms; ticks++; if (ms > worstSimMs) worstSimMs = ms;
                    accumulator -= MatchSimulation.Tick; steps++;
                }
                if (accumulator > MatchSimulation.Tick) accumulator = 0;
                try { room.Pump(0f); } catch (System.Exception) { Exit(); return; }
            }
            if (drawing == null || room == null || room.State == null) return;
            clock.Restart();
            SyncDeployment(room.State);
            drawing.Draw(room.State, dt, yaw, pitch, aim && !paused, examine && !paused, !room.Hosting);
            MapCamera(room.State,dt);
            clock.Stop();
            drawMs += (float)clock.Elapsed.TotalMilliseconds;
        }

        void Update()
        {
            if(MobilePad.Active)
            {
                if(!paused)NorthlineQuality.Budget();
                var current=online?room?.State:sim?.State;
                bool menu=current==null || paused || current.finished || current.players[local].staging || onMap || dive>0;
                if(!menu && current.Defuse)menu=current.mission.phase==DefusalRound.Phase.Buy || current.mission.phase==DefusalRound.Phase.Result;
                if(!menu)MobilePad.Context(current,current.players[local]);
                MobilePad.Sample(menu?MobilePad.Page.Menu:!current.players[local].Up?MobilePad.Page.Down:current.Sport?MobilePad.Page.Sport:MobilePad.Page.Match);
            }
            if (online) { UpdateOnline(); return; }
            if (sim == null) return;
            float dt = reel ? 1f/30f : Mathf.Min(Time.unscaledDeltaTime, .1f);
            elapsed += dt; frames++; fpsFrames++; fpsWindow += dt;
            if (qualityToast > 0) qualityToast -= dt;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && !bench && kb.f3Key.wasPressedThisFrame) CycleQuality();
            if (!bench)
            {
                if (paused)
                {
                    if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) TogglePause();
                    else if (kb != null && kb.digit0Key.wasPressedThisFrame) { Exit(); return; }
                }
                else if (sim.State.finished)
                {
                    if (kb != null && kb.enterKey.wasPressedThisFrame) { Exit(); return; }
                }
                else ReadInput();
            }
#endif
            if (bench) { yaw = sim.State.players[local].yaw; pitch = sim.State.players[local].pitch; }
            if(feedbackTest) FeedbackCheck();
            if(reel)
            {
                yaw=-6;pitch=8;
                sim.Input[local]=new Controls{yaw=yaw,pitch=pitch,
                    fire=reelFrame>=30 && reelFrame<46 || reelFrame==58,grenade=reelFrame==78};
            }
            if(deploymentTest) TestMap();
            if (!paused && !sim.State.finished && !(onMap && sim.State.time<0 && sim.Input[local].deploy==0))
            {
                accumulator += dt;
                int steps = 0;
                while (accumulator >= MatchSimulation.Tick && steps < 4)
                {
                    clock.Restart(); sim.Step(); clock.Stop();
                    float ms = (float)clock.Elapsed.TotalMilliseconds;
                    simMs += ms; ticks++; if (ms > worstSimMs) worstSimMs = ms;
                    accumulator -= MatchSimulation.Tick; steps++;
                }
                if (accumulator > MatchSimulation.Tick) accumulator = 0;
            }
            clock.Restart();
            SyncDeployment(sim.State);
            drawing.Draw(sim.State, dt, yaw, pitch, (aim || vmAim) && (!paused || ViewModelTest), examine && !paused, false);
            MapCamera(sim.State,dt);
            clock.Stop();
            drawMs += (float)clock.Elapsed.TotalMilliseconds;
            if (bench && ViewModelTest) ViewModelShowcase();
            if(reel)
            {
                if(reelShots!=sim.State.players[local].shots || reelBlasts!=sim.State.blasts)
                    UnityEngine.Debug.Log($"NLFRAME {reelFrame} {sim.State.players[local].shots} {sim.State.blasts} {sim.State.blastPos}");
                reelShots=sim.State.players[local].shots;reelBlasts=sim.State.blasts;
                ScreenCapture.CaptureScreenshot(shotPrefix+"_fx"+(reelFrame++).ToString("D3")+".png");
            }
            if (fpsWindow >= 1f)
            {
                float fps = fpsFrames / fpsWindow;
                if (elapsed > 2f) fpsMin = Mathf.Min(fpsMin, fps);
                if (bench)
                    UnityEngine.Debug.Log($"NLBENCH t={elapsed:F1} fps={fps:F1} simMsPerTick={(ticks > 0 ? simMs / ticks : 0):F3} drawMs={(drawMs / frames):F3} time={sim.State.time:F1} score={sim.State.score[0]}:{sim.State.score[1]}");
                fpsWindow = 0; fpsFrames = 0;
            }
            if (bench)
            {
                if (!Application.isBatchMode && !shot1 && !ViewModelTest && elapsed > 8f) { shot1 = true; ScreenCapture.CaptureScreenshot(shotPrefix + "1.png"); }
                if (!Application.isBatchMode && !shot2 && !ViewModelTest && elapsed > 14f) { shot2 = true; hudFrame=Time.frameCount; ScreenCapture.CaptureScreenshot(shotPrefix + "2.png"); }
                if (photo && hudFrame!=Time.frameCount && elapsed > 9f && elapsed >= photoNext && photoIndex < 6)
                {
                    int target = -1;
                    for (int i = 0; i < sim.State.players.Length; i++)
                    {
                        int k = (1 + i) % sim.State.players.Length;
                        if (k != local && sim.State.players[k].Up) { target = k; break; }
                    }
                    if (target >= 0)
                    {
                        var p = sim.State.players[target];
                        Vector3 center = p.position + Vector3.up * 1.02f;
                        float offs = 180f + photoIndex % 4 * 90f;
                        view.transform.position = center + Quaternion.Euler(0, p.yaw + offs, 0) * new Vector3(0, .22f, 2.5f);
                        view.transform.LookAt(center);
                        view.fieldOfView = 45f;
                        drawing.HideEquipmentForPhoto();
                        ScreenCapture.CaptureScreenshot(shotPrefix + "_p" + photoIndex + ".png");
                        UnityEngine.Debug.Log($"NLBENCH photo {photoIndex} target={target} pos={p.position} yaw={p.yaw:F0} speed={p.speed:F1} up={p.Up}");
                        photoIndex++;
                        photoNext = elapsed + 1.3f;
                    }
                }
                if (elapsed >= benchSeconds)
                {
                    // dt is clamped for simulation stability. Software rendering may take
                    // longer than 100 ms so also report real frame throughput independently.
                    double wall=Time.realtimeSinceStartupAsDouble-benchStart;
                    UnityEngine.Debug.Log($"NLBENCH WALL seconds={wall:F3} fps={frames/System.Math.Max(.001,wall):F2}");
                    UnityEngine.Debug.Log($"NLBENCH DONE mode={mode} seconds={elapsed:F1} avgFps={frames / elapsed:F1} minFps1s={fpsMin:F1} simMsPerTick={(ticks > 0 ? simMs / ticks : 0):F3} worstSimMs={worstSimMs:F2} drawMsPerFrame={(drawMs / frames):F3} ticks={ticks} frames={frames} score={sim.State.score[0]}:{sim.State.score[1]} time={sim.State.time:F1} finished={sim.State.finished}");
                    guestHall?.Dispose();guestHall=null;
            if (drawing != null) { drawing.Dispose(); drawing = null; }
                    if (sim != null) { sim.Dispose(); sim = null; }
                    enabled = false;
                    Application.Quit(0);
                }
            }
        }

        // Exercise real hit resolution and the rendered HUD in an isolated offline benchmark.
        void FeedbackCheck()
        {
            if(elapsed<1+feedbackFrame*1.2f || feedbackFrame>5) return;
            var s=sim.State;
            switch(feedbackFrame)
            {
                case 0: s.Hit(s.players[1],s.players[0],32);break;
                case 1: s.Hit(s.players[0],s.players[1],100);break;
                case 2: s.Hit(s.players[3],s.players[0],100);break;
                case 3: sim.Input[2].aid=true;break;
                case 4: break;
                case 5: sim.Input[1].jump=true;break;
            }
            if(feedbackFrame!=3) ScreenCapture.CaptureScreenshot(shotPrefix+"_event"+feedbackFrame+".png");
            feedbackFrame++;
        }

        void ViewModelShowcase()
        {
            int k = (int)(elapsed / 2.2f);
            if (k < 8 && k != vmWindow)
            {
                vmWindow = k;
                vmAim = k >= 4;
                sim.State.players[local].weapon = k % 4;
            }
            if (k < 8 && !vmShot[k] && elapsed >= (k + .8f) * 2.2f)
            {
                vmShot[k] = true;
                ScreenCapture.CaptureScreenshot(shotPrefix + "_vm" + (k % 4) + (vmAim ? "_ads" : "") + ".png");
                UnityEngine.Debug.Log("NLBENCH vm " + (k % 4) + " ads=" + vmAim);
            }
            // Fire once per window (paused state, no simulation step): the viewmodel sees flash jump -> kick, muzzle flash, shell, tracer.
            if (k < 8 && !vmFired[k] && elapsed >= k * 2.2f + 1.32f)
            {
                vmFired[k] = true;
                sim.State.players[local].flash += 1f;
                sim.State.players[local].shots++;
            }
            if (k < 8 && !vmKickShot[k] && elapsed >= k * 2.2f + 1.36f)
            {
                vmKickShot[k] = true;
                ScreenCapture.CaptureScreenshot(shotPrefix + "_vm" + (k % 4) + (vmAim ? "_ads" : "") + "_fire.png");
            }
        }

        // Soft circular aperture for the SCOUT scope: transparent inside, near-black outside.
        static Texture2D ScopeMask()
        {
            if (scopeMask != null) return scopeMask;
            int n = 256;
            scopeMask = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((r - .983f) / .012f));
                    px[y * n + x] = new Color32(4, 6, 5, (byte)(a * 252));
                }
            scopeMask.SetPixels32(px);
            scopeMask.wrapMode = TextureWrapMode.Clamp;
            scopeMask.Apply();
            return scopeMask;
        }

        static void Panel(Rect rect, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Text(float x, float y, int size, Color color, string value, float width = 900f, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            label.fontSize = size; label.alignment = anchor; label.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, size * 1.4f), value, label);
        }
        static string KeyHint(string action)
        {
            string key=Bindings.Name(action);
            switch(key)
            {
                case "Mouse1":return "左键";
                case "Mouse2":return "右键";
                case "Mouse3":return "中键";
                case "Mouse4":return "侧键1";
                case "Mouse5":return "侧键2";
                case "LeftCtrl":return "左Ctrl";
                case "RightCtrl":return "右Ctrl";
                case "LeftShift":return Bindings.BothShift?"Shift":"左Shift";
                case "RightShift":return "右Shift";
                case "Space":return "空格";
                case "LeftArrow":return "←";
                case "RightArrow":return "→";
                case "UpArrow":return "↑";
                case "DownArrow":return "↓";
                default:return key;
            }
        }
        void PauseHint(float x,float y,string value)
        {
            label.fontSize=15;
            float width=label.CalcSize(new GUIContent(value)).x;
            Text(x+30,y,width>436?Mathf.Max(10,Mathf.FloorToInt(15*436f/width)):15,Color.white,value,436);
        }
        bool Button(float x, float y, float width, string value)
        {
            var rect = new Rect(x, y, width, 46);
            bool hover = rect.Contains(Event.current.mousePosition);
            Panel(rect, hover ? new Color(1, .72f, .4f) : new Color(.19f, .26f, .31f));
            label.fontSize = 19; label.alignment = TextAnchor.MiddleLeft;
            label.normal.textColor = hover ? new Color(.08f, .09f, .1f) : Color.white;
            if (MobilePad.ButtonAt(rect, GUIContent.none, GUIStyle.none)) return true;
            GUI.Label(new Rect(x + 14, y, width - 20, 46), MobilePad.Active?MobilePad.Hint(value):value, label);
            return false;
        }
        void Bar(float x, float y, float width, float height, float fill, Color color)
        {
            Panel(new Rect(x, y, width, height), new Color(.02f, .03f, .05f, .8f));
            Panel(new Rect(x + 2, y + 2, Mathf.Max(0, (width - 4) * Mathf.Clamp01(fill)), height - 4), color);
        }

        void OnGUI()
        {
            // MobilePad samples touches in Update and accepts taps only on Repaint.
            // Skip IMGUI layout and pointer passes, including deployment physics queries.
            if(MobilePad.Active && Event.current.type!=EventType.Repaint)return;
            if (bench && !ViewModelTest && !feedbackTest && !reel && !deploymentTest && hudFrame!=Time.frameCount) return;
            MatchState state = online ? (room != null ? room.State : null) : (sim != null ? sim.State : null);
            if (state == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0) };
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            if(checkingBindings){tour.BindMenu(w,h);return;}
            var s = state;
            var me = s.players[local];
            if(me.staging && !paused && !s.finished){DeploymentPanel(s,me,w,h);return;}
            if(dive>0 && !paused && !s.finished) return;
            bool scoped = me.Up && (!paused || ViewModelTest) && !s.finished && drawing != null && me.weapon == 2 && drawing.Ads >= .87f;
            if (me.Up && !paused && !s.finished && !scoped)
            {
                Reticle(w*.5f,h*.5f,me,s.Sport);
            }
            if (scoped)
            {
                float r = Mathf.Min(w, h) * .5f * .91f;
                var dark = new Color(.016f, .022f, .02f, .986f);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(w / 2 - r, h / 2 - r, r * 2, r * 2), ScopeMask(), ScaleMode.StretchToFill, true);
                Panel(new Rect(0, 0, w / 2 - r + 1, h), dark);
                Panel(new Rect(w / 2 + r - 1, 0, w / 2 - r + 1, h), dark);
                Panel(new Rect(w / 2 - r - 1, 0, r * 2 + 2, h / 2 - r + 1), dark);
                Panel(new Rect(w / 2 - r - 1, h / 2 + r - 1, r * 2 + 2, h / 2 - r + 1), dark);
                var hair = new Color(.1f, .08f, .07f, .9f);
                Panel(new Rect(w / 2 - r * .55f, h / 2 - 1, r * .55f, 2), hair);
                Panel(new Rect(w / 2, h / 2 - 1, r * .55f, 2), hair);
                Panel(new Rect(w / 2 - 1, h / 2 - r * .55f, 2, r * .55f), hair);
                Panel(new Rect(w / 2 - 1, h / 2, 2, r * .55f), hair);
                for (int i = 1; i <= 5; i++)
                {
                    float d = r * .086f * i;
                    float c = (i % 2 == 0) ? 8f : 5f;
                    Panel(new Rect(w / 2 + d - 1, h / 2 - c, 2, c), hair);
                    Panel(new Rect(w / 2 - d - 1, h / 2 - c, 2, c), hair);
                    Panel(new Rect(w / 2 - c, h / 2 + d - 1, c, 2), hair);
                    Panel(new Rect(w / 2 - c, h / 2 - d - 1, c, 2), hair);
                }
                Panel(new Rect(w / 2 - 3, h / 2 - 3, 6, 6), new Color(.27f, .055f, .035f, 1));
                Panel(new Rect(w / 2 - 1.5f, h / 2 - 1.5f, 3, 3), new Color(1, .45f, .32f, 1));
            }
            if (bench && !feedbackTest && !reel && !deploymentTest && hudFrame!=Time.frameCount) return;
            Overlay(s,me,w,h,scoped);
            if(!paused && !s.finished)MobilePad.Draw(font,me,aim,transferLabel,!s.Defuse || s.mission.HasGun(local));
            if(!s.finished && !paused) return;
            float x=w*.5f-248,y=h*.5f-184;
            Panel(new Rect(x,y,496,368),Ink);
            Panel(new Rect(x,y,106,4),Gold);
            FieldUI.Badge(x+394,y+27,66,Gold);
            Text(x+29,y+24,14,Gold,"战犬：决战工附     /     "+MatchState.Modes[(int)s.mode]);
            if(s.finished)
            {
                string result=s.winner<0?"平局":s.winner==me.Side?"对战胜利":"对战失利";
                Text(x+27,y+57,38,Color.white,result);
                Text(x+30,y+123,18,Ice,"蓝队   "+s.score[0]);
                Text(x+180,y+123,18,Ember,"橙队   "+(s.Assault?(3-s.stage)+" 区":s.score[1].ToString()));
                string[] keys=s.Defuse?new[]{"淘汰","目标","阵亡","积分"}:new[]{s.Sport?"触碰":"击倒",s.Sport?"夺旗":"占领","救援","积分"};
                int[] values={me.tags,me.captures,s.Defuse?me.deaths:me.revives,me.points};
                for(int i=0;i<4;i++)
                {
                    float bx=x+30+110*i;
                    Panel(new Rect(bx,y+173,104,82),Shadow);
                    Text(bx,y+180,15,FieldUI.Pale,keys[i],104,Middle);
                    Text(bx,y+206,27,Color.white,values[i].ToString(),104,Middle);
                }
                if(Button(x+30,y+290,436,"返回主页      Enter")){Exit();return;}
            }
            else
            {
                Text(x+27,y+54,34,Color.white,online?"对战菜单":"暂停对战");
                Text(x+30,y+108,15,Gold,online?"联机期间对局继续":"操作说明");
                if(MobilePad.Active)
                {
                    Text(x+30,y+137,17,Color.white,"左侧移动，推满疾跑。右侧滑动转向。");
                    Text(x+30,y+166,16,Color.white,s.Sport?"轻触对手，带旗返回己方基地。":"点瞄准开关瞄镜，按住开火可拖动。点弹药栏切枪。");
                    if(Button(x+29,y+191,437,"画质    "+NorthlineQuality.Names[NorthlineQuality.Mode]))CycleQuality();
                }
                else
                {
                    var move=KeyHint("W")+KeyHint("A")+KeyHint("S")+KeyHint("D");
                    PauseHint(x,y+141,move+" 移动   "+KeyHint("LeftShift")+" 疾跑   "+KeyHint("Space")+" 跳跃   "+KeyHint("C")+" 蹲姿   F3 画质");
                    PauseHint(x,y+170,KeyHint("Mouse1")+(s.Sport?" 触碰      携旗回到己方基地得分":
                        " 开火   "+KeyHint("Mouse2")+" 瞄准   "+KeyHint("R")+" 换弹   "+KeyHint("V")+" 切枪   "+KeyHint("G")+" 手雷"));
                    if(!s.Sport)PauseHint(x,y+199,s.Defuse?KeyHint("B")+" 购买   "+KeyHint("E")+" 互动   "+KeyHint("T")+" 切刀   "+KeyHint("J")+" 丢换":
                        KeyHint("E")+" 救援   "+KeyHint("X")+" 装备   "+KeyHint("Q")+" 标记   "+KeyHint("H")+" 请求   "+KeyHint("T")+" 切刀");
                }
                if(Button(x+30,y+238,436,"继续对战      Esc")) TogglePause();
                if(Button(x+30,y+291,436,"返回主页      0")){Exit();return;}
            }
        }
    }
}
