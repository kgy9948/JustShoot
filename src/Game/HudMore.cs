// 조준점 모양 · 피해 숫자 · 화면 밖 공격 알림 · 버릇 한 줄
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal sealed partial class Hud
    {
        struct Nm { public V3 P; public double V, L; public bool H; } readonly List<Nm> _num = new List<Nm>(); public string Pace;
        /// <summary>0 괄호 · 1 십자 · 2 점 · 3 원. gap = 총알이 퍼지는 반지름(픽셀)</summary>
        public static void Cross(Draw2D d, float cx, float cy, float gap, float al, float s, int kind, double size, uint col)
        {
            float z = (float)size * s, gp = gap + 7 * z; if (kind == 0) { float bh = 8 * z, t = 2.2f * z; for (int q = -1; q <= 1; q += 2) foreach (var o in new[] { 1.2f, 0 }) { uint c = o > 0 ? 0x000000u : col; float a = al * (o > 0 ? 0.45f : 0.95f), x = cx + q * gp, xx = q < 0 ? x : x - 5 * z; d.Box(x - t / 2 - o, cy - bh - o, t + 2 * o, bh * 2 + 2 * o, c, a); d.Box(xx - o, cy - bh - o, 5 * z + 2 * o, t + 2 * o, c, a); d.Box(xx - o, cy + bh - t - o, 5 * z + 2 * o, t + 2 * o, c, a); } }
            else if (kind == 1) { float l = 9 * z, t = 2.2f * z; gp -= 2 * z; foreach (var o in new[] { 1.2f, 0 }) { uint c = o > 0 ? 0x000000u : col; float a = al * (o > 0 ? 0.45f : 0.95f); d.Box(cx - gp - l - o, cy - t / 2 - o, l + 2 * o, t + 2 * o, c, a); d.Box(cx + gp - o, cy - t / 2 - o, l + 2 * o, t + 2 * o, c, a); d.Box(cx - t / 2 - o, cy - gp - l - o, t + 2 * o, l + 2 * o, c, a); d.Box(cx - t / 2 - o, cy + gp - o, t + 2 * o, l + 2 * o, c, a); } }
            else if (kind == 3) { float r = gp + 3 * z; d.Arc(cx, cy, r + 1.2f, (r - 3.2f * z) / (r + 1.2f), 0, 7, 0x000000, al * 0.4f); d.Arc(cx, cy, r, (r - 2 * z) / r, 0, 7, col, al * 0.95f); }
            float dr = (kind == 2 ? 3.2f : 1.3f) * z; d.Dot(cx, cy, dr + 1 * s, 0x000000, 0.45f * al); d.Dot(cx, cy, dr, col, al);
        }
        /// <summary>산탄처럼 한꺼번에 맞은 것은 하나로 합침</summary>
        void Number(Ev e) { for (int i = 0; i < _num.Count; i++) { var n = _num[i]; if (n.L > 0.72 && (n.P - e.P).Len < 1.4) { n.V += e.Val; n.H |= e.Name == "hithead"; _num[i] = n; return; } } if (_num.Count > 24) _num.RemoveAt(0); _num.Add(new Nm { P = e.P, V = e.Val, L = 0.8, H = e.Name == "hithead" }); }
        void Numbers(Draw2D d, double dt, float s) { for (int i = _num.Count - 1; i >= 0; i--) { var n = _num[i]; n.L -= dt; if (n.L <= 0) { _num.RemoveAt(i); continue; } _num[i] = n; float x, y; if (!_h.Proj(n.P + new V3(0, 0, 0.35 + (0.8 - n.L) * 0.9), out x, out y)) continue; float al = (float)Math.Min(1, n.L * 3), px = (n.H ? 23 : 18) * s; x += 26 * s; string t = Math.Max(1, Math.Round(Math.Min(n.V, 9999))).ToString("0"); d.Text(t, x + 1.3f * s, y + 1.3f * s, px, 0x000000, true, 0.5f, al * 0.7f); d.Text(t, x, y, px, n.H ? 0xFFD24Au : 0xFFFFFFu, true, 0.5f, al); } }
        /// <summary>보이지 않는 쪽에서 곧 공격할 적을 미리 알림 (맞고 나서 아는 일이 없게)</summary>
        void Warnings(Draw2D d, Game g, Cam c, float cx, float cy, float s) { double half = Math.Atan(Math.Tan(c.Fov * Math.PI / 360) * d.W / d.H) * 0.94; foreach (var u in g.Foes) { if (u.S != St.Wind || u.Hp <= 0) continue; V3 q = u.P - g.P; double an = Mth.Wrap(Math.Atan2(q.X, q.Y) - g.Yaw); if (Math.Abs(an) < half || q.Flat > 45) continue; float al = (float)Mth.Clamp(0.95 - q.Flat * 0.012, 0.45, 0.95); d.Arc(cx, cy, 196 * s, 0.975f, (float)(an - 0.17), 0.34f, 0x000000, al * 0.4f); d.Arc(cx, cy, 194 * s, 0.965f, (float)(an - 0.16), 0.32f, 0xFFB347, al); float ax = cx + (float)Math.Sin(an) * 212 * s, ay = cy - (float)Math.Cos(an) * 212 * s; d.Dot(ax, ay, 9 * s, 0x000000, al * 0.4f); d.Dot(ax, ay, 7.5f * s, Def.Foes[(int)u.Kind].Color, al); } }
        static string Lean(Game g) { double r = g.Mine.LeanR(g.Past); return r >= 0.5 ? T("오른쪽 회피 ", "dodging right ") + (r * 100).ToString("0") + "%" : T("왼쪽 회피 ", "dodging left ") + ((1 - r) * 100).ToString("0") + "%"; }
        public static string DayLine(int day) { var r = Days.Rule((ulong)day); return r.Name.Get(Tr.En) + "  ·  " + r.Desc.Get(Tr.En); }
    }
}
