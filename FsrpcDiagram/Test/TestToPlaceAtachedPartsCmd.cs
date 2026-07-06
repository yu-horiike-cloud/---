using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using FsrpcDiagram.Utils;
using FsrpcDiagram.Utils.SelectionFilter;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.Test
{

	[Transaction(TransactionMode.Manual)]
	class TestToPlaceAtachedPartsCmd : IExternalCommand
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
			Element elem = Utilities.GetSelectObject(uidoc, doc, "柱選択", new StructuralColumnSelectionFilter());
			if (elem == null)
				return Result.Cancelled;

			List<PlanarFace> faces = GeomUtilities.GetPlanarFaces(elem, true);
			if (faces == null)
				return Result.Cancelled;

			PlanarFace top = faces.Find(x => Utilities.IsNearlyEqual(x.FaceNormal, XYZ.BasisZ));
			if (top == null)
				return Result.Cancelled;


#if true
			FamilySymbol symbol = Utils.Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_ElectricalEquipment, "F電気機器_避雷導体用絶縁電線", "F電気機器_避雷導体用絶縁電線");

			Level baseLevel = doc.GetElement(elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId()) as Level;

			using (Transaction t = new Transaction(doc, "避雷導体用電線配置テスト"))
			{
				t.Start();

				if (!symbol.IsActive)
					symbol.Activate();

				BoundingBoxUV box = top.GetBoundingBox();
				UV centerUV = (box.Max + box.Min) / 2;

				double z = (doc.GetElement(elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId()) as Level).Elevation;

				//UV uv = new UV(box.Min.U + UnitUtils.ConvertToInternalUnits(200, DisplayUnitType.DUT_MILLIMETERS), box.Min.V + UnitUtils.ConvertToInternalUnits(400, DisplayUnitType.DUT_MILLIMETERS));

				XYZ center = top.Evaluate(centerUV);
				XYZ location = new XYZ(
					center.X + UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters),
					center.Y + UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters),
					0);

				XYZ normal = top.ComputeNormal(centerUV);
				XYZ refDir = normal.CrossProduct(XYZ.BasisZ);

				// 配置の時点では2面に向いている
				//FamilyInstance instance = doc.Create.NewFamilyInstance(location, symbol, StructuralType.NonStructural);
				FamilyInstance instance = doc.Create.NewFamilyInstance(location, symbol, baseLevel, StructuralType.NonStructural);

				// 3面に向ける
				Line line = Line.CreateBound(location, new XYZ(location.X, location.Y, location.Z+10));
				instance.Location.Rotate(line, Math.PI / 2);
				

				t.Commit();
			}

#else
			FamilySymbol symbol = Utils.Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_GenericModel, "F一般モデル_インサート_JLY-M16", "鉄骨梁BPL用インサート");

			using (Transaction t = new Transaction(doc, "インサート配置テスト"))
			{
				t.Start();

				if (!symbol.IsActive)
					symbol.Activate();

				BoundingBoxUV box = top.GetBoundingBox();
				UV centerUV = (box.Max + box.Min) / 2;

				//UV uv = new UV(box.Min.U + UnitUtils.ConvertToInternalUnits(200, DisplayUnitType.DUT_MILLIMETERS), box.Min.V + UnitUtils.ConvertToInternalUnits(400, DisplayUnitType.DUT_MILLIMETERS));

				XYZ center = top.Evaluate(centerUV);
				XYZ location = new XYZ(
					center.X + UnitUtils.ConvertToInternalUnits(200, UnitTypeId.Millimeters),
					center.Y + UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters),
					center.Z);

				XYZ normal = top.ComputeNormal(centerUV);
				XYZ refDir = normal.CrossProduct(XYZ.BasisZ);

				doc.Create.NewFamilyInstance(top, location, refDir, symbol);
				
				t.Commit();
			}
#endif

			return Result.Succeeded;
		}
	}
		
}
