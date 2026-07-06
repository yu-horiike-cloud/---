using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.FramingElevationView
{
	class DimensionTopBottom
	{
		double _top;
		public double Top { get { return _top; } }

		double _bottom;
		public double Bottom { get { return _bottom; } }

		public DimensionTopBottom(double top, double bottom)
		{
			_top = top;
			_bottom = bottom;
		}

		public bool IsSame(DimensionTopBottom compare)
		{
			return compare.IsSame(_top, _bottom);
		}

		bool IsSame(double top, double bottom)
		{
			return
				Utilities.IsNearlyEqual(_top, top) &&
				Utilities.IsNearlyEqual(_bottom, bottom);
		}
	}

	class ColumnDimensions
	{
		bool _bXAxis;
		List<Grid> _gridList;
		List<Level> _levels;
		DimensionType _dimensionType;

		double _interval;
		double _dimensionPos;


		FamilySymbol _floorOffsetAnno;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ColumnDimensions(bool bXAxis, List<Grid> gridList,  List<Level> levels, DimensionType dimensionType, int scale, FamilySymbol floorOffsetAnno)
		{
			_bXAxis = bXAxis;
			_gridList = gridList;
			_levels = levels;
			_dimensionType = dimensionType;
			_interval = scale * Const.FRAMINGLEVATION_DIMENSION_INTERVAL;
			_dimensionPos = scale * Const.FRAMINGLEVATION_DIMENSION_POS;

			_floorOffsetAnno = floorOffsetAnno;

		}

		public bool Create(ViewSection view, Dictionary<Level, List<FamilyInstance>> columnMap, int startIndex, int lastIndex)
		{
			Document doc = view.Document;

			List<MarkSettingModel> markSettingList = App.thisApp.FsrpcConstructionData.GetMarkSettingList(doc);

			Dictionary<Level, List<FamilyInstance>> data = FilterRange(columnMap, startIndex, lastIndex, view);					   			 
			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CREATE_DIMENSION))
			{
				try
				{
					if (t.Start() == TransactionStatus.Started)
					{						
						foreach(KeyValuePair<Level, List<FamilyInstance>> item in data)
						{			
							List<DimensionTopBottom> columnHeightList = new List<DimensionTopBottom>();
							List<DimensionTopBottom> spaceHeightList = new List<DimensionTopBottom>();
							List<DimensionTopBottom> girderHeightList = new List<DimensionTopBottom>();
							List<DimensionTopBottom> floorHeightList = new List<DimensionTopBottom>();
							List<double> floorOffsetList = new List<double>();

							foreach (FamilyInstance column in item.Value)
							{
								GeomUtilities.GetTopBottomFaceForReference(column, view, out PlanarFace top, out PlanarFace bottom);
                                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                                MarkSettingModel markSetting = markSettingList.Find(x => x.Mark == column.Symbol.Name);
								double topLevelElevation = ColumnUtilities.GetTopLevel(column).Elevation;
								double baseLevelElevation = ColumnUtilities.GetBaseLevel(column).Elevation;
								double topOffset = ColumnUtilities.GetTopLevelOffset(column);
								double baseOffset = ColumnUtilities.GetBaseLevelOffset(column);

								BoundingBoxXYZ box = column.get_BoundingBox(view);

								DimensionTopBottom columnHeight = new DimensionTopBottom(topLevelElevation + topOffset, baseLevelElevation + baseOffset);

								// ⑦構造柱寸法 ////////////////////////////////////////////////////////
								// 1つ前に作成したものと同じか？
								if (columnHeightList.Count == 0 ||
									!columnHeightList.Last().IsSame(columnHeight))
								{
									// ⑦寸法作成
									ReferenceArray refArray = CreateReferenceArray(new Reference[] {bottom.Reference, top.Reference });
									Line line = CreateDimensionLine(box, columnHeight, _dimensionPos + _interval*3);

									Dimension dimension = doc.Create.NewDimension(view, line, refArray);
									if (dimension.GetTypeId() != _dimensionType.Id)
										dimension.ChangeTypeId(_dimensionType.Id);

									columnHeightList.Add(columnHeight);
								}							

								ColumnConvertModel convertModel = App.thisApp.FsrpcColumnData.GetColumnData(column.Document, column);
								Element diaphragm = doc.GetElement(new ElementId(convertModel.DiaphragmModel.DiaphragmId));

								// 分割柱　下層柱なら⑧⑨は飛ばす
								string pcName = column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString();
								if (pcName.EndsWith(Const.PCNAME_LOWER_COLUMN) == false)
								{
									DimensionTopBottom spaceHeight = new DimensionTopBottom(topLevelElevation + topOffset + markSetting.SpaceHeightInternalUnits + markSetting.BottomBandPlateHeightInternalUnits, topLevelElevation + topOffset);

									// ⑧下部バンドプレート高さ+逃げ高さ寸法 ////////////////////////////////////////
									// 1つ前に作成したものと同じか？
									if (spaceHeightList.Count == 0 ||
										!spaceHeightList.Last().IsSame(spaceHeight))
									{
										// ⑧寸法作成
										ReferenceArray refArray = CreateReferenceArray(new Reference[] { top.Reference, Utilities.GetReferenceByName(diaphragm as FamilyInstance, Const.DIAPHRAGM_REF_STIFFENER_BOTTOM) });
										Line line = CreateDimensionLine(box, spaceHeight, _dimensionPos + _interval * 2);

										Dimension dimension = doc.Create.NewDimension(view, line, refArray);
										if (dimension.GetTypeId() != _dimensionType.Id)
											dimension.ChangeTypeId(_dimensionType.Id);

										spaceHeightList.Add(spaceHeight);
									}

									// ⑨梁成寸法 /////////////////////////////////////////////////////////////////
									DimensionTopBottom girderHeight = new DimensionTopBottom(topLevelElevation + DiaphragmUtilities.GetStiffenerTopOffsetFromRefLevel(diaphragm), topLevelElevation + DiaphragmUtilities.GetStiffenerBottomOffsetFromRefLevel(diaphragm));
									// 1つ前に作成したものと同じか？
									if (girderHeightList.Count == 0 ||
										!girderHeightList.Last().IsSame(girderHeight))
									{
										// ⑨寸法作成
										ReferenceArray refArray = CreateReferenceArray(
											new Reference[] {
											Utilities.GetReferenceByName(diaphragm as FamilyInstance, Const.DIAPHRAGM_REF_STIFFENER_BOTTOM),
											Utilities.GetReferenceByName(diaphragm as FamilyInstance, Const.DIAPHRAGM_REF_STIFFENER_TOP)
											});
										Line line = CreateDimensionLine(box, girderHeight, _dimensionPos + _interval);

										Dimension dimension = doc.Create.NewDimension(view, line, refArray);
										if (dimension.GetTypeId() != _dimensionType.Id)
											dimension.ChangeTypeId(_dimensionType.Id);

										girderHeightList.Add(girderHeight);
									}
								}

								// ⑪スラブ厚 下端を決定した要素が床 分割柱の上層なら飛ばす
								if(pcName.EndsWith(Const.PCNAME_UPPER_COLUMN) == false
                                    && convertModel.BaseModel.BaseElemType == ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR)
								{
									DimensionTopBottom floorHeight = new DimensionTopBottom(baseLevelElevation + convertModel.BaseModel.Offset, baseLevelElevation + convertModel.BaseModel.BottomOffset);

									// 1つ前に作成したものと同じか？
									if(floorHeightList.Count == 0 ||
										!floorHeightList.Last().IsSame(floorHeight))
									{
										Element floor = doc.GetElement(new ElementId(convertModel.BaseModel.BaseElementId));
										//GeomUtilities.GetTopBottomFaceForReference(floor, view, out PlanarFace floorTop, out PlanarFace floorBottom);

										XYZ columnPos = (column.Location as LocationPoint).Point;
										ColumnConvertModel convetModel = App.thisApp.FsrpcColumnData.GetColumnData(doc, column);
											
										double baseElemTopZ = baseLevelElevation + convertModel.BaseModel.Offset;
										double baseElemBottomZ = baseLevelElevation + convertModel.BaseModel.BottomOffset;
										// 詳細線分を作る
										Reference floorTop = Utilities.CreateDetailLineReference(columnPos, baseElemTopZ, view);
										Reference floorBottom = Utilities.CreateDetailLineReference(columnPos, baseElemBottomZ, view);

										// ⑪寸法作成
										ReferenceArray refArray = CreateReferenceArray(new Reference[] { floorBottom, floorTop });
										Line line = CreateDimensionLine(box, floorHeight, _dimensionPos);


										Dimension dimension = doc.Create.NewDimension(view, line, refArray);
										if (dimension.GetTypeId() != _dimensionType.Id)
											dimension.ChangeTypeId(_dimensionType.Id);

										floorHeightList.Add(floorHeight);
									}

									// ⑩レベル高さからのスラブ上端差分
									if(floorOffsetList.Count == 0 ||
										floorOffsetList.Last() != convertModel.BaseModel.Offset)
									{
										FamilyInstance anno = doc.Create.NewFamilyInstance(new XYZ(box.Min.X, box.Min.Y, box.Min.Z + _interval), _floorOffsetAnno, view);
										string strOffset = (convertModel.BaseModel.Offset == 0 ? Properties.Resources.STR_PLUSMINUS : "" ) +
											UnitUtils.ConvertFromInternalUnits(convertModel.BaseModel.Offset, UnitTypeId.Millimeters).ToString("N0");									
										anno.LookupParameter(Const.ANNO_PARAM_FLOOROFFSET).Set(strOffset);

										floorOffsetList.Add(convertModel.BaseModel.Offset);
									}

								}
							}
						}
					}
					t.Commit();
				}
				catch (Exception e)
				{
					Utilities.ShowExceptionMessage(e.Message);
					return false;
				}
			}

			return true;
		}

		ReferenceArray CreateReferenceArray(Reference[] refs)
		{
			ReferenceArray refArray = new ReferenceArray();

			foreach (Reference reference in refs)
				refArray.Append(reference);

			return refArray;
		}

		Line CreateDimensionLine(BoundingBoxXYZ box, DimensionTopBottom dimensionHeight, double interval)
		{
			//BoundingBoxXYZ box = column.get_BoundingBox(view);

			return Line.CreateBound(
				new XYZ(
					(_bXAxis ? box.Min.X - interval : box.Min.X),
					box.Min.Y - interval,
					dimensionHeight.Bottom),
				new XYZ(
					(_bXAxis ? box.Min.X - interval : box.Min.X),
					box.Min.Y - interval,
					dimensionHeight.Top));
		}

		/// <summary>
		/// 分割した位置の通芯でフィルタ
		/// </summary>
		/// <param name="columnMap"></param>
		/// <param name="startIndex"></param>
		/// <param name="lastIndex"></param>
		/// <returns></returns>
		Dictionary<Level, List<FamilyInstance>> FilterRange(Dictionary<Level,  List<FamilyInstance>> columnMap, int startIndex, int lastIndex, View view)
		{
			Dictionary<Level, List<FamilyInstance>> filtered = new Dictionary<Level, List<FamilyInstance>>();

			foreach(KeyValuePair<Level, List<FamilyInstance>> item in columnMap)
			{

				List<FamilyInstance> filteredList = new List<FamilyInstance>();
				filteredList.AddRange(item.Value.FindAll(x => Utilities.IsElementVisibleInView(view, x)));
				//for(int i = startIndex; i <= lastIndex; i++)
				//{
				//	filteredList.AddRange(item.Value.FindAll(x => Utilities.IsColumnOnGrid(x, _gridList[i].Name)));
				//}
				filtered.Add(item.Key, filteredList);
			}

			return filtered;
		}
	
	}
}
