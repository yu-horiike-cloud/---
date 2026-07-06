#region Namespaces
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Setting;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
#endregion

namespace FsrpcDiagram.Test
{
	[Transaction(TransactionMode.Manual)]
	class TestToPrintSheets : IExternalCommand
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

			if (!GetPrintSetting(doc, out PrintSetting printSetting))
				return Result.Cancelled;

			string file = @"G:\work\svn_aws\technomaterial\FsrpcDiagram\trunk\models\20200719_test01_2②モデル変換\部材図\C101.rvt";
			Document pcColumnDoc = app.OpenDocumentFile(file);

			using (Transaction t = new Transaction(pcColumnDoc, "test"))
			{
				t.Start();

				PrintManager printManager = doc.PrintManager;

				// 設定をコピー
				//printManager.PrintSetup.CurrentPrintSetting = printSetting;

				//printManager.PrintSetup

				t.Commit();
			}

			pcColumnDoc.Close(false);




			ViewSet viewSet = new ViewSet();
			viewSet.Insert(doc.ActiveView);

			CreateAndPrintViewSet(doc, viewSet);

			return Result.Succeeded;
		}

		bool GetPrintSetting(Document doc, out PrintSetting printSetting)
		{
			printSetting = null;

			//　設定画面で設定している印刷設定があるか
			SettingFileXml xml = new SettingFileXml();
			if (!xml.LoadSetting(out SettingModel setting))
				return false;

			printSetting = Utilities.GetPrintSettingByName(doc, setting.PrintSetting);

			return printSetting != null;
		}

		private void CreateAndPrintViewSet(Document document, ViewSet viewSet)
		{
			PrintManager printManager = document.PrintManager;
			using (TransactionGroup tg = new TransactionGroup(document, "test print"))
			{
				tg.Start();
				using (Transaction t = new Transaction(document, "test print"))
				{
					t.Start();
					printManager.PrintRange = PrintRange.Select;
					
					ViewSheetSetting viewSheetSetting = printManager.ViewSheetSetting;
					viewSheetSetting.CurrentViewSheetSet.Views = viewSet;
					
					viewSheetSetting.SaveAs("MyViewSet");

					//printManager.CombinedFile = true;


					t.Commit();
				}

				printManager.SubmitPrint();

				// ビューセットは保存しない
				tg.RollBack();
			}	

		}


	}
}
