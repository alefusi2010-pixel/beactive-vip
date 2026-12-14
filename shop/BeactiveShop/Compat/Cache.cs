// HttpRuntime.Cache di System.Web (usata da CorrezioneIndirizzo.cs per non richiedere due volte gli stessi
// comuni/vie/civici al servizio di copertura): qui è una MemoryCache del processo, con la stessa scadenza assoluta.
#nullable disable
using System;
using Microsoft.Extensions.Caching.Memory;

namespace System.Web
{
    public static class HttpRuntime
    {
        public static Caching.Cache Cache { get; } = new Caching.Cache();
    }
}

namespace System.Web.Caching
{
    public sealed class CacheDependency { }

    public sealed class Cache
    {
        public static readonly DateTime NoAbsoluteExpiration = DateTime.MaxValue;
        public static readonly TimeSpan NoSlidingExpiration = TimeSpan.Zero;

        private readonly MemoryCache cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 20000 });

        public object this[string chiave]
        {
            get { return cache.TryGetValue(chiave, out object v) ? v : null; }
            set { Insert(chiave, value); }
        }

        public object Get(string chiave) { return this[chiave]; }

        public void Insert(string chiave, object valore)
        {
            cache.Set(chiave, valore, new MemoryCacheEntryOptions { Size = 1 });
        }

        public void Insert(string chiave, object valore, CacheDependency dipendenza, DateTime scadenzaAssoluta, TimeSpan scadenzaScorrevole)
        {
            var o = new MemoryCacheEntryOptions { Size = 1 };
            if (scadenzaAssoluta != NoAbsoluteExpiration) o.AbsoluteExpiration = new DateTimeOffset(scadenzaAssoluta.ToUniversalTime(), TimeSpan.Zero);
            if (scadenzaScorrevole != NoSlidingExpiration) o.SlidingExpiration = scadenzaScorrevole;
            cache.Set(chiave, valore, o);
        }

        public object Remove(string chiave)
        {
            object v = this[chiave];
            cache.Remove(chiave);
            return v;
        }
    }
}
