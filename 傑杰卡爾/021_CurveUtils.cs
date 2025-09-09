using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace RL.Tools.AreaBO
{
    public static class CurveUtils
    {
        /// <summary>
        /// 將一組封閉曲線（Circle, Ellipse, Spline, Polyline, Arc, Line）轉為封閉 Polyline。
        /// 對於圓、橢圓、樣條等會自動多段化，公差預設 0.1%。
        /// </summary>
        /// <param name="curves">封閉曲線集合</param>
        /// <param name="tolerance">多段化公差（預設 0.001）</param>
        /// <returns>List<Polyline></returns>
        public static List<Polyline> CurveToClosedPolyline(DBObjectCollection curves, double tolerance = 0.001)
        {
            var result = new List<Polyline>();
            foreach (DBObject dbo in curves)
            {
                if (dbo is Polyline pl && pl.Closed)
                {
                    result.Add((Polyline)pl.Clone());
                }
                else if (dbo is Circle circle)
                {
                    result.Add(ApproximateCircle(circle, tolerance));
                }
                else if (dbo is Ellipse ellipse)
                {
                    result.Add(ApproximateEllipse(ellipse, tolerance));
                }
                else if (dbo is Spline spline)
                {
                    result.Add(ApproximateSpline(spline, tolerance));
                }
                else if (dbo is Arc arc)
                {
                    result.Add(ApproximateArc(arc, tolerance));
                }
                else if (dbo is Line line)
                {
                    var poly = new Polyline();
                    poly.AddVertexAt(0, new Point2d(line.StartPoint.X, line.StartPoint.Y), 0, 0, 0);
                    poly.AddVertexAt(1, new Point2d(line.EndPoint.X, line.EndPoint.Y), 0, 0, 0);
                    poly.Closed = true;
                    result.Add(poly);
                }
            }
            return result;
        }

        private static Polyline ApproximateCircle(Circle circle, double tol)
        {
            int segs = 64; // 固定分段，或依 tol 動態決定
            var poly = new Polyline();
            for (int i = 0; i < segs; i++)
            {
                double angle = 2 * System.Math.PI * i / segs;
                var pt = circle.Center + new Vector3d(
                    circle.Radius * System.Math.Cos(angle),
                    circle.Radius * System.Math.Sin(angle),
                    0);
                poly.AddVertexAt(i, new Point2d(pt.X, pt.Y), 0, 0, 0);
            }
            poly.Closed = true;
            return poly;
        }

        private static Polyline ApproximateEllipse(Ellipse ellipse, double tol)
        {
            int segs = 128; // 固定分段，或依 tol 動態決定
            var poly = new Polyline();
            for (int i = 0; i < segs; i++)
            {
                double param = ellipse.StartParam + (ellipse.EndParam - ellipse.StartParam) * i / segs;
                var pt = ellipse.GetPointAtParameter(param);
                poly.AddVertexAt(i, new Point2d(pt.X, pt.Y), 0, 0, 0);
            }
            poly.Closed = true;
            return poly;
        }

        private static Polyline ApproximateSpline(Spline spline, double tol)
        {
            int segs = 128; // 固定分段，或依 tol 動態決定
            var poly = new Polyline();
            double startParam = spline.StartParam;
            double endParam = spline.EndParam;
            for (int i = 0; i < segs; i++)
            {
                double param = startParam + (endParam - startParam) * i / segs;
                var pt = spline.GetPointAtParameter(param);
                poly.AddVertexAt(i, new Point2d(pt.X, pt.Y), 0, 0, 0);
            }
            poly.Closed = spline.Closed;
            return poly;
        }

        private static Polyline ApproximateArc(Arc arc, double tol)
        {
            int segs = 64; // 固定分段，或依 tol 動態決定
            var poly = new Polyline();
            for (int i = 0; i < segs; i++)
            {
                double param = arc.StartAngle + (arc.EndAngle - arc.StartAngle) * i / segs;
                var pt = arc.Center + new Vector3d(
                    arc.Radius * System.Math.Cos(param),
                    arc.Radius * System.Math.Sin(param),
                    0);
                poly.AddVertexAt(i, new Point2d(pt.X, pt.Y), 0, 0, 0);
            }
            // Arc 沒有 IsClosed 屬性，需自行判斷是否為完整圓弧
            poly.Closed = System.Math.Abs(arc.EndAngle - arc.StartAngle - 2 * System.Math.PI) < 1e-6;
            return poly;
        }
    }
}
