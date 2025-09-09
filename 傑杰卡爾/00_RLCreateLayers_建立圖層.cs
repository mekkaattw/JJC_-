using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Colors;

public class RLCreateLayersHelper
{
    [CommandMethod("RL_CreateLayers_NET")]
    public void CreateLayersWithStandardTextStyle()
    {
        try
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            var db = doc.Database;

            // 圖層名稱與 ACI 標準色彩索引清單
            var layers = new (string Name, short ColorIndex)[]
            {
                ("RL01_版_序號_[文字]", 3),
                ("RL02_版_[線段]", 5),
                ("RL03_版_[計算]", 2),
                
                ("RL06_版_開口_序號_[文字]", 6),
                ("RL07_版_開口_[線段]", 4),
                ("RL08_版_開口_[計算]", 2),
                
                ("RL10_梁_序號_[文字]", 92),
                ("RL11_梁_規格_[文字]", 7),
                ("RL12_梁_序號_規格_[計算]", 24),
                ("RL13_梁_[線段]", 1),
                
                ("RL20_柱_序號_[文字]", 3),
                ("RL21_柱_規格_[文字]", 7),
                ("RL22_柱_序號_規格_[計算]", 30),
                ("RL23_柱_[線段]", 1),
                
                ("RL30_牆_序號_[文字]", 141),
                ("RL31_牆_規格_[文字]", 7),
                ("RL32_牆_序號_規格_[計算]", 250),
                ("RL33_牆_[線段]", 8),
                
                ("RL34_牆_開口_序號_規格_[計算]", 104),
                ("RL35_牆_開口_[線段]", 4),
                ("RL36_牆_開口_序號_[文字]", 4),

                ("RL40_基礎_序號_[文字]", 30),
                ("RL41_基礎_[線段]", 9),
                ("RL42_基礎_序號_規格_[計算]", 250),
                
                ("RL50_重架_序號_規格_[計算]", 24),

                ("RL55_免拆網_序號_[文字]", 2),
                ("RL56_免拆網_[線段]", 1),
                ("RL57_免拆網_序號_規格_[計算]", 24),

                ("RL90_圖框_標題_[文字]", 7),
                ("RL91_放樣_參考_[線段]", 2),
                ("RL92_軸線_[線段]", 4),
                ("RL99_資料表_[文字]", 9)
            };

            using (var tr = db.TransactionManager.StartTransaction())
            {
                EnsureStandardTextStyle(tr, db);
                foreach (var (layerName, colorIndex) in layers)
                {
                    CreateLayerIfNotExists(tr, db, layerName, colorIndex);
                }
                tr.Commit();
            }
        }
        catch (System.Exception ex)
        {
            Application.DocumentManager.MdiActiveDocument.Editor.WriteMessage(
                $"\n[RL_CreateLayers_NET] 發生錯誤: {ex.Message}");
        }
    }

    private void EnsureStandardTextStyle(Transaction tr, Database db)
    {
        var textStyleTable = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
        if (!textStyleTable.Has("Standard"))
        {
            textStyleTable.UpgradeOpen();
            var standardStyle = new TextStyleTableRecord { Name = "Standard" };
            textStyleTable.Add(standardStyle);
            tr.AddNewlyCreatedDBObject(standardStyle, true);
        }
    }

    private void CreateLayerIfNotExists(Transaction tr, Database db, string layerName, short colorIndex)
    {
        var layerTable = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
        if (!layerTable.Has(layerName))
        {
            layerTable.UpgradeOpen();
            var newLayer = new LayerTableRecord
            {
                Name = layerName,
                Color = Color.FromColorIndex(ColorMethod.ByAci, colorIndex),
                LinetypeObjectId = db.ContinuousLinetype
            };
            layerTable.Add(newLayer);
            tr.AddNewlyCreatedDBObject(newLayer, true);
        }
    }
}