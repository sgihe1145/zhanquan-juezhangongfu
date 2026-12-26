using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Northline
{
    // A room owns one authoritative simulation. Guests only submit controls, never hits or scores.
    public sealed class MatchRoom : IDisposable
    {
        public const int Port=29739, Limit=5;
        const int Version=5;
        // Older players have the isolated arena. Reject that map only, preserving
        // compatibility with unaffected game modes on the previous mobile build.
        static int WireVersion(GameMode mode)=>mode==GameMode.Defusal?6:Version;
        [Serializable] public class Roster
        {
            public bool[] present=new bool[6], ready=new bool[6];
            public int[] role=new int[6];
            public int Count { get {int n=0;foreach(bool b in present) if(b)n++;return n;} }
        }
        [Serializable] class Command
        {
            public int version,role,round;
            public bool ready;
            public Controls input;
        }
        [Serializable] class Snapshot
        {
            public int version,slot,round;
            public GameMode mode;
            public bool playing;
            public Roster roster;
            public MatchState state;
        }
        // Non-blocking, length-prefixed frames. Never queue additional snapshots for a slow reader.
        sealed class Link : IDisposable
        {
            readonly Socket socket;
            readonly InternetRoom.Channel channel;
            public Link(InternetRoom.Channel transport){channel=transport;}
            readonly byte[] buffer;
            int received,sent;
            byte[] pending;
            public float idle;
            public bool Available => channel!=null?channel.Writable:pending==null;
            public Link(Socket s,int limit)
            {
                socket=s;socket.NoDelay=true;socket.Blocking=false;
                buffer=new byte[limit+4];
            }
            public void Send<T>(T value)
            {
                if(!Available) return;
                string json=JsonUtility.ToJson(value);
                if(channel!=null){channel.Send(json);return;}
                int length=Encoding.UTF8.GetByteCount(json);
                pending=new byte[length+4];
                BitConverter.GetBytes(IPAddress.HostToNetworkOrder(length)).CopyTo(pending,0);
                Encoding.UTF8.GetBytes(json,0,json.Length,pending,4);
                sent=0;
            }
            public void Pump(float dt,Action<string> read)
            {
                if(channel!=null){channel.Pump(read);return;}
                idle+=dt;
                if(idle>10) throw new TimeoutException();
                try
                {
                    if(pending!=null && socket.Poll(0,SelectMode.SelectWrite))
                    {
                        sent+=socket.Send(pending,sent,pending.Length-sent,SocketFlags.None);
                        if(sent==pending.Length) pending=null;
                    }
                    for(int i=0;i<8 && socket.Poll(0,SelectMode.SelectRead);i++)
                    {
                        int count=socket.Receive(buffer,received,buffer.Length-received,SocketFlags.None);
                        if(count==0) throw new System.IO.EndOfStreamException();
                        received+=count;
                        while(received>=4)
                        {
                            int size=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(buffer,0));
                            if(size<=0 || size>buffer.Length-4) throw new FormatException();
                            if(received<size+4) break;
                            read(Encoding.UTF8.GetString(buffer,4,size));
                            idle=0;
                            received-=size+4;
                            Buffer.BlockCopy(buffer,size+4,buffer,0,received);
                        }
                    }
                }
                catch(SocketException ex) when(ex.SocketErrorCode==SocketError.WouldBlock) {}
            }
            public void Dispose(){socket?.Dispose();channel?.Dispose();}
        }

        readonly Link[] peers=new Link[6];
        TcpListener server;
        TcpClient joining;
        System.Threading.Tasks.Task connect;
        Link uplink;
        float elapsed,sendIn;
        int role,round;
        bool ready;
        Controls pending;
        public Roster Seats { get; private set; } = new Roster();
        public int Slot { get; private set; }=-1;
        public GameMode Mode { get; private set; }
        public MatchSimulation Simulation { get; private set; }
        MatchState received;
        public MatchState State => Hosting?Simulation?.State:received;
        InternetRoom internet;
        public bool Hosting => server!=null || (internet!=null && hostingNet);
        bool hostingNet;
        public bool Internet=>internet!=null;
        public string Code=>internet?.Ticket;
        public bool NoAddress=>internet!=null && internet.Unavailable;
        public void Punch(string value)=>internet.Punch(value);
        public static MatchRoom Remote(GameMode mode,int side,int role,string code=null,bool test=false)
        {
            var r=new MatchRoom{Mode=mode,role=role,hostingNet=code==null};
            r.internet=new InternetRoom(code,test);
            if(code==null)
            {
                r.Slot=side;r.Seats.present[side]=r.Seats.ready[side]=true;r.Seats.role[side]=role;
            }
            else r.uplink=new Link(r.internet.lanes[0]);
            return r;
        }
        public bool Ready => ready;
        public bool CanStart
        {
            get
            {
                if(!Hosting || State!=null || Seats.Count<2) return false;
                for(int i=0;i<6;i++) if(Seats.present[i] && !Seats.ready[i]) return false;
                return true;
            }
        }
        public static MatchRoom Host(GameMode mode,int side,int role,bool loopback=false)
        {
            var r=new MatchRoom{Mode=mode,Slot=side};
            r.server=new TcpListener(loopback?IPAddress.Loopback:IPAddress.Any,Port);
            try {r.server.Start(Limit);}
            catch {r.server.Stop();throw;}
            r.Seats.present[side]=r.Seats.ready[side]=true;
            r.Seats.role[side]=role;
            return r;
        }
        public static MatchRoom Join(string ip,int role)
        {
            if(!IPAddress.TryParse(ip.Trim(),out var addr) || addr.AddressFamily!=AddressFamily.InterNetwork)
                throw new FormatException();
            var r=new MatchRoom{joining=new TcpClient(),role=role};
            r.connect=r.joining.ConnectAsync(addr,Port);
            return r;
        }
        public void ToggleReady(){ready=!ready;sendIn=0;}
        public void SetRole(int value){role=Mathf.Clamp(value,0,3);if(Hosting)Seats.role[Slot]=role;sendIn=0;}
        public void Submit(Controls input)
        {
            if(Hosting) Simulation?.Input[Slot].Append(input);
            else pending.Append(input);
        }
        public void Begin()
        {
            if(!CanStart) return;
            Simulation=new MatchSimulation(Mode,System.Environment.TickCount);
            for(int i=0;i<6;i++) if(Seats.present[i])
            {
                Simulation.BeginDeployment(i);
                if(State.Defuse)continue;
                var p=State.players[i];p.role=p.nextRole=Seats.role[i];
                p.Equip();
                Simulation.Input[i].yaw=p.yaw;
            }
            round++;sendIn=0;
        }
        public void Lobby()
        {
            if(!Hosting) return;
            Simulation?.Dispose();Simulation=null;
            for(int i=0;i<6;i++) Seats.ready[i]=i==Slot;
            round++;sendIn=0;
        }
        int InternetSeat()
        {
            if(State!=null || Seats.Count>=Limit)return -1;
            for(int i=1;i<Limit;i++)
            {
                int slot=i^Slot;
                if(Seats.present[slot])continue;
                Seats.present[slot]=true;Seats.ready[slot]=false;sendIn=0;
                return slot;
            }
            return -1;
        }
        void Accept()
        {
            if(!server.Pending()) return;
            var socket=server.AcceptSocket();
            if(State==null && Seats.Count<Limit)
            {
                for(int n=1;n<Limit;n++)
                {
                    int slot=n^Slot;
                    if(Seats.present[slot]) continue;
                    Seats.present[slot]=true;Seats.ready[slot]=false;
                    peers[slot]=new Link(socket,2048);
                    sendIn=0;
                    return;
                }
            }
            socket.Dispose();
        }
        void CommandFrom(int slot,string json)
        {
            var cmd=JsonUtility.FromJson<Command>(json);
            if(cmd==null || cmd.version!=Version) throw new FormatException();
            if(cmd.round!=round) return;
            if(State==null)
            {
                Seats.ready[slot]=cmd.ready;
                Seats.role[slot]=Mathf.Clamp(cmd.role,0,3);
                return;
            }
            var c=cmd.input;
            if(!(Mathf.Abs(c.x)<=1.01f && Mathf.Abs(c.z)<=1.01f &&
                Mathf.Abs(c.yaw)<1000000 && Mathf.Abs(c.pitch)<=90)) throw new FormatException();
            Simulation.Input[slot].Append(c);
        }
        void Receive(string json)
        {
            var packet=JsonUtility.FromJson<Snapshot>(json);
            if(packet==null || packet.version!=WireVersion(packet.mode) || packet.slot<0 || packet.slot>=6 ||
               packet.roster?.present?.Length!=6 || packet.roster.ready?.Length!=6 || packet.roster.role?.Length!=6 ||
               (int)packet.mode<0 || (int)packet.mode>3) throw new FormatException();
            if(!packet.playing) packet.state=null;
            else if(packet.state==null || packet.state.mode!=packet.mode ||
                packet.state.players?.Length!=(packet.mode==GameMode.Flags || packet.mode==GameMode.Defusal?6:12)) throw new FormatException();
            if(packet.playing)
            {
                var st=packet.state;
                if(st.Defuse && (st.mission?.money?.Length!=6 || st.mission.armor?.Length!=6 ||
                    st.mission.tools?.Length!=6 || st.mission.primary?.Length!=6 ||
                    st.mission.carrier < -1 || st.mission.carrier>=6 || st.mission.site>1))
                    throw new FormatException();
                for(int i=0;i<st.players.Length;i++)
                {
                    var p=st.players[i];
                    if(p==null || p.slot!=i || p.weapon<0 || p.weapon>4 || p.role<0 || p.role>3 ||
                        p.mag?.Length!=5 || p.pool?.Length!=5)throw new FormatException();
                }
            }
            if(round!=packet.round) {ready=false;pending=default;round=packet.round;}
            Slot=packet.slot;Mode=packet.mode;Seats=packet.roster;received=packet.state;
        }
        public void Pump(float dt)
        {
            sendIn-=dt;
            if(internet!=null)
            {
                internet.Poll(InternetSeat);
                if(Hosting)for(int i=0;i<6;i++)
                    if(peers[i]==null && internet.lanes[i]!=null)peers[i]=new Link(internet.lanes[i]);
            }
            if(Hosting)
            {
                if(server!=null)Accept();
                for(int i=0;i<6;i++)
                {
                    var peer=peers[i];if(peer==null) continue;
                    try
                    {
                        peer.Pump(dt,json=>CommandFrom(i,json));
                        if(sendIn<=0 && peer.Available)
                            peer.Send(new Snapshot{version=WireVersion(Mode),round=round,slot=i,mode=Mode,roster=Seats,state=State,playing=State!=null});
                    }
                    catch(Exception)
                    {
                        peer.Dispose();peers[i]=null;
                        if(internet!=null)internet.lanes[i]=null;
                        Seats.present[i]=Seats.ready[i]=false;
                        if(Simulation!=null){Simulation.Human[i]=false;Simulation.Input[i]=default;}
                    }
                }
                if(sendIn<=0) sendIn=State==null?.15f:Internet?1/15f:1/20f;
                return;
            }
            if(uplink==null)
            {
                elapsed+=dt;
                if(elapsed>6) throw new TimeoutException();
                if(!connect.IsCompleted) return;
                connect.GetAwaiter().GetResult();
                uplink=new Link(joining.Client,65536);
            }
            uplink.Pump(dt,Receive);
            if(sendIn<=0 && uplink.Available)
            {
                uplink.Send(new Command{version=Version,role=role,round=round,ready=ready,input=pending});
                pending.Consume();sendIn=State==null?.14f:1/35f;
            }
        }
        public void Dispose()
        {
            Simulation?.Dispose();Simulation=null;
            foreach(var link in peers) link?.Dispose();
            uplink?.Dispose();joining?.Dispose();server?.Stop();internet?.Dispose();
        }
    }
}
