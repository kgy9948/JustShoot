// 오늘의 작전(날마다 같은 씨앗 · 오늘의 규칙 · 8웨이브)과 조준 훈련 세 가지
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal static class Days
    {
        public const int Waves = 8; static Aug R(string name, string spec) => new Aug { Id = 0, Name = name, Spec = spec.Split(',').Select(x => { var p = x.Split(':'); return new KeyValuePair<string, double>(p[0], double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)); }).ToArray() };
        public static readonly Aug[] Rules = { R("낮은 중력|Low gravity", "grav:-50,jmp:25"), R("머리만 노려라|Heads only", "hsd:90,dmg:-25"), R("빠른 발|Fast feet", "spd:30,hp:-6"), R("가까이서|Up close", "mel:150,msp:40,mrg:40"), R("빠른 손|Quick hands", "rl:70,mag:-30"), R("정조준|Steady aim", "focus:1,amv:60"), R("전리품|Spoils", "kh:20,hp:-8"), R("꿰뚫기|Skewer", "pc:2,mag:-20"), R("유리 대포|Glass cannon", "dmg:60,hp:-10"), R("무거운 총|Heavy barrels", "dmg:35,rec:60,rl:-20") };
        /// <summary>하루의 번호 (20270102 꼴)</summary>
        public static int Of(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day; public static Aug Rule(ulong day) => Rules[new Rng(day * 7 + 3).Int(Rules.Length)];
        /// <summary>그날 모두에게 같은 스킬 두 개</summary>
        public static int[] Skill(ulong day) { var r = new Rng(day * 13 + 5); var l = Skills.All; int a = l[r.Int(l.Length)].Id, b; do b = l[r.Int(l.Length)].Id; while (b == a); return new[] { a, b }; }
    }
    internal sealed partial class Game
    {
        public bool Daily => St.Id == "daily"; public readonly Dictionary<string, double> Ops = new Dictionary<string, double>(); void Day() { foreach (var s in Days.Rule(_seed).Spec) Ops[s.Key] = s.Value; Recalc(); Hp = HpMax; }

        // ── 조준 훈련 ──
        public bool Drill => St.Id == "drill"; public const double DrillSec = 45; /// <summary>0 빨리 맞히기 · 1 따라가기 · 2 옮겨 맞히기</summary>
        public int DrillKind; public double DrillT, OnT, MsSum, MsBest = 9999; public int DrillHits, DrillMiss; double _born, _wait = 0.6, _tv, _turnT; int _tid = 7000;
        void DrillInit(int kind) { DrillKind = Math.Max(0, Math.Min(2, kind)); Ops["rec"] = -100; Recalc(); for (int i = 0; i < Arms.N; i++) Own[i] = false; Array.Clear(Att, 0, Att.Length); Grant(DrillKind == 2 ? 3 : 0, true); Cur = Last = DrillKind == 2 ? 3 : 0; Mag[Cur] = MagMax(Cur); }
        void Pop(double lo, double hi) { double a = _r.Range(-0.5, 0.5), d = _r.Range(lo, hi); Foes.Add(new Unit { Id = ++_tid, Kind = Foe.Target, Def = Def.Foes[0], Hp = 1, Max = 1, P = new V3(P.X + Math.Sin(a) * d, P.Y + Math.Cos(a) * d, _r.Range(0, 2.6)), Yaw = Math.PI, S = St2.Move }); _born = Time; Cue("tick", Foes[Foes.Count - 1].P + new V3(0, 0, 1.2)); }
        void DrillTick()
        {
            if (Phase == "ready") { if (PhaseT < 2) return; Phase = "fight"; PhaseT = 0; Cue("wave", P, 0); } if (Phase != "fight") return; Mag[Cur] = MagMax(Cur); Combo = 0; DrillT += Dt; if (DrillT >= DrillSec) { Foes.Clear(); Score = DrillScore; Phase = "won"; PhaseT = 0; Won = true; Cue("won", P); return; }
            if (DrillKind == 1) { if (Foes.Count == 0) { Pop(13, 13); _tv = 4; } var u = Foes[0]; u.Hp = u.Max = 1e9; if ((_turnT -= Dt) <= 0) { _turnT = _r.Range(0.5, 1.6); _tv = (_tv > 0 ? -1 : 1) * _r.Range(2.5, 6.5); if (_r.Hit(0.35)) _tv = -_tv; } if (u.P.X > P.X + 7) _tv = -Math.Abs(_tv); else if (u.P.X < P.X - 7) _tv = Math.Abs(_tv); u.V = new V3(Mth.Damp(u.V.X, _tv, 7, Dt), Math.Sin(Time * 0.9) * 0.8, Math.Sin(Time * 1.7) * 0.9); u.P = u.P + u.V * Dt; u.P.Z = Mth.Clamp(u.P.Z, 0.1, 2.6); double t; if (Sph(Eye, View, u.P + new V3(0, 0, 1.25), 0.5, out t)) { OnT += Dt; u.Hurt = 1; } Score = DrillScore; return; }
            int want = DrillKind == 0 ? 1 : 4; if (DrillKind == 0 && Foes.Count > 0 && Time - _born > 1.8) { DrillMiss++; Cue("empty"); Foes.Clear(); _wait = 0.4; } if (Foes.Count < want && (_wait -= Dt) <= 0) { _wait = DrillKind == 0 ? _r.Range(0.35, 1.2) : 0.12; Pop(11, 21); } Score = DrillScore;
        }
        /// <summary>표적이 사라질 때 (Damage 에서 부름)</summary>
        void DrillHit() { double ms = (Time - _born) * 1000; DrillHits++; if (DrillKind == 0) { MsSum += ms; MsBest = Math.Min(MsBest, ms); } }
        public double DrillMs => DrillHits > 0 ? MsSum / DrillHits : 0; public double OnPct => DrillT > 0 ? 100 * OnT / DrillT : 0;
        /// <summary>점수: 0 = 맞힌 것마다 100 + 빠를수록 더, 빗나간 총알 -25 · 1 = 올려 둔 비율 × 100 · 2 = 맞힌 것마다 100, 가운데 +50, 빗나가면 -25</summary>
        public int DrillScore => Math.Max(0, DrillKind == 1 ? (int)Math.Round(OnPct * 100) : DrillHits * 100 + (DrillKind == 0 ? (int)(Math.Max(0, 900 * DrillHits - MsSum) / 4) : Heads * 50) - 25 * Math.Max(0, Fired - DrillHits));
    }
}
