using System;
using System.Collections.Generic;

namespace PatiPatlatma.Utils
{
    /// <summary>
    /// Genel amaçlı nesne havuzu: bomba ve patlama efektleri sürekli yaratılıp yok edilmesin (GC sıçraması olmasın).
    /// Oluşturma/alma/bırakma davranışı dışarıdan verilir; havuz yalnızca saklamayı bilir (SRP).
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _inactive = new();
        private readonly HashSet<T> _active = new();
        private readonly Func<T> _create;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

        public int CountActive => _active.Count;
        public int CountInactive => _inactive.Count;

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, int prewarm = 0)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            for (int i = 0; i < prewarm; i++)
            {
                var item = _create();
                _onRelease?.Invoke(item);
                _inactive.Push(item);
            }
        }

        public T Get()
        {
            var item = _inactive.Count > 0 ? _inactive.Pop() : _create();
            _active.Add(item);
            _onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (!_active.Remove(item))
                throw new InvalidOperationException("Havuza ait olmayan ya da zaten bırakılmış nesne bırakılamaz.");
            _onRelease?.Invoke(item);
            _inactive.Push(item);
        }

        public bool IsActive(T item) => _active.Contains(item);
    }
}
