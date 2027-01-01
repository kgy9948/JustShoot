// 다시 보기: 적어 둔 입력으로 규칙을 처음부터 다시 돌린다. 앞뒤로 옮기기 · 빠르기 · 그 자리에서 이어 하기에 쓴다.
using System;
using System.IO;

namespace NowPlay
{
    internal sealed class Replay
    {
        public readonly Tape T; readonly Action _make; readonly Action<int[]> _step; readonly Action<int, int> _ev; Tape.Reader _r; readonly int[] _f = new int[Tape.Fields]; int _want = -1, _from; double _acc; readonly double _dt; static readonly double[] Speeds = { 0.25, 0.5, 1, 2, 4 }; int _sp = 2;
        public bool Paused, Bad; public double Speed => Speeds[_sp]; public int Tick => _r.Tick; public bool End => _r.End; /// <summary>원하는 자리로 옮겨 가는 중</summary>
        public bool Seeking => _want >= 0; public double Alpha => Paused || Seeking || End ? 1 : Mth.Clamp(_acc / _dt, 0, 1); public double SeekK => _want <= _from ? 1 : Mth.Clamp((_r.Tick - _from) / (double)(_want - _from), 0, 1);
        /// <summary>make 처음 상태 만들기 · step 한 걸음 · ev 걸음이 아닌 일</summary>
        public Replay(Tape t, double dt, Action make, Action<int[]> step, Action<int, int> ev) { T = t; _dt = dt; _make = make; _step = step; _ev = ev; Rewind(); }
        void Rewind() { _r = T.Read(); _acc = 0; try { _make(); } catch (Exception e) when (Broken(e)) { Bad = true; } }
        static bool Broken(Exception e) => e is InvalidDataException || e is IndexOutOfRangeException || e is ArgumentException || e is NullReferenceException || e is InvalidOperationException || e is IOException || e is ArithmeticException;
        bool One() { if (Bad) return false; try { if (!_r.Next(_f, _ev)) return false; _step(_f); return true; } catch (Exception e) when (Broken(e)) { Bad = true; _want = -1; return false; } }
        public void Faster(int d) => _sp = Math.Max(0, Math.Min(Speeds.Length - 1, _sp + d));
        public void Seek(int tick) { tick = Math.Max(0, Math.Min(tick, T.Ticks)); if (tick < _r.Tick) Rewind(); _from = _r.Tick; _want = tick; _acc = 0; }
        /// <summary>한 프레임. 옮겨 가는 중에는 화면이 멈추지 않게 정해진 시간만큼만 계산</summary>
        public void Run(double dt, double budgetMs = 11)
        {
            if (_want >= 0) { var t0 = System.Diagnostics.Stopwatch.StartNew(); int k = 0; while (_r.Tick < _want) { if (!One()) break; if ((++k & 15) == 0 && t0.Elapsed.TotalMilliseconds > budgetMs) return; } _want = -1; return; }
            if (Paused || End || Bad) return; _acc += dt * Speed; int n = 0; while (_acc >= _dt && n++ < 60) { _acc -= _dt; if (!One()) { _acc = 0; break; } } if (n >= 60) _acc = 0;
        }
    }
}
