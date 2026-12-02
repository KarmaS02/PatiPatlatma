using System;
using System.Collections.Generic;

namespace PatiPatlatma.Core.Services
{
    /// <summary>
    /// Hafif servis bulucu. Singleton yığını yerine tek bir kayıt noktası sağlar;
    /// testlerde <see cref="Reset"/> ile temizlenip sahte (mock) servisler kaydedilebilir.
    /// Servisler arayüz tipleriyle kaydedilir (ör. IGridQuery), böylece tüketiciler somut sınıfa bağlanmaz (DIP).
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new();

        public static void Register<TService>(TService service) where TService : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));

            var key = typeof(TService);
            if (Services.ContainsKey(key))
                throw new InvalidOperationException($"{key.Name} zaten kayıtlı. Önce Unregister çağırın.");

            Services[key] = service;
        }

        public static TService Get<TService>() where TService : class
        {
            if (TryGet(out TService service)) return service;
            throw new InvalidOperationException($"{typeof(TService).Name} kayıtlı değil.");
        }

        public static bool TryGet<TService>(out TService service) where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out var raw))
            {
                service = (TService)raw;
                return true;
            }

            service = null;
            return false;
        }

        /// <summary>Yalnızca kayıtlı örnek verilen örnekse kaldırır; başka bir sahnenin servisini yanlışlıkla silmez.</summary>
        public static bool Unregister<TService>(TService service) where TService : class
        {
            var key = typeof(TService);
            if (Services.TryGetValue(key, out var current) && ReferenceEquals(current, service))
                return Services.Remove(key);
            return false;
        }

        public static bool IsRegistered<TService>() where TService : class => Services.ContainsKey(typeof(TService));

        public static void Reset() => Services.Clear();

        /// <summary>Domain reload kapalıyken (Enter Play Mode Options) önceki oturumun servisleri kalmasın.</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
