using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace FsrpcDiagram.Test
{
    [Transaction(TransactionMode.Manual)]
    class TestExportCategoryJapaneseName : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Autodesk.Revit.ApplicationServices.Application app = uiapp.Application;
            Document doc = uidoc.Document;

            /*using (Transaction t = new Transaction(doc, "カテゴリ名称出力"))
            {
                t.Start();
                
                t.Commit();
            }*/
            int counter = 1;
            string result = string.Empty;
            result += "カテゴリ名称\n";
            foreach (BuiltInCategory val in Enum.GetValues(typeof(BuiltInCategory)))
            {
                try
                {
                    result += counter + "," + (int)val + "," + val + "," + Category.GetCategory(doc, (BuiltInCategory)(int)val).Name + "\n";
                }
                catch
                {
                    result += counter + "," + (int)val + "," + val + "," + "\n";
                }
                counter++;
            }
            result += "パラメータ名称\n";
            counter = 1;
            foreach (BuiltInParameter val in Enum.GetValues(typeof(BuiltInParameter)))
            {
                try
                {
                    result += counter + "," + (int)val + "," + val + "," + LabelUtils.GetLabelFor(val) + "\n";
                }
                catch (Exception)
                {
                    result += counter + "," + (int)val + "," + val + ",\n";
                }
                counter++;
            }
            result += "パラメータタイプ名称\n";
            counter = 1;
            foreach (SpecTypeId val in Enum.GetValues(typeof(SpecTypeId)))
            {
                try
                {
                    result += counter + "," + val.ToString() + "," + val + "," + LabelUtils.GetLabelForSpec(new ForgeTypeId(val.ToString())) + "\n";
                }
                catch (Exception)
                {
                    result += counter + "," + val.ToString() + "," + val + ",\n";
                }
                counter++;
            }
            result += "単位名称\n";
            counter = 1;
            foreach (UnitTypeId val in Enum.GetValues(typeof(UnitTypeId)))
            {
                try
                {
                    result += counter + "," + val.ToString() + "," + val + "," + LabelUtils.GetLabelForUnit(new ForgeTypeId(val.ToString())) + "\n";
                }
                catch (Exception)
                {
                    result += counter + "," + val.ToString() + "," + val + ",\n";
                }
                counter++;
            }
            SaveFileDialog saveFileDialog = new SaveFileDialog()
            {
                FileName = "FileName.csv",
                Filter = "csvファイル(*.csv; *.csv)| *.csv; *.csv | すべてのファイル(*.*) | *.*",
                FilterIndex = 1,
                Title = "Title",
                RestoreDirectory = true,
                OverwritePrompt = true,
                CheckPathExists = true,
            };

            if (saveFileDialog.ShowDialog() != DialogResult.OK)
            {
                TaskDialog.Show("Result", "中断します。");
                return Result.Cancelled;
            }

            string index = "No.,Id,BuiltInCategory,日本語カテゴリ名\n";
            using (StreamWriter streamWriter = new StreamWriter(saveFileDialog.FileName, false, Encoding.GetEncoding(932)))
            {
                streamWriter.Write(index + result);
                TaskDialog.Show("Result", "csvファイルを保存しました。");
            }

            return Result.Succeeded;
        }
    }
}
