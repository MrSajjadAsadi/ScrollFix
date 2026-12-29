using System;
using System.Diagnostics;
using System.Threading;

namespace ScrollFix
{
    public enum DirectionMode
    {
        Both = 0,
        ProtectUp = 1,
        ProtectDown = 2
    }

    public struct WheelEventRecord
    {
        public long Sequence;
        public long TimestampUtcTicks;
        public int Delta;
        public int ElapsedSinceAcceptedMs;
        public bool IsHorizontal;
        public bool WasBlocked;
        public bool WasInjected;
        public bool WasExcluded;
        public bool IsReversalSwitch;
    }

    public struct CalibrationSample
    {
        public long TimestampTicks;
        public int Delta;
        public int Phase; // 1 = up test, 2 = down test
    }

    /// <summary>
    /// High-speed, zero-allocation reverse-bounce filter for noisy mouse wheel encoders.
    /// Safe to run inside a WH_MOUSE_LL callback (no locks, no heap allocations, monotonic timestamps).
    /// </summary>
    public sealed class ScrollFilter
    {
        public const int StandardWheelDelta = 120;
        public const int EventBufferSize = 64;
        public const int CalibrationBufferSize = 2048;

        private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

        // Mutable configuration (written by UI thread, read by hook thread)
        private volatile bool _enabled = true;
        private volatile int _debounceMs = 180;
        private volatile int _confirmTicks = 2; // 0 = strict time-only, >= 2 = confirm reversal after N ticks
        private volatile int _directionMode = (int)DirectionMode.Both;
        private volatile bool _filterHorizontal = false;
        private volatile bool _skipInjected = true;
        private volatile bool _appExcluded = false;

        // Calibration capture state (0 = off, 1 = capturing up phase, 2 = capturing down phase)
        private volatile int _calibrationPhase = 0;
        private readonly CalibrationSample[] _calSamples = new CalibrationSample[CalibrationBufferSize];
        private int _calCount;

        // Per-axis filter state (accessed only from hook thread or single caller)
        private int _vLastDir;
        private long _vLastTicks;
        private int _vPendingOppositeDelta;

        private int _hLastDir;
        private long _hLastTicks;
        private int _hPendingOppositeDelta;

        // Lock-free counters (Interlocked)
        private long _passedCount;
        private long _blockedCount;
        private long _totalCount;

        // Lock-free ring buffer for live UI monitor & session logger
        private readonly WheelEventRecord[] _ringBuffer = new WheelEventRecord[EventBufferSize];
        private long _writeSeq;

        // Signal to reset axis state cleanly from UI thread
        private int _pendingReset;

        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        public int DebounceMs
        {
            get { return _debounceMs; }
            set { _debounceMs = Clamp(value, 20, 1000); }
        }

        public int ConfirmTicks
        {
            get { return _confirmTicks; }
            set
            {
                if (value <= 0)
                    _confirmTicks = 0;
                else
                    _confirmTicks = Clamp(value, 2, 6);
            }
        }

        public DirectionMode Mode
        {
            get { return (DirectionMode)_directionMode; }
            set { _directionMode = (int)value; }
        }

        public bool FilterHorizontal
        {
            get { return _filterHorizontal; }
            set { _filterHorizontal = value; }
        }

        public bool SkipInjected
        {
            get { return _skipInjected; }
            set { _skipInjected = value; }
        }

        public bool AppExcluded
        {
            get { return _appExcluded; }
            set { _appExcluded = value; }
        }

        public int CalibrationPhase
        {
            get { return _calibrationPhase; }
        }

        public int CalibrationSampleCount
        {
            get { return Thread.VolatileRead(ref _calCount); }
        }

        public long PassedCount
        {
            get { return Interlocked.Read(ref _passedCount); }
        }

        public long BlockedCount
        {
            get { return Interlocked.Read(ref _blockedCount); }
        }

        public long TotalCount
        {
            get { return Interlocked.Read(ref _totalCount); }
        }

        public void ApplySettings(AppSettings settings)
        {
            if (settings == null) return;
            Enabled = settings.Enabled;
            DebounceMs = settings.DebounceMs;
            ConfirmTicks = settings.ConfirmTicks;
            Mode = settings.Mode;
            FilterHorizontal = settings.FilterHorizontal;
            SkipInjected = settings.SkipInjected;
            RequestStateReset();
        }

        public void RequestStateReset()
        {
            Interlocked.Exchange(ref _pendingReset, 1);
        }

        public void ResetStats()
        {
            Interlocked.Exchange(ref _passedCount, 0);
            Interlocked.Exchange(ref _blockedCount, 0);
            Interlocked.Exchange(ref _totalCount, 0);
            Interlocked.Exchange(ref _writeSeq, 0);
            Array.Clear(_ringBuffer, 0, _ringBuffer.Length);
        }

        public void StartCalibration()
        {
            Interlocked.Exchange(ref _calCount, 0);
            _calibrationPhase = 1;
        }

        public void SetCalibrationPhase(int phase)
        {
            _calibrationPhase = phase;
        }

        public void StopCalibration()
        {
            _calibrationPhase = 0;
        }

        public CalibrationSample[] GetCalibrationSamples()
        {
            int count = Math.Min(Thread.VolatileRead(ref _calCount), CalibrationBufferSize);
            CalibrationSample[] copy = new CalibrationSample[count];
            if (count > 0)
            {
                Array.Copy(_calSamples, 0, copy, 0, count);
            }
            return copy;
        }

        /// <summary>
        /// Evaluates a single wheel event using Stopwatch.GetTimestamp().
        /// Returns true if the event should be BLOCKED (swallowed).
        /// </summary>
        public bool ProcessEvent(int delta, bool isHorizontal, bool isInjected)
        {
            return ProcessEventAt(delta, isHorizontal, isInjected, Stopwatch.GetTimestamp());
        }

        /// <summary>
        /// Deterministic overload accepting an explicit monotonic timestamp (used by unit tests).
        /// Returns true if the event should be BLOCKED (swallowed).
        /// </summary>
        public bool ProcessEventAt(int delta, bool isHorizontal, bool isInjected, long nowTicks)
        {
            if (Interlocked.Exchange(ref _pendingReset, 0) != 0)
            {
                _vLastDir = 0;
                _vLastTicks = 0;
                _vPendingOppositeDelta = 0;
                _hLastDir = 0;
                _hLastTicks = 0;
                _hPendingOppositeDelta = 0;
            }

            if (delta == 0)
            {
                return false;
            }

            // Capture raw vertical hardware ticks during calibration wizard (and pass them through untouched)
            int calPhase = _calibrationPhase;
            if (calPhase != 0 && !isHorizontal && !(isInjected && _skipInjected))
            {
                int idx = Interlocked.Increment(ref _calCount) - 1;
                if (idx >= 0 && idx < CalibrationBufferSize)
                {
                    CalibrationSample sample;
                    sample.TimestampTicks = nowTicks;
                    sample.Delta = delta;
                    sample.Phase = calPhase;
                    _calSamples[idx] = sample;
                }
                else
                {
                    Interlocked.Decrement(ref _calCount);
                }
                RecordEvent(delta, -1, false, false, false, false, false);
                return false;
            }

            if (isInjected && _skipInjected)
            {
                RecordEvent(delta, -1, isHorizontal, false, true, false, false);
                return false;
            }

            if (_appExcluded)
            {
                RecordEvent(delta, -1, isHorizontal, false, false, true, false);
                return false;
            }

            bool axisEnabled = _enabled && (!isHorizontal || _filterHorizontal);
            int dir = delta > 0 ? 1 : -1;
            int absDelta = delta > 0 ? delta : -delta;

            int lastDir = isHorizontal ? _hLastDir : _vLastDir;
            long lastTicks = isHorizontal ? _hLastTicks : _vLastTicks;
            int pendingOpposite = isHorizontal ? _hPendingOppositeDelta : _vPendingOppositeDelta;

            int elapsedMs = -1;
            if (lastDir != 0)
            {
                double elapsed = (nowTicks - lastTicks) * TicksToMs;
                if (elapsed < 0) elapsed = 0;
                elapsedMs = elapsed > 999999.0 ? 999999 : (int)elapsed;
            }

            bool shouldBlock = false;
            bool isReversalSwitch = false;

            if (!axisEnabled || lastDir == 0)
            {
                lastDir = dir;
                lastTicks = nowTicks;
                pendingOpposite = 0;
            }
            else if (dir == lastDir)
            {
                lastTicks = nowTicks;
                pendingOpposite = 0;
            }
            else
            {
                int debounceMs = _debounceMs;
                DirectionMode mode = (DirectionMode)_directionMode;
                bool isProtected = isHorizontal ||
                    mode == DirectionMode.Both ||
                    (mode == DirectionMode.ProtectUp && lastDir > 0) ||
                    (mode == DirectionMode.ProtectDown && lastDir < 0);

                if (!isProtected || elapsedMs >= debounceMs)
                {
                    lastDir = dir;
                    lastTicks = nowTicks;
                    pendingOpposite = 0;
                    isReversalSwitch = true;
                }
                else
                {
                    int confirmTicks = _confirmTicks;
                    if (confirmTicks >= 2)
                    {
                        pendingOpposite += absDelta;
                        int requiredDelta = confirmTicks * StandardWheelDelta;
                        if (pendingOpposite >= requiredDelta)
                        {
                            lastDir = dir;
                            lastTicks = nowTicks;
                            pendingOpposite = 0;
                            isReversalSwitch = true;
                        }
                        else
                        {
                            shouldBlock = true;
                        }
                    }
                    else
                    {
                        shouldBlock = true;
                    }
                }
            }

            if (isHorizontal)
            {
                _hLastDir = lastDir;
                _hLastTicks = lastTicks;
                _hPendingOppositeDelta = pendingOpposite;
            }
            else
            {
                _vLastDir = lastDir;
                _vLastTicks = lastTicks;
                _vPendingOppositeDelta = pendingOpposite;
            }

            Interlocked.Increment(ref _totalCount);
            if (shouldBlock)
            {
                Interlocked.Increment(ref _blockedCount);
            }
            else
            {
                Interlocked.Increment(ref _passedCount);
            }

            RecordEvent(delta, elapsedMs, isHorizontal, shouldBlock, false, false, isReversalSwitch);
            return shouldBlock;
        }

        private void RecordEvent(int delta, int elapsedMs, bool isHorizontal, bool wasBlocked, bool wasInjected, bool wasExcluded, bool isReversalSwitch)
        {
            long seq = Interlocked.Increment(ref _writeSeq);
            int idx = (int)((seq - 1) & (EventBufferSize - 1));
            WheelEventRecord rec;
            rec.Sequence = seq;
            rec.TimestampUtcTicks = DateTime.UtcNow.Ticks;
            rec.Delta = delta;
            rec.ElapsedSinceAcceptedMs = elapsedMs;
            rec.IsHorizontal = isHorizontal;
            rec.WasBlocked = wasBlocked;
            rec.WasInjected = wasInjected;
            rec.WasExcluded = wasExcluded;
            rec.IsReversalSwitch = isReversalSwitch;
            _ringBuffer[idx] = rec;
        }

        /// <summary>
        /// Copies the most recent events (newest first) into the caller-supplied array.
        /// Returns the number of records copied.
        /// </summary>
        public int GetRecentEvents(WheelEventRecord[] destination)
        {
            if (destination == null || destination.Length == 0)
                return 0;

            long latestSeq = Interlocked.Read(ref _writeSeq);
            if (latestSeq <= 0)
                return 0;

            int count = (int)Math.Min(Math.Min(latestSeq, EventBufferSize), destination.Length);
            int copied = 0;
            for (int i = 0; i < count; i++)
            {
                long seq = latestSeq - i;
                int idx = (int)((seq - 1) & (EventBufferSize - 1));
                WheelEventRecord rec = _ringBuffer[idx];
                if (rec.Sequence == seq)
                {
                    destination[copied++] = rec;
                }
            }
            return copied;
        }

        /// <summary>
        /// Reads events strictly newer than lastSequence in chronological order (oldest first).
        /// </summary>
        public int GetEventsSince(long lastSequence, WheelEventRecord[] destination, out long latestSequence)
        {
            latestSequence = Interlocked.Read(ref _writeSeq);
            if (destination == null || destination.Length == 0 || latestSequence <= lastSequence)
                return 0;

            long firstSeq = Math.Max(lastSequence + 1, latestSequence - EventBufferSize + 1);
            int copied = 0;
            for (long seq = firstSeq; seq <= latestSequence && copied < destination.Length; seq++)
            {
                int idx = (int)((seq - 1) & (EventBufferSize - 1));
                WheelEventRecord rec = _ringBuffer[idx];
                if (rec.Sequence == seq)
                {
                    destination[copied++] = rec;
                }
            }
            return copied;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
