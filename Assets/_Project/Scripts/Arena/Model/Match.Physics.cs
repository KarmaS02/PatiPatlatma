using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    /// <summary>Hareket, çarpışma, köşeden kayma, yumak bırakma/tekme ve oyuncu adımı (referans: Fizik + update).</summary>
    public sealed partial class Match
    {
        private const float R = ArenaConst.Radius;

        public Bomb BombAt(int c, int r)
        {
            foreach (var b in Bombs) if (b.C == c && b.R == r) return b;
            return null;
        }

        public int OwnedBombs(Player p)
        {
            int n = 0;
            foreach (var b in Bombs) if (b.Owner == p) n++;
            return n;
        }

        public bool Solid(Player p, int c, int r)
        {
            if (!Board.InBounds(c, r)) return true;
            if (Board.Cell(c, r) != 0) return true;
            var b = BombAt(c, r);
            return b != null && !b.Pass.Contains(p.Id);
        }

        private bool BoxFree(Player p, float x, float y)
        {
            for (int r = Mathf.FloorToInt(y - R); r <= Mathf.FloorToInt(y + R - 1e-4f); r++)
            for (int c = Mathf.FloorToInt(x - R); c <= Mathf.FloorToInt(x + R - 1e-4f); c++)
                if (Solid(p, c, r)) return false;
            return true;
        }

        /// <summary>Köşeden kayma için denenecek şeritler: bulunduğu şerit, ortadan 0.18'den fazla saptıysa komşusu.</summary>
        private static List<int> Lanes(float v)
        {
            int f = Mathf.FloorToInt(v);
            float o = v - f - 0.5f;
            var a = new List<int> { f };
            if (Mathf.Abs(o) > 0.18f) a.Add(f + (int)Mathf.Sign(o));
            return a;
        }

        private void TryKick(Player p, int c, int r, int dx, int dy)
        {
            var b = BombAt(c, r);
            if (b == null || !p.CanKick || b.Pass.Contains(p.Id) || b.Slide != null) return;
            b.Slide = new Vector2Int(dx, dy);
            b.Spd = 8f;
            b.Mv = 0;
            b.Conv = false;
            PlaySound("kick");
        }

        public void Move(Player p, int dx, int dy, float d, bool kick = true)
        {
            if (dx != 0)
            {
                float nx = p.X + dx * d;
                if (BoxFree(p, nx, p.Y)) p.X = nx;
                else
                {
                    int cc = Mathf.FloorToInt(p.X) + dx;
                    if (kick) TryKick(p, cc, Mathf.FloorToInt(p.Y), dx, 0);
                    foreach (int r in Lanes(p.Y))
                        if (!Solid(p, cc, r))
                        {
                            float o = r + 0.5f - p.Y;
                            p.Y += Mathf.Sign(o) * Mathf.Min(Mathf.Abs(o), d);
                            break;
                        }
                }
            }

            if (dy != 0)
            {
                float ny = p.Y + dy * d;
                if (BoxFree(p, p.X, ny)) p.Y = ny;
                else
                {
                    int rr = Mathf.FloorToInt(p.Y) + dy;
                    if (kick) TryKick(p, Mathf.FloorToInt(p.X), rr, 0, dy);
                    foreach (int c in Lanes(p.X))
                        if (!Solid(p, c, rr))
                        {
                            float o = c + 0.5f - p.X;
                            p.X += Mathf.Sign(o) * Mathf.Min(Mathf.Abs(o), d);
                            break;
                        }
                }
            }

            foreach (var b in Bombs)
                if (b.Pass.Contains(p.Id) && !p.Overlaps(b.C, b.R)) b.Pass.Remove(p.Id);
        }

        public void DropBomb(Player p)
        {
            var cell = p.Cell;
            int c = cell.x, r = cell.y;
            if (BombAt(c, r) != null || Board.Cell(c, r) != 0 || Board.IsTunnel(c, r)) return;
            if (OwnedBombs(p) >= p.MaxBombs) return;
            var bomb = new Bomb(c, r, p, p.Range, ArenaConst.Fuse);
            foreach (var q in Players) if (q.Alive && q.Overlaps(c, r)) bomb.Pass.Add(q.Id);
            Bombs.Add(bomb);
            PlaySound("place");
        }

        public bool BombFree(int c, int r)
        {
            if (Board.Cell(c, r) != 0 || BombAt(c, r) != null || Board.IsTunnel(c, r)) return false;
            foreach (var q in Players) if (q.Alive && q.Overlaps(c, r)) return false;
            return true;
        }

        private void MoveBombs(float dt)
        {
            foreach (var b in Bombs)
            {
                if (b.Slide == null && Board.TryConveyor(b.C, b.R, out var cd))
                {
                    b.Slide = cd; b.Spd = 2.2f; b.Conv = true; b.Mv = 0;
                }

                if (b.Slide == null) continue;
                b.Mv += b.Spd * dt;
                while (b.Mv >= 1)
                {
                    var s = b.Slide.Value;
                    int nx = b.C + s.x, ny = b.R + s.y;
                    if (BombFree(nx, ny))
                    {
                        b.C = nx; b.R = ny; b.Mv -= 1; b.Pass.Clear();
                        if (b.Conv)
                        {
                            if (Board.TryConveyor(nx, ny, out var nd)) b.Slide = nd;
                            else { b.Slide = null; b.Mv = 0; b.Conv = false; break; }
                        }
                    }
                    else { b.Slide = null; b.Mv = 0; b.Conv = false; break; }
                }

                if (b.Slide != null && !BombFree(b.C + b.Slide.Value.x, b.R + b.Slide.Value.y)) b.Mv = Mathf.Min(b.Mv, 0f);
            }
        }

        /// <summary>Bir kedinin karesi: girdi, lanet, su, hareket, bant, tünel, yumak, alev ve güçlendirme.</summary>
        /// <returns>Künye güncellenmeli mi.</returns>
        private bool UpdatePlayer(Player p, float dt)
        {
            if (!p.Alive) { p.Dead -= dt; return false; }
            bool changed = false;
            p.Inv -= dt;
            if (p.TickCurse(dt)) changed = true;

            var inp = State == MatchState.Play && p.Input != null ? p.Input.Read(p, this, dt) : InputFrame.None;
            if (p.Curse == CurseType.Ters) { inp.Dx = -inp.Dx; inp.Dy = -inp.Dy; }
            if (p.Curse == CurseType.Yasak) inp.Bomb = false;
            if (p.Curse == CurseType.Otomatik && State == MatchState.Play) inp.Bomb = true;

            var cell = p.Cell;
            if (Board.Special(cell.x, cell.y) is Water)
            {
                if (p.Slide != null) { inp.Dx = p.Slide.Value.x; inp.Dy = p.Slide.Value.y; }
                else if (inp.Dx != 0 || inp.Dy != 0) p.Slide = new Vector2Int(inp.Dx, inp.Dy);
            }
            else p.Slide = null;

            p.Moving = inp.Dx != 0 || inp.Dy != 0;
            if (inp.Dx > 0) p.Dir = Facing.Right;
            else if (inp.Dx < 0) p.Dir = Facing.Left;
            else if (inp.Dy > 0) p.Dir = Facing.Down;
            else if (inp.Dy < 0) p.Dir = Facing.Up;

            float sp = p.EffectiveSpeed * (p.Slide != null ? 1.35f : 1f), ox = p.X, oy = p.Y;
            if (p.Moving)
            {
                Move(p, inp.Dx, inp.Dy, sp * dt);
                p.Walk += dt * sp * 2.4f;
            }
            else p.Walk = 0;

            if (p.Slide != null && Mathf.Abs(p.X - ox) + Mathf.Abs(p.Y - oy) < 1e-4f) p.Slide = null;

            cell = p.Cell;
            if (Board.TryConveyor(cell.x, cell.y, out var belt)) Move(p, belt.x, belt.y, 1.7f * dt, false);

            cell = p.Cell;
            int k = ArenaConst.Key(cell);
            if (Board.TryTunnel(cell.x, cell.y, out var exit) && p.TpLock != k)
            {
                p.X = exit.x + 0.5f; p.Y = exit.y + 0.5f;
                p.TpLock = ArenaConst.Key(exit);
                p.BotTarget = null;
                PlaySound("tp");
                cell = exit;
            }
            else if (p.TpLock != null && p.TpLock != k) p.TpLock = null;

            if (inp.Bomb) DropBomb(p);

            foreach (var f in Flames)
                if (f.C == cell.x && f.R == cell.y)
                {
                    if (p.TakeHit(f.Owner)) { PlaySound("hit"); changed = true; }
                    break;
                }

            var u = PowerUps.Find(x => x.Wait <= 0 && x.C == cell.x && x.R == cell.y);
            if (u != null)
            {
                u.Apply(p, Rules);
                p.Stats.Picks++;
                PowerUps.Remove(u);
                PlaySound(u is Curse ? "curse" : "pick");
                changed = true;
            }

            return changed;
        }
    }
}
