using System.Net;
using System.Net.Sockets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Northline
{
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class CampusTour : MonoBehaviour
    {
        public Camera view;
        public Font font;
        public static readonly Vector3 StartPoint = new Vector3(13, .005f, -12);
        // Unity looks along +Z. The source snapshots use a horizontal FOV and one intentional roll.
        static readonly Vector3[] Eyes = {
            new Vector3(-56,67,59), new Vector3(5.4f,3.98f,36.6f), new Vector3(5.4f,3.98f,36.6f),
            new Vector3(-31,1.69f,84), new Vector3(24.4f,1.65f,29.36f), new Vector3(50,1.72f,87.3f),
            new Vector3(-52.4f,1.67f,72.7f), new Vector3(-5,26,82)
        };
        static readonly Vector3[] Targets = {
            new Vector3(-8,1,131), new Vector3(20.3f,3.5f,-31), new Vector3(36,3.49f,5.04f),
            new Vector3(5,4,127), new Vector3(20.83f,3.01f,27.7f), new Vector3(35.97249f,1.95999f,94.9923f),
            new Vector3(-63.1f,2,68.8f), new Vector3(-51,1,86)
        };
        static readonly float[] Fov = {58, 52, 52, 80, 53, 89.91f, 81, 76};
        static readonly string[] Names = {"步行", "冬季操场", "礼堂", "三联球场", "篮架", "蓝顶楼", "校门", "林荫草坪"};
        CharacterController body;
        float yaw = -.44f * Mathf.Rad2Deg, pitch, vertical;
        Vector3 velocity;
        int shot;
        bool home = true, paused, showInfo = true;
        GUIStyle label;
        MatchSession match;
        // Home-screen battle setup and the LAN lobby.
        GameMode chosen = GameMode.Conquest;
        int side, screen, lobbyRole;
        MatchRoom room;
        string status = "", address = "";
        bool pad;
        string ips;
        float refreshIps;
        void CreateRoom(bool internet)
        {
            pad=false;
            try
            {
                room=internet?MatchRoom.Remote(chosen,side,lobbyRole):MatchRoom.Host(chosen,side,lobbyRole);
                status="";
            }
            catch(System.Exception){status="无法建房，请检查网络或端口 29739";}
        }
        void PasteInvite()
        {
            try
            {
                string code=(GUIUtility.systemCopyBuffer??"").Trim();
                if(room!=null){room.Punch(code);status="已发送回连请求";return;}
                if(code.StartsWith("NL1-")){room=MatchRoom.Remote(chosen,side,lobbyRole,code);status="";}
                else {address=code;JoinRoom();}
            }
            catch(System.Exception){status="请先复制本房间的有效邀请码或回连码";}
        }
        void AddressPad(float x,float y)
        {
            Panel(new Rect(x,y,680,560),FieldUI.Navy);
            TextAt(x+36,y+26,25,Color.white,"输入房主的局域网地址");
            TextAt(x+36,y+92,28,FieldUI.Amber,address+"|");
            string[] keys={"1","2","3","4","5","6","7","8","9",".","0","删除"};
            for(int i=0;i<12;i++)
                if(MenuAction(x+36+205*(i%3),y+158+72*(i/3),194,64,keys[i],""))
                {
                    if(i==11){if(address.Length>0)address=address.Substring(0,address.Length-1);}
                    else if(address.Length<15)address+=keys[i];
                }
            if(MenuAction(x+36,y+470,195,56,"取消",""))pad=false;
            if(MenuAction(x+242,y+470,195,56,"清空",""))address="";
            if(MenuAction(x+447,y+470,195,56,"加入","",true)){pad=false;JoinRoom();}
        }

        void Start()
        {
            body = GetComponent<CharacterController>();
            NorthlineQuality.Init();
            chosen=GameMode.Defusal;
            if(MobilePad.Active)
            {
                Screen.sleepTimeout=SleepTimeout.NeverSleep;
                MobilePad.Verify();
                MobilePad.Sample(MobilePad.Page.Menu);
                Debug.Log("NLMOBILE touch OK");
            }
            // Immutable campus geometry is never used for runtime queries. Collision uses boxes.
            // Release the CPU copy only in the player, leaving imported editor meshes editable.
            if(!Application.isEditor)
            {
                var campus=GameObject.Find("旧城校区");
                if(campus)foreach(var item in campus.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=item.sharedMesh;
                    if(mesh && mesh.isReadable)mesh.UploadMeshData(true);
                }
            }
            if(!Application.isEditor)
            {
                var alternate=GameObject.Find("旧城校区")?.GetComponent<DefusalSurface>();
                if(alternate)foreach(var mesh in alternate.cut)
                    if(mesh && mesh.isReadable)mesh.UploadMeshData(true);
            }
            ShowHome();
            var args = System.Environment.GetCommandLineArgs();
            if(CheckLinkArgs(args))return;
            if(System.Array.IndexOf(args,"-northline-defusal")>=0)
            {
                StartMatch(GameMode.Defusal);
                match.StartCoroutine(match.DefusalCheck());return;
            }
            int bench = System.Array.IndexOf(args, "-northline-bench");
            bool photo = System.Array.IndexOf(args, "-northline-photo") >= 0;
            MatchSession.ViewModelTest = System.Array.IndexOf(args, "-northline-vm") >= 0;
            int qualityArg = System.Array.IndexOf(args, "-nl-quality");
            if (qualityArg >= 0 && qualityArg + 1 < args.Length) NorthlineQuality.Apply(int.Parse(args[qualityArg + 1]));
            if (bench >= 0 || photo)
            {
                float seconds = 20f;
                if (bench + 1 < args.Length) float.TryParse(args[bench + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out seconds);
                StartMatch(System.Array.IndexOf(args,"-northline-feedback")>=0 ? GameMode.Breakthrough : GameMode.Conquest, true, seconds, photo);
                return;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-northline-verify") >= 0)
                StartCoroutine(CheckPlayer());
        }

        public void StartMatch(GameMode mode, bool bench = false, float seconds = 20f, bool photo = false, int team = 0)
        {
            if (match != null) return;
            enabled = false;
            body.enabled = false;
            match = gameObject.AddComponent<MatchSession>();
            match.Begin(view, font, this, mode, bench, seconds, photo, team);
        }

        void StartOnline()
        {
            var joined = room;
            room = null; screen = 0; status = "";
            enabled = false;
            body.enabled = false;
            match = gameObject.AddComponent<MatchSession>();
            match.BeginOnline(view, font, this, joined);
        }

        public void ReturnFromMatch()
        {
            match = null;
            body.enabled = true;
            enabled = true;
            ShowHome();
        }

        // Exercise the actual player, including the packaged shaders, input backend and controller.
        System.Collections.IEnumerator CheckPlayer()
        {
            yield return new WaitForSecondsRealtime(2.6f);
            var prefix=System.IO.Path.Combine(Application.dataPath,"..","nlbench_");
            if (!Application.isBatchMode) ScreenCapture.CaptureScreenshot(prefix+"home.png");
            yield return null;
            screen=1;
            yield return null;
            if (!Application.isBatchMode) ScreenCapture.CaptureScreenshot(prefix+"lobby.png");
            yield return null;
            screen=0;
            yield return StoryPlayerCheck(prefix);
            for (int i=1; i<=7; ++i)
            {
                SelectView(i);
                yield return null;
                if ((view.transform.position-Eyes[i]).sqrMagnitude > .001f)
                {
                    Debug.LogError("Northline player camera " + i);
                    Application.Quit(1);
                    yield break;
                }
            }
            SelectView(0);
            for (int i=0; i<25; ++i) yield return null;
            bool ok = body.isGrounded && Mathf.Abs(transform.position.y) < .1f && font;
            ShowHome();
            Debug.Log("Northline player check: " + ok);
            Application.Quit(ok ? 0 : 1);
        }

        // Bound idle work on high-refresh displays. Live play keeps the original sync
        // setting, and MatchSession owns its own benchmark frame policy.
        static void IdleScreen(bool idle)
        {
            if(!Application.isPlaying)return;
            if(MobilePad.Active){NorthlineQuality.MobileFrameRate(idle);return;}
            QualitySettings.vSyncCount=idle?0:1;
            Application.targetFrameRate=idle?30:144;
        }

        public void ShowHome()
        {
            if (room != null) { room.Dispose(); room = null; }
            screen = 0; status = "";
            home = true;
            IdleScreen(true);
            location = 0;
            paused = false;
            if (Application.isPlaying) Lock(false);
            Place(0);
        }

        static void Lock(bool active)
        {
            if(MobilePad.Active)active=false;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        void OnDisable() { if(story!=null) CloseStory(false); Lock(false); }
        void OnApplicationFocus(bool focused)
        {
            if(!focused)MobilePad.Reset();
            if(story!=null){ if(!focused) PauseStory(); return; }
            if (!focused && !home) { paused = true; Lock(false); }
        }

        void Place(int id)
        {
            view.transform.SetPositionAndRotation(Eyes[id], Quaternion.LookRotation(Targets[id] - Eyes[id]));
            if (id == 5) view.transform.Rotate(0, 0, -.115f * Mathf.Rad2Deg, Space.Self);
            view.fieldOfView = id == 0 ? 58 : Camera.HorizontalToVerticalFieldOfView(Fov[id], view.aspect);
        }

        public void SelectView(int id)
        {
            if (id < 0 || id >= Eyes.Length) return;
            home = paused = false;
            IdleScreen(false);
            shot = id;
            if (Application.isPlaying) Lock(true);
            if (id != 0) Place(id);
            else WalkView();
        }

        void WalkView()
        {
            view.fieldOfView = 70;
            view.transform.SetPositionAndRotation(transform.position + Vector3.up * 1.63f, Quaternion.Euler(pitch, yaw, 0));
        }

        static string SlotName(int slot) => (slot % 2 == 0 ? "蓝队 " : "橙队 ") + (slot / 2 + 1) + " 号位";

        static string LocalAddresses()
        {
            try
            {
                var list = new System.Collections.Generic.List<string>();
                foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
                if (list.Count == 0) list.Add("127.0.0.1");
                return string.Join("   /   ", list.ToArray());
            }
            catch { return "127.0.0.1"; }
        }

        void JoinRoom()
        {
            try { room = MatchRoom.Join(address, lobbyRole); status = "正在连接 " + address + " …"; }
            catch (System.FormatException) { status = "地址格式不对，正确写法例如 192.168.1.20"; }
            catch (System.Exception) { status = "加入失败：" + address; }
        }

        void UpdateLobby(bool escape, bool enter, bool hostKey, bool joinKey, bool roleKey, bool readyKey, int digit, bool period, bool backspace)
        {
            if(pad && escape){pad=false;return;}
            if (room != null)
            {
                try { room.Pump(Mathf.Min(Time.unscaledDeltaTime, .1f)); }
                catch (System.TimeoutException) { status = room.Internet?"直连超时，可交换回连码重试。网络受限时需要中继。":"连接超时，已退出房间"; room.Dispose(); room = null; return; }
                catch (System.Exception) { room.Dispose(); room = null; status = "连接断开，已退出房间"; return; }
                if (room.State != null) { StartOnline(); return; }
            }
            if (escape)
            {
                if (room != null) { room.Dispose(); room = null; status = ""; }
                else { screen = 0; status = ""; }
                return;
            }
            if (room == null)
            {
                if (roleKey) lobbyRole = (lobbyRole + 1) % 4;
                if (backspace && address.Length > 0) address = address.Substring(0, address.Length - 1);
                if (digit >= 0 && address.Length < 15) address += (char)('0' + digit);
                if (period && address.Length < 15) address += '.';
                if (hostKey)
                {
                    CreateRoom(false);
                }
                else if (joinKey) JoinRoom();
                return;
            }
            if (roleKey) { lobbyRole = (lobbyRole + 1) % 4; room.SetRole(lobbyRole); }
            if (!room.Hosting && readyKey) room.ToggleReady();
            if (room.Hosting && enter && room.CanStart)
            {
                room.Begin();
                if (room.State != null) StartOnline();
            }
        }

        void Update()
        {
            if(Bindings.open)
            {
                if(MobilePad.Active)MobilePad.Sample(MobilePad.Page.Menu);
#if ENABLE_INPUT_SYSTEM
                else Bindings.Capture();
#endif
                return;
            }
            if(MobilePad.Active)
            {
                if(!home && !paused || story!=null && story.Locked)NorthlineQuality.Budget();
                bool reading=story?.run!=null && story.memory==null && (story.run.Brief||story.run.Now.Scene);
                var page=story!=null?(story.gallery!=null?MobilePad.Page.Album:
                    !story.Locked?MobilePad.Page.Menu:reading?MobilePad.Page.Reading:story.run.Extended || story.memory!=null?MobilePad.Page.Narrative:MobilePad.Page.Story):
                    home || paused || screen==1?MobilePad.Page.Menu:MobilePad.Page.Tour;
                MobilePad.Sample(page);
                bool back=MobilePad.Down(MobilePad.Key.Pause);
                if(story!=null)UpdateStory(MobilePad.Move,MobilePad.Look,MobilePad.Sprint,
                    MobilePad.Down(MobilePad.Key.Continue),false,back,false,false,-1);
                else if(screen==1)UpdateLobby(false,false,false,false,false,false,-1,false,false);
                else if(!home && !paused)MoveTour(MobilePad.Move,MobilePad.Look,MobilePad.Sprint,MobilePad.Down(MobilePad.Key.Jump),back,
                    MobilePad.Down(MobilePad.Key.Next)?(shot+1)%8:-1);
                return;
            }
            Vector2 move, look;
            bool escape, jump, sprint, enter, help, fullscreen, battle;
            bool qualityKey = false;
            bool mKey = false, nKey = false, lKey = false, roleKey = false, readyKey = false, hostKey = false, joinKey = false, period = false, backspace = false;
            int requested = -1, digit = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if(kb==null)
            {
                if(screen==1)UpdateLobby(false,false,false,false,false,false,-1,false,false);
                return;
            }
            escape = kb.escapeKey.wasPressedThisFrame;
            jump = kb.spaceKey.wasPressedThisFrame;
            enter = kb.enterKey.wasPressedThisFrame;
            help = kb.f1Key.wasPressedThisFrame;
            fullscreen = kb.f11Key.wasPressedThisFrame;
            battle = kb.bKey.wasPressedThisFrame;
            mKey = kb.mKey.wasPressedThisFrame;
            nKey = kb.nKey.wasPressedThisFrame;
            lKey = kb.lKey.wasPressedThisFrame;
            roleKey = kb.kKey.wasPressedThisFrame;
            readyKey = kb.rKey.wasPressedThisFrame;
            hostKey = kb.hKey.wasPressedThisFrame;
            joinKey = kb.jKey.wasPressedThisFrame;
            qualityKey = kb.f3Key.wasPressedThisFrame;
            period = kb.periodKey.wasPressedThisFrame;
            backspace = kb.backspaceKey.wasPressedThisFrame;
            for (int i=0; i<=9; i++)
                if (kb[(Key)((int)Key.Digit0+i)].wasPressedThisFrame) digit = i;
            sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            move = new Vector2(kb.dKey.ReadValue()-kb.aKey.ReadValue(),kb.wKey.ReadValue()-kb.sKey.ReadValue());
            look = Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue() * .135f;
            for (int i=0; i<=(story!=null?8:7); i++)
                if (kb[i==0 ? Key.Digit0 : (Key)((int)Key.Digit1+i-1)].wasPressedThisFrame) requested = i;
#else
            escape = Input.GetKeyDown(KeyCode.Escape);
            jump = Input.GetKeyDown(KeyCode.Space);
            enter = Input.GetKeyDown(KeyCode.Return);
            help = Input.GetKeyDown(KeyCode.F1);
            fullscreen = Input.GetKeyDown(KeyCode.F11);
            battle = Input.GetKeyDown(KeyCode.B);
            mKey = Input.GetKeyDown(KeyCode.M);
            nKey = Input.GetKeyDown(KeyCode.N);
            lKey = Input.GetKeyDown(KeyCode.L);
            roleKey = Input.GetKeyDown(KeyCode.K);
            readyKey = Input.GetKeyDown(KeyCode.R);
            hostKey = Input.GetKeyDown(KeyCode.H);
            joinKey = Input.GetKeyDown(KeyCode.J);
            qualityKey = Input.GetKeyDown(KeyCode.F3);
            period = Input.GetKeyDown(KeyCode.Period);
            backspace = Input.GetKeyDown(KeyCode.Backspace);
            for (int i=0; i<=9; i++) if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))) digit = i;
            sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            move = new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                               (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 1.35f;
            for (int i=0; i<=(story!=null?8:7); i++) if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))) requested=i;
#endif
            if (fullscreen) Screen.fullScreen = !Screen.fullScreen;
            if(story!=null)
            {
                UpdateStory(move,look,sprint,enter,jump,escape,hostKey,roleKey,requested);
                return;
            }
            if (help) showInfo = !showInfo;
            if (qualityKey) NorthlineQuality.Next();
            if (screen == 1)
            {
                UpdateLobby(escape, enter, hostKey, joinKey, roleKey, readyKey, digit, period, backspace);
                return;
            }
            if (home || paused)
            {
                if (home)
                {
#if ENABLE_INPUT_SYSTEM
                    if(kb.cKey.wasPressedThisFrame){OpenStory();return;}
#else
                    if(Input.GetKeyDown(KeyCode.C)){OpenStory();return;}
#endif
                    if (mKey) chosen = (GameMode)(((int)chosen + 1) % MatchState.Modes.Length);
                    if (nKey) side = 1 - side;
                    if (lKey) { screen = 1; status = ""; return; }
                }
                if (battle && home) { StartMatch(chosen, false, 20f, false, side); return; }
                if (enter || (escape && paused)) SelectView(home ? 0 : shot);
                else if (requested >= 0) SelectView(requested);
                return;
            }
            MoveTour(move,look,sprint,jump,escape,requested);
        }
        void MoveTour(Vector2 move,Vector2 look,bool sprint,bool jump,bool escape,int requested)
        {
            if (escape) { paused = true; Lock(false); return; }
            if (requested >= 0) SelectView(requested);
            if (move.sqrMagnitude > 0) shot = 0;
            if (shot != 0) { Place(shot); return; }

            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -79.64f, 79.64f);
            float dt = Mathf.Min(Time.deltaTime, .06f);
            var desired = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(new Vector3(move.x,0,move.y), 1);
            velocity = Vector3.MoveTowards(velocity, desired * (sprint ? 8.9f : 5.6f), dt * (body.isGrounded ? 43 : 15));
            vertical = body.isGrounded ? (jump ? 6.35f : -2) : Mathf.Max(-28, vertical - dt * 20.5f);
            body.Move((velocity + Vector3.up * vertical) * dt);
            if (transform.position.y < -3)
            {
                body.enabled = false;
                transform.position = StartPoint;
                body.enabled = true;
                velocity = Vector3.zero;
                vertical = 0;
            }
            WalkView();
        }

        void LobbyGui(float w, float h)
        {
            float x = w / 2 - 340, y = h / 2 - 280;
            if(pad){AddressPad(x,y);return;}
            if(ips==null || Time.unscaledTime>=refreshIps){ips=LocalAddresses();refreshIps=Time.unscaledTime+8;}
            Color dim = new Color(.66f, .74f, .82f), bright = Color.white, accent = new Color(1f, .85f, .6f);
            Panel(new Rect(0,0,w,h),new Color(.01f,.03f,.05f,.54f));
            Panel(new Rect(x,y,680,560),FieldUI.Navy);
            Panel(new Rect(x,y,150,4),FieldUI.Amber);
            FieldUI.Badge(x+590,y+23,62,FieldUI.Amber);
            Panel(new Rect(x + 28, y + 32, 4, 18), new Color(1, .68f, .32f));
            TextAt(x + 44, y + 20, 15, accent, "战犬：决战工附    /    跨端联机");
            TextAt(x + 28, y + 52, 38, bright, room == null ? "联机大厅" : (room.Hosting ? "联机房间 · 房主" : "联机房间 · 客机"));
            if (room == null)
            {
                TextAt(x + 28, y + 108, 17, bright, chosen==GameMode.Defusal?"爆破行动    /    二号院    ·    3 对 3    ·    每回合购买装备":$"模式  {MatchState.Modes[(int)chosen]}      队伍  {(side == 0 ? "蓝队" : "橙队")}      兵种  {MatchState.Roles[lobbyRole]}（K 切换）");
                TextAt(x + 28, y + 140, 14, dim, "同一网络用下方地址。异地请建异地房，复制邀请码发给朋友。");
                Panel(new Rect(x + 28, y + 166, 624, 42), new Color(.05f, .09f, .13f, .95f));
                TextAt(x + 42, y + 166, 19, accent, ips,600);
                if (Button(x + 28, y + 222, 300, "局域网建房      H"))
                {
                    CreateRoom(false);
                    return;
                }
                if (chosen!=GameMode.Defusal && Button(x + 340, y + 222, 312, "切换兵种      K")) lobbyRole = (lobbyRole + 1) % 4;
                TextAt(x + 28, y + 288, 14, dim, "局域网加入    /    点击输入房主地址，或直接输入数字和小数点");
                Panel(new Rect(x + 28, y + 312, 420, 46), new Color(.05f, .09f, .13f, .95f));
                TextAt(x + 42, y + 316, 20, bright, address.Length==0?"点击输入 IP":address,380);
                if(MobilePad.ButtonAt(new Rect(x+28,y+312,420,46),GUIContent.none,GUIStyle.none)){pad=true;return;}
                if (Button(x + 456, y + 311, 196, "加入房间  J")) { JoinRoom(); return; }
                if(Button(x+28,y+370,300,"异地建房")){CreateRoom(true);return;}
                if(Button(x+340,y+370,312,"粘贴邀请码加入")){PasteInvite();return;}
                TextAt(x+28,y+418,14,dim,"异地直连会向 STUN 查询公网地址。邀请码含地址，仅与信任的朋友分享。");
                if(Button(x+28,y+458,300,"返回主页      Esc")){screen=0;status="";return;}
                if(Button(x+340,y+458,312,"切换模式    "+MatchState.Modes[(int)chosen]))chosen=(GameMode)(((int)chosen+1)%MatchState.Modes.Length);
                if (!string.IsNullOrEmpty(status)) TextAt(x + 28, y + 518, 15, accent, status);
            }
            else
            {
                var seats = room.Seats;
                if(room.Internet && (room.Hosting || room.Slot<0))
                {
                    string help=room.NoAddress?"暂未取得公网地址，检查 UDP 网络或改用局域网":
                        room.Code==null?"正在查询公网地址…":room.Hosting?"复制邀请码发给朋友。若对方连不上，粘贴对方发来的回连码。":
                        "若未连上，复制回连码发给房主，请房主点粘贴回连码。";
                    TextAt(x+28,y+350,15,accent,help);
                    if(room.Code!=null && Button(x+340,y+452,312,room.Hosting?"复制邀请码":"复制回连码"))
                    {GUIUtility.systemCopyBuffer=room.Code;status="已复制";}
                    if(room.Hosting && Button(x+340,y+502,312,"粘贴回连码")){PasteInvite();return;}
                    TextAt(x+28,y+506,14,dim,status,305);
                }
                else if(room.Hosting)TextAt(x+28,y+350,15,accent,"房主地址    "+ips,624);
                string mine = room.Slot < 0 ? "等待房主分配位置…" : room.Mode==GameMode.Defusal?"爆破行动   /   二号院      "+SlotName(room.Slot):$"你是 {SlotName(room.Slot)}  ·  {MatchState.Roles[seats.role[room.Slot]]}";
                TextAt(x + 28, y + 108, 17, accent, mine);
                for (int i = 0; i < 6; i++)
                {
                    float ry = y + 142 + i * 36;
                    bool on = seats.present[i], left = i % 2 == 0;
                    Color bg = on ? (left ? new Color(.10f, .24f, .40f, .92f) : new Color(.42f, .24f, .09f, .92f)) : new Color(.07f, .09f, .12f, .75f);
                    Panel(new Rect(x + 28, ry, 624, 32), bg);
                    if (on)
                        TextAt(x + 42, ry, 16, bright, (i == room.Slot ? "▶ " : "   ") + SlotName(i) + "   " + (room.Mode==GameMode.Defusal?"":MatchState.Roles[seats.role[i]]) + "   " + (seats.ready[i] ? "已准备" : "未准备") + (i == room.Slot ? "（你）" : ""));
                    else
                        TextAt(x + 42, ry, 16, new Color(.5f, .56f, .62f), "   " + SlotName(i) + "   空位");
                }
                float by = y + 366;
                if (room.Hosting)
                {
                    if (room.CanStart)
                    {
                        if (Button(x + 28, by + 28, 300, "开始对战      Enter")) { room.Begin(); if (room.State != null) StartOnline(); return; }
                    }
                    else
                    {
                        Panel(new Rect(x + 28, by + 28, 300, 48), new Color(.14f, .18f, .22f, .75f));
                        TextAt(x + 44, by + 28, 17, new Color(.6f, .66f, .72f), room.Seats.Count < 2 ? "等待玩家加入（至少 2 人）" : "等待所有玩家准备…");
                    }
                    if (room.Mode!=GameMode.Defusal && Button(x + 340, by + 28, 312, "切换兵种      K")) { lobbyRole = (lobbyRole + 1) % 4; room.SetRole(lobbyRole); }
                }
                else
                {
                    if (room.Slot>=0 && Button(x + 28, by + 28, 300, room.Ready ? "取消准备      R" : "准备      R")) room.ToggleReady();
                    if (room.Mode!=GameMode.Defusal && Button(x + 340, by + 28, 312, "切换兵种      K")) { lobbyRole = (lobbyRole + 1) % 4; room.SetRole(lobbyRole); }
                }
                if (Button(x + 28, by + 86, 300, "离开房间      Esc")) { room.Dispose(); room = null; status = ""; return; }
            }
        }

        void OnGUI()
        {
            // MobilePad samples touches in Update and accepts taps only on Repaint.
            // Skip IMGUI layout and pointer passes, including deployment physics queries.
            if(MobilePad.Active && Event.current.type!=EventType.Repaint)return;
            if (!showInfo && !home && !paused) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) {
                font = font, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0,0,0,0)
            };
            float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w = Screen.width/scale, h = Screen.height/scale;
            if (story!=null) { StoryGui(w,h);if(story!=null && story.Locked)MobilePad.Draw(font);return; }
            if (screen == 1) { LobbyGui(w, h); return; }
            if(home) { if(Bindings.open)BindMenu(w,h);else FrontPage(w,h); return; }
            if(paused)
            {
                float y=h*.5f-130,x=w*.5f-194;
                Panel(new Rect(0,0,w,h),new Color(.01f,.028f,.043f,.52f));
                Panel(new Rect(x,y,388,260),FieldUI.Navy);
                Panel(new Rect(x,y,86,4),FieldUI.Amber);
                TextAt(x+26,y+23,30,Color.white,"暂停漫游");
                if(MenuAction(x+26,y+88,336,54,"继续漫游","Enter",true)) SelectView(shot);
                if(MenuAction(x+26,y+156,336,54,"返回首页","")) ShowHome();
            }
            else
            {
                if(MobilePad.Active){MobilePad.Draw(font);TextAt(36,32,19,Color.white,Names[shot]);return;}
                Panel(new Rect(28,h-69,694,42), new Color(.026f,.055f,.083f,.76f));
                TextAt(43,h-69,16,Color.white,Names[shot]+"    /    WASD  移动     Shift  跑     空格  跳     1–7  机位     0  步行     F1  隐藏     F3  画质");
            }
        }

        static void Panel(Rect rect, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void TextAt(float x, float y, int size, Color color, string value, float width = 660f, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            if(MobilePad.Active)value=MobilePad.Hint(value);
            label.fontSize = size;
            label.alignment = anchor;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, Mathf.Max(size * 1.4f, 30f)), value, label);
        }
        bool Button(float x, float y, float width, string value)
        {
            return MenuAction(x,y,width,48,value,"",value.StartsWith("创建") || value.StartsWith("开始") || value.StartsWith("准备"));
        }
    }
}
