using System.Collections.Generic;
using PatiPatlatma.Arena.Art;
using UnityEngine;

namespace PatiPatlatma.Arena.View
{
    /// <summary>Güçlendirme kartları, yumaklar, alevler, kediler ve karanlık (referans: drawBoard ikinci yarı).</summary>
    public sealed partial class BoardView
    {
        private sealed class CatRig
        {
            public SpriteRenderer Body, Shadow, Band1, Band2, Shield;
            public SpriteRenderer[] Curse;
            public Sprite[][] Frames;
        }

        private readonly List<SpriteRenderer> _pups = new(), _bombs = new(), _bombSh = new(), _flames = new();
        private readonly Dictionary<Player, CatRig> _cats = new();
        private static readonly Color Shade = new(0, 0, 0, .2f);

        private void ClearCats()
        {
            foreach (var rig in _cats.Values)
                if (rig.Body != null) Destroy(rig.Body.transform.parent.gameObject);
            _cats.Clear();
        }

        private void HideActors()
        {
            HideFrom(_pups, 0); HideFrom(_bombs, 0); HideFrom(_bombSh, 0); HideFrom(_flames, 0);
            foreach (var rig in _cats.Values) rig.Body.transform.parent.gameObject.SetActive(false);
            _dark.Hide();
        }

        private void DrawActors(float now)
        {
            int i = 0;
            int bob = Mathf.RoundToInt(Mathf.Sin(now / 160));
            foreach (var u in _m.PowerUps)
            {
                if (u.Wait > 0) continue;
                var sr = Pooled(_pups, i++, "Pup", SoPup);
                sr.sprite = ActorArt.Card(u.Icon, u.Bad);
                Place(sr, u.C, u.R + bob * Px);
            }
            HideFrom(_pups, i);

            i = 0;
            foreach (var b in _m.Bombs)
            {
                bool flash = b.T < .7f && Mathf.FloorToInt(now / 70) % 2 == 1;
                int s = Mathf.FloorToInt((ArenaConst.Fuse - b.T) * 6) % 2;
                float ox = 0, oy = 0;
                if (b.Slide is { } sl && _m.BombFree(b.C + sl.x, b.R + sl.y)) { ox = b.Mv * sl.x; oy = b.Mv * sl.y; }
                var sh = Pooled(_bombSh, i, "BombShadow", SoBombShadow);
                sh.sprite = ActorArt.Pixel; sh.color = Shade; sh.transform.localScale = new Vector3(10, 2, 1);
                Place(sh, b.C + 3 * Px + ox, b.R + 13 * Px + oy);
                var sr = Pooled(_bombs, i++, "Bomb", SoBomb);
                var col = b.Owner != null ? b.Owner.Color : new Color32(0x88, 0x88, 0x88, 255);
                sr.sprite = TileArt.Yarn(flash ? PixelGrid.Mix(col, new Color32(255, 255, 255, 255), .55f) : col);
                Place(sr, b.C + ox, b.R - s * Px + oy);
            }
            HideFrom(_bombs, i); HideFrom(_bombSh, i);

            i = 0;
            int fr = Mathf.FloorToInt(now / 90) % 2;
            foreach (var f in _m.Flames)
            {
                var sr = Pooled(_flames, i++, "Flame", SoFlame);
                sr.sprite = TileArt.Flame(f.Kind, fr);
                sr.color = new Color(1, 1, 1, Mathf.Min(1, f.T / ArenaConst.FlameTime * 2));
                Place(sr, f.C, f.R);
            }
            HideFrom(_flames, i);

            foreach (var p in _m.Players) DrawCat(p, now);
            DrawDarkness();
        }

        private CatRig Rig(Player p)
        {
            if (_cats.TryGetValue(p, out var rig)) return rig;
            var root = new GameObject("Cat" + p.Id).transform;
            root.SetParent(_root, false);
            SpriteRenderer Part(string n, Sprite s)
            {
                var go = new GameObject(n);
                go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                return sr;
            }

            rig = new CatRig
            {
                Frames = CatArt.Frames(p.CatIndex, p.Color, p.AccIndex),
                Shadow = Part("Shadow", ActorArt.Pixel),
                Body = Part("Body", null),
                Band1 = Part("Band1", ActorArt.Pixel),
                Band2 = Part("Band2", ActorArt.Pixel),
                Shield = Part("Shield", ActorArt.ShieldRing()),
                Curse = new[] { Part("C0", ActorArt.Pixel), Part("C1", ActorArt.Pixel), Part("C2", ActorArt.Pixel) },
            };
            rig.Shadow.color = Shade; rig.Shadow.transform.localScale = new Vector3(12, 2, 1);
            rig.Band1.color = p.Color; rig.Band1.transform.localScale = new Vector3(4, 1, 1);
            rig.Band2.color = p.Color; rig.Band2.transform.localScale = new Vector3(2, 1, 1);
            foreach (var c in rig.Curse) { c.color = PixelGrid.Hex("#8fa04a"); c.transform.localScale = new Vector3(2, 2, 1); }
            _cats[p] = rig;
            return rig;
        }

        private void DrawCat(Player p, float now)
        {
            var rig = Rig(p);
            var go = rig.Body.transform.parent.gameObject;
            if (!p.Alive && p.Dead <= 0) { go.SetActive(false); return; }
            go.SetActive(true);

            int order = SoCat + Mathf.RoundToInt(p.Y * 10) * 4;
            float x = p.X, y = p.Y;
            rig.Shadow.sortingOrder = order;
            Place(rig.Shadow, x - 6 * Px, y + 14f / 48f);

            bool blink = p.Inv > 0 && p.Alive && Mathf.FloorToInt(now / 80) % 2 == 1;
            rig.Body.enabled = rig.Band1.enabled = rig.Band2.enabled = !blink;
            rig.Shield.enabled = !blink && p.Shield;
            foreach (var c in rig.Curse) c.enabled = !blink && p.Curse != null && p.Alive;
            if (blink) return;

            int f = p.Moving ? Mathf.FloorToInt(p.Walk) % 4 : 0;
            rig.Body.sprite = rig.Frames[(int)p.Dir][f];
            rig.Body.sortingOrder = order + 1;
            rig.Body.color = new Color(1, 1, 1, p.Alive ? 1 : Mathf.Max(0, p.Dead / .8f));
            float lift = p.Alive ? 0 : (.8f - p.Dead) * 30f / 48f;
            Place(rig.Body, x - 11 * Px, y - 40f / 48f - lift);

            if (p.Shield)
            {
                rig.Shield.sortingOrder = order + 2;
                Place(rig.Shield, x - 12 * Px, y - 8f / 48f - 12 * Px);
            }

            if (p.Curse != null && p.Alive)
                for (int i = 0; i < 3; i++)
                {
                    float a = now / 300 + i * 2.1f;
                    rig.Curse[i].sortingOrder = order + 2;
                    Place(rig.Curse[i], x + Mathf.Cos(a) * 22f / 48f - Px, y - 20f / 48f + Mathf.Sin(a) * 14f / 48f - Px);
                }

            rig.Band1.sortingOrder = rig.Band2.sortingOrder = order + 3;
            Place(rig.Band1, x - 2 * Px, y - 50f / 48f);
            Place(rig.Band2, x - Px, y - 47f / 48f);
        }

        /// <summary>Çatı katı: yerel kedilerin, yumakların ve alevlerin çevresi açık, gerisi karanlık.</summary>
        private void DrawDarkness()
        {
            if (!_m.Arena.IsDark || !_m.Players.Exists(p => p.Alive && _isLocal(p))) { _dark.Hide(); return; }
            var lights = new List<Vector3>();
            foreach (var p in _m.Players)
                if (p.Alive && _isLocal(p)) lights.Add(new Vector3(p.X, p.Y - 10f / 48f, 3.3f));
            foreach (var b in _m.Bombs) lights.Add(new Vector3(b.C + .5f, b.R + .5f, 1.3f));
            for (int i = 0; i < _m.Flames.Count; i += 2) lights.Add(new Vector3(_m.Flames[i].C + .5f, _m.Flames[i].R + .5f, 1.4f));
            _dark.Draw(lights);
        }
    }
}
