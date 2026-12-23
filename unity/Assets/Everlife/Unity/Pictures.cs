using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Everlife.People;

namespace Everlife.Unity
{
    /// <summary>
    /// The skin and cloth pictures for the painters that work in the background. Files can only be opened on the main thread, so a worker asks and waits,
    /// Serve (called every frame) opens the file, and the worker decodes it. The last few pictures are kept.
    /// </summary>
    public sealed class Pictures : IPictures
    {
        sealed class Order { public string name; public byte[] file; public readonly ManualResetEventSlim done = new ManualResetEventSlim(); }
        readonly ConcurrentQueue<Order> orders = new ConcurrentQueue<Order>(); readonly LinkedList<KeyValuePair<string, Picture>> kept = new LinkedList<KeyValuePair<string, Picture>>(); readonly int keep, main = Thread.CurrentThread.ManagedThreadId;
        public Pictures(int keep) { this.keep = keep; }
        static byte[] Open(string name) { try { return Files.Bytes("People/" + name); } catch (System.IO.FileNotFoundException) { UnityEngine.Debug.LogWarning("Hiányzó kép: people/" + name); return null; } }
        public Picture Get(string name)
        {
            lock (kept) for (var n = kept.First; n != null; n = n.Next) if (n.Value.Key == name) { kept.Remove(n); kept.AddFirst(n); return n.Value.Value; }
            byte[] f; if (Thread.CurrentThread.ManagedThreadId == main) f = Open(name); else { var o = new Order { name = name }; orders.Enqueue(o); o.done.Wait(); f = o.file; } if (f == null) return null;
            var p = Png.Read(f); lock (kept) { kept.AddFirst(new KeyValuePair<string, Picture>(name, p)); while (kept.Count > keep) kept.RemoveLast(); } return p;
        }
        public void Serve() { while (orders.TryDequeue(out var o)) { o.file = Open(o.name); o.done.Set(); } }
    }
}
