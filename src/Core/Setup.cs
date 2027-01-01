// 한 판의 처음 조건. 이것과 입력만 있으면 같은 판을 다시 만들 수 있다. 파일에서도 읽으므로 값을 모두 확인한다.
using System;
using System.IO;
using System.Linq;

namespace NowPlay
{
    internal sealed class Setup
    {
        public string St = "endless"; public int Diff = 1, Wave, Bots, Rule, Goal, Blade; public ulong Seed; public int[] Skill = { 0, 0 }, Att = new int[Arms.N]; public Habit Past = new Habit(); /// <summary>이어 하는 판이면 앞 판에서 넘겨받은 것</summary>
        public bool Cont; public int Score, Retries, Kills; public double Time, Taken;
        public static readonly Stage[] Extra = { Mode.Duel, Mode.Daily, Mode.Drill }; public static Stage Find(string id) => Def.Stages.FirstOrDefault(s => s.Id == id) ?? Extra.FirstOrDefault(s => s.Id == id) ?? (id == "multi" ? null : Mode.Get(id));
        public Game Make()
        {
            var st = Find(St); if (st == null) throw new InvalidDataException(); var g = new Game(st, Diff, Seed, Past, Wave, 1, Bots, Rule, Goal); g.Loadout(0, Skill[0], Skill[1]); if (!g.Daily && !g.Drill) g.SetGear(0, Att, Blade); if (Cont) { g.Score = Score; g.Retries = Retries; g.Time = Time; g.Kills = Kills; g.Taken = Taken; } return g;
        }
        public byte[] Bytes()
        {
            using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); w.Write(St); w.Write((byte)Diff); w.Write((byte)Wave); w.Write((byte)Bots); w.Write((byte)Rule); w.Write((byte)Goal); w.Write((byte)Blade); w.Write(Seed); w.Write(Skill[0]); w.Write(Skill[1]); w.Write((byte)Att.Length); foreach (int a in Att) w.Write(a); foreach (double d in Past.Gun) w.Write(d); foreach (double d in Past.All) w.Write(d); w.Write(Cont); w.Write(Score); w.Write(Retries); w.Write(Kills); w.Write(Time); w.Write(Taken); w.Flush(); return ms.ToArray(); }
        }
        public static Setup From(byte[] b)
        {
            try
            {
                var r = new BinaryReader(new MemoryStream(b)); Func<double, double> ok = v => v >= 0 && v < 1e12 ? v : throw new InvalidDataException(); var s = new Setup { St = r.ReadString(), Diff = r.ReadByte(), Wave = r.ReadByte(), Bots = r.ReadByte(), Rule = r.ReadByte(), Goal = r.ReadByte(), Blade = r.ReadByte(), Seed = r.ReadUInt64(), Skill = new[] { r.ReadInt32(), r.ReadInt32() } }; if (r.ReadByte() != Arms.N) throw new InvalidDataException(); for (int i = 0; i < Arms.N; i++) s.Att[i] = r.ReadInt32(); for (int i = 0; i < Arms.N; i++) s.Past.Gun[i] = ok(r.ReadDouble()); var h = new double[Habit.Fields]; for (int i = 0; i < h.Length; i++) h[i] = ok(r.ReadDouble()); s.Past.All = h; s.Cont = r.ReadBoolean(); s.Score = r.ReadInt32(); s.Retries = r.ReadInt32(); s.Kills = r.ReadInt32(); s.Time = ok(r.ReadDouble()); s.Taken = ok(r.ReadDouble());
                var st = Find(s.St); if (st == null || s.Diff > 2 || s.Bots > 7 || s.Rule >= Mode.Rules.Length || s.Goal > 100 || s.Blade >= Arms.Blades.Length || s.Score < 0 || s.Kills < 0 || s.Retries < 0 || s.Wave >= Math.Max(1, st.Waves.Length) || s.Bots != (s.St == "duel" ? 1 : Mode.IsVersus(st.Goal) ? 7 : 0)) throw new InvalidDataException(); return s;
            }
            catch (EndOfStreamException) { throw new InvalidDataException(); } catch (FormatException) { throw new InvalidDataException(); }
        }

        // ── 입력을 정수로 (게임도 그 값으로 진행해야 다시 볼 때 똑같음) ──
        static int Qi(double v, double k, double lim) => double.IsNaN(v) ? 0 : (int)Math.Round(Mth.Clamp(v, -lim, lim) * k);
        public static void Pack(Cmd c, int[] f) { f[0] = (Qi(c.Mx, 100, 2) + 200) * 512 + Qi(c.My, 100, 2) + 200; f[1] = Qi(Mth.Wrap(c.Yaw), 1e6, 4); f[2] = Qi(c.Pitch, 1e6, 1.55); f[3] = (int)c.Held; f[4] = (int)c.Down; f[5] = Math.Max(-99, Math.Min(99, c.Wheel)); }
        public static Cmd Unpack(int[] f) => new Cmd { Mx = Mth.Clamp(((f[0] >> 9) - 200) / 100.0, -2, 2), My = Mth.Clamp(((f[0] & 511) - 200) / 100.0, -2, 2), Yaw = Mth.Clamp(f[1] / 1e6, -4, 4), Pitch = Mth.Clamp(f[2] / 1e6, -1.55, 1.55), Held = (B)f[3], Down = (B)f[4], Wheel = Math.Max(-99, Math.Min(99, f[5])) };
    }
}
