// 미라주 결투: 내 버릇(자주 피하는 쪽 · 거리 · 무기)을 베낀 상대와 1:1. 버릇대로 움직이면 빨리 따라오고, 버릇을 깨면 늦게 따라온다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    /// <summary>지금까지의 버릇 (미라주가 따라 함)</summary>
    internal sealed class Habit
    {
        public double[] Gun = new double[Arms.N]; public double Dash, Jump, Nade, Secs, Shots, Hits, Skills;
        /// <summary>피한 방향 · 싸우며 옆으로 걸은 시간 · 맞힌 거리의 합과 수 · 싸운 시간과 그중 조준한 시간</summary>
        public double DashL, DashR, DashF, DashB, StrL, StrR, DistSum, DistN, FightT, AdsT;
        double SideN => DashL + DashR + (StrL + StrR) * 0.25; double SideR => DashR + StrR * 0.25;
        /// <summary>오른쪽으로 피하는 비율 (0~1). old = 예전 버릇, 이번 판의 것이 더 무겁게 셈</summary>
        public double LeanR(Habit old) { double w = old == null || old.SideN <= 0 ? 0 : Math.Min(1, 10 / old.SideN); return (SideR + (w > 0 ? old.SideR * w : 0) + 1.5) / (SideN + (w > 0 ? old.SideN * w : 0) + 3); }
        /// <summary>즐겨 싸우는 거리 (m)</summary>
        public double Range(Habit old) { double w = old == null || old.DistN <= 0 ? 0 : Math.Min(1, 30 / old.DistN); return Mth.Clamp((DistSum + (w > 0 ? old.DistSum * w : 0) + 11 * 4) / (DistN + (w > 0 ? old.DistN * w : 0) + 4), 4, 26); }
        public double Aims(Habit old) { double w = old == null || old.FightT <= 0 ? 0 : Math.Min(1, 30 / old.FightT); return Mth.Clamp((AdsT + (w > 0 ? old.AdsT * w : 0) + 2) / (FightT + (w > 0 ? old.FightT * w : 0) + 4), 0, 1); }
        public static double PerMin(double a, double b, double sa, double sb) => (a + b) / Math.Max(0.5, (sa + sb) / 60);
        public double[] All { get => new[] { Dash, Jump, Nade, Secs, Shots, Hits, Skills, DashL, DashR, DashF, DashB, StrL, StrR, DistSum, DistN, FightT, AdsT }; set { Dash = value[0]; Jump = value[1]; Nade = value[2]; Secs = value[3]; Shots = value[4]; Hits = value[5]; Skills = value[6]; DashL = value[7]; DashR = value[8]; DashF = value[9]; DashB = value[10]; StrL = value[11]; StrR = value[12]; DistSum = value[13]; DistN = value[14]; FightT = value[15]; AdsT = value[16]; } } public const int Fields = 17;
    }

    internal sealed partial class Game
    {
        /// <summary>규칙의 번호. 움직임 · 총 · 봇 · 점수의 셈을 바꾸면 올려야 함 (다르면 옛 기록은 다시 볼 수 없음)</summary>
        public const int Rules = 1;
        public bool Duel => St.Id == "duel"; public int RoundGoal => Duel ? KillGoal : 3; public Habit Mine => _cur == 0 ? Me : Heroes[0].Me; int _duelRound = -1, _duelGun;
        /// <summary>결투에서 이번 라운드에 둘 다 드는 총: 내가 즐겨 쓰는 것과 무작위를 섞음</summary>
        int DuelGun() { if (_duelRound == RoundN) return _duelGun; _duelRound = RoundN; var r = new Rng(_seed * 31 + (ulong)RoundN); var fav = Enumerable.Range(0, Arms.N).Where(i => Def.Guns[i].Cat >= 1 && Def.Guns[i].Cat <= 5).OrderByDescending(i => (Past.Gun[i] * 0.5 + Mine.Gun[i]) / (Def.Guns[i].Rpm / 200)).ToArray(); _duelGun = RoundN % 2 == 0 && Past.Gun.Sum() + Mine.Gun.Sum() > 30 ? fav[Math.Min(RoundN / 2, 2)] : fav[r.Int(fav.Length)]; return _duelGun; }
        /// <summary>둘 다 같은 총 · 같은 부착물 · 같은 근접 무기로 시작</summary>
        void DuelGear() { int g = DuelGun(); int[] a = _cur == 0 ? Att : Heroes[0].Att; int code = a[g], p = a[0], bl = _cur == 0 ? Blade : Heroes[0].Blade; if (_cur != 0) { Array.Clear(Att, 0, Att.Length); Att[g] = code; Att[0] = p; Blade = bl; } for (int i = 0; i < Arms.N; i++) Own[i] = false; Grant(0, true); Grant(g, true); Cur = Last = g; FullMags(); }
        /// <summary>움직인 방향과 거리를 버릇에 더함</summary>
        void Learn(Cmd c, double l) { if (FireT < -0.6 || Dead) return; Me.FightT += Dt; if (AimK > 0.5) Me.AdsT += Dt; if (l > 0.3 && Math.Abs(c.Mx) > 0.4) { if (c.Mx > 0) Me.StrR += Dt; else Me.StrL += Dt; } }
        void Dodged(V3 d, V3 f, V3 r) { double s = d.Dot(r); if (Math.Abs(s) > 0.5) { if (s > 0) Me.DashR++; else Me.DashL++; } else if (d.Dot(f) > 0) Me.DashF++; else Me.DashB++; }
    }

    internal sealed partial class Bot
    {
        /// <summary>대결 상대로 쓰는 봇: 보이는 쪽에 있거나, 소리를 냈거나, 나를 맞힌 상대만 알아챔</summary>
        public bool Fair; /// <summary>미라주: 사람의 버릇으로 움직임</summary>
        public bool Mir; /// <summary>입력(Cmd)으로만 조작 — 기록을 남기는 자동 플레이어용</summary>
        public bool KeysOnly; readonly V3[] _hp = new V3[48], _hv = new V3[48]; int _hn; double _jt = 1, _dt = 1;
        public bool Notices(Unit u, double d) { if (!Fair || u.Id == _tgt && _seen > 0 || d < 4.5) return true; if (_g.HurtT < 1.2) return true; if (u.HeroIx >= 0 && _g.Loud(u.HeroIx) && d < 34) return true; V3 q = u.Mid - _g.Eye; return Math.Abs(Mth.Wrap(Math.Atan2(q.X, q.Y) - _yaw)) < 1.05; } double _seen;
        /// <summary>미라주가 보는 상대의 자리: 조금 전 자리에서 그때의 속도로 이어 본 것. 버릇과 같은 쪽으로 움직이면 늦음이 짧음</summary>
        V3 Follow(Unit u)
        {
            _hp[_hn % 48] = u.Mid; _hv[_hn % 48] = u.V; _hn++; var me = _g.Mirrored; V3 r = new V3(Math.Cos(u.Yaw), -Math.Sin(u.Yaw), 0); double s = u.V.Dot(r), lean = me.LeanR(_g.Past), p = Math.Abs(s) < 1.2 ? 0.6 : s > 0 ? lean : 1 - lean; double lag = Mth.Lerp(0.24, 0.03, Mth.Clamp(p, 0, 1)) + (_g.Diff == 0 ? 0.08 : _g.Diff == 2 ? -0.02 : 0); int k = Math.Min(Math.Min(46, _hn - 1), (int)(lag / Game.Dt)); int i = ((_hn - 1 - k) % 48 + 48) % 48; return _hp[i] + new V3(_hv[i].X, _hv[i].Y, 0) * (k * Game.Dt);
        }
        /// <summary>버릇에서 온 거리 · 회피 · 점프 · 수류탄 · 조준</summary>
        void Mirage(ref Cmd c, ref V3 mv, double d, V3 side, V3 to)
        {
            var me = _g.Mirrored; var old = _g.Past; double want = me.Range(old), dash = Habit.PerMin(me.Dash, Math.Min(old.Dash, 200), me.Secs, old.Dash > 200 ? old.Secs * 200 / old.Dash : old.Secs), jump = Habit.PerMin(me.Jump, Math.Min(old.Jump, 200), me.Secs, old.Jump > 200 ? old.Secs * 200 / old.Jump : old.Secs); double lean = me.LeanR(old);
            if (_sideT > 0.4 && _r.Hit(0.01)) _side = _r.Hit(lean) ? 1 : -1; mv = d > want + 3 ? to + side * 0.5 : d < want - 3 ? side - to * 0.8 : side + to * 0.1; if (me.Aims(old) > 0.5 ? d > 5 : d > 15) c.Held |= B.Aim; else c.Held &= ~B.Aim;
            if ((_dt -= Game.Dt) <= 0) { _dt = Mth.Clamp(60 / Math.Max(4, dash), 2.2, 9) * (0.7 + 0.6 * _r.D()); c.Down |= B.Dash; mv = side; } if ((_jt -= Game.Dt) <= 0) { _jt = Mth.Clamp(60 / Math.Max(3, jump), 1.5, 14) * (0.6 + 0.8 * _r.D()); c.Down |= B.Jump; }
        }
    }
    internal sealed partial class Game { /// <summary>미라주가 베끼는 사람의 이번 판 버릇</summary>
        public Habit Mirrored => Mine; public bool Loud(int i) => FxOf(i)[Fx.Seen] > 0; }
}
