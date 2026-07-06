using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ManagePcColumnPlan;
using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.SelectionFilter;

namespace FsrpcDiagram.Test
{
    [Transaction(TransactionMode.Manual)]
	class TestToCreatePcColumnPlanCmd : IExternalCommand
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

			// 構造柱選択
			Element column = Utilities.GetSelectObject(uidoc, doc, "構造柱選択", new StructuralColumnSelectionFilter());
			if (column == null)
				return Result.Cancelled;
			// マッピングテーブルの更新
			if (Utilities.UpdateMappingTable() == false)
				return Result.Cancelled;

			UpdatePcColumnPlan updatePcColumnPlan = new UpdatePcColumnPlan(doc, app);

			if(updatePcColumnPlan.Execute(column))
			{
				Utilities.ShowInfoMessage("正常終了");
			}

			return Result.Succeeded;
		}
	}
}
