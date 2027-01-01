// 한 판의 기록. 규칙은 같은 처음 조건 + 같은 입력이면 같은 결과를 내므로, 입력만 적어 두면 그대로 다시 볼 수 있다.
// 파일은 밖에서 올 수도 있으니 크기 · 길이 · 값의 범위를 모두 확인하고, 이상하면 InvalidDataException 을 낸다.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace NowPlay
{
    internal sealed class Tape
    {
        public const int Fields = 6, MaxTicks = 120 * 60 * 90, MaxBody = 24 << 20, MaxFile = 6 << 20, MaxHead = 1 << 15;
        const uint Magic = 0x3150544E;      // "NTP1"
        /// <summary>Rules 가 다르면 규칙이 바뀐 것이라 다시 볼 수 없음</summary>
        public string App = "", Key = "", Name = "", Date = ""; public int Rules, Ticks; public long Score; public double Time; public byte[] Head = new byte[0];
        byte[] _b = new byte[4096]; int _n; readonly int[] _last = new int[Fields]; int _run, _runAt = -1; public int Size => _n; public bool Full => Ticks >= MaxTicks || _n > MaxBody - 64;

        // ── 적기 ──
        // 0xxxxxxx       같은 입력이 x+1 걸음 더
        // 10mmmmmm d…    바뀐 칸(m)마다 차이를 적고 한 걸음
        // 11cccccc v     걸음이 아닌 일 (증강 고르기 · 사기 …)
        void Put(byte v) { if (_n == _b.Length) Array.Resize(ref _b, _n * 2); _b[_n++] = v; }
        void Var(int v) { uint u = (uint)(v << 1 ^ v >> 31); while (u > 127) { Put((byte)(u | 128)); u >>= 7; } Put((byte)u); }
        public void Tick(int[] f)
        {
            if (Full) return; Ticks++; int m = 0; for (int i = 0; i < Fields; i++) if (f[i] != _last[i]) m |= 1 << i;
            if (m == 0) { if (_runAt >= 0 && _runAt == _n - 1 && _run < 127) _b[_runAt] = (byte)++_run; else { _runAt = _n; _run = 0; Put(0); } return; }
            _runAt = -1; Put((byte)(128 | m)); for (int i = 0; i < Fields; i++) if ((m & 1 << i) != 0) { Var(unchecked(f[i] - _last[i])); _last[i] = f[i]; }
        }
        public void Event(int code, int arg) { if (Full) return; _runAt = -1; Put((byte)(192 | code & 63)); Var(arg); }

        // ── 읽기 ──
        public sealed class Reader
        {
            readonly Tape _t; int _p, _run; readonly int[] _f = new int[Fields]; public int Tick; public Reader(Tape t) { _t = t; } public bool End => Tick >= _t.Ticks;
            int Byte() { if (_p >= _t._n) throw new InvalidDataException(); return _t._b[_p++]; }
            int Var() { uint u = 0; for (int s = 0; s < 35; s += 7) { int b = Byte(); u |= (uint)(b & 127) << s; if (b < 128) return (int)(u >> 1) ^ -(int)(u & 1); } throw new InvalidDataException(); }
            /// <summary>다음 한 걸음. 그 앞에 있던 일은 먼저 알려 줌. 끝이면 false</summary>
            public bool Next(int[] f, Action<int, int> ev)
            {
                if (End) return false; if (_run > 0) _run--; else for (; ; )
                    {
                        int c = Byte(); if (c < 128) { _run = c; break; } if (c >= 192) { int a = Var(); ev(c & 63, a); continue; }
                        for (int i = 0; i < Fields; i++) if ((c & 1 << i) != 0) _f[i] = unchecked(_f[i] + Var()); break;
                    }
                Tick++; Array.Copy(_f, f, Fields); return true;
            }
            /// <summary>마지막 걸음 뒤에 적힌 일</summary>
            public void Rest(Action<int, int> ev) { while (_run == 0 && _p < _t._n) { int c = Byte(); if (c < 192) return; int a = Var(); ev(c & 63, a); } }
        }
        public Reader Read() => new Reader(this);
        /// <summary>code 인 일이 있던 걸음들</summary>
        public List<int> Find(int code) { var l = new List<int>(); var r = Read(); var f = new int[Fields]; try { while (r.Next(f, (c, a) => { if (c == code && l.Count < 500) l.Add(r.Tick); })) { } r.Rest((c, a) => { if (c == code) l.Add(r.Tick); }); } catch (InvalidDataException) { } return l; }
        /// <summary>처음 t 걸음까지만 남긴 복사본 (거기서부터 이어 함)</summary>
        public Tape Cut(int t) { var n = new Tape { App = App, Key = Key, Name = Name, Date = Date, Rules = Rules, Head = Head }; var r = Read(); var f = new int[Fields]; while (r.Tick < t && r.Next(f, n.Event)) n.Tick(f); return n; }

        // ── 파일 ──
        static string Txt(BinaryReader r) { int n = r.ReadUInt16(); if (n > 200) throw new InvalidDataException(); var s = Encoding.UTF8.GetString(Need(r, n)); var b = new StringBuilder(); foreach (char c in s) if (!char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format) b.Append(c); return b.Length > 40 ? b.ToString(0, 40) : b.ToString(); }
        static byte[] Need(BinaryReader r, int n) { var b = r.ReadBytes(n); if (b.Length != n) throw new InvalidDataException(); return b; }
        static void Txt(BinaryWriter w, string s) { var b = Encoding.UTF8.GetBytes(s ?? ""); w.Write((ushort)b.Length); w.Write(b); }
        public byte[] Save()
        {
            using (var ms = new MemoryStream())
            {
                var w = new BinaryWriter(ms); w.Write(Magic); Txt(w, App); Txt(w, Key); Txt(w, Name); Txt(w, Date); w.Write(Rules); w.Write(Ticks); w.Write(Score); w.Write(Time); w.Write(Head.Length); w.Write(Head); w.Write(_n); w.Flush();
                using (var z = new DeflateStream(ms, CompressionLevel.Optimal, true)) z.Write(_b, 0, _n); var all = ms.ToArray(); byte[] h; using (var sha = SHA256.Create()) h = sha.ComputeHash(all); ms.Position = ms.Length; ms.Write(h, 0, 16); return ms.ToArray();
            }
        }
        /// <summary>head = 목록에 보일 것만 읽음</summary>
        public static Tape Load(byte[] all, string app, bool head = false)
        {
            if (all.Length < 60 || all.Length > MaxFile) throw new InvalidDataException(); using (var sha = SHA256.Create()) { var h = sha.ComputeHash(all, 0, all.Length - 16); for (int i = 0; i < 16; i++) if (h[i] != all[all.Length - 16 + i]) throw new InvalidDataException(); }
            try
            {
                var ms = new MemoryStream(all, 0, all.Length - 16, false); var r = new BinaryReader(ms); if (r.ReadUInt32() != Magic) throw new InvalidDataException(); var t = new Tape { App = Txt(r), Key = Txt(r), Name = Txt(r), Date = Txt(r), Rules = r.ReadInt32(), Ticks = r.ReadInt32(), Score = r.ReadInt64(), Time = r.ReadDouble() };
                if (t.App != app || t.Ticks < 1 || t.Ticks > MaxTicks || !(t.Time >= 0 && t.Time < 1e6) || t.Score < 0 || t.Score > 1000000000000) throw new InvalidDataException(); int hn = r.ReadInt32(); if (hn < 0 || hn > MaxHead) throw new InvalidDataException(); t.Head = Need(r, hn); int n = r.ReadInt32(); if (n < 1 || n > MaxBody) throw new InvalidDataException(); if (head) return t;
                t._b = new byte[n]; using (var z = new DeflateStream(ms, CompressionMode.Decompress, true)) while (t._n < n) { int k = z.Read(t._b, t._n, n - t._n); if (k <= 0) throw new InvalidDataException(); t._n += k; } return t;
            }
            catch (EndOfStreamException) { throw new InvalidDataException(); }
        }
    }
}
