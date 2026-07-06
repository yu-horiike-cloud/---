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
	class TestToFindConnectedFloor : IExternalCommand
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
			Element elem = Utils.Utilities.GetSelectObject(uidoc, doc, "構造柱選択", new StructuralColumnSelectionFilter());
			if (elem == null)
				return Result.Cancelled;


			//List<ElementId> ids = JoinGeometryUtils.GetJoinedElements(doc, elem).ToList();

			List<ElementId> ids = GetConnectedFloorList(doc, elem);
			if(ids.Count > 0)
			{

				Selection sel = uidoc.Selection;
				sel.SetElementIds(ids);

			}



			return Result.Succeeded;
			
		}

		List<ElementId> GetConnectedFloorList(Document doc, Element column)
		{
			LocationPoint location = column.Location as LocationPoint;

			ElementId topId = column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId();
			ElementId baseId = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();

			BoundingBoxXYZ box = column.get_BoundingBox(null);
			XYZ[] points = new XYZ[]
			{
				new XYZ(box.Min.X, box.Min.Y, 0),
				new XYZ(box.Min.X, box.Max.Y, 0),
				new XYZ(box.Max.X, box.Min.Y, 0),
				new XYZ(box.Max.X, box.Max.Y, 0),
			};

			FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType();

			return (from Floor elem in collector
					where (elem.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId() == topId || elem.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId() == baseId) &&
					IsContainInsidePlane(elem.get_BoundingBox(null), points)
					select elem.Id).ToList();

		}

		bool IsContainInsidePlane(BoundingBoxXYZ floorBox, XYZ[] points)
		{
			return
				IsContainInsidePlane(floorBox, points[0]) ||
				IsContainInsidePlane(floorBox, points[1]) ||
				IsContainInsidePlane(floorBox, points[2]) ||
				IsContainInsidePlane(floorBox, points[3]);
		}


		bool IsContainInsidePlane(BoundingBoxXYZ floorBox, XYZ pos)
		{
			return
			(floorBox.Min.X /*- UnitUtils.ConvertToInternalUnits(10, DisplayUnitType.DUT_MILLIMETERS)*/) <= pos.X &&
			(floorBox.Max.X /*+ UnitUtils.ConvertToInternalUnits(10, DisplayUnitType.DUT_MILLIMETERS)*/) >= pos.X &&
			(floorBox.Min.Y /*- UnitUtils.ConvertToInternalUnits(10, DisplayUnitType.DUT_MILLIMETERS)*/) <= pos.Y &&
			(floorBox.Max.Y /*+ UnitUtils.ConvertToInternalUnits(10, DisplayUnitType.DUT_MILLIMETERS)*/) >= pos.Y;
		}


	}
}
