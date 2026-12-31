using UnityEngine;

namespace MobileTycoon
{
    // Orthographic width, ground-plane delta and pivot zoom from ValleyCamera.
    public sealed class TycoonCamera
    {
        readonly Vector3 home;
        readonly float homeWidth, minWidth, maxWidth, pitch, yaw;
        Bounds bounds;
        Vector3 from, to;
        float fromWidth, toWidth, blend;
        bool moving;

        public Camera Lens { get; }
        public Vector3 Center { get; private set; }
        public float Width { get; private set; }

        public TycoonCamera(Camera lens, Bounds bounds, VisualTheme theme)
        {
            Lens = lens;
            this.bounds = bounds;
            home = bounds.center;
            var size = bounds.size;
            pitch = Mathf.Clamp(theme.pitch, 20, 75);
            yaw = theme.yaw;
            Quaternion turn = Quaternion.Euler(0, -yaw, 0);
            Vector3 x = turn * Vector3.right;
            float projected = Mathf.Abs(x.x) * size.x + Mathf.Abs(x.z) * size.z;
            homeWidth = Mathf.Max(12f, projected + 1.5f);
            minWidth = 6f;
            maxWidth = homeWidth * 1.8f;
            Set(home, homeWidth);
        }

        // A park larger than the screen: the first view frames the entrance, not everything.
        public TycoonCamera(Camera lens, Bounds limits, float pitch, float yaw, Vector3 home, float width, float nearest, float widest)
        {
            Lens = lens;
            bounds = limits;
            this.home = home;
            this.pitch = Mathf.Clamp(pitch, 20, 75);
            this.yaw = yaw;
            homeWidth = width;
            minWidth = nearest;
            maxWidth = widest;
            Set(home, width);
        }

        public Bounds Limits { get => bounds; set => bounds = value; }
        public bool Away => (Center - home).sqrMagnitude > 9 || Mathf.Abs(Width / homeWidth - 1) > .12f;

        void Set(Vector3 center, float width)
        {
            // One undefined value (a panel not laid out yet) would otherwise lose the camera for good.
            float sum = center.x + center.y + center.z + width;
            if (float.IsNaN(sum) || float.IsInfinity(sum)) return;
            Center = bounds.ClosestPoint(center);
            Width = Mathf.Clamp(width, minWidth, maxWidth);
            Draw();
        }

        public void Draw()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            Lens.transform.SetPositionAndRotation(Center - rotation * Vector3.forward * Mathf.Max(104, Width * 1.04f), rotation);
            Lens.orthographic = true;
            Lens.nearClipPlane = .1f;
            Lens.farClipPlane = Mathf.Max(455f, Width * 3);
            Lens.orthographicSize = Width / (2 * Mathf.Max(.1f, Lens.aspect));
        }

        Vector3 Delta(Vector2 screen)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            var d = new Vector3(screen.x, 0, screen.y / Mathf.Sin(pitch * Mathf.Deg2Rad));
            return turn * d * (Width / Mathf.Max(1, Lens.pixelWidth));
        }

        public void Pan(Vector2 difference)
        {
            moving = false;
            Set(Center - Delta(difference), Width);
        }

        public void Zoom(Vector2 pivot, float factor)
        {
            moving = false;
            float next = Mathf.Clamp(Width * factor, minWidth, maxWidth);
            Vector2 offset = pivot - Lens.pixelRect.center;
            Set(Center + Delta(offset) * (1 - next / Width), next);
        }

        public void Aim(Vector3 center, float width, bool reduced)
        {
            from = Center;
            fromWidth = Width;
            to = center;
            toWidth = width;
            blend = 0;
            moving = !reduced;
            if (reduced) Set(to, toWidth);
        }

        // Keeps a moving point in the middle without interrupting a zoom in progress.
        public void Follow(Vector3 point, float delta)
        {
            if (moving) { to = point; return; }
            Set(Vector3.Lerp(Center, point, 1 - Mathf.Exp(-6 * delta)), Width);
        }

        public void Reset(bool reduced) => Aim(home, homeWidth, reduced);

        public void Update(float delta, bool reduced)
        {
            if (!moving) { Draw(); return; }
            blend = reduced ? 1 : Mathf.Min(1, blend + delta * 4);
            float t = Mathf.SmoothStep(0, 1, blend);
            Set(Vector3.Lerp(from, to, t), Mathf.Lerp(fromWidth, toWidth, t));
            moving = blend < 1;
        }
    }
}
