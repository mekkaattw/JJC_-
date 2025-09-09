using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Colors;

// TODO: 根據專案實際命名空間調整
namespace RL.Tools.AreaBO
{
    public static class StateStore
    {
        // 記憶上次設定（僅記憶體層級）
        public static string LastUnit = "cm";
        public static double LastTextHeight = 25;
        public static double LastRotation = 0;
    }

    public class Commands
    {
        [CommandMethod("RL_AREA_BO")]
        public void AreaBOCommand()
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            var ed = doc.Editor;
            // Undo 群組
            using (doc.LockDocument())
            {
                doc.TransactionManager.EnableGraphicsFlush(true);
                ed.Command(new object[] { "_.UNDO", "_GROUP" });
                try
                {
                    // 啟動時詢問單位、字高、旋轉
                    string unit = PromptUnit(ed);
                    StateStore.LastUnit = unit;
                    double textHeight = PromptTextHeight(ed);
                    StateStore.LastTextHeight = textHeight;
                    double rotation = PromptRotation(ed);
                    StateStore.LastRotation = rotation;

                    // 連續點選迴圈
                    bool keepRunning = true;
                    while (keepRunning)
                    {
                        // 1) 種子點
                        PromptPointResult ppr = ed.GetPoint("\n請點選 文字插入點 (ESC to finish):");
                        if (ppr.Status != PromptStatus.OK)
                        {
                            keepRunning = false;
                            break;
                        }
                        Point3d seedPoint = ppr.Value;

                        // 2) 取得邊界
                        ed.WriteMessage("\n正在偵測封閉邊界，請稍候...\n");
                        var view = ed.GetCurrentView();
                        var minPt = new Point3d(view.CenterPoint.X - view.Width/2, view.CenterPoint.Y - view.Height/2, 0);
                        var maxPt = new Point3d(view.CenterPoint.X + view.Width/2, view.CenterPoint.Y + view.Height/2, 0);
                        var filter = new SelectionFilter(new[] {
                            new TypedValue((int)DxfCode.Start, "LINE,ARC,CIRCLE,LWPOLYLINE,POLYLINE,ELLIPSE,SPLINE")
                        });
                        var selRes = ed.SelectCrossingWindow(minPt, maxPt, filter);
                        DBObjectCollection boundaryCurves = null;
                        if (selRes.Status == PromptStatus.OK)
                        {
                            ed.WriteMessage($"\n已選取 {selRes.Value.Count} 個可用物件，執行邊界偵測...\n");
                            boundaryCurves = ed.TraceBoundary(seedPoint, true);
                        }
                        if (boundaryCurves == null || boundaryCurves.Count == 0)
                        {
                            ed.WriteMessage("\n未能偵測到封閉邊界，請檢查圖形。\n");
                            List<Point3d> problemPoints = new List<Point3d> { seedPoint };
                            using (var tr = doc.TransactionManager.StartTransaction())
                            {
                                DiagnosticsService.Diagnose_Report(doc.Database, tr, ed, problemPoints, 100, "Boundary not closed near seed point. 已以圓圈標示，請檢查端點延伸/修剪。");
                                tr.Commit();
                            }
                            continue;
                        }
                        ed.WriteMessage($"\n偵測到 {boundaryCurves.Count} 梵邊界曲線。\n");

                        // 3) 呼叫 RegionService 取得面積/周長
                        var (area, perimeter) = RegionService.CalcAreaPerimeter(boundaryCurves, false);
                        // 單位換算
                        if (StateStore.LastUnit == "cm")
                        {
                            perimeter /= 100.0; // cm → m
                            area /= 10000.0;    // cm² → m²
                        }
                        else if (StateStore.LastUnit == "mm")
                        {
                            perimeter /= 1000.0; // mm → m
                            area /= 1_000_000.0; // mm² → m²
                        }
                        ed.WriteMessage($"\n計算結果：面積={area:F2}，周長={perimeter:F2}\n");

                        // 4) 呼叫 CurveUtils 轉 Polyline
                        var polylines = CurveUtils.CurveToClosedPolyline(boundaryCurves);
                        ed.WriteMessage($"\n已產生 {polylines.Count} 條封閉 Polyline。\n");

                        // 5) 呼叫 LabelService 放置標註
                        using (var tr = doc.TransactionManager.StartTransaction())
                        {
                            var bt = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                            foreach (var pl in polylines)
                            {
                                ms.AppendEntity(pl);
                                tr.AddNewlyCreatedDBObject(pl, true);
                            }
                            LabelService.PlaceLabel(doc.Database, tr, seedPoint, area, perimeter, 0, textHeight, rotation);
                            tr.Commit();
                        }
                        ed.WriteMessage("\n已寫入 Polyline 與標註。\n");
                    }
                }
                finally
                {
                    ed.Command(new object[] { "_.UNDO", "_END" });
                }
            }
        }

        private string PromptUnit(Editor ed)
        {
            var opts = new PromptKeywordOptions("\n選擇圖紙單位 0=mm, 1=cm [0/1] <" + GetUnitOptionNumber(StateStore.LastUnit) + ">:", "0 1");
            opts.AllowNone = true;
            var res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.OK)
                return res.StringResult == "0" ? "mm" : "cm";
            return StateStore.LastUnit;
        }

        private string GetUnitOptionNumber(string unit)
        {
            switch (unit)
            {
                case "mm": return "0";
                case "cm": return "1";
                default: return "1";
            }
        }

        private double PromptTextHeight(Editor ed)
        {
            var opts = new PromptDoubleOptions("\n文字高度，請輸入數值（如 25 或 250）<" + StateStore.LastTextHeight + ">:");
            opts.AllowNone = true;
            opts.DefaultValue = StateStore.LastTextHeight;
            var res = ed.GetDouble(opts);
            if (res.Status == PromptStatus.OK)
                return res.Value;
            return StateStore.LastTextHeight;
        }

        private double PromptRotation(Editor ed)
        {
            var opts = new PromptDoubleOptions("\n文字旋轉角度，請輸入數值（如 0 或 90）<" + StateStore.LastRotation + ">:");
            opts.AllowNone = true;
            opts.DefaultValue = StateStore.LastRotation;
            var res = ed.GetDouble(opts);
            if (res.Status == PromptStatus.OK)
                return res.Value;
            return StateStore.LastRotation;
        }

        [CommandMethod("RL_AREA_BO_GUI")]
        public void AreaBOGuiCommand()
        {
            // 建立 WPF 視窗
            var panel = new AreaBOPanel();
            var window = new System.Windows.Window
            {
                Title = "區域標註工具",
                Content = panel,
                Width = 320,
                Height = 220,
                WindowStartupLocation = System.Windows.WindowStartupLocation.CenterScreen
            };
            panel.StartButton.Click += (s, e) =>
            {
                // 取得參數
                StateStore.LastUnit = panel.SelectedUnit;
                StateStore.LastTextHeight = panel.TextHeight;
                StateStore.LastRotation = panel.Rotation;
                window.Hide();
                // 呼叫原本的點選流程
                AreaBOCommand();
                window.Show();
            };
            panel.CloseButton.Click += (s, e) => window.Close();
            window.ShowDialog();
        }
    }

    public static class LabelService
    {
        public static void PlaceLabel(
            Database db,
            Transaction tr,
            Point3d insertPoint,
            double area,
            double perimeter,
            int labelNumber,
            double textHeight,
            double rotationRad)
        {
            // 1. 確保圖層存在
            string layerName = "RL01_SL_SN_[TXT]";
            EnsureLayer(db, tr, layerName, Color.FromColorIndex(ColorMethod.ByAci, 2)); // 黃色

            // 2. 產生內容（修正格式）
            string line1 = $"[{labelNumber}]_[A]{area:F2}[m2]";
            string line2 = $"[{labelNumber}]_[P]{perimeter:F2}[m]";
            string content = line1 + "\\P" + line2; // \\P = AutoCAD MText 換行

            // 3. 建立 MText
            MText mtext = new MText
            {
                Contents = content,
                Location = insertPoint,
                TextHeight = textHeight,
                Rotation = rotationRad,
                Layer = layerName,
                Attachment = AttachmentPoint.MiddleCenter
            };

            // 4. 加入 ModelSpace
            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            ms.AppendEntity(mtext);
            tr.AddNewlyCreatedDBObject(mtext, true);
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
