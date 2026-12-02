using System;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Tek hücredeki patlama görseli (havuzlanır). Kol/uç sprite'ları sağa bakar; diğer yönler 90° döndürülür
    /// — pixel art için kayıpsız dönüş.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FlameView : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private float _duration;
        private float _elapsed;
        private Action<FlameView> _onFinished;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        public void Play(Vector3 position, Direction direction, Sprite[] frames, float duration, int sortingOrder, Action<FlameView> onFinished)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, AngleFor(direction)));
            _frames = frames;
            _duration = Mathf.Max(0.01f, duration);
            _elapsed = 0f;
            _onFinished = onFinished;
            _renderer.sortingOrder = sortingOrder;
            _renderer.sprite = frames.Length > 0 ? frames[0] : null;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                var callback = _onFinished;
                _onFinished = null;
                callback?.Invoke(this);
                return;
            }

            if (_frames.Length > 1)
            {
                // İlk yarı tam güç, sonra sönme kareleri.
                float t = _elapsed / _duration;
                int index = Mathf.Min(_frames.Length - 1, (int)(t * t * _frames.Length));
                _renderer.sprite = _frames[index];
            }
        }

        private static float AngleFor(Direction direction) => direction switch
        {
            Direction.Up => 90f,
            Direction.Left => 180f,
            Direction.Down => 270f,
            _ => 0f,
        };
    }
}
