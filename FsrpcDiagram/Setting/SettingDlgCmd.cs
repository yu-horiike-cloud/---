#region Namespaces
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
#endregion

namespace FsrpcDiagram.Setting
{

    [Transaction(TransactionMode.Manual)]
    public class SettingDlgCmd : IExternalCommand
    {
        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            // ファミリファイルか
            if (doc.IsFamilyDocument)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_CURRENTDOC_ISFAMILY);
                return Result.Cancelled;
            }

            // 親ファイルかの確認
            FsrpcRelDiagram fsrpcRelDiagram = App.thisApp.FsrpcRelDiagram;
            if (fsrpcRelDiagram.GetIsParent(doc) == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_CURRENTDOC_NOTPARENT);
                return Result.Cancelled;
            }

            // 設定情報読み込み
            SettingFileXml xml = new SettingFileXml();
            if (xml.LoadSetting(out SettingModel setting) == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_SETTING_FAILED_OPENFILE);
                return Result.Failed;
            }

            SettingDlg settingDlg = new SettingDlg(doc, setting);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(settingDlg);
            x.Owner = Utilities.GetMainWindowHandle();
            settingDlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;


            if (settingDlg.ShowDialog() == true)
            {
                // XML保存
                xml.SaveSetting(settingDlg.DataContext as SettingModel);
            }

            return Result.Succeeded;
        }
    }
}
