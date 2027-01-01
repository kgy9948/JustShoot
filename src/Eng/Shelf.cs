// 다시 보기 파일을 두는 곳 (data\replays): 방식마다 최고 기록 하나 + 최근 열 판. 다른 곳에서 가져온 파일도 여기에 넣으면 보임.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NowKit;

namespace NowPlay
{
    internal static class Shelf
    {
        const string Ext = ".ntp"; const int Recent = 10, Most = 60; public sealed class Entry { public string File; public Tape T; public bool Best; } static Task _job = Task.FromResult(0); static readonly object _lk = new object(); public static bool Off;
        public static string Dir => Path.Combine(Kit.DataDir, "replays"); static string Safe(string k) => new string((k ?? "").Where(c => c < 128 && char.IsLetterOrDigit(c) || c == '-').ToArray());
        /// <summary>판이 끝난 뒤 저장 (게임을 멈추지 않게 뒤에서)</summary>
        public static void Keep(Tape t, bool best)
        {
            if (Off || t == null || t.Ticks < 1) return; lock (_lk) _job = _job.ContinueWith(_ =>
            {
                try
                {
                    Directory.CreateDirectory(Dir); var b = t.Save(); if (b.Length > Tape.MaxFile) return; string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss"); Write(Path.Combine(Dir, "game-" + stamp + "-" + Safe(t.Key) + Ext), b); if (best) Write(Path.Combine(Dir, "best-" + Safe(t.Key) + Ext), b);
                    foreach (var f in Directory.GetFiles(Dir, "game-*" + Ext).OrderByDescending(f => f, StringComparer.Ordinal).Skip(Recent)) File.Delete(f);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Kit.Log("다시 보기 저장 실패: " + e.Message); }
            }, TaskScheduler.Default);
        }
        static void Write(string f, byte[] b) { string tmp = f + ".tmp"; File.WriteAllBytes(tmp, b); if (File.Exists(f)) File.Replace(tmp, f, null); else File.Move(tmp, f); }
        public static void Wait() { Task j; lock (_lk) j = _job; try { j.Wait(3000); } catch (AggregateException) { } }
        public static List<Entry> List(string app)
        {
            Wait(); var l = new List<Entry>(); if (Off) return l; try { if (Directory.Exists(Dir)) foreach (var f in Directory.GetFiles(Dir, "*" + Ext).Take(Most * 4)) { var t = Open(f, app, true); if (t != null) l.Add(new Entry { File = f, T = t, Best = Path.GetFileName(f).StartsWith("best-", StringComparison.Ordinal) }); } } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Kit.Log("다시 보기 목록 실패: " + e.Message); }
            return l.OrderByDescending(e => e.Best).ThenByDescending(e => e.T.Date, StringComparer.Ordinal).Take(Most).ToList();
        }
        /// <summary>읽을 수 없으면 null</summary>
        public static Tape Open(string f, string app, bool head = false) { try { if (new FileInfo(f).Length > Tape.MaxFile) return null; return Tape.Load(File.ReadAllBytes(f), app, head); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { return null; } }
        public static void Delete(string f) { try { File.Delete(f); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
        public static void Clear() { Wait(); if (Off) return; try { if (Directory.Exists(Dir)) foreach (var f in Directory.GetFiles(Dir, "*" + Ext)) Delete(f); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
    }
}
