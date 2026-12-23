// SpeedHook.cs - Attack Faster with Any Weapon: the hook on the game's "set the motion speed" function.
//
// How the game sets the hunter's motion speed: once per frame, just before the hunter's animation, the player update multiplies
// its factors (the action's own speed, a skill factor, a parameter, the slow factor of the hit-stop ...), stores the product
// in the player object and hands it to one small function, which writes it to the animation. This mod lets that function get
// the product times the multiplier of the action that is playing. So
//   - nothing adds up over the frames: the game makes the product anew from its own factors every frame;
//   - the hit-stop and the game's own speed changes stay in, because they are factors of the product;
//   - there is nothing to undo when an action ends: the next frame gets the game's own value.
// Monsters, Palicoes and other characters use the same function. Their calls go through unchanged: only a call for the main
// player that carries exactly the product the player update has just stored is changed.
//
// Thread: the game may run the player update on a worker thread. The hook body only reads two fields the game thread sets,
// does not allocate, and writes no log itself.
using System;
using System.Diagnostics;
using System.Threading;

namespace AttackFaster
{
    public delegate void SetMotionSpeedFn(nint entity, float speed);

    // what one action did (only while WriteLog is on)
    internal struct Played
    {
        public ActionNames Names;
        public int Set, Id, Frames, SlowFrames, OtherSpeedFrames, MotionFrames;
        public float Multiplier, GameMin, GameMax, WrittenMin, WrittenMax;
        public double Seconds;
        // how far the motion went, and how far it should have gone per unit of motion speed (written speed x seconds)
        public double Motion, SpeedSeconds;
    }

    internal sealed unsafe class SpeedHook
    {
        // player object
        public const int ActionList = 0x6260, ActionCount = 0x6268, CurrentSet = 0x6274;   // the action number follows the set
        public const int WeaponActionSet = 3;
        private const int Layer = 0x468, Blend = 0x470, Param = 0xE470;
        private const int Speed = 0xE17C, Factor = 0xE180, UpperFactor = 0xE190, HitSlow = 0xB2F8, ParamUpper = 0x1EC;
        // animation layers: 0 = the whole body, 1 to 4 = parts of the body. Each has four speed slots, and one more in the blend part.
        private const int LayerSize = 0x2570, BlendSize = 0x90, BlendSpeed = 0x1A4;
        private static readonly int[] LayerSlots = { 0x11C, 0x2CC, 0x47C, 0x62C };
        private const int LayerFrame = 0x10C, LayerSpeed = 0x11C;

        private const long StoppedMs = 1500;     // without OnUpdate for this long (a menu mod muted the plugin) nothing is sped up
        private const int StaleUpdates = 3, MaxFaults = 20;

        // ---- set by the game thread ----
        private long _player;
        private volatile SpeedTable _table;      // null = nothing is sped up
        private volatile ActionNames _names;     // only for the log
        private long _beat = long.MinValue / 2;
        public volatile bool LogOn;
        private volatile SetMotionSpeedFn _original;

        // ---- set by the hook ----
        private long _calls, _changed, _others;
        private int _faults, _thread;
        private volatile string _fault;
        private long _lastEntity;
        private float _lastMultiplier = 1f, _lastGame, _lastWritten, _lastUpperGame, _lastUpperWritten;

        // ---- game thread only ----
        private long _seenCalls;
        private int _quietUpdates;

        public long Calls => Volatile.Read(ref _calls);
        public long Changed => Volatile.Read(ref _changed);
        public long Others => Volatile.Read(ref _others);
        public int Faults => Volatile.Read(ref _faults);
        public string Fault => _fault;
        public bool Stopped => Faults >= MaxFaults;
        public int HookThread => Volatile.Read(ref _thread);
        public int Restores { get; private set; }

        public void SetOriginal(SetMotionSpeedFn original) => _original = original;
        public void Beat() => Volatile.Write(ref _beat, Environment.TickCount64);
        public void SetPlayer(long player) => Volatile.Write(ref _player, player);
        public long Player => Volatile.Read(ref _player);
        public SpeedTable Table { get => _table; set => _table = value; }
        public ActionNames Names { get => _names; set => _names = value; }

        // The hook body. The original runs exactly once on every path.
        public void OnSetMotionSpeed(nint entity, float speed)
        {
            bool hunter = false;
            float written = speed, m = 1f;
            try
            {
                if (entity != 0 && entity == Volatile.Read(ref _player))
                {
                    hunter = Mem.TryRead((long)entity + Speed, out int stored) && stored == BitConverter.SingleToInt32Bits(speed);
                    if (!hunter) Interlocked.Increment(ref _others);
                    else
                    {
                        if (!Mem.TryRead((long)entity + CurrentSet, out long action)) action = -1;
                        int set = (int)action, id = (int)(action >> 32);
                        m = MultiplierOf(entity, set, id);
                        if (m != 1f) written = speed * m;
                        if (!float.IsFinite(written)) { written = speed; m = 1f; }
                        if (LogOn) Follow(entity, set, id, m, speed, written);
                    }
                }
            }
            catch (Exception e) { written = speed; m = 1f; Fail(e); }

            CallOriginal(entity, written);

            if (!hunter) return;
            try { Finish(entity, speed, written, m); }
            catch (Exception e) { Fail(e); }
        }

        private float MultiplierOf(nint entity, int set, int id)
        {
            var t = _table;
            if (t == null || set != WeaponActionSet || id < 0 || id >= t.Speed.Length || Stopped) return 1f;
            float m = t.Speed[id];
            if (m == 1f) return 1f;
            if (Environment.TickCount64 - Volatile.Read(ref _beat) > StoppedMs) return 1f;
            // the table is only right for the list of actions it was made from
            return Mem.TryRead((long)entity + ActionList, out long list) && list == t.Names.List ? m : 1f;
        }

        private void Finish(nint entity, float game, float written, float m)
        {
            float upperGame = 0, upperWritten = 0;
            if (m != 1f && Mem.TryRead((long)entity + Factor, out float factor))
            {
                // the game's own copy of the product: the moving parts of the weapon take their speed from it
                *(float*)(entity + Speed) = written;
                // The game now sets the layers for parts of the body from this factor and then puts the factor back to 1 (it does
                // so every frame). Multiplying it keeps those layers in step with the body.
                float faster = factor * m;
                *(float*)(entity + Factor) = faster;
                if (Mem.TryRead((long)entity + UpperFactor, out float upper) && Mem.TryRead((long)entity + HitSlow, out float slow) &&
                    Mem.TryRead((long)entity + Param, out long param) && Mem.TryRead(param + ParamUpper, out float own))
                {
                    upperGame = upper * factor * own * slow;
                    upperWritten = upper * faster * own * slow;
                }
            }
            if (m != 1f) _changed++;
            _lastEntity = entity;
            _lastGame = game;
            _lastWritten = written;
            _lastUpperGame = upperGame;
            _lastUpperWritten = upperWritten;
            _lastMultiplier = m;
            _thread = Environment.CurrentManagedThreadId;
            Volatile.Write(ref _calls, _calls + 1);
        }

        private void CallOriginal(nint entity, float speed)
        {
            var o = _original;
            if (o == null)
            {
                // the hook can fire before Hook.Create has returned: wait for the original (never expected to take long)
                var sw = Stopwatch.StartNew();
                while ((o = _original) == null && sw.ElapsedMilliseconds < 1000) Thread.Sleep(1);
                if (o == null) return;   // the speed stays as it was for this frame
            }
            o(entity, speed);
        }

        private void Fail(Exception e)
        {
            _fault = $"{e.GetType().Name}: {e.Message}";
            Interlocked.Increment(ref _faults);
        }

        // ---------- a speed that was left behind (game thread, once per OnUpdate) ----------
        // In a cutscene the game does not set the hunter's speed, so the last value of an attack would stay. When the player
        // update has not come by for a few frames after a sped-up one, the game's own value is put back, but only where this
        // mod's value still is. Returns true when something was put back.
        public bool RestoreLeftOver()
        {
            long calls = Volatile.Read(ref _calls);
            if (calls != _seenCalls) { _seenCalls = calls; _quietUpdates = 0; return false; }
            if (_lastMultiplier == 1f || ++_quietUpdates < StaleUpdates) return false;
            _lastMultiplier = 1f;
            long entity = _lastEntity;
            if (entity == 0 || entity != Volatile.Read(ref _player) || _lastWritten == _lastGame) return false;
            long layer = Mem.Ptr(entity + Layer), blend = Mem.Ptr(entity + Blend);
            int n = PutBack(entity + Speed, _lastWritten, _lastGame);
            n += PutBackLayer(layer, blend, 0, _lastWritten, _lastGame);
            if (_lastUpperWritten != _lastUpperGame)
                for (int i = 1; i <= 4; i++) n += PutBackLayer(layer, blend, i, _lastUpperWritten, _lastUpperGame);
            if (n == 0) return false;
            Restores++;
            return true;
        }

        private static int PutBackLayer(long layer, long blend, int index, float ours, float game)
        {
            int n = 0;
            if (layer != 0) foreach (int slot in LayerSlots) n += PutBack(layer + (long)index * LayerSize + slot, ours, game);
            if (blend != 0) n += PutBack(blend + (long)index * BlendSize + BlendSpeed, ours, game);
            return n;
        }

        private static int PutBack(long address, float ours, float game) =>
            Mem.TryRead(address, out int now) && now == BitConverter.SingleToInt32Bits(ours) && Mem.TryWrite(address, game) ? 1 : 0;

        // ---------- the record for the log ----------
        // One entry per action, handed to the game thread through a ring of fixed size (one writer, one reader).
        private const int RingSize = 128;
        private readonly Played[] _ring = new Played[RingSize];
        private long _put, _taken;
        private int _lost;
        private Played _now;
        private long _lastTick;
        private float _lastFrame, _lastLogWritten;
        private bool _lastFrameKnown;
        public int Lost => _lost;

        private void Follow(nint entity, int set, int id, float m, float game, float written)
        {
            long tick = Stopwatch.GetTimestamp();
            double dt = _lastTick == 0 ? 0 : (tick - _lastTick) / (double)Stopwatch.Frequency;
            _lastTick = tick;
            bool gap = dt <= 0 || dt > 0.25;     // loading, cutscene or the log was just switched on
            if (gap || _now.Frames == 0 || _now.Set != set || _now.Id != id || _now.Multiplier != m)
            {
                PushNow();
                _now = new Played { Names = _names, Set = set, Id = id, Multiplier = m, GameMin = game, GameMax = game, WrittenMin = written, WrittenMax = written };
            }
            else
            {
                _now.Seconds += dt;
            }
            _now.Frames++;
            if (game < _now.GameMin) _now.GameMin = game;
            if (game > _now.GameMax) _now.GameMax = game;
            if (written < _now.WrittenMin) _now.WrittenMin = written;
            if (written > _now.WrittenMax) _now.WrittenMax = written;
            if (game < 0.5f) _now.SlowFrames++;

            // what the animation did with the speed of the frame before
            long layer = Mem.Ptr((long)entity + Layer);
            bool known = false;
            float frame = 0;
            if (layer != 0 && Mem.TryRead(layer + LayerFrame, out frame) && Mem.TryRead(layer + LayerSpeed, out float used))
            {
                known = float.IsFinite(frame);
                if (!gap && _lastFrameKnown && known)
                {
                    if (used != _lastLogWritten) _now.OtherSpeedFrames++;   // another mod's speed was used
                    else if (_now.Frames > 1 && frame > _lastFrame)         // within one action and one motion
                    {
                        _now.Motion += frame - _lastFrame;
                        _now.SpeedSeconds += _lastLogWritten * dt;
                        _now.MotionFrames++;
                    }
                }
            }
            _lastFrame = frame;
            _lastFrameKnown = known;
            _lastLogWritten = written;
        }

        private void PushNow()
        {
            if (_now.Frames == 0) return;
            long put = _put;
            if (put - Volatile.Read(ref _taken) >= RingSize) { _lost++; return; }
            _ring[put % RingSize] = _now;
            Volatile.Write(ref _put, put + 1);
        }

        public bool Take(out Played p)
        {
            p = default;
            long taken = _taken;
            if (taken >= Volatile.Read(ref _put)) return false;
            p = _ring[taken % RingSize];
            Volatile.Write(ref _taken, taken + 1);
            return true;
        }
    }
}
