using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Colors;

namespace RL.Tools.AreaBO
{
    public static class DiagnosticsService
    {
        /// <summary>
        /// 畫圓標示疑似問題點，並於命令列輸出診斷訊息。
        /// </summary>
        /// <param name="db">AutoCAD Database</param>
        /// <param name="tr">Transaction</param>
        /// <param name="editor">Editor</param>
        /// <param name="points">問題點清單</param>
        /// <param name="radius">圓半徑</param>
        /// <param name="message">診斷訊息</param>
        public static void Diagnose_Report(Database db, Transaction tr, Editor editor, List<Point3d> points, double radius, string message)
        {
            // 確保診斷圖層
            string diagLayer = "RL-DIAG";
            EnsureLayer(db, tr, diagLayer, Color.FromColorIndex(ColorMethod.ByAci, 1)); // 紅色
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            foreach (var pt in points)
            {
                var circle = new Circle(pt, Vector3d.ZAxis, radius)
                {
                    Layer = diagLayer
                };
                ms.AppendEntity(circle);
                tr.AddNewlyCreatedDBObject(circle, true);
            }
            editor.WriteMessage("\n" + message + "\n");
        }

        private static void EnsureLayer(Database db, Transaction tr, string layerName, Color color)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (!lt.Has(layerName))
            {
                lt.UpgradeOpen();
                LayerTableRecord ltr = new LayerTableRecord
                {
                    Name = layerName,
                    Color = color
                };
                lt.Add(ltr);
                tr.AddNewlyCreatedDBObject(ltr, true);
            }
        }
    }
}
