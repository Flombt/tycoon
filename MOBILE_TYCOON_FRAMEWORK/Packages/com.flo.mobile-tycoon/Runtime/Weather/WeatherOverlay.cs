using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    /// <summary>A decorative layer driven by the host's elapsed effect time.</summary>
    public abstract class WeatherOverlay : VisualElement
    {
        float elapsed;

        protected WeatherOverlay(string elementName)
        {
            name = elementName;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0;
            style.overflow = Overflow.Hidden;
            generateVisualContent += BuildMesh;
        }

        public void SetTime(float seconds)
        {
            if (elapsed == seconds) return;
            elapsed = seconds;
            MarkDirtyRepaint();
        }

        void BuildMesh(MeshGenerationContext context)
        {
            var bounds = contentRect;
            if (bounds.width > 0 && bounds.height > 0)
                Draw(context, bounds.width, bounds.height, elapsed);
        }

        protected abstract void Draw(MeshGenerationContext context, float width, float height, float seconds);

        protected static void Ribbon(MeshWriteData mesh, int vertex, Vector2 tail, Vector2 head,
            float tailRadius, float headRadius, Color32 tailColor, Color32 headColor)
        {
            var direction = head - tail;
            var across = new Vector2(-direction.y, direction.x).normalized;
            mesh.SetNextVertex(Point(tail - across * tailRadius, tailColor));
            mesh.SetNextVertex(Point(head - across * headRadius, headColor));
            mesh.SetNextVertex(Point(head + across * headRadius, headColor));
            mesh.SetNextVertex(Point(tail + across * tailRadius, tailColor));
            mesh.SetNextIndex((ushort)vertex);
            mesh.SetNextIndex((ushort)(vertex + 1));
            mesh.SetNextIndex((ushort)(vertex + 2));
            mesh.SetNextIndex((ushort)vertex);
            mesh.SetNextIndex((ushort)(vertex + 2));
            mesh.SetNextIndex((ushort)(vertex + 3));
        }

        static Vertex Point(Vector2 point, Color32 color) => new Vertex
        {
            position = new Vector3(point.x, point.y, Vertex.nearZ),
            tint = color
        };
    }
}
