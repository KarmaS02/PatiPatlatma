using System;
using PatiPatlatma.Grid;
using UnityEngine;

namespace PatiPatlatma.Entities
{
    /// <summary>Bir yön için duruş + yürüme kareleri.</summary>
    [Serializable]
    public sealed class DirectionalFrames
    {
        public Sprite idle;
        public Sprite[] walk = Array.Empty<Sprite>();
    }

    /// <summary>
    /// Karakterin bakış yönüne ve hareket durumuna göre sprite seçer. Sol yön, sağ karelerin
    /// yatay aynasıdır (asset sayısını yarıya indirir). Animator Controller gerektirmez:
    /// 3 karelik pixel art için kod tabanlı kare değiştirme daha basit ve test edilebilir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        [SerializeField] private Character character;
        [SerializeField] private DirectionalFrames down = new();
        [SerializeField] private DirectionalFrames up = new();
        [SerializeField] private DirectionalFrames side = new();
        [SerializeField] private Sprite deadSprite;
        [SerializeField, Min(1f)] private float walkFramesPerSecond = 8f;
        [SerializeField] private Color frozenTint = new(0.55f, 0.8f, 1f, 1f);
        [SerializeField] private Color deadTint = new(0.75f, 0.75f, 0.75f, 1f);
        [SerializeField, Min(1f)] private float invulnerableBlinkHz = 12f;

        private SpriteRenderer _renderer;
        private float _walkTime;

        public void Configure(Character owner, DirectionalFrames downFrames, DirectionalFrames upFrames, DirectionalFrames sideFrames, Sprite dead = null)
        {
            character = owner;
            down = downFrames;
            up = upFrames;
            side = sideFrames;
            deadSprite = dead;
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (character == null) character = GetComponentInParent<Character>();
        }

        private void LateUpdate()
        {
            if (character == null) return;

            if (!character.IsAlive)
            {
                _renderer.flipX = false;
                if (deadSprite != null) _renderer.sprite = deadSprite;
                _renderer.color = deadTint;
                _renderer.enabled = true;
                return;
            }

            _renderer.color = character.IsFrozen ? frozenTint : Color.white;
            // Koruma süresinde yanıp sönme (donmuşken değil — donma rengi okunabilsin).
            _renderer.enabled = !character.IsInvulnerable || character.IsFrozen ||
                                Mathf.Repeat(Time.time * invulnerableBlinkHz, 1f) < 0.6f;

            var facing = character.Facing;
            var frames = facing switch
            {
                Direction.Up => up,
                Direction.Left or Direction.Right => side,
                _ => down,
            };

            _renderer.flipX = facing == Direction.Left;

            if (character.IsMoving && frames.walk.Length > 0)
            {
                _walkTime += Time.deltaTime;
                int index = (int)(_walkTime * walkFramesPerSecond) % frames.walk.Length;
                _renderer.sprite = frames.walk[index];
            }
            else
            {
                _walkTime = 0f;
                _renderer.sprite = frames.idle;
            }
        }
    }
}
