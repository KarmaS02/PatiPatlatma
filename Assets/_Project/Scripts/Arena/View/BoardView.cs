using System;
using System.Collections.Generic;
using PatiPatlatma.Arena.Art;
using UnityEngine;

namespace PatiPatlatma.Arena.View
{
    /// <summary>
    /// Maçı dünyada çizer (referans: drawBoard). Model y aşağı; hücre (c,r) sol üstü dünyada (c, -r).
    /// Karolar sabit havuzda, yumak/alev/güçlendirme/kedi her karede durumdan yeniden yerleştirilir.
    /// Maç yokken menünün arkasında boş bir Salon görünür (referans: idleBoard).
    /// </summary>
    public sealed partial class BoardView : MonoBehaviour
    {
        private const int SoFloor = 0, SoSpecial = 1, SoSolid = 2, SoPup = 3, SoBombShadow = 4, SoBomb = 5, SoFlame = 6;
        private const int SoCat = 10, SoDark = 900;
        private const float Px = 1f / 16f;

        private Match _m;
        private Func<Player, bool> _isLocal;
        private Board _idle;
        private Transform _root;
        private SpriteRenderer[,] _floor, _spec, _solid;
        private DarknessOverlay _dark;

        public Match Match => _m;

        public void Show(Match m, Func<Player, bool> isLocal)
        {
            _m = m;
            _isLocal = isLocal ?? (_ => false);
            ClearCats();
        }

        public void ShowIdle()
        {
            _m = null;
            ClearCats();
        }

        private void Awake()
        {
            _root = new GameObject("Board").transform;
            _root.SetParent(transform, false);
            BuildBackdrop();
            _floor = new SpriteRenderer[ArenaConst.W, ArenaConst.H];
            _spec = new SpriteRenderer[ArenaConst.W, ArenaConst.H];
            _solid = new SpriteRenderer[ArenaConst.W, ArenaConst.H];
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
            {
                _floor[c, r] = Sr($"F{c}_{r}", SoFloor, c, r);
                _spec[c, r] = Sr($"S{c}_{r}", SoSpecial, c, r);
                _solid[c, r] = Sr($"W{c}_{r}", SoSolid, c, r);
            }

            _dark = new GameObject("Darkness").AddComponent<DarknessOverlay>();
            _dark.transform.SetParent(_root, false);
            _dark.Init(SoDark);
            _idle = IdleBoard();
        }

        private SpriteRenderer Sr(string name, int order, float x, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(x, -y, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Çizgili duvar kâğıdı ve ahşap çerçeve (referans: body arka planı ve .frame).</summary>
        private void BuildBackdrop()
        {
            var paper = PixelGrid.Hex("#f4e7cf");
            var stripe = PixelGrid.Hex("#ecdbbd");
            var tex = new Texture2D(44, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int x = 0; x < 44; x++) tex.SetPixel(x, 0, x % 11 == 10 ? stripe : paper);
            tex.Apply();
            var wall = Sr("Wallpaper", -20, 0, 0);
            wall.sprite = Sprite.Create(tex, new Rect(0, 0, 44, 1), new Vector2(0, 1), 16, 0, SpriteMeshType.FullRect);
            wall.drawMode = SpriteDrawMode.Tiled;
            wall.transform.localPosition = new Vector3(-4, 4, 0);
            wall.size = new Vector2(44f / 16f * 15, 26);

            Rect(-12, "#3a2516", -7, -5, 254, 224);           // gölge (0 6px)
            Rect(-11, "#3a2516", -7, -7, 254, 222);           // mürekkep kenar
            Rect(-10, "#8a5a33", -6, -6, 252, 220);           // ahşap
            Rect(-9, "#a8733f", -5, -5, 250, 218);            // iç çizgi
            Rect(-8, "#8a5a33", -4, -4, 248, 216);
            Rect(-7, "#5e3a1f", -1, -1, 242, 210);            // tuval kenarı
        }

        private void Rect(int order, string hex, int xPx, int yPx, int wPx, int hPx)
        {
            var sr = Sr("Frame" + order, order, xPx * Px, yPx * Px);
            sr.sprite = ActorArt.Pixel;
            sr.color = PixelGrid.Hex(hex);
            sr.transform.localScale = new Vector3(wPx, hPx, 1);
        }

        private static Board IdleBoard()
        {
            var def = ArenaDefs.All[0];
            var g = new System.Text.StringBuilder();
            var sp = new System.Text.StringBuilder();
            var bv = new System.Text.StringBuilder();
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
            {
                char ch = def.Layout[r][c];
                g.Append(ch == '#' ? '1' : (r * 7 + c * 3) % 5 < 2 && !(r < 3 && c < 3) ? '2' : '0');
                sp.Append('.');
                bv.Append((char)('0' + (r + c) % 3));
            }
            return Board.Decode(def, g.ToString(), sp.ToString(), bv.ToString());
        }

        private void LateUpdate()
        {
            float now = Time.time * 1000f;
            var board = _m?.Board ?? _idle;
            DrawTiles(board, now);
            if (_m != null && _m.Board != null) DrawActors(now);
            else HideActors();
        }

        private void DrawTiles(Board b, float now)
        {
            var th = TileArt.Theme(b.Def.Theme);
            int fr2 = Mathf.FloorToInt(now / 160) % 2;
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
            {
                _floor[c, r].sprite = th.Floor[(r * 3 + c) % 2];
                char s = b.SpecialSymbol(c, r);
                _spec[c, r].sprite = s switch
                {
                    'w' => TileArt.Puddle(fr2),
                    'A' => TileArt.Tunnel(false),
                    'B' => TileArt.Tunnel(true),
                    '\0' => null,
                    _ => ArenaConst.ConveyorDir(s, out _) ? TileArt.Conveyor(s, fr2) : null,
                };
                int cell = b.Cell(c, r);
                bool edge = r == 0 || c == 0 || r == ArenaConst.H - 1 || c == ArenaConst.W - 1;
                _solid[c, r].sprite = cell == 1 ? (edge ? th.Edge : th.Wall) : cell == 2 ? TileArt.Box(b.BoxVariant(c, r)) : null;
            }
        }

        private static float Snap(float v) => Mathf.Round(v * 16f) / 16f;

        private static void Place(SpriteRenderer sr, float x, float y)
        {
            sr.enabled = true;
            sr.transform.localPosition = new Vector3(Snap(x), -Snap(y), 0);
        }

        private SpriteRenderer Pooled(List<SpriteRenderer> pool, int i, string name, int order)
        {
            while (pool.Count <= i) pool.Add(Sr(name + pool.Count, order, 0, 0));
            return pool[i];
        }

        private static void HideFrom(List<SpriteRenderer> pool, int i)
        {
            for (; i < pool.Count; i++) pool[i].enabled = false;
        }
    }
}
