using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Utils.SelectionFilter;
using System;
using System.Linq;

namespace FsrpcDiagram.Test
{
	[Transaction(TransactionMode.Manual)]
	class TestToSplitColumnCmd : IExternalCommand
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
			Element elem = Utils.Utilities.GetSelectObject(uidoc, doc, "柱選択", new StructuralColumnSelectionFilter());
			if (elem == null)
				return Result.Cancelled;

		
			double baseOffset = elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble();
			double topOffset = elem.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).AsDouble();
			ElementId baseLevelId = elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();
			ElementId topLevelId = elem.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId();

			double copiedOffset = baseOffset + UnitUtils.ConvertToInternalUnits(3500, UnitTypeId.Millimeters);

			double newOffset = -
				((doc.GetElement(topLevelId) as Level).Elevation -
				(doc.GetElement(baseLevelId) as Level).Elevation -
				copiedOffset) - UnitUtils.ConvertToInternalUnits(15, UnitTypeId.Millimeters);		// クリアランス分

			// 選択柱を下端から3500mmで分割テストコード
			try
			{
				using (TransactionGroup tg = new TransactionGroup(doc, "split column"))
				using (Transaction t = new Transaction(doc, "split column"))
				{
					tg.Start();

					t.Start();
					ElementId copied = ElementTransformUtils.CopyElement(doc, elem.Id, XYZ.Zero).ToList().First();

					// コピー元の上端を下げる
					//elem.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).Set(baseLevelId);
					elem.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).Set(newOffset);

					//// コピーした要素の下端を上げる
					Element copiedElem = doc.GetElement(copied);
					copiedElem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).Set(copiedOffset);

					t.Commit();

					tg.Assimilate();

				}
			}
			catch(Exception e)
			{
				Utils.Utilities.ShowExceptionMessage(e.Message);
				return Result.Failed;
			}

			return Result.Succeeded;
		}
	}
}
