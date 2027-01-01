// 새 화면: 미라주 결투 · 오늘의 작전 · 조준 훈련 · 조준 설정 · 다시 보기 목록
using System;
using System.Collections.Generic;
using System.Linq;
using NowKit;

namespace NowPlay
{
    internal sealed partial class Screens
    {
        List<Shelf.Entry> _list; int _tp;
        void TapeRows(bool fell) { if (_h.IsMulti || _h.LastTape == null) return; if (fell && _h.FallAt > 0) Button("last", T("쓰러지기 10초 전으로", "Go back 10 s before you fell"), () => _h.TakeLast(), T("그 자리에서 이어서 연습 · 기록에 남지 않음", "Play on from there as practice · not recorded")); Button("watch", T("다시 보기", "Watch the replay"), () => _h.WatchLast()); }

        // ── 미라주 결투 ──
        void Bar2(string l, string r, double k) { G.Text(l, X + 18 * S, Y, 15 * S, k < 0.5 ? K.Text : K.Sub, k < 0.5); G.Text(r, X + W - 18 * S, Y, 15 * S, k >= 0.5 ? K.Text : K.Sub, k >= 0.5, 1); Y += 24 * S; float w = W - 36 * S; G.Box(X + 18 * S, Y, w, 9 * S, K.Line, 1, 4.5f * S); float a = (float)Mth.Clamp(k, 0.02, 0.98); if (a < 0.5f) G.Box(X + 18 * S, Y, w * (1 - a), 9 * S, K.Accent, 1, 4.5f * S); else G.Box(X + 18 * S + w * (1 - a), Y, w * a, 9 * S, K.Accent, 1, 4.5f * S); G.Box(X + 17 * S + w / 2, Y - 3 * S, 2 * S, 15 * S, K.Text, 0.7f); Y += 20 * S; }
        void HabitBox(Habit me, Habit old, string title)
        {
            float y0 = Y; G.Box(X, Y, W, 178 * S, K.Panel, 0.94f, 12 * S); Y += 12 * S; G.Text(title, X + 18 * S, Y, 15 * S, K.Accent, true); Y += 28 * S; double r = me.LeanR(old); Bar2(T("왼쪽 회피 ", "Dodge left ") + ((1 - r) * 100).ToString("0") + "%", T("오른쪽 회피 ", "Dodge right ") + (r * 100).ToString("0") + "%", r); double sa = me.Secs, sb = old == null ? 0 : old.Secs; var v = new[] { T("싸우는 거리", "Range"), me.Range(old).ToString("0") + " m", T("분당 대시", "Dashes / min"), Habit.PerMin(me.Dash, old?.Dash ?? 0, sa, sb).ToString("0"), T("분당 점프", "Jumps / min"), Habit.PerMin(me.Jump, old?.Jump ?? 0, sa, sb).ToString("0"), T("조준 사격", "Aimed fire"), (me.Aims(old) * 100).ToString("0") + "%" }; float cw = (W - 36 * S) / 4; for (int i = 0; i < 4; i++) { float cx = X + 18 * S + i * cw + cw / 2; G.Text(v[i * 2 + 1], cx, Y + 4 * S, 21 * S, K.Text, true, 0.5f); G.Fit(v[i * 2], cx, Y + 34 * S, cw - 8 * S, 13 * S, K.Sub, false, 0.5f); } Y = y0 + 190 * S;
        }
        void DuelPage()
        {
            Head(T("미라주 결투", "Mirage Duel"), T("미라주가 내 버릇을 그대로 들고 나옵니다. 둘 다 같은 무기로 시작하고, 라운드마다 무기와 전장이 바뀝니다.", "MIRAGE fights with your own habits. Both start with the same weapon, and the weapon and arena change every round.")); Button("go", T("시작", "Start"), () => _h.StartDuel(), null, true); int gi = (int)Mth.Clamp(Kit.GetNum("duel.goal", 1), 0, 2); Choice("goal", T("먼저 이길 라운드", "Rounds to win"), Play.DuelGoals[gi].ToString(), () => Kit.Set("duel.goal", (gi + 2) % 3), () => Kit.Set("duel.goal", (gi + 1) % 3)); BotRow(); ArmRow(); Y += 4 * S;
            var h = Store.Habit(); HabitBox(h, null, T("지금까지의 내 버릇", "Your habits so far")); double r = h.LeanR(null); Para(h.Dash + h.StrL + h.StrR < 20 ? T("아직 아는 것이 적습니다. 싸울수록 미라주가 나를 닮아 갑니다.", "It knows little about you yet. The more you fight, the more it becomes you.") : Math.Abs(r - 0.5) < 0.07 ? T("양쪽으로 고르게 피하고 있습니다. 미라주가 어느 쪽도 미리 따라가지 못합니다.", "You dodge both ways evenly, so MIRAGE cannot follow either side early.") : r > 0.5 ? T("오른쪽으로 자주 피합니다. 미라주는 오른쪽을 더 빨리 따라오니 왼쪽을 섞어 보세요.", "You often dodge right. MIRAGE follows that side sooner, so mix in some left.") : T("왼쪽으로 자주 피합니다. 미라주는 왼쪽을 더 빨리 따라오니 오른쪽을 섞어 보세요.", "You often dodge left. MIRAGE follows that side sooner, so mix in some right."), 15.5f, K.Text);
            Stat4(T("승리", "Wins"), Store.Stat("duel.win").ToString("0"), T("결투", "Duels"), Store.Stat("duel.n").ToString("0"), T("최다 연승", "Longest streak"), Store.Stat("duel.top").ToString("0")); Button("back", T("뒤로", "Back"), Esc);
        }

        // ── 오늘의 작전 ──
        void DailyPage()
        {
            int day = Play.Today; var r = Days.Rule((ulong)day); var sk = Days.Skill((ulong)day); Head(T("오늘의 작전", "Daily Operation"), T("날마다 적 · 전장 · 증강 · 스킬이 모두에게 똑같습니다. 8웨이브를 버티세요. 몇 번이든 다시 할 수 있습니다.", "Enemies, arenas, augments and skills are the same for everyone today. Hold out for eight waves. Retry as often as you like.")); G.Box(X, Y, W, 124 * S, K.Panel, 0.94f, 12 * S); G.Box(X, Y + 14 * S, 5 * S, 96 * S, K.Accent, 1, 2.5f * S); G.Text(T("오늘의 규칙", "Today's rule"), X + 22 * S, Y + 12 * S, 14 * S, K.Accent, true); G.Fit(r.Name.Get(Tr.En), X + 22 * S, Y + 32 * S, W - 44 * S, 25 * S, K.Text, true); G.Fit(r.Desc.Get(Tr.En), X + 22 * S, Y + 68 * S, W - 44 * S, 16 * S, K.Text); G.Fit(T("스킬  ", "Skills  ") + SkName(sk[0]) + "  ·  " + SkName(sk[1]), X + 22 * S, Y + 94 * S, W - 44 * S, 15 * S, K.Sub); Y += 138 * S;
            Button("go", T("시작", "Start"), () => _h.StartDaily(), null, true); Stat4(T("오늘 최고", "Best today"), Store.DayBest(day).ToString("N0"), T("이어서 한 날", "Days in a row"), Store.Stat("day.last") >= Days.Of(DateTime.Now.AddDays(-1)) ? Store.Stat("day.row").ToString("0") : "0", T("한 날", "Days played"), Store.Stat("day.n").ToString("0"), T("역대 최고", "Best ever"), Store.Stat("day.top").ToString("N0")); Para(T("난이도는 보통으로 정해져 있고, 무기고의 부착물은 쓰지 않습니다.", "Difficulty is fixed at Normal and Armory attachments are not used."), 14.5f); Button("back", T("뒤로", "Back"), Esc);
        }

        // ── 조준 훈련 ──
        static readonly string[] DrK = { "빨리 맞히기", "따라가기", "옮겨 맞히기" }, DrE = { "Reflex", "Tracking", "Switching" }; static string DrName(int k) => T(DrK[k], DrE[k]);
        void SensRow() => Num("sens", T("마우스 감도", "Mouse sensitivity"), "sens", 1, 0.1, 5, 0.05, "0.00", T("한 바퀴 " + Play.Turn360(Kit.GetNum("sens", 1), Dpi).ToString("0.0") + " cm (마우스 " + Dpi + " DPI 기준)", Play.Turn360(Kit.GetNum("sens", 1), Dpi).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " cm for a full turn at " + Dpi + " DPI")); int Dpi => (int)Mth.Clamp(Kit.GetNum("dpi", 800), 100, 6400); void DpiRow() => Num("dpi", T("마우스 DPI", "Mouse DPI"), "dpi", 800, 200, 6400, Dpi < 1600 ? 100 : 400, "0", T("한 바퀴 길이 계산에만 씀", "Only used to work out the length of a full turn"));
        void DrillPage()
        {
            Head(T("조준 훈련", "Aim Drills"), T("45초씩입니다. 퍼짐과 반동 없이 조준만 봅니다.", "45 seconds each, without spread or recoil. Only your aim counts.")); string[] sk = { "하나씩 나타나는 표적을 되도록 빨리", "움직이는 표적에 조준점을 계속 올려 두기 (쏘지 않음)", "네 표적을 옮겨 가며, 가운데는 추가 점수" }, se = { "Hit each target as soon as it appears", "Keep the crosshair on a moving target (no shooting)", "Four targets at a time, more for the centre" }; for (int k = 0; k < 3; k++) { int q = k; double b = Store.Stat("drill" + k + ".best"), ms = Store.Stat("drill" + k + ".ms"); float y0 = Y; Button("d" + k, DrName(k), () => _h.StartDrill(q), T(sk[k], se[k])); if (b > 0) G.Text(b.ToString("N0") + (k == 0 && ms > 0 ? "  ·  " + ms.ToString("0") + " ms" : ""), X + W - 20 * S, y0 + 10 * S, 17 * S, Sel == "d" + k ? K.OnAccent : K.Accent, true, 1); }
            Y += 8 * S; G.Text(T("감도 맞추기", "Sensitivity"), X, Y, 15 * S, K.Sub, true); Y += 26 * S; SensRow(); DpiRow(); Para(T("감도를 조금씩 바꿔 가며 세 훈련의 점수를 견주면 나에게 맞는 값을 찾기 쉽습니다.", "Change the sensitivity a little at a time and compare your scores to find the value that suits you."), 14.5f); Button("back", T("뒤로", "Back"), Esc);
        }
        void DrillOver()
        {
            var g = _h.G1; int k = g.DrillKind; Head(DrName(k), _h.Practice ? T("연습이라 기록에 남지 않습니다.", "This was practice, so it is not recorded.") : T("조준 훈련", "Aim Drills")); G.Text(g.Score.ToString("N0"), X, Y, 50 * S, K.Text, true); Y += 70 * S; if (_h.NewDrill && !_h.Practice) { G.Text(T("최고 점수 갱신!", "New best score!"), X, Y, 20 * S, K.Accent, true); Y += 32 * S; } int acc = g.Fired > 0 ? Math.Min(100, 100 * g.DrillHits / g.Fired) : 0;
            if (k == 0) Stat4(T("평균", "Average"), g.DrillMs.ToString("0") + " ms", T("가장 빠른", "Fastest"), g.DrillHits > 0 ? g.MsBest.ToString("0") + " ms" : "—", T("맞힘 · 놓침", "Hit · missed"), g.DrillHits + " · " + g.DrillMiss, T("명중률", "Accuracy"), acc + "%"); else if (k == 1) Stat4(T("올려 둔 비율", "On target"), g.OnPct.ToString("0.0") + "%", T("최고", "Best"), (Store.Stat("drill1.best") / 100).ToString("0.0") + "%"); else Stat4(T("맞힘", "Hits"), g.DrillHits.ToString(), T("가운데", "Centre"), g.Heads.ToString(), T("명중률", "Accuracy"), acc + "%", T("최고", "Best"), Store.Stat("drill2.best").ToString("N0"));
            Button("again", T("다시 하기", "Play again"), () => _h.StartDrill(k), null, true); SensRow(); Button("other", T("다른 훈련", "Other drills"), () => { _h.ToMenu(); Stack("main", "range", "drill"); }); TapeRows(false); Button("menu", T("메인 메뉴로", "Main menu"), () => _h.ToMenu());
        }

        // ── 조준 설정 ──
        static readonly string[] XK = { "괄호", "십자", "점", "원" }, XE = { "Brackets", "Cross", "Dot", "Circle" }, CK = { "하양", "초록", "하늘", "노랑", "분홍", "주황" }, CE = { "White", "Green", "Cyan", "Yellow", "Pink", "Orange" };
        void AimPage()
        {
            Head(T("조준점 · 조준 방식", "Crosshair & aiming")); float ph = 150 * S; for (int i = 0; i < 3; i++) G.Box(X + i * W / 3, Y, W / 3 + 1, ph, new[] { 0x1B2436u, 0x7D8796u, 0xE6EAF0u }[i], 1, i == 1 ? 0 : 10 * S); for (int i = 0; i < 3; i++) Hud.Cross(G, X + (i * 2 + 1) * W / 6, Y + ph / 2, 7 * S, 1, S * 1.3f, _h.XKind, _h.XSize, _h.XCol); Y += ph + 10 * S; Action<string, int, int> put = (k, v, n) => { Kit.Set(k, (v + n) % n); _h.Apply(); }; int ci = Math.Max(0, Array.IndexOf(Play.XCols, _h.XCol));
            Choice("kind", T("모양", "Shape"), T(XK[_h.XKind], XE[_h.XKind]), () => put("xh.kind", _h.XKind - 1, 4), () => put("xh.kind", _h.XKind + 1, 4)); Choice("col", T("색", "Colour"), T(CK[ci], CE[ci]), () => put("xh.col", ci - 1, 6), () => put("xh.col", ci + 1, 6)); Num("size", T("크기 (%)", "Size (%)"), "xh.size", 100, 50, 200, 10, "0"); Flag("follow", T("총알이 퍼지는 만큼 벌어지기", "Opens with bullet spread"), "xh.follow", true); Flag("atog", T("한 번 눌러 조준 유지", "Press once to keep aiming"), "aim.toggle", false, T("끄면 누르고 있는 동안만 조준", "When off, hold the button to aim")); Flag("num", T("피해 숫자 표시", "Show damage numbers"), "dmgnum", true); Flag("warn", T("화면 밖 공격 알림", "Warn of attacks off screen"), "warn", true, T("보이지 않는 쪽에서 쏘려는 적의 방향을 표시", "Marks the direction of enemies about to attack unseen")); DpiRow(); Button("back", T("뒤로", "Back"), Esc);
        }

        // ── 다시 보기 목록 ──
        void TapesPage()
        {
            if (_list == null) _list = Shelf.List("JustShoot"); Head(T("다시 보기", "Replays"), T("방식마다 최고 기록과 최근 열 판을 둡니다. 보다가 그 자리에서 이어 할 수도 있습니다. 멀티 플레이와 훈련장은 남기지 않습니다.", "Your best run in each mode and the last ten games. You can also play on from any moment. Multiplayer and the range are not kept.")); if (_list.Count == 0) { G.Box(X, Y, W, 60 * S, K.Panel, 0.94f, 10 * S); G.Text(T("아직 저장된 판이 없습니다", "No recordings yet"), X + W / 2, Y + 18 * S, 17 * S, K.Sub, false, 0.5f); Y += 70 * S; }
            int room = Math.Max(1, (int)((HH - Y - 180 * S) / (62 * S))), pages = Math.Max(1, (_list.Count + room - 1) / room); _tp = Math.Min(_tp, pages - 1); for (int i = _tp * room; i < _list.Count && i < (_tp + 1) * room; i++) { var e = _list[i]; string id = "t" + i; bool on = Sel == id, ok = Play.Playable(e.T); Add(id, 56 * S, () => { var t = Shelf.Open(e.File, "JustShoot"); if (t == null) _h.Toast(T("읽을 수 없는 파일입니다", "This file cannot be read")); else _h.Watch(t); }); G.Box(X, Y, W, 56 * S, on ? K.Accent : K.Panel, on ? 1 : 0.94f, 10 * S); uint c0 = on ? K.OnAccent : ok ? K.Text : K.Sub, c1 = on ? K.OnAccent : K.Sub; G.Fit(Play.NameOf(e.T) + (e.Best ? T("  ·  최고 기록", "  ·  best") : ""), X + 18 * S, Y + 6 * S, W * 0.62f, 18 * S, c0, true); bool vs = Setup.Find(e.T.Key) is Stage st && Mode.IsVersus(st.Goal); G.Text((vs ? T("처치 ", "Kills ") : "") + e.T.Score.ToString("N0"), X + W - 18 * S, Y + 6 * S, 18 * S, c0, true, 1); G.Fit(ok ? e.T.Date : T("다른 버전의 기록", "From a different version"), X + 18 * S, Y + 31 * S, W * 0.6f, 14 * S, c1); G.Text(Tm(e.T.Time), X + W - 18 * S, Y + 31 * S, 14 * S, c1, false, 1); Y += 62 * S; }
            if (pages > 1) Choice("pg", T("쪽", "Page"), _tp + 1 + " / " + pages, () => _tp = (_tp + pages - 1) % pages, () => _tp = (_tp + 1) % pages); Button("dir", T("파일이 있는 폴더 열기", "Open the folder"), () => { try { System.IO.Directory.CreateDirectory(Shelf.Dir); } catch (Exception) { } Kit.Open(Shelf.Dir); }); Button("back", T("뒤로", "Back"), Esc);
        }
    }
}
