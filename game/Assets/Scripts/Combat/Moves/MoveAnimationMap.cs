using System;
using System.Collections.Generic;

namespace Game.Combat.Moves
{
    /// <summary>What the map needs to know about one segment's clip.</summary>
    public readonly struct MoveClipInfo
    {
        public readonly float Length;
        public readonly float FrameRate;
        public readonly float StateSpeed;

        public MoveClipInfo(float length, float frameRate, float stateSpeed = 1f)
        {
            Length = length;
            FrameRate = frameRate;
            StateSpeed = stateSpeed > 0f ? stateSpeed : 1f;
        }
    }

    /// <summary>Which segment to show and the animator speed to play it at.</summary>
    public readonly struct MoveAnimationSample
    {
        public readonly int Segment;
        public readonly float Speed;

        public MoveAnimationSample(int segment, float speed)
        {
            Segment = segment;
            Speed = speed;
        }
    }

    /// <summary>
    /// Maps a move's time to its animation: each phase's source span, from its marker to the next one (or the
    /// end of the last segment), is played in exactly that phase's authored length. With invalid markers
    /// (<see cref="Error"/>) the segments play one after another at animator speed 1.
    /// </summary>
    public sealed class MoveAnimationMap
    {
        private const double Epsilon = 1e-5;
        private const int Phases = 3;

        private readonly MoveClipInfo[] _clips;
        private readonly double[] _segmentStart;
        private readonly double[] _phaseStart = new double[Phases + 1];
        private readonly double[] _sourceStart = new double[Phases + 1];

        private MoveAnimationMap(string name, MoveData move, MoveAnimationData data, IReadOnlyList<MoveClipInfo> clips)
        {
            _clips = new MoveClipInfo[clips?.Count ?? 0];
            _segmentStart = new double[_clips.Length];
            double total = 0;
            for (int i = 0; i < _clips.Length; i++)
            {
                _clips[i] = clips[i];
                _segmentStart[i] = total;
                total += _clips[i].Length;
            }

            Error = Validate(name, data);
            if (Error != null)
            {
                return;
            }

            _phaseStart[1] = FrameTime.ToSeconds(move.ActiveStartFrame);
            _phaseStart[2] = FrameTime.ToSeconds(move.ActiveEndFrame);
            _phaseStart[3] = FrameTime.ToSeconds(move.TotalFrames);
            _sourceStart[0] = Position(data.startup);
            _sourceStart[1] = Position(data.active);
            _sourceStart[2] = Position(data.recovery);
            _sourceStart[3] = total;
        }

        /// <summary>Null when the markers are valid, otherwise an error naming the move and the field.</summary>
        public string Error { get; }

        public static MoveAnimationMap Create(string name, MoveData move, MoveAnimationData data, IReadOnlyList<MoveClipInfo> clips)
        {
            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            return new MoveAnimationMap(name, move, data, clips);
        }

        /// <summary>The segment shown and the speed at <paramref name="moveSeconds"/> after the move started.</summary>
        public MoveAnimationSample Sample(float moveSeconds)
        {
            if (Error != null)
            {
                return new MoveAnimationSample(SegmentAt(moveSeconds), 1f);
            }

            int phase = PhaseAt(moveSeconds);
            int segment = SegmentAt(SourceAt(moveSeconds));
            double length = _phaseStart[phase + 1] - _phaseStart[phase];
            double rate = length > 0 ? (_sourceStart[phase + 1] - _sourceStart[phase]) / length : 1;
            return new MoveAnimationSample(segment, (float)(rate / _clips[segment].StateSpeed));
        }

        /// <summary>
        /// Like <see cref="Sample"/>, but with the average speed since <paramref name="fromSeconds"/>, so a frame
        /// that straddles a phase boundary still ends on the right pose.
        /// </summary>
        public MoveAnimationSample Sample(float fromSeconds, float toSeconds)
        {
            MoveAnimationSample at = Sample(toSeconds);
            if (Error != null || !(toSeconds - fromSeconds > Epsilon))
            {
                return at;
            }

            double rate = (SourceAt(toSeconds) - SourceAt(fromSeconds)) / (toSeconds - fromSeconds);
            return new MoveAnimationSample(at.Segment, (float)(rate / _clips[at.Segment].StateSpeed));
        }

        /// <summary>Position in the concatenated clips, in seconds, at <paramref name="moveSeconds"/>.</summary>
        public double SourceAt(float moveSeconds)
        {
            if (Error != null)
            {
                return moveSeconds;
            }

            int phase = PhaseAt(moveSeconds);
            double length = _phaseStart[phase + 1] - _phaseStart[phase];
            double progress = length > 0 ? (moveSeconds - _phaseStart[phase]) / length : 1;
            progress = Math.Min(Math.Max(progress, 0), 1);
            return _sourceStart[phase] + progress * (_sourceStart[phase + 1] - _sourceStart[phase]);
        }

        private int PhaseAt(float moveSeconds)
        {
            if (moveSeconds + Epsilon < _phaseStart[1])
            {
                return 0;
            }

            return moveSeconds + Epsilon < _phaseStart[2] ? 1 : 2;
        }

        private int SegmentAt(double source)
        {
            int segment = 0;
            for (int i = 1; i < _segmentStart.Length; i++)
            {
                if (source + Epsilon >= _segmentStart[i])
                {
                    segment = i;
                }
            }

            return segment;
        }

        private double Position(MoveMarker marker)
        {
            return _segmentStart[marker.segmentIndex] + marker.sourceFrame / _clips[marker.segmentIndex].FrameRate;
        }

        private string Validate(string name, MoveAnimationData data)
        {
            if (data == null || _clips.Length == 0)
            {
                return $"{name}.animation has no clip.";
            }

            for (int i = 0; i < _clips.Length; i++)
            {
                if (!(_clips[i].Length > 0f) || !(_clips[i].FrameRate > 0f))
                {
                    return $"{name}.animation.segments[{i}] has no clip.";
                }
            }

            string error = ValidateMarker(name, "startup", data.startup)
                ?? ValidateMarker(name, "active", data.active)
                ?? ValidateMarker(name, "recovery", data.recovery);
            if (error != null)
            {
                return error;
            }

            if (Position(data.active) < Position(data.startup))
            {
                return $"{name}.animation.active marker must not be before the startup marker.";
            }

            if (Position(data.recovery) < Position(data.active))
            {
                return $"{name}.animation.recovery marker must not be before the active marker.";
            }

            return null;
        }

        private string ValidateMarker(string name, string field, MoveMarker marker)
        {
            if (marker.segmentIndex < 0 || marker.segmentIndex >= _clips.Length)
            {
                return $"{name}.animation.{field} marker names segment {marker.segmentIndex}, but there are {_clips.Length}.";
            }

            MoveClipInfo clip = _clips[marker.segmentIndex];
            double frames = clip.Length * clip.FrameRate;
            if (!(marker.sourceFrame >= 0f) || marker.sourceFrame > frames + 1e-3)
            {
                return $"{name}.animation.{field} marker ({marker.sourceFrame}) lies outside its clip (0 to {frames:0.##} frames).";
            }

            return null;
        }
    }
}
