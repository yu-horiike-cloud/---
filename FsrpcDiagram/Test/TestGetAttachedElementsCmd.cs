#region Namespaces
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using FsrpcDiagram.Utils.SelectionFilter;
using System.Collections.Generic;
using System.Linq;
#endregion
namespace FsrpcDiagram.Test
{
	[Transaction(TransactionMode.Manual)]
	class TestGetAttachedElementsCmd : IExternalCommand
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
			Element elem = Utils.Utilities.GetSelectObject(uidoc, doc, "要素選択");
			if (elem == null)
				return Result.Cancelled;


			// Updater登録
			//App.thisApp.EnableStructuralFoundationUpdater(doc);

			FamilyInstance instance = elem as FamilyInstance;

			//ColumnAttachment attach = ColumnAttachment.GetColumnAttachment(instance, 0);
			//if(attach != null)
			//{
			//	uidoc.Selection.SetElementIds(new List<ElementId>() { attach.TargetId });
			//	using (Transaction t = new Transaction(doc, "test"))
			//	{
			//		if (t.Start() == TransactionStatus.Started)
			//		{
			//			ColumnAttachment.RemoveColumnAttachment(instance, attach.TargetId);
			//		}
			//		instance.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).Set(0);
			//		t.Commit();
			//	}
			//}

			//// Updater削除
			//App.thisApp.DisableStructuralFoundationUpdater();


			List<ElementId> ids = JoinGeometryUtils.GetJoinedElements(doc, elem).ToList();

			if (ids.Count > 0)
			{

				uidoc.Selection.SetElementIds(ids);

				//using (Transaction t = new Transaction(doc, "test"))
				//{
				//	if (t.Start() == TransactionStatus.Started)
				//	{
				//		foreach (ElementId id in ids)
				//		{
				//			JoinGeometryUtils.UnjoinGeometry(doc, elem, doc.GetElement(id));
				//		}
				//	}
				//	t.Commit();
				//}
			}


			return Result.Succeeded;
		}
	}
}
