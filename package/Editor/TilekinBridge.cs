using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    // Bound transport concurrency. Only Tick touches terrain or Unity APIs.
    internal sealed class TilekinBridge : IDisposable
    {
        internal readonly string Url,Token;
        readonly HttpListener listener=new HttpListener();
        readonly string host;
        readonly IntegrationSession session;
        readonly Action changed;
        readonly object gate=new object();
        readonly double expires;
        volatile bool closed,failed;
        const int MaxClients=12;
        readonly Queue<Pending> queue=new Queue<Pending>();
        int clients;
        sealed class Pending
        {
            internal string method,path,body,reply;
            internal int code;
            internal bool started,cancelled;
        }
        [Serializable] sealed class Problem { public string error; }

        internal TilekinBridge(IntegrationSession session,int port,Action changed)
        {
            if(port<1024||port>65535)throw new ArgumentException("Choose a port from 1024 to 65535.");
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode to connect.");
            this.session=session;this.changed=changed;
            var data=new byte[32];
            using(var rng=RandomNumberGenerator.Create())rng.GetBytes(data);
            Token=BitConverter.ToString(data).Replace("-","");
            host="127.0.0.1:"+port;Url="http://"+host;
            listener.Prefixes.Add(Url+"/");
            try{listener.Start();}
            catch{listener.Close();throw new InvalidOperationException("Could not start the local API. Try a different port.");}
            expires=EditorApplication.timeSinceStartup+3600;
            EditorApplication.update+=Tick;
            EditorApplication.playModeStateChanged+=Play;
            AssemblyReloadEvents.beforeAssemblyReload+=Dispose;
            EditorApplication.quitting+=Dispose;
            new Thread(Serve){IsBackground=true,Name="Tilekin local API"}.Start();
            session.Log("Connected on port "+port);
        }
        internal bool Active=>!closed;
        internal int Minutes=>Math.Max(0,(int)Math.Ceiling((expires-EditorApplication.timeSinceStartup)/60));
        void Play(PlayModeStateChange state){if(state==PlayModeStateChange.ExitingEditMode)Dispose();}
        public void Dispose()
        {
            if(closed)return;
            closed=true;
            EditorApplication.update-=Tick;
            EditorApplication.playModeStateChanged-=Play;
            AssemblyReloadEvents.beforeAssemblyReload-=Dispose;
            EditorApplication.quitting-=Dispose;
            lock(gate){queue.Clear();Monitor.PulseAll(gate);}
            listener.Close();session.Disconnect();changed?.Invoke();
        }
        void Serve()
        {
            while(!closed)
            {
                HttpListenerContext context;
                try{context=listener.GetContext();}
                catch{if(!closed)failed=true;return;}
                if(Interlocked.Increment(ref clients)>MaxClients)
                {
                    Interlocked.Decrement(ref clients);
                    try{Reply(context,503,"{\"error\":\"All request slots are in use. Retry shortly.\"}");}catch{}
                    finally{try{context.Response.Close();}catch{}}
                    continue;
                }
                ThreadPool.QueueUserWorkItem(Respond,context);
            }
        }
        void Respond(object state)
        {
            var context=(HttpListenerContext)state;
            try{Handle(context);}
            catch(Exception){try{Reply(context,400,"{\"error\":\"Send a complete UTF-8 JSON object.\"}");}catch{}}
            finally
            {
                try{context.Response.Close();}catch{}
                Interlocked.Decrement(ref clients);
            }
        }
        static void Reply(HttpListenerContext ctx,int status,string body)
        {
            var bytes=Encoding.UTF8.GetBytes(body);
            var res=ctx.Response;res.StatusCode=status;res.KeepAlive=false;
            res.ContentType="application/json; charset=utf-8";res.Headers["Cache-Control"]="no-store";
            res.ContentLength64=bytes.Length;
            res.OutputStream.Write(bytes,0,bytes.Length);
        }
        void Handle(HttpListenerContext ctx)
        {
            var r=ctx.Request;
            if(!IPAddress.IsLoopback(r.RemoteEndPoint.Address)||r.Headers["Host"]!=host||r.Headers["Origin"]!=null)
            {Reply(ctx,403,"{\"error\":\"Loopback clients only.\"}");return;}
            if(r.Headers["Authorization"]!="Bearer "+Token)
            {Reply(ctx,401,"{\"error\":\"Check your session token.\"}");return;}
            if(r.HttpMethod!="GET"&&r.HttpMethod!="POST"&&r.HttpMethod!="PATCH")
            {Reply(ctx,405,"{\"error\":\"Unsupported method.\"}");return;}
            if(r.ContentLength64>8192||r.RawUrl.Length>160||r.Headers["Transfer-Encoding"]!=null)
            {Reply(ctx,413,"{\"error\":\"Use a fixed body up to 8192 bytes.\"}");return;}
            var pending=new Pending{method=r.HttpMethod,path=r.RawUrl,body="{}"};
            if(r.HasEntityBody)
            {
                if(r.ContentLength64<0||!string.Equals(r.ContentType?.Split(';')[0].Trim(),"application/json",StringComparison.OrdinalIgnoreCase))
                {Reply(ctx,415,"{\"error\":\"Send application/json.\"}");return;}
                var buffer=new byte[(int)r.ContentLength64];
                using var cancel=new CancellationTokenSource(5000);
                var clock=System.Diagnostics.Stopwatch.StartNew();
                for(int offset=0;offset<buffer.Length;)
                {
                    var read=r.InputStream.ReadAsync(buffer,offset,buffer.Length-offset,cancel.Token);
                    if(!read.Wait(Math.Max(0,5000-(int)clock.ElapsedMilliseconds))||read.Result==0)throw new IOException();
                    offset+=read.Result;
                }
                pending.body=new UTF8Encoding(false,true).GetString(buffer).Trim();
                if(!pending.body.StartsWith("{")||!pending.body.EndsWith("}"))throw new IOException();
            }
            lock(gate)
            {
                if(closed)return;
                if(queue.Count<MaxClients)
                {
                    queue.Enqueue(pending);
                    var clock=System.Diagnostics.Stopwatch.StartNew();
                    while(!closed&&pending.code==0)
                    {
                        // Never return a retry response after a mutation has started.
                        if(pending.started){Monitor.Wait(gate);continue;}
                        int left=15000-(int)clock.ElapsedMilliseconds;
                        if(left<=0){pending.cancelled=true;break;}
                        Monitor.Wait(gate,left);
                    }
                }
            }
            if(!closed)Reply(ctx,pending.code==0?503:pending.code,pending.reply??"{\"error\":\"Unity is busy. Retry in Edit Mode.\"}");
        }
        void Tick()
        {
            if(failed||EditorApplication.timeSinceStartup>=expires){Dispose();return;}
            Pending p;
            lock(gate)
            {
                while(queue.Count>0&&queue.Peek().cancelled)queue.Dequeue();
                if(queue.Count==0)return;
                p=queue.Dequeue();p.started=true;
            }
            int status;
            try
            {
                p.reply=session.Execute(p.method,p.path,p.body);
                status=p.path.EndsWith("/export",StringComparison.Ordinal)?202:200;
            }
            catch(Exception e)
            {
                status=e is KeyNotFoundException?404:e is UnauthorizedAccessException?403:
                    e is InvalidOperationException?409:e is ArgumentException?400:500;
                p.reply=JsonUtility.ToJson(new Problem{error=status==500?"Operation failed. Review your settings in Unity.":e.Message});
            }
            lock(gate){p.code=status;Monitor.PulseAll(gate);}
            if(p.method=="GET"&&p.code==200)return;
            if(!p.path.StartsWith("/requests/",StringComparison.Ordinal)||p.code!=200)
                session.Log(p.method+"   "+(p.code==404?"Unknown route":p.path.StartsWith("/tilesets/")?"tilesets":"session")+"   ·   "+p.code);
            changed?.Invoke();
        }
    }
}
