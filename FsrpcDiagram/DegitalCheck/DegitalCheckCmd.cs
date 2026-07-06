#region
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;
using FsrpcDiagram.UI;
using FsrpcDiagram.Utils;
#endregion

namespace FsrpcDiagram.DegitalCheck
{
    /// <summary>
    /// デジタルチェックコマンド
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    class DegitalCheckCmd : IExternalCommand
    {
        /// <summary>
        /// デジタルチェックコマンド押下時の処理
        /// </summary>
        /// <param name="commandData">コマンドデータ</param>
        /// <param name="message">メッセージ</param>
        /// <param name="elements">メッセージの対象要素</param>
        /// <returns>処理結果</returns>
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Autodesk.Revit.ApplicationServices.Application app = uiapp.Application;
            Autodesk.Revit.DB.Document originalDoc = uidoc.Document;

            // 構造モデルではない場合、処理中止
            if (!Utilities.IsParentDocument(originalDoc)) {
                return Result.Cancelled;
            }

            // 比較対象のrvtファイルを選択させるダイアログ表示
            CompareParameter comparisonParameter = new CompareParameter(app, originalDoc);
            DegitalCheckDlg openRvtDlg = new DegitalCheckDlg(comparisonParameter);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(openRvtDlg);
            x.Owner = Utils.Utilities.GetMainWindowHandle();
            openRvtDlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

            if (openRvtDlg.ShowDialog() == true)
            {
                try
                {
                    if (comparisonParameter.ExeDegitalCheck())
                    {
                        return Result.Succeeded;
                    }
                    else
                    {
                        return Result.Failed;
                    }
                }
                catch
                {
                    return Result.Failed;
                }
            }
            else
            {
                return Result.Cancelled;
            }
        }
    }
}
