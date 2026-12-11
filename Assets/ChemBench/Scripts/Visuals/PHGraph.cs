using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>World-space titration curve (pH vs volume of titrant), drawn from the simulation's own data.</summary>
    public class PHGraph : MonoBehaviour
    {
        public float width = 0.3f, height = 0.16f;
        public float yMin = 0f, yMax = 14f;
        public LineRenderer curve, axes, marker;
        readonly List<Vector2> points = new List<Vector2>();
        float xMax = 30f;

        void Awake()
        {
            // So a graph made by hand works: draw the axes from width/height if they aren't set.
            if (axes != null && axes.positionCount < 3)
            {
                axes.useWorldSpace = false;
                axes.positionCount = 3;
                axes.SetPosition(0, new Vector3(0, height, 0));
                axes.SetPosition(1, Vector3.zero);
                axes.SetPosition(2, new Vector3(width, 0, 0));
            }
            if (curve != null) curve.useWorldSpace = false;
            if (marker != null) { marker.useWorldSpace = false; marker.positionCount = 0; }
        }

        public void SetData(IList<Vector2> volumePH, float equivalenceMl)
        {
            SetData(volumePH, equivalenceMl, Mathf.Max(10f, equivalenceMl * 1.6f));
        }

        public void SetData(IList<Vector2> volumePH, float equivalenceMl, float minXMax)
        {
            points.Clear();
            points.AddRange(volumePH);
            xMax = minXMax;
            foreach (var p in points) xMax = Mathf.Max(xMax, p.x * 1.05f);
            curve.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) curve.SetPosition(i, Map(points[i]));
            if (equivalenceMl > 0)
            {
                marker.positionCount = 2;
                marker.SetPosition(0, Map(new Vector2(equivalenceMl, 0)));
                marker.SetPosition(1, Map(new Vector2(equivalenceMl, yMax)));
            }
        }

        Vector3 Map(Vector2 p) => new Vector3(p.x / xMax * width, (Mathf.Clamp(p.y, yMin, yMax) - yMin) / (yMax - yMin) * height, -0.001f);
    }
}
