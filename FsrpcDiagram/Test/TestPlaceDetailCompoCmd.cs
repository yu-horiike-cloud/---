#region Namespaces
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
#endregion

namespace FsrpcDiagram.Test
{
	[Transaction(TransactionMode.Manual)]
	class TestPlaceDetailCompoCmd : IExternalCommand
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



			string start = DateTime.Now.ToLongTimeString();
			CreateSectionViews(doc);
			string end = DateTime.Now.ToLongTimeString();

			TaskDialog.Show("debug", string.Format("start\t:{0}\r\nend\t:{1}", start, end));	

			return Result.Succeeded;
		}

		bool CreateSectionViews(Document doc)
		{

			// 構造柱すべて取得
			List<FamilyInstance> columnList = Utilities.GetConvertTargetColumnList(doc);

			using (TransactionGroup tg = new TransactionGroup(doc, "test"))
			{
				tg.Start();

				// 詳細項目ファミリ取得
				FamilySymbol barSymbol = GetMainBarFamilySymbol(doc);
				if (barSymbol == null)
				{
					tg.RollBack();
					return false;
				}


				// 立面図ファミリタイプ取得
				ViewFamilyType sectionViewType = Utilities.GetViewFamilySectionType(doc);
				if(sectionViewType == null)
				{
					tg.RollBack();
					return false;					
				}

				int size = columnList.Count;
				int cnt = 0;
				using (Transaction t = new Transaction(doc, "test"))
				{
					if (!barSymbol.IsActive)
					{
						t.Start();
						barSymbol.Activate();
						t.Commit();
					}
				

					foreach (FamilyInstance column in columnList)
					{
						Utilities.SetStatusText(string.Format("{0}/{1}柱主筋計画図作成中", ++cnt, size));
						t.Start();
						try
						{
							// 構造柱の真ん中で立面図作成
							BoundingBoxXYZ sectionBox = CreateSectionBoxParallelToColumn(column);
							ViewSection view = ViewSection.CreateSection(doc, sectionViewType.Id, sectionBox);

							view.Name = string.Format("柱主筋計画図_{0}", column.Id.ToString());


							// 詳細項目カテゴリフファミリを構造柱に配置
							// とりあえず10本ずつくらい
							double interval = UnitUtils.ConvertToInternalUnits(50, UnitTypeId.Millimeters);

							LocationPoint locPt = column.Location as LocationPoint;

							double y = locPt.Point.Y - 5 * interval;

							XYZ min = column.get_BoundingBox(null).Min;
							XYZ max = column.get_BoundingBox(null).Max;

							for (int i = 0; i < 10; i++)
							{
								XYZ pt = new XYZ(locPt.Point.X, y+ i * interval, min.Z);
								FamilyInstance bar = doc.Create.NewFamilyInstance(pt, barSymbol, view);
								bar.LookupParameter("height").Set(max.Z - min.Z);
							}
						}
						catch(Exception e)
						{
							TaskDialog.Show("debug", e.Message);

							t.RollBack();
							continue;
						}
						t.Commit();

					}
				}

				tg.Assimilate();

			}


			return true;
		}


		FamilySymbol GetMainBarFamilySymbol(Document doc)
		{
			FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, "詳細項目_主筋", "詳細項目_主筋");
			if (symbol == null)
			{
				symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath("詳細項目_主筋"), "詳細項目_主筋");
			}
			return symbol;
		}

		BoundingBoxXYZ CreateSectionBoxParallelToColumn(FamilyInstance column)
		{

			LocationPoint locP = column.Location as LocationPoint;

			BoundingBoxXYZ columnBox = column.get_BoundingBox(null);

			double minZ = columnBox.Min.Z;
			double maxZ = columnBox.Max.Z;

			double width = UnitUtils.ConvertToInternalUnits(1500, UnitTypeId.Millimeters);

			double offset = 0.1 * width;

			XYZ min = new XYZ(-width, minZ - offset, -offset);
			XYZ max = new XYZ(width, maxZ + offset,  0);

			XYZ dir = XYZ.BasisY;

			Transform t = Transform.Identity;
			t.Origin = locP.Point;
			t.BasisX = XYZ.BasisY;
			t.BasisY = XYZ.BasisZ;
			t.BasisZ = XYZ.BasisY.CrossProduct(XYZ.BasisZ);

			BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();

			sectionBox.Transform = t;
			sectionBox.Min = min;
			sectionBox.Max = max;

			sectionBox.set_MinEnabled(0, true);
			sectionBox.set_MinEnabled(1, true);
			sectionBox.set_MinEnabled(2, true);

			sectionBox.set_MaxEnabled(0, true);
			sectionBox.set_MaxEnabled(1, true);
			sectionBox.set_MaxEnabled(2, true);

			sectionBox.Enabled = true;

			return sectionBox;
		}

	}
}
