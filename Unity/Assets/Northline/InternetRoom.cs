using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using kcp2k;

namespace Northline
{
    // Private peer-to-peer rooms. STUN only discovers this socket's mapping.
    // No public lobby, account, or traffic forwarded through the STUN service.
    internal sealed class InternetRoom : IDisposable
    {
        const int Tag=16, Header=8+Tag;
        const byte Data=1, Hello=2, Bye=3;
        readonly Socket socket;
        readonly byte[] key=new byte[16], query=new byte[20], rx=new byte[2048], tx=new byte[1500];
        readonly HMACSHA256 mac;
        readonly bool host;
        internal readonly Channel[] lanes=new Channel[6];
        readonly IPEndPoint[] reverse=new IPEndPoint[4];
        int knock;
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        uint Now=>(uint)clock.ElapsedMilliseconds;
        Task<IPAddress[]> dns;
        IPEndPoint binding, mapped;
        uint nextLookup,nextPing;
        int attempt;
        public string Ticket {get;private set;}
        public bool Unavailable=>mapped==null && Now>9000;
        static void Fill(byte[] data){using(var rng=RandomNumberGenerator.Create())rng.GetBytes(data);}
        static uint Id(){var bytes=new byte[4];Fill(bytes);return BitConverter.ToUInt32(bytes,0)|1u;}
        internal static string Encode(IPEndPoint target,byte[] token,bool reply)
        {
            var raw=new byte[22];target.Address.GetAddressBytes().CopyTo(raw,0);
            raw[4]=(byte)(target.Port>>8);raw[5]=(byte)target.Port;
            token.CopyTo(raw,6);
            return (reply?"NR1-":"NL1-")+Convert.ToBase64String(raw).TrimEnd('=').Replace('+','-').Replace('/','_');
        }
        static IPEndPoint Parse(string code,byte[] token,bool reply)
        {
            if(code==null || code.Length!=34 || !code.StartsWith(reply?"NR1-":"NL1-",StringComparison.Ordinal))throw new FormatException();
            var raw=Convert.FromBase64String(code.Substring(4).Replace('-','+').Replace('_','/')+"==");
            int port=raw[4]*256+raw[5];
            if(raw.Length!=22 || port<1024 || raw[0]==0 || raw[0]>=224)throw new FormatException();
            for(int i=0;i<16;i++)
                if(!reply)token[i]=raw[6+i];else if(token[i]!=raw[6+i])throw new FormatException();
            return new IPEndPoint(new IPAddress(new byte[]{raw[0],raw[1],raw[2],raw[3]}),port);
        }
        internal InternetRoom(string invite,bool test=false)
        {
            host=invite==null;
            IPEndPoint target=null;
            if(host)Fill(key);else target=Parse(invite,key,false);
            mac=new HMACSHA256(key);
            socket=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
            try
            {
                socket.Bind(new IPEndPoint(test?IPAddress.Loopback:IPAddress.Any,host&&!test?MatchRoom.Port:0));
                socket.Blocking=false;
                if(!host)lanes[0]=new Channel(this,target,Id());
                if(test)SetMapping((IPEndPoint)socket.LocalEndPoint);
            }
            catch{Dispose();throw;}
        }
        void SetMapping(IPEndPoint ep){mapped=ep;Ticket=Encode(ep,key,!host);}
        public void Punch(string code)
        {
            var target=Parse(code.Trim(),key,true);
            reverse[knock++%reverse.Length]=target;
            nextPing=0;
        }
        void Discover()
        {
            if(mapped!=null && IPAddress.IsLoopback(mapped.Address))return;
            if(binding!=null && mapped==null && Now>=nextLookup)binding=null;
            if(binding==null && dns==null && Now>=nextLookup)
            {
                dns=Dns.GetHostAddressesAsync((attempt++%2)==0?"stun.cloudflare.com":"stun.l.google.com");
                nextLookup=Now+3000;
            }
            if(dns!=null && dns.IsCompleted)
            {
                if(dns.Status==TaskStatus.RanToCompletion)
                {
                    foreach(var a in dns.Result)if(a.AddressFamily==AddressFamily.InterNetwork)
                    {binding=new IPEndPoint(a,(attempt%2)==1?3478:19302);break;}
                }
                else _=dns.Exception;
                dns=null;
                if(binding!=null)nextLookup=Now;
            }
            if(binding==null || Now<nextLookup)return;
            Fill(query);query[0]=0;query[1]=1;query[2]=query[3]=0;
            query[4]=0x21;query[5]=0x12;query[6]=0xa4;query[7]=0x42;
            SendRaw(binding,query,20);
            nextLookup=Now+(mapped==null?1750u:18000u);
        }
        static int Word(byte[] b,int i)=>b[i]*256+b[i+1];
        internal static IPEndPoint MappedAddress(byte[] b,int n,byte[] request)
        {
            if(n<20 || Word(b,0)!=0x101 || Word(b,2)!=n-20)return null;
            for(int i=4;i<20;i++)if(b[i]!=request[i])return null;
            for(int p=20;p+4<=n;)
            {
                int type=Word(b,p),len=Word(b,p+2);
                if(p+4+len>n)return null;
                if((type==0x20 || type==1) && len==8 && b[p+5]==1)
                {
                    int port=Word(b,p+6)^(type==1?0:0x2112);
                    var addr=new byte[4];
                    for(int j=0;j<4;j++)addr[j]=(byte)(b[p+8+j]^(type==1?0:request[4+j]));
                    if(port<1024)return null;
                    return new IPEndPoint(new IPAddress(addr),port);
                }
                p+=4+((len+3)&~3);
            }
            return null;
        }
        void SendRaw(IPEndPoint to,byte[] data,int len)
        {
            try{socket.SendTo(data,0,len,SocketFlags.None,to);}
            catch(SocketException){} // A transient queue drop is retried by KCP.
        }
        void Write(IPEndPoint to,byte kind,uint id,byte[] data=null,int n=0)
        {
            tx[Tag]=78;tx[Tag+1]=76;tx[Tag+2]=1;tx[Tag+3]=kind;
            for(int j=0;j<4;j++)tx[Tag+4+j]=(byte)(id>>(8*j));
            if(n>0)Buffer.BlockCopy(data,0,tx,Header,n);
            Buffer.BlockCopy(mac.ComputeHash(tx,Tag,8+n),0,tx,0,Tag);
            SendRaw(to,tx,Header+n);
        }
        public void Poll(Func<int> seat)
        {
            if(host || lanes[0].Waiting)Discover();
            if(host && Now>=nextPing)
            {
                nextPing=Now+900;
                foreach(var target in reverse)if(target!=null)Write(target,Hello,0);
            }
            EndPoint remote=new IPEndPoint(IPAddress.Any,0);
            for(int i=0;i<90 && socket.Poll(0,SelectMode.SelectRead);i++)
            {
                int len;
                try{len=socket.ReceiveFrom(rx,ref remote);}catch(SocketException){break;}
                var ep=(IPEndPoint)remote;
                if(ep.Equals(binding))
                {
                    var ep2=MappedAddress(rx,len,query);
                    if(ep2!=null)SetMapping(ep2);
                    continue;
                }
                if(len<Header || len>1400 || rx[Tag]!=78 || rx[Tag+1]!=76 || rx[Tag+2]!=1)continue;
                var tag=mac.ComputeHash(rx,Tag,len-Tag);
                int diff=0;for(int j=0;j<Tag;j++)diff|=tag[j]^rx[j];
                if(diff!=0)continue;
                byte kind=rx[Tag+3];uint id=BitConverter.ToUInt32(rx,Tag+4);
                if(id==0)continue;
                Channel peer=null;
                foreach(var existing in lanes)
                    if(existing!=null && existing.Target.Equals(ep) && existing.Id==id){peer=existing;break;}
                if(host && peer==null && kind==Data && len>=Header+24)
                {
                    int slot=seat();
                    if(slot<0)continue;
                    peer=lanes[slot]=new Channel(this,ep,id);
                }
                if(peer==null)continue;
                if(kind==Bye)peer.Closed=true;
                if(kind==Data)peer.Ingest(rx,len);
            }

        }
        public void Dispose(){foreach(var ch in lanes)ch?.Dispose();socket.Dispose();mac.Dispose();}

        internal sealed class Channel : IDisposable
        {
            readonly InternetRoom hub;
            readonly Kcp pipe;
            public readonly IPEndPoint Target;
            public readonly uint Id;
            public bool Closed,Waiting=true;
            bool disposed;
            readonly byte[] frame,unpacked;
            uint last;
            public bool Writable=>pipe.WaitSnd<8;
            public Channel(InternetRoom owner,IPEndPoint ep,uint id)
            {
                hub=owner;Target=ep;Id=id;last=hub.Now;
                frame=new byte[owner.host?2048:65536];unpacked=new byte[frame.Length];
                pipe=new Kcp(id,(b,n)=>hub.Write(ep,Data,id,b,n));
                pipe.SetMtu(1150);pipe.SetWindowSize(96,128);pipe.SetNoDelay(1,15,2,false);
            }
            public void Ingest(byte[] data,int length)
            {
                if(pipe.Input(data,Header,length-Header)<0)Closed=true;
            }
            public void Send(string json)
            {
                var bytes=Encoding.UTF8.GetBytes(json);
                if(hub.host)
                {
                    using(var output=new MemoryStream())
                    {
                        using(var deflate=new DeflateStream(output,CompressionLevel.Fastest,true))
                            deflate.Write(bytes,0,bytes.Length);
                        bytes=output.ToArray();
                    }
                }
                if(pipe.Send(bytes,0,bytes.Length)<0)throw new IOException();
            }
            public void Pump(Action<string> receive)
            {
                if(Closed)throw new EndOfStreamException();
                if(hub.Now-last>(Waiting&&!hub.host?90000u:13000u))throw new TimeoutException();
                for(int j=0;j<12;j++)
                {
                    int size=pipe.PeekSize();
                    if(size<0)break;
                    if(size==0 || size>frame.Length || pipe.Receive(frame,size)!=size)throw new FormatException();
                    if(hub.host)receive(Encoding.UTF8.GetString(frame,0,size));
                    else
                    {
                        using(var stream=new DeflateStream(new MemoryStream(frame,0,size),CompressionMode.Decompress))
                        {
                            int p=0,q;
                            while(p<unpacked.Length && (q=stream.Read(unpacked,p,unpacked.Length-p))>0)p+=q;
                            if(p==unpacked.Length)throw new FormatException();
                            receive(Encoding.UTF8.GetString(unpacked,0,p));
                        }
                    }
                    Waiting=false;last=hub.Now;
                }
                pipe.Update(hub.Now);
            }
            public void Dispose()
            {
                if(!disposed)hub.Write(Target,Bye,Id);
                disposed=true;
            }
        }
    }
}
