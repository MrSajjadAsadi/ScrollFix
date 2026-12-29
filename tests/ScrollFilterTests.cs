using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ScrollFix.Tests
{
    internal static class Program
    {
        private static readonly long TicksPerMs = Stopwatch.Frequency / 1000;
        private static int _passed;
        private static int _failed;

        private static long Ms(int ms)
        {
            return (long)ms * TicksPerMs;
        }

        private static void AssertEqual<T>(string name, T expected, T actual)
        {
            if (object.Equals(expected, actual))
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL [{0}]: expected={1}, actual={2}", name, expected, actual);
            }
        }

        private static void AssertTrue(string name, bool condition)
        {
            AssertEqual(name, true, condition);
        }

        private static int Main()
        {
            TestNormalScrollingSameDirection();
            TestSingleReverseBounceBlocked();
            TestAlternatingBounceStreamBlocked();
            TestIntentionalReversalAfterWindow();
            TestConfirmTicksReversal();
            TestStrictTimeOnlyBlocksDoubleBounce();
            TestHighResolutionFractionalDeltas();
            TestProtectUpOnlyMode();
            TestProtectDownOnlyMode();
            TestDisabledPassthrough();
            TestHorizontalIndependence();
            TestInjectedEventsSkipped();
            TestBlockedEventsDoNotExtendWindow();
            TestAppExcludedPassthrough();
            TestRingBufferAndGetEventsSince();
            TestCalibrationCaptureAndAnalysis();
            TestSessionLoggerCsvExport();
            TestUpdateVersionComparison();
            TestSettingsRoundTrip();
            TestProcessNameNormalization();

            Console.WriteLine("Tests completed: {0} passed, {1} failed", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void TestNormalScrollingSameDirection()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 180;
            AssertEqual("normal_1", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("normal_2", false, f.ProcessEventAt(120, false, false, Ms(30)));
            AssertEqual("normal_3", false, f.ProcessEventAt(120, false, false, Ms(60)));
            AssertEqual("normal_4", false, f.ProcessEventAt(120, false, false, Ms(400)));
            AssertEqual("normal_5", false, f.ProcessEventAt(-120, false, false, Ms(700)));
            AssertEqual("normal_6", false, f.ProcessEventAt(-120, false, false, Ms(740)));
        }

        private static void TestSingleReverseBounceBlocked()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 180;
            f.ConfirmTicks = 2;
            AssertEqual("single_up1", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("single_glitch_down", true, f.ProcessEventAt(-120, false, false, Ms(25)));
            AssertEqual("single_up2", false, f.ProcessEventAt(120, false, false, Ms(55)));
        }

        private static void TestAlternatingBounceStreamBlocked()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 180;
            f.ConfirmTicks = 2;

            int[] deltas = new int[] { 120, -120, 120, -120, 120, -120, 120, 120, -120, 120 };
            int[] times = new int[] { 0, 18, 40, 62, 85, 100, 130, 160, 175, 200 };
            bool[] expected = new bool[] { false, true, false, true, false, true, false, false, true, false };

            for (int i = 0; i < deltas.Length; i++)
            {
                AssertEqual("alt_" + i, expected[i], f.ProcessEventAt(deltas[i], false, false, Ms(times[i])));
            }
            AssertEqual("alt_blocked_count", 4L, f.BlockedCount);
            AssertEqual("alt_passed_count", 6L, f.PassedCount);
        }

        private static void TestIntentionalReversalAfterWindow()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 180;
            f.ConfirmTicks = 0;
            AssertEqual("rev_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("rev_down_too_soon", true, f.ProcessEventAt(-120, false, false, Ms(179)));
            AssertEqual("rev_down_allowed", false, f.ProcessEventAt(-120, false, false, Ms(181)));
            AssertEqual("rev_up_bounce", true, f.ProcessEventAt(120, false, false, Ms(220)));
        }

        private static void TestConfirmTicksReversal()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 300;
            f.ConfirmTicks = 2;
            AssertEqual("conf_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("conf_down1_block", true, f.ProcessEventAt(-120, false, false, Ms(40)));
            AssertEqual("conf_down2_flip", false, f.ProcessEventAt(-120, false, false, Ms(80)));
            AssertEqual("conf_down3_pass", false, f.ProcessEventAt(-120, false, false, Ms(110)));
            AssertEqual("conf_up_bounce", true, f.ProcessEventAt(120, false, false, Ms(140)));
        }

        private static void TestStrictTimeOnlyBlocksDoubleBounce()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 250;
            f.ConfirmTicks = 0;
            AssertEqual("strict_up1", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("strict_down1", true, f.ProcessEventAt(-120, false, false, Ms(30)));
            AssertEqual("strict_down2", true, f.ProcessEventAt(-120, false, false, Ms(60)));
            AssertEqual("strict_down3", true, f.ProcessEventAt(-120, false, false, Ms(90)));
            AssertEqual("strict_up2", false, f.ProcessEventAt(120, false, false, Ms(120)));
            AssertEqual("strict_down_after_win", false, f.ProcessEventAt(-120, false, false, Ms(375)));
        }

        private static void TestHighResolutionFractionalDeltas()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 250;
            f.ConfirmTicks = 2;
            AssertEqual("hires_up", false, f.ProcessEventAt(30, false, false, Ms(0)));
            AssertEqual("hires_d1", true, f.ProcessEventAt(-30, false, false, Ms(20)));
            AssertEqual("hires_d2", true, f.ProcessEventAt(-30, false, false, Ms(40)));
            AssertEqual("hires_d3", true, f.ProcessEventAt(-30, false, false, Ms(60)));
            AssertEqual("hires_d4", true, f.ProcessEventAt(-30, false, false, Ms(80)));
            AssertEqual("hires_d5", true, f.ProcessEventAt(-30, false, false, Ms(100)));
            AssertEqual("hires_d6", true, f.ProcessEventAt(-30, false, false, Ms(120)));
            AssertEqual("hires_d7", true, f.ProcessEventAt(-30, false, false, Ms(140)));
            AssertEqual("hires_d8_flip", false, f.ProcessEventAt(-30, false, false, Ms(160)));
        }

        private static void TestProtectUpOnlyMode()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 200;
            f.ConfirmTicks = 0;
            f.Mode = DirectionMode.ProtectUp;

            AssertEqual("pup_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("pup_down_blocked", true, f.ProcessEventAt(-120, false, false, Ms(50)));
            AssertEqual("pup_down_after_win", false, f.ProcessEventAt(-120, false, false, Ms(250)));
            AssertEqual("pup_up_not_blocked", false, f.ProcessEventAt(120, false, false, Ms(280)));
        }

        private static void TestProtectDownOnlyMode()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 200;
            f.ConfirmTicks = 0;
            f.Mode = DirectionMode.ProtectDown;

            AssertEqual("pdown_down", false, f.ProcessEventAt(-120, false, false, Ms(0)));
            AssertEqual("pdown_up_blocked", true, f.ProcessEventAt(120, false, false, Ms(50)));
            AssertEqual("pdown_up_after_win", false, f.ProcessEventAt(120, false, false, Ms(250)));
            AssertEqual("pdown_down_not_blocked", false, f.ProcessEventAt(-120, false, false, Ms(280)));
        }

        private static void TestDisabledPassthrough()
        {
            ScrollFilter f = new ScrollFilter();
            f.Enabled = false;
            f.DebounceMs = 500;
            AssertEqual("dis_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("dis_down", false, f.ProcessEventAt(-120, false, false, Ms(10)));
            AssertEqual("dis_blocked", 0L, f.BlockedCount);
        }

        private static void TestHorizontalIndependence()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 200;
            f.ConfirmTicks = 0;
            f.FilterHorizontal = false;

            AssertEqual("h_vert_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("h_horiz_pass", false, f.ProcessEventAt(-120, true, false, Ms(20)));
            AssertEqual("h_vert_down_still_blocked", true, f.ProcessEventAt(-120, false, false, Ms(40)));

            f.FilterHorizontal = true;
            AssertEqual("h_horiz_left", false, f.ProcessEventAt(-120, true, false, Ms(500)));
            AssertEqual("h_horiz_right_blocked", true, f.ProcessEventAt(120, true, false, Ms(520)));
        }

        private static void TestInjectedEventsSkipped()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 200;
            f.SkipInjected = true;
            AssertEqual("inj_real_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("inj_synth_down", false, f.ProcessEventAt(-120, false, true, Ms(20)));
            AssertEqual("inj_real_down_still_blocked", true, f.ProcessEventAt(-120, false, false, Ms(40)));
        }

        private static void TestBlockedEventsDoNotExtendWindow()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 150;
            f.ConfirmTicks = 0;
            AssertEqual("ext_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("ext_d1", true, f.ProcessEventAt(-120, false, false, Ms(100)));
            AssertEqual("ext_d2", true, f.ProcessEventAt(-120, false, false, Ms(140)));
            AssertEqual("ext_d3_allow", false, f.ProcessEventAt(-120, false, false, Ms(155)));
        }

        private static void TestAppExcludedPassthrough()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 300;
            f.AppExcluded = true;
            AssertEqual("exc_up", false, f.ProcessEventAt(120, false, false, Ms(0)));
            AssertEqual("exc_down", false, f.ProcessEventAt(-120, false, false, Ms(15)));

            WheelEventRecord[] buf = new WheelEventRecord[2];
            int count = f.GetRecentEvents(buf);
            AssertEqual("exc_count", 2, count);
            AssertTrue("exc_flag", buf[0].WasExcluded);
            AssertEqual("exc_blocked_zero", 0L, f.BlockedCount);
        }

        private static void TestRingBufferAndGetEventsSince()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 180;
            for (int i = 0; i < 80; i++)
            {
                f.ProcessEventAt(120, false, false, Ms(i * 10));
            }
            WheelEventRecord[] buf = new WheelEventRecord[10];
            int count = f.GetRecentEvents(buf);
            AssertEqual("ring_count", 10, count);
            AssertEqual("ring_newest_seq", 80L, buf[0].Sequence);
            AssertEqual("ring_oldest_in_slice", 71L, buf[9].Sequence);

            WheelEventRecord[] inc = new WheelEventRecord[16];
            long latest;
            int got = f.GetEventsSince(75, inc, out latest);
            AssertEqual("since_latest", 80L, latest);
            AssertEqual("since_count", 5, got);
            AssertEqual("since_first", 76L, inc[0].Sequence);
            AssertEqual("since_last", 80L, inc[4].Sequence);

            f.ResetStats();
            AssertEqual("reset_total", 0L, f.TotalCount);
            AssertEqual("reset_recent", 0, f.GetRecentEvents(buf));
        }

        private static void TestCalibrationCaptureAndAnalysis()
        {
            // Insufficient samples
            CalibrationResult emptyRes = CalibrationEngine.Analyze(new CalibrationSample[2]);
            AssertEqual("cal_empty", false, emptyRes.HasEnoughData);

            // Healthy wheel
            ScrollFilter fHealthy = new ScrollFilter();
            fHealthy.StartCalibration();
            for (int i = 0; i < 8; i++) fHealthy.ProcessEventAt(120, false, false, Ms(i * 40));
            fHealthy.SetCalibrationPhase(2);
            for (int i = 0; i < 8; i++) fHealthy.ProcessEventAt(-120, false, false, Ms(1000 + i * 40));
            fHealthy.StopCalibration();
            CalibrationResult healthyRes = CalibrationEngine.Analyze(fHealthy.GetCalibrationSamples());
            AssertTrue("cal_healthy_ok", healthyRes.HasEnoughData);
            AssertEqual("cal_healthy_glitches", 0, healthyRes.UpPhaseGlitches + healthyRes.DownPhaseGlitches);
            AssertEqual("cal_healthy_deb", 120, healthyRes.RecommendedDebounceMs);

            // UP-only bounce with double-glitch cluster
            ScrollFilter fUp = new ScrollFilter();
            fUp.StartCalibration();
            fUp.ProcessEventAt(120, false, false, Ms(0));
            fUp.ProcessEventAt(120, false, false, Ms(40));
            fUp.ProcessEventAt(-120, false, false, Ms(80));
            fUp.ProcessEventAt(-120, false, false, Ms(130));
            fUp.ProcessEventAt(120, false, false, Ms(170));
            fUp.ProcessEventAt(120, false, false, Ms(210));
            fUp.SetCalibrationPhase(2);
            for (int i = 0; i < 6; i++) fUp.ProcessEventAt(-120, false, false, Ms(1000 + i * 40));
            fUp.StopCalibration();

            CalibrationResult upRes = CalibrationEngine.Analyze(fUp.GetCalibrationSamples());
            AssertTrue("cal_up_ok", upRes.HasEnoughData);
            AssertEqual("cal_up_glitches", 2, upRes.UpPhaseGlitches);
            AssertEqual("cal_down_glitches", 0, upRes.DownPhaseGlitches);
            AssertEqual("cal_max_consec", 2, upRes.MaxConsecutiveGlitches);
            AssertEqual("cal_strict_recommended", 0, upRes.RecommendedConfirmTicks);
            AssertEqual("cal_mode_protect_up", DirectionMode.ProtectUp, upRes.RecommendedMode);
            AssertTrue("cal_deb_range", upRes.RecommendedDebounceMs >= 140 && upRes.RecommendedDebounceMs <= 600);
        }

        private static void TestSessionLoggerCsvExport()
        {
            ScrollFilter f = new ScrollFilter();
            f.DebounceMs = 200;
            SessionLogger logger = new SessionLogger();
            f.ProcessEventAt(120, false, false, Ms(0));
            f.ProcessEventAt(-120, false, false, Ms(25));
            logger.DrainFrom(f);
            AssertEqual("csv_count", 2, logger.Count);

            string tempCsv = Path.Combine(Path.GetTempPath(), "ScrollFix_test_" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                logger.ExportCsv(tempCsv);
                string content = File.ReadAllText(tempCsv);
                AssertTrue("csv_header", content.Contains("Sequence,TimestampUtc,Axis,Delta,ElapsedSinceAcceptedMs,Status"));
                AssertTrue("csv_ok_row", content.Contains(",V,120,,OK"));
                AssertTrue("csv_blk_row", content.Contains(",V,-120,25,BLOCKED"));
            }
            finally
            {
                if (File.Exists(tempCsv)) File.Delete(tempCsv);
            }
        }

        private static void TestUpdateVersionComparison()
        {
            AssertTrue("ver_newer", UpdateChecker.IsNewerVersion("v1.1.0", "1.0.0"));
            AssertTrue("ver_major", UpdateChecker.IsNewerVersion("2.0.0", "1.9.9"));
            AssertEqual("ver_same", false, UpdateChecker.IsNewerVersion("v1.0.0", "1.0.0"));
            AssertEqual("ver_older", false, UpdateChecker.IsNewerVersion("0.9.5", "1.0.0"));
            AssertEqual("ver_prerelease_same", false, UpdateChecker.IsNewerVersion("1.0.0-beta", "1.0.0"));
        }

        private static void TestSettingsRoundTrip()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "ScrollFix_test_" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                AppSettings s = new AppSettings();
                s.Enabled = false;
                s.DebounceMs = 310;
                s.ConfirmTicks = 3;
                s.Mode = DirectionMode.ProtectUp;
                s.FilterHorizontal = true;
                s.SkipInjected = false;
                s.ShownMinimizeTip = true;
                s.Language = "en";
                s.Theme = ThemeMode.Dark;
                s.HotkeyEnabled = true;
                s.HotkeyModifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
                s.HotkeyKey = Keys.F9;
                s.ExcludedApps.Add("cs2");
                s.ExcludedApps.Add("blender");
                s.SaveTo(tempFile);

                AppSettings loaded = AppSettings.LoadFrom(tempFile);
                AssertEqual("cfg_enabled", false, loaded.Enabled);
                AssertEqual("cfg_debounce", 310, loaded.DebounceMs);
                AssertEqual("cfg_confirm", 3, loaded.ConfirmTicks);
                AssertEqual("cfg_mode", DirectionMode.ProtectUp, loaded.Mode);
                AssertEqual("cfg_horiz", true, loaded.FilterHorizontal);
                AssertEqual("cfg_skip", false, loaded.SkipInjected);
                AssertEqual("cfg_tip", true, loaded.ShownMinimizeTip);
                AssertEqual("cfg_lang", "en", loaded.Language);
                AssertEqual("cfg_theme", ThemeMode.Dark, loaded.Theme);
                AssertEqual("cfg_hotkey_on", true, loaded.HotkeyEnabled);
                AssertEqual("cfg_hotkey_key", Keys.F9, loaded.HotkeyKey);
                AssertEqual("cfg_exc_count", 2, loaded.ExcludedApps.Count);
                AssertEqual("cfg_exc_0", "cs2", loaded.ExcludedApps[0]);
                AssertEqual("cfg_exc_1", "blender", loaded.ExcludedApps[1]);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        private static void TestProcessNameNormalization()
        {
            AssertEqual("norm_exe", "notepad", AppSettings.NormalizeProcessName("Notepad.EXE"));
            AssertEqual("norm_trim", "cs2", AppSettings.NormalizeProcessName("  CS2  "));
            AssertEqual("norm_empty", "", AppSettings.NormalizeProcessName("   "));
        }
    }
}
