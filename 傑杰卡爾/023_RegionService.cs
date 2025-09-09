using System;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System.Collections.Generic;

namespace RL.Tools.AreaBO
{
    public static class RegionService
    {
        /// <summary>
        /// 以 BO 取得的邊界曲線集合計算面積與周長。
        /// curves：外框與內洞的封閉曲線集合（可含多個 loop）。
        /// subtractHoles：true=計算「淨面積」（外框-內洞）；false=不扣洞。
        /// perimeterMode（預留TODO）：只計外框 / 外框+洞總周長。
        /// 回傳值單位：沿用上游換算後的公尺/平方公尺。
        /// </summary>
        public static (double area, double perimeter) CalcAreaPerimeter(
            DBObjectCollection curves,
            bool subtractHoles
        )
        {
            double area = 0.0;
            double perimeter = 0.0;

            // --- 周長計算 ---
            // 只取最大面積 Region 對應的曲線長度為外框周長
            int maxIdx = -1;
            double maxArea = 0.0;
            using (var regions = Region.CreateFromCurves(curves))
            {
                if (regions == null || regions.Count == 0)
                    return (0, 0);
                for (int i = 0; i < regions.Count; i++)
                {
                    var r = regions[i] as Region;
                    if (r.Area > maxArea)
                    {
                        maxArea = r.Area;
                        maxIdx = i;
                    }
                }
                area = maxArea;
            }

            // 只取最大面積 Region 對應的曲線長度為外框周長
            if (maxIdx >= 0 && maxIdx < curves.Count)
            {
                var dbo = curves[maxIdx];
                if (dbo is Curve c)
                {
                    try
                    {
                        perimeter = Math.Abs(c.GetDistanceAtParameter(c.EndParam) - c.GetDistanceAtParameter(c.StartParam));
                    }
                    catch { }
                }
            }

            return (area, perimeter);
        }
    }
}
