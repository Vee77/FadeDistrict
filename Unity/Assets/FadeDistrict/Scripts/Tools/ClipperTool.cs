using UnityEngine;

namespace FadeDistrict
{
    public enum Lever { Closed, Half, Open }

    public class ClipperSettings
    {
        public static readonly string[] GuardNames = { "0", "½", "1", "1½", "2", "3", "4", "5", "6", "7", "8" };
        static readonly float[] GuardMm = { 0.5f, 1.5f, 3f, 4.5f, 6f, 10f, 13f, 16f, 19f, 22f, 25f };

        public int guard = 5;
        public Lever lever = Lever.Closed;
        public bool scoop, precision;
        public bool trimmer;                       // T-blade: down to the skin with a sharp edge, for lineups

        public float LengthMm => trimmer ? 0.2f : GuardMm[guard] + (int)lever * 0.75f;
        public float wide = 1f;                      // a better clipper's blade
        public float HalfWidth => trimmer ? (precision ? 0.0035f : 0.012f) : (precision ? 0.0055f : 0.020f) * wide;
        public float HalfDepth => trimmer ? 0.0016f : precision ? 0.0022f : 0.0045f;
    }

    /// <summary>Turns the path of a finger or mouse over the head into a chain of blade stamps.</summary>
    public class ClipperTool
    {
        const float Spacing = 0.0015f;
        const float ScoopRate = 0.18f;    // extra hair left per metre of upward travel while scooping

        readonly HairField _field;
        public readonly ClipperSettings Settings = new();

        /// <summary>Set by the coach: cuts stay under this head-space height.</summary>
        public bool Limited;
        public float Ceiling, Above;

        Vector3 _last, _startPoint, _travel;
        bool _down;

        public bool IsDown => _down;
        /// <summary>How far a scooping stroke has travelled up.</summary>
        public float Rise => _down && Settings.scoop && !Settings.trimmer ? Mathf.Max(0f, Position.y - _startPoint.y) : 0f;
        public Vector3 Position { get; private set; }
        public Vector3 Normal { get; private set; }
        public Vector3 Across { get; private set; }
        public Vector3 Along { get; private set; }

        /// <summary>Cells shortened and hair removed since the last ConsumeRemoved().</summary>
        float _removed; int _cells; Vector3 _removedAt;

        public ClipperTool(HairField field) => _field = field;

        /// <summary>Positions the preview without cutting.</summary>
        public void Hover(Vector3 point, Vector3 normal)
        {
            Vector3 dir = _down ? _travel : Vector3.up;
            Vector3 along = Vector3.ProjectOnPlane(dir, normal);
            if (along.sqrMagnitude < 1e-8f) along = Vector3.ProjectOnPlane(Vector3.back, normal);
            Position = point;
            Normal = normal;
            Along = along.normalized;
            Across = Vector3.Cross(normal, Along).normalized;
        }

        public void Press(Vector3 point, Vector3 normal)
        {
            _field.BeginStroke();
            _down = true;
            _last = _startPoint = point;
            _travel = Vector3.up;            // a clipper is held teeth-up until it moves
            Hover(point, normal);
            Stamp(point, normal);
        }

        public void Drag(Vector3 point, Vector3 normal)
        {
            if (!_down) { Press(point, normal); return; }
            Vector3 step = point - _last;
            float dist = step.magnitude;
            if (dist < Spacing * 0.5f) { Hover(point, normal); return; }
            if (dist > 0.05f) { _last = point; return; }       // jumped across the head: do not cut a line through it

            // Smoothed travel direction; the blade stays square to it, teeth leading.
            Vector3 dir = step / dist;
            if (Vector3.Dot(dir, _travel) < -0.5f) dir = -dir;  // dragging back over the same path keeps the grip
            _travel = Vector3.Slerp(_travel, dir, Mathf.Clamp01(dist / 0.012f)).normalized;

            int n = Mathf.CeilToInt(dist / Spacing);
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(_last, point, i / (float)n);
                Hover(p, normal);
                Stamp(p, normal);
            }
            _last = point;
        }

        public void Lift()
        {
            _down = false;
            _field.EndStroke();
        }

        public void Cancel()
        {
            _down = false;
            _field.CancelStroke();
        }

        void Stamp(Vector3 p, Vector3 n)
        {
            float length = Settings.LengthMm * 0.001f;
            if (Settings.scoop && !Settings.trimmer) length += Mathf.Max(0f, p.y - _startPoint.y - 0.004f) * ScoopRate;
            var stamp = new CutStamp
            {
                centre = p, normal = n, across = Across, along = Along,
                halfWidth = Settings.HalfWidth, halfDepth = Settings.HalfDepth, length = length, crisp = Settings.trimmer,
                limited = Limited, ceiling = Ceiling, above = Mathf.Max(Above, length)
            };
            int cells = _field.Apply(stamp, out var where, out var removed);
            if (cells > 0)
            {
                _cells += cells;
                _removed += removed;
                _removedAt = where;
            }
        }

        public float ConsumeRemoved(out Vector3 where, out int cells)
        {
            where = _removedAt;
            cells = _cells;
            _cells = 0;
            float r = _removed;
            _removed = 0f;
            return r;
        }
    }
}
