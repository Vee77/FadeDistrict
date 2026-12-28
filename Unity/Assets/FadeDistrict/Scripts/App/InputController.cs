using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace FadeDistrict
{
    /// <summary>
    /// One finger on the head cuts; one finger off the head turns it; two fingers turn and zoom.
    /// After any camera gesture every finger must lift before cutting can start again.
    /// Mouse: left drag on the head cuts, elsewhere turns; right drag turns; wheel zooms.
    /// </summary>
    public class InputController : MonoBehaviour
    {
        enum Mode { Idle, Cutting, Turning, Pinching, Blocked, Brushing }

        /// <summary>A second finger this soon after the first means it was a camera gesture, not a cut.</summary>
        const float GestureGrace = 0.22f;

        FadeApp _app;
        Mode _mode;
        float _pressTime;
        Vector2 _lastPos, _cutPos;
        float _lastSpread;
        readonly List<RaycastResult> _hits = new();

        public bool RotateOnly;
        public bool ShowCursor { get; private set; }

        public void Init(FadeApp app)
        {
            _app = app;
            EnhancedTouchSupport.Enable();
        }

        /// <summary>The blade cuts exactly where the finger touches, on screen and mouse alike.</summary>
        Vector2 ToolPoint(Vector2 finger, bool touch) => finger;

        bool OverUI(Vector2 screen)
        {
            if (!EventSystem.current) return false;
            _hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, _hits);
            return _hits.Count > 0;
        }

        bool HitHead(Vector2 screen, out RaycastHit hit)
        {
            var ray = _app.Orbit.Camera.ScreenPointToRay(screen);
            return _app.HeadCollider.Raycast(ray, out hit, 3f);
        }

        bool HitSurface(Vector2 screen, out RaycastHit hit) => _app.HitSurface(_app.Orbit.Camera.ScreenPointToRay(screen), out hit);

        /// <summary>Hair-bearing part of the head, with a margin so strokes can start just below the hairline.</summary>
        bool Cuttable(Vector3 p) => p.y > _app.Head.eyeY - 0.085f && !(p.z < -0.075f && p.y < _app.Head.eyeY + 0.035f);

        void Update()
        {
            if (AutoTest.Running && !AutoTest.DrivingInput) return;
            var touches = Touch.activeTouches;
            if (touches.Count > 0) Touches(touches.Count);
            else Mouse_();
        }

        void Touches(int count)
        {
            var first = Touch.activeTouches[0];
            Vector2 a = first.screenPosition;

            if (count >= 2)
            {
                var second = Touch.activeTouches[1];
                Vector2 b = second.screenPosition, mid = (a + b) * 0.5f;
                float spread = Vector2.Distance(a, b);
                if (_mode != Mode.Pinching)
                {
                    if (_mode == Mode.Cutting)
                    {
                        if (Time.unscaledTime - _pressTime < GestureGrace) _app.Clipper.Cancel();
                        else _app.Clipper.Lift();
                    }
                    _mode = Mode.Pinching;
                    _lastPos = mid;
                    _lastSpread = spread;
                }
                _app.Orbit.Rotate(mid - _lastPos);
                if (spread > 1f && _lastSpread > 1f) _app.Orbit.Zoom(_lastSpread / spread);
                _lastPos = mid;
                _lastSpread = spread;
                ShowCursor = false;
                return;
            }

            bool ended = first.phase == UnityEngine.InputSystem.TouchPhase.Ended || first.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
            if (_mode == Mode.Pinching) _mode = Mode.Blocked;
            if (first.phase == UnityEngine.InputSystem.TouchPhase.Began) Begin(a, true);
            else Continue(a, true);
            if (ended) End();
        }

        void Mouse_()
        {
            var mouse = Mouse.current;
            if (mouse == null) { if (_mode != Mode.Idle) End(); return; }
            Vector2 p = mouse.position.ReadValue();

            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && !OverUI(p)) _app.Orbit.Zoom(wheel > 0 ? 0.92f : 1.08f);

            if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
            {
                if (_mode == Mode.Cutting) _app.Clipper.Lift();
                if (_mode != Mode.Turning) { _mode = Mode.Turning; _lastPos = p; }
                _app.Orbit.Rotate(p - _lastPos);
                _lastPos = p;
                ShowCursor = false;
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame) Begin(p, false);
            else if (mouse.leftButton.isPressed) Continue(p, false);
            else
            {
                if (_mode != Mode.Idle) End();
                if (_app.Brushing)
                {
                    ShowCursor = !RotateOnly && !OverUI(p) && HitSurface(p, out var over);
                    if (ShowCursor) { HitSurface(p, out var spot); _app.BrushAt = spot.point; _app.BrushNormal = spot.normal; }
                }
                else
                {
                    ShowCursor = !RotateOnly && !OverUI(p) && HitHead(p, out var h) && Cuttable(h.point);
                    if (ShowCursor) { HitHead(p, out var hit); _app.Clipper.Hover(hit.point, SmoothNormal(hit)); }
                }
            }

            var kb = Keyboard.current;
            if (kb != null && kb.zKey.wasPressedThisFrame) _app.Field.Undo();
        }

        void Begin(Vector2 finger, bool touch)
        {
            if (OverUI(finger)) { _mode = Mode.Blocked; return; }
            _lastPos = finger;
            _pressTime = Time.unscaledTime;
            _cutPos = ToolPoint(finger, touch);
            if (_app.Brushing && !RotateOnly && HitSurface(_cutPos, out var spot))
            {
                _mode = Mode.Brushing;
                _app.Sweep(spot.point, spot.normal);
                ShowCursor = true;
            }
            else if (!_app.Brushing && !RotateOnly && HitHead(_cutPos, out var hit) && Cuttable(hit.point))
            {
                _mode = Mode.Cutting;
                _app.Clipper.Press(hit.point, SmoothNormal(hit));
                ShowCursor = true;
            }
            else
            {
                _mode = Mode.Turning;
                ShowCursor = false;
            }
        }

        void Continue(Vector2 finger, bool touch)
        {
            if (_mode == Mode.Turning)
            {
                _app.Orbit.Rotate(finger - _lastPos);
                _lastPos = finger;
                return;
            }
            if (_mode == Mode.Brushing)
            {
                int sweeps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(_cutPos, finger) / 24f));
                for (int i = 1; i <= sweeps; i++)
                    if (HitSurface(Vector2.Lerp(_cutPos, finger, i / (float)sweeps), out var spot)) _app.Sweep(spot.point, spot.normal);
                _cutPos = _lastPos = finger;
                return;
            }
            if (_mode != Mode.Cutting) return;

            Vector2 target = ToolPoint(finger, touch);
            // precision mode gears the mouse down; a finger always cuts where it touches
            if (!touch && _app.Clipper.Settings.precision) target = _cutPos + (ToolPoint(finger, touch) - ToolPoint(_lastPos, touch)) * 0.4f;
            _lastPos = finger;

            // walk along the screen path so a fast swipe still follows the curve of the head
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(_cutPos, target) / 12f));
            Vector2 from = _cutPos;
            for (int i = 1; i <= steps; i++)
            {
                if (HitHead(Vector2.Lerp(from, target, i / (float)steps), out var hit) && Cuttable(hit.point))
                {
                    _app.Cut(hit.point, SmoothNormal(hit));
                    ShowCursor = true;
                }
            }
            _cutPos = target;
        }

        void End()
        {
            if (_mode == Mode.Cutting) _app.Clipper.Lift();
            _mode = Mode.Idle;
            ShowCursor = false;
        }

        Vector3 SmoothNormal(RaycastHit hit)
        {
            var skin = _app.Head.Skin;
            int t = hit.triangleIndex * 3;
            var b = hit.barycentricCoordinate;
            return (skin.normals[skin.triangles[t]] * b.x + skin.normals[skin.triangles[t + 1]] * b.y
                  + skin.normals[skin.triangles[t + 2]] * b.z).normalized;
        }
    }
}
