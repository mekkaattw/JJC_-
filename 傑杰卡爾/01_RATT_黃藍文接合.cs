using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Colors;

namespace JJC_傑杰卡爾.傑杰卡爾.傑杰卡爾
{
    public class _01_RATT_黃藍文接合
    {
        [CommandMethod("RATT")]
        public void RunRatt()
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            var ed = doc.Editor;
            var db = doc.Database;

            try
            {
                // 1. 取得兩點作為 threshold
                ed.WriteMessage("\n請點選第一個距離參考點...");
                var ppr1 = ed.GetPoint("\n請點選第一個距離參考點: ");
                if (ppr1.Status != PromptStatus.OK) return;
                ed.WriteMessage("\n請點選第二個距離參考點...");
                var ppr2 = ed.GetPoint("\n請點選第二個距離參考點: ");
                if (ppr2.Status != PromptStatus.OK) return;
                var threshold = ppr1.Value.DistanceTo(ppr2.Value);
                ed.WriteMessage($"\n最大容許距離閾值: {threshold:0.###}");

                // 2. 框選文字
                var peo = new PromptSelectionOptions { MessageForAdding = "\n請框選包含黃色與藍色文字的區域..." };
                var per = ed.GetSelection(peo, new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "TEXT") }));
                if (per.Status != PromptStatus.OK)
                {
                    ed.WriteMessage("\n[取消] 未選取任何文字，程式結束。");
                    return;
                }

                var yellowList = new List<(ObjectId id, string text, Point3d pt)>();
                var blueList = new List<(ObjectId id, string text, Point3d pt)>();

                using (var tr = db.TransactionManager.StartTransaction())
                {
                    foreach (SelectedObject so in per.Value)
                    {
                        if (so == null) continue;
                        var ent = tr.GetObject(so.ObjectId, OpenMode.ForRead) as DBText;
                        if (ent == null) continue;
                        var colorIndex = ent.Color.ColorIndex;
                        var text = ent.TextString;
                        var pt = ent.Position;
                        if (colorIndex == 2)
                            yellowList.Add((so.ObjectId, text, pt));
                        else if (colorIndex == 5)
                            blueList.Add((so.ObjectId, text, pt));
                    }

                    int matchedCount = 0;
                    foreach (var y in yellowList)
                    {
                        double minDist = double.MaxValue;
                        (ObjectId id, string text, Point3d pt) nearestBlue = default;
                        foreach (var b in blueList)
                        {
                            var dist = y.pt.DistanceTo(b.pt);
                            if (dist < minDist)
                            {
                                minDist = dist;
                                nearestBlue = b;
                            }
                        }
                        if (minDist <= threshold && nearestBlue.id != ObjectId.Null)
                        {
                            // 合併
                            var yEnt = (DBText)tr.GetObject(y.id, OpenMode.ForWrite);
                            yEnt.TextString = y.text + nearestBlue.text;
                            yEnt.DowngradeOpen();
                            ed.WriteMessage($"\n✔ 合併「{y.text}」 + 「{nearestBlue.text}」@距離: {minDist:0.###}");
                            matchedCount++;
                        }
                        else
                        {
                            ed.WriteMessage($"\n⚠ 無法為「{y.text}」找到附近藍色文字。");
                        }
                    }
                    tr.Commit();
                    ed.WriteMessage($"\n✅ 完成，共合併 {matchedCount} 組文字。\n");
                }
            }
            catch (System.Exception ex)
            {
                ed.WriteMessage($"\n[RATT] 發生錯誤: {ex.Message}");
            }
        }
    }
}
