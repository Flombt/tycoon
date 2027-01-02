// Extracted from Snowlift Valley, StationLayout.cs (RoadPath).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon
{
    public sealed class RoadPath
    {
        readonly Vector3[] points;
        readonly float[] distances;
        public float Length => distances[distances.Length - 1];
        public IReadOnlyList<Vector3> Points => points;
        public RoadPath(IReadOnlyList<Vector3> waypoints, float radius)
        {
            if (waypoints.Count < 2)
                throw new ArgumentException("A route needs two waypoints.", nameof(waypoints));

            var samples = new List<Vector3> { waypoints[0] };
            for (int i = 1; i < waypoints.Count - 1; i++)
            {
                Vector3 corner = waypoints[i];
                Vector3 incoming = waypoints[i - 1] - corner;
                Vector3 outgoing = waypoints[i + 1] - corner;
                float inset = Mathf.Min(radius, .44f * Mathf.Min(incoming.magnitude, outgoing.magnitude));
                Vector3 a = corner + incoming.normalized * inset;
                Vector3 b = corner + outgoing.normalized * inset;
                for (int step = 0; step <= 7; step++)
                {
                    float t = step / 7f;
                    AddPoint(Vector3.Lerp(Vector3.Lerp(a, corner, t), Vector3.Lerp(corner, b, t), t));
                }
            }
            AddPoint(waypoints[waypoints.Count - 1]);
            points = samples.ToArray();
            distances = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                distances[i] = distances[i - 1] + Vector3.Distance(points[i - 1], points[i]);

            void AddPoint(Vector3 point)
            {
                if ((samples[samples.Count - 1] - point).sqrMagnitude > .00001f)
                    samples.Add(point);
            }
        }

        public Vector3 Position(float distance)
        {
            if (distance <= 0f) return points[0];
            if (distance >= Length) return points[points.Length - 1];
            int index = Array.BinarySearch(distances, distance);
            if (index >= 0) return points[index];
            int next = ~index;
            return Vector3.Lerp(points[next - 1], points[next],
                (distance - distances[next - 1]) / (distances[next] - distances[next - 1]));
        }

        public Vector3 Direction(float distance)
        {
            Vector3 direction = Position(distance + .32f) - Position(distance - .32f);
            return direction.sqrMagnitude > .00001f ? direction.normalized : Vector3.forward;
        }
    }
}
