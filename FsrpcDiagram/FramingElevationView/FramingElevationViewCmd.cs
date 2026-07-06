#region
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.Models;
using FsrpcDiagram.Setting;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
#endregion

namespace FsrpcDiagram.FramingElevationView
{

    /// <summary>
    /// 軸組図作成コマンド
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    class FramingElevationViewCmd : IExternalCommand
    {
        ProgressManager _progress;

        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            if (Utilities.IsParentDocument(doc) == false)
                return Result.Cancelled;

            // モデル変換済みか確認
            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (opFlag == null || opFlag.Convert == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_CONVERT_FALSE);
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

			// 軸組図作成済みか
			List<View> oldViewList = GetOldViewList(doc);
			if(oldViewList.Count > 0)
			{
				if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_DELETE_FRAMINGELEATION) != WINDLG.TaskDialogResult.Ok)
					return Result.Cancelled;

				// 削除対象のビューがアクティブビューか
				if (oldViewList.FindIndex(x => doc.ActiveView.Id.IntegerValue == x.Id.IntegerValue) >= 0)
				{
					Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_DELETE_ACTIVEVIEW);
					return Result.Cancelled;
				}
			}

            _progress = new ProgressManager(OPERATIONTYPE.FRAMINGELEVATION);
            _progress.Execute();

            // 時間取得
            DateTime startTime = DateTime.Now;
            bool bRet = CreateFramingElevationView(doc, oldViewList, opFlag);
            DateTime endTime = DateTime.Now;

            _progress.CloseProcess();

#if DEBUG
            TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif

            if (bRet)
            {
                // 正常終了
                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_FRAMINGELEVATION_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information);
            }

            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);

            return Result.Succeeded;
        }

		List<View> GetOldViewList(Document doc)
		{
			List<View> oldViewList = new List<View>();

			List<View> viewSectionList = Utilities.GetViewList(doc, typeof(ViewSection)).FindAll(x => x.Name.Contains(Const.FRAMINGELEVATION_VIEWTEMPLATENAME) && !x.IsTemplate);
			if (viewSectionList.Count > 0)
				oldViewList.AddRange(viewSectionList);

			List<View> viewSheetList = Utilities.GetViewList(doc, typeof(ViewSheet)).FindAll(x => x.Name.Contains(Const.FRAMINGELEVATION_VIEWTEMPLATENAME) && !x.IsTemplate);
			if (viewSheetList.Count > 0)
				oldViewList.AddRange(viewSheetList);

			return oldViewList;
		}

		/// <summary>
		/// 軸組図ビュー作成
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="viewTemplateName"></param>
		/// <returns></returns>
		bool CreateFramingElevationView(Document doc, List<View> oldViewList, OperationFlagModel opFlag)
        {
            // 設定情報取得
            if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SETTING))
                return false;
            if (!CheckViewSettingModel(
                doc,
                out FamilySymbol columnMarkTagType,
                out FamilySymbol framingTagType,
                out double viewLocation,
                out double viewDepth,
                out DimensionType dimensionType,
                out int scale))
            {
				_progress.CloseProcess();
                // 設定ミス
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ELEVATION_SETTING);
                return false;
            }

            // 要素取得
            if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.ELEMENT))
                return false;

            // 高さ情報取得
            List<Level> levels = Utilities.GetLevelList(doc);

            // 通り芯取得
            List<Grid> gridListX = Utilities.GetGridList(doc, true, true);
            List<Grid> gridListY = Utilities.GetGridList(doc, false, true);

            // 変換対象柱を通芯・レベル単位で取得
            Dictionary<Grid, Dictionary<Level, List<FamilyInstance>>> columnMap = Utilities.GetConvertTargetColumnListByLevelByGrid(doc, gridListX, gridListY, levels);
			if(columnMap.Values.Count == 0)
			{
				_progress.CloseProcess();
				// 対象柱が存在しない
				Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_TARGETCOLUMN_NOTEXIST);
				return false;

			}

            double maxZ = levels.Last().Elevation;

            // 立面図ビューファミリタイプ
            ViewFamilyType viewFamilyType = Utilities.GetViewFamilySectionType(doc);

            // X軸沿いの軸組図のY幅取得
            double minY = Math.Min(gridListX.Min(x => (x.Curve as Line).GetEndPoint(0).Y), gridListX.Min(x => (x.Curve as Line).GetEndPoint(1).Y)) - Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
            double maxY = Math.Max(gridListX.Min(x => (x.Curve as Line).GetEndPoint(0).Y), gridListX.Max(x => (x.Curve as Line).GetEndPoint(1).Y)) + Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;

            // Y軸沿いの軸組図のX幅取得
            double minX = Math.Min(gridListY.Min(x => (x.Curve as Line).GetEndPoint(0).X), gridListY.Min(x => (x.Curve as Line).GetEndPoint(1).X)) - Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
            double maxX = Math.Max(gridListY.Max(x => (x.Curve as Line).GetEndPoint(0).X), gridListY.Max(x => (x.Curve as Line).GetEndPoint(1).X)) + Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;

            Dictionary<Grid, List<ViewSection>> viewXDic = new Dictionary<Grid, List<ViewSection>>();
            Dictionary<Grid, List<ViewSection>> viewYDic = new Dictionary<Grid, List<ViewSection>>();

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_FRAMINGELEVATIONVVIEW))
            {
                tg.Start();

                try
                {
					// 前回ビュー・シート削除
					if(oldViewList.Count > 0)
					{
						if(!DeleteOldViewAndSheetList(doc, oldViewList))
						{
							tg.RollBack();
							return false;
						}
					}


                    // ビューテンプレート取得
                    if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.VIEWTEMPLATE))
                    {
                        tg.RollBack();
                        return false;
                    }
                    ViewSection viewTemplate = GetViewTemplate(doc);
					if(viewTemplate == null)
					{
						_progress.CloseProcess();
						Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_VIEWTEMPLATE_NOTEXIST);
						tg.RollBack();
						return false;
					}

                    // 柱タグファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.COLUMNTAGFAMILY))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol columnTagType = GetColumnTagFamilySymbol(doc);

                    // 図面枠ファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.TITLEBLOCK))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol titleBlock = GetElevationTitleBlockFamilySymbol(doc);

                    // 床オフセットファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SETTING, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SIZE, (int)FRAMINGELEVATION_SUBTYPE_SETTING_TYPE.SLABOFFSETTAGFAMILY))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol floorOffsetAnno = GetFloorOffsetAnnoFamilySymbol(doc);

                    if (columnTagType == null || titleBlock == null || floorOffsetAnno == null)
                    {
                        tg.RollBack();
						_progress.CloseProcess();
						Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ELEVATIONFAMILY_MISSING);
                        return false;
                    }

                    Dictionary<Grid, List<FamilyInstance>> girderMap = Utilities.GetConvertTargetGirderListByGrid(doc, gridListX, gridListY);

                    Dictionary<ElementId, List<Element>> floorMap = Utilities.GetFloorListByLevel(doc);

                    int gridNum = gridListX.Count + gridListY.Count;
                    int cnt = 0;

                    // X軸沿い用の階高寸法ref作成
                    double minZ = Math.Min(levels.First().Elevation, GetLowestBaseElementBottomOffset(doc, columnMap));
                    foreach (Grid grid in gridListX)
                    {
                        if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.VIEW, gridNum, ++cnt))
                        {
                            tg.RollBack();
                            return false;
                        }
                        if (!CreateViewSection(doc, viewFamilyType.Id, viewTemplate.Id, grid, columnMap[grid], columnTagType, columnMarkTagType, girderMap[grid], framingTagType, true, minX, maxX, minY, maxY, minZ, maxZ, viewLocation, viewDepth, out ViewSection viewSection))
                        {
                            tg.RollBack();
                            return false;
                        }
                        viewXDic.Add(grid, new List<ViewSection>() { viewSection });

//#if DEBUG
//						break;
//#endif
					}

                    foreach (Grid grid in gridListY)
                    {

                        if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.VIEW, gridNum, ++cnt))
                        {
                            tg.RollBack();
                            return false;
                        }
                        if (!CreateViewSection(doc, viewFamilyType.Id, viewTemplate.Id, grid, columnMap[grid], columnTagType, columnMarkTagType, girderMap[grid], framingTagType, false, minX, maxX, minY, maxY, minZ, maxZ, viewLocation, viewDepth, out ViewSection viewSection))
                        {
                            tg.RollBack();
                            return false;
                        }
                        viewYDic.Add(grid, new List<ViewSection>() { viewSection });
//#if DEBUG
//						break;
//#endif
					}

					// ビューポートタイプ取得
					ElementType viewportType = Utilities.GetViewportTypeWithTitle(doc);

                    // シート作成
                    int size = 1, sheetNo = 0;
                    if (!CreateSheet(
                        doc,
                        ref viewXDic,
                        titleBlock,
                        viewTemplate,
                        dimensionType,
                        viewportType,
                        scale,
                        ref size,
                        ref sheetNo,
                        gridListY,
                        levels,
                        true,
                        out List<int> divIndexListX,
                        gridNum,
                        0))
                    {
                        tg.RollBack();
                        return false;
                    }

                    // シート作成
                    if (!CreateSheet(
                        doc,
                        ref viewYDic,
                        titleBlock,
                        viewTemplate,
                        dimensionType,
                        viewportType,
                        scale,
                        ref size,
                        ref sheetNo,
                        gridListX,
                        levels,
                        false,
                        out List<int> divIndexListY,
                        gridNum,
                        gridListX.Count))
                    {
                        tg.RollBack();
                        return false;
                    }

					// 作成されたビュー数
					int viewNum = viewXDic.Select(x => x.Value.Count).Sum() + viewYDic.Select(x => x.Value.Count).Sum();
					int viewCnt = 0;

					// 構造柱の寸法作成
					ColumnDimensions columnDimensionsX = new ColumnDimensions(true, gridListY, levels, dimensionType, viewTemplate.Scale, floorOffsetAnno);
					foreach (KeyValuePair<Grid, List<ViewSection>> item in viewXDic)
					{
						int startIndex = 0;
						for (int i = 0; i < item.Value.Count; i++)
						{
							if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.COLUMNDIMENSION, viewNum, ++viewCnt))
							{
								tg.RollBack();
								return false;
							}

							int lastIndex = divIndexListX.Count <= i ? gridListY.Count - 1 : divIndexListX[i];
							if (!columnDimensionsX.Create(item.Value[i], columnMap[item.Key], startIndex, lastIndex))
							{
								tg.RollBack();
								return false;
							}
							startIndex = lastIndex;
						}
					}

					ColumnDimensions columnDiensionsY = new ColumnDimensions(false, gridListX, levels, dimensionType, viewTemplate.Scale, floorOffsetAnno);
					foreach (KeyValuePair<Grid, List<ViewSection>> item in viewYDic)
					{
						int startIndex = 0;
						for (int i = 0; i < item.Value.Count; i++)
						{
							if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.COLUMNDIMENSION, viewNum, ++viewCnt))
							{
								tg.RollBack();
								return false;
							}

							int lastIndex = divIndexListY.Count <= i ? gridListX.Count - 1 : divIndexListY[i];
							if (!columnDimensionsX.Create(item.Value[i], columnMap[item.Key], startIndex, lastIndex))
							{
								tg.RollBack();
								return false;
							}
							startIndex = lastIndex;
						}
					}

					opFlag.FramingElevation = true;
                    App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);
                }
                catch (Exception e)
                {
                    tg.RollBack();

                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }

                tg.Assimilate();
            }
            return true;
        }


		/// <summary>
		/// 前回作成ビュー・シート削除
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="oldKeyPlanList"></param>
		/// <returns></returns>
		bool DeleteOldViewAndSheetList(Document doc, List<View> oldViewList)
		{
			List<ElementId> delIds = (from View view in oldViewList select view.Id).ToList();

			using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_DELETE_FRAMINGELEVATIONVIEW))
			{
				t.Start();

				try
				{
					doc.Delete(delIds);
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

		/// <summary>
		/// モデル変換で下端を決定した要素の下端オフセットで一番低いもの取得
		/// <returns></returns>
		double GetLowestBaseElementBottomOffset(Document doc, Dictionary<Grid, Dictionary<Level, List<FamilyInstance>>> columnMap)
        {
            double elevation = 0;
            double minOffset = 0;
            bool bFirst = true;
            foreach (KeyValuePair<Grid, Dictionary<Level, List<FamilyInstance>>> eachGrid in columnMap)
            {
                foreach (KeyValuePair<Level, List<FamilyInstance>> eachLevel in eachGrid.Value)
                {
                    if (bFirst)
                    {
                        elevation = eachLevel.Key.Elevation;
                        minOffset = eachLevel.Value.Min(x => App.thisApp.FsrpcColumnData.GetColumnData(doc, x).BaseModel.BottomOffset);
                        bFirst = false;
                    }
                    else
                        minOffset = Math.Min(minOffset, eachLevel.Value.Min(x => App.thisApp.FsrpcColumnData.GetColumnData(doc, x).BaseModel.BottomOffset));

                    // 最初のレベルのみ確認
                    break;
                }
            }

            return elevation + minOffset;
        }

        /// <summary>
        /// ビュー生成
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="viewTypeId"></param>
        /// <param name="viewTemplateId"></param>
        /// <param name="grid"></param>
        /// <param name="gridList"></param>
        /// <param name="bXAxis"></param>
        /// <param name="minX"></param>
        /// <param name="maxX"></param>
        /// <param name="minY"></param>
        /// <param name="maxY"></param>
        /// <param name="minZ"></param>
        /// <param name="maxZ"></param>
        /// <param name="location"></param>
        /// <param name="depth"></param>
        /// <param name="viewSection"></param>
        /// <returns></returns>
        bool CreateViewSection(
            Document doc,
            ElementId viewTypeId,
            ElementId viewTemplateId,
            Grid grid,
            Dictionary<Level, List<FamilyInstance>> columnMap,
            ElementType columnTag,
			ElementType columnMarkTag,
            List<FamilyInstance> girderList,
            ElementType framingTag,
            bool bXAxis,
            double minX,
            double maxX,
            double minY,
            double maxY,
            double minZ,
            double maxZ,
            double location,
            double depth,
            out ViewSection viewSection)
        {
            viewSection = null;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_FRAMINGELEVATIONVVIEW))
            {
                try
                {
                    if (t.Start() == TransactionStatus.Started)
                    {
                        // 既にビューがあったら削除
                        string name = string.Format(Const.FRAMINGELEVATION_VIEWNAME_FMT, grid.Name);
                        Element currentView = Utilities.GetViewByName(doc, name);
                        if (currentView != null)
                            doc.Delete(currentView.Id);

                        BoundingBoxXYZ sectionBox = bXAxis ?
                            CreateSectionBoxForXAxisView(minX, maxX, minZ, maxZ, (grid.Curve as Line).GetEndPoint(0).Y - location, depth) :
                            CreateSectionBoxForYAxisView(minY, maxY, minZ, maxZ, (grid.Curve as Line).GetEndPoint(0).X + location, depth);

                        viewSection = ViewSection.CreateSection(doc, viewTypeId, sectionBox);
                        viewSection.Name = name;
                        viewSection.ViewTemplateId = viewTemplateId;

                        // ビューをトリミング
                        viewSection.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION).Set(1);
                        viewSection.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE).Set(0);

                        //260226
                        //下側のレベル名を非表示にする
                        List<Level> levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();

                        List<ElementId> hideIds = new List<ElementId>();

                        foreach (Level level in levels) {
                            ElementId lev = level.get_Parameter(BuiltInParameter.ELEM_TYPE_PARAM).AsElementId();
                            LevelType levelType = doc.GetElement(lev) as LevelType;
                            if (levelType.Name.Contains("下")) {
                                hideIds.Add(level.Id);
                            }
                        }

                        viewSection.HideElements(hideIds);


                        // 構造柱タグ生成
#if !DEBUG
						foreach (KeyValuePair<Level, List<FamilyInstance>> columnOnLevel in columnMap)
						{
							foreach (FamilyInstance column in columnOnLevel.Value)
							{
								Reference reference = new Reference(column);
								XYZ center = GetCenter(viewSection, column);
								IndependentTag.Create(doc, columnTag.Id, viewSection.Id, reference, false, TagOrientation.Horizontal, center);
								if (!_progress.UpdateCurrentNumber())
									return false;

								BoundingBoxXYZ columnBox = column.get_BoundingBox(viewSection);
								IndependentTag tag = IndependentTag.Create(doc, columnMarkTag.Id, viewSection.Id, reference, false, TagOrientation.Horizontal, center);
								BoundingBoxXYZ box = tag.get_BoundingBox(viewSection);
								ElementTransformUtils.MoveElement(doc, tag.Id,
									new XYZ(
										bXAxis ? -(box.Min.X - columnBox.Min.X)-UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters)*viewSection.Scale : 0,
										bXAxis ? 0 : -(box.Min.Y - columnBox.Min.Y)- UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters) * viewSection.Scale,
										0));


								if (!_progress.UpdateCurrentNumber())
									return false;
							}
						}

						// 構造フレームタグ生成
						foreach (FamilyInstance girder in girderList)
						{
							XYZ pos = GetAbovePosisiton(viewSection, girder);
							if (bXAxis && (pos.X < minX || pos.X > maxX) ||
								!bXAxis && (pos.Y < minY || pos.Y > maxY))
								continue;

							IndependentTag tag = IndependentTag.Create(doc, framingTag.Id, viewSection.Id, new Reference(girder), false, TagOrientation.Horizontal, pos);

							if (!_progress.UpdateCurrentNumber())
								return false;
						}
#endif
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

        /// <summary>
        /// ビュー断面ボックス作成　X軸沿い
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="gridListY"></param>
        /// <param name="minZ"></param>
        /// <param name="maxZ"></param>
        /// <returns></returns>
        BoundingBoxXYZ CreateSectionBoxForXAxisView(double minX, double maxX, double minZ, double maxZ, double location, double depth/*, bool bUpdate*/)
        {
            BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
			Transform transform;
			
			sectionBox.Min = new XYZ(
				-maxX,
				minZ,
				location
				);

			sectionBox.Max = new XYZ(
				- minX,
				maxZ,
				location + depth
				);

			transform = Transform.Identity;
			transform.Origin = new XYZ(
				0,
				0,
				0
				);
			
            transform.BasisX = -XYZ.BasisX;
            transform.BasisY = XYZ.BasisZ;
            transform.BasisZ = transform.BasisX.CrossProduct(XYZ.BasisZ);
            sectionBox.Transform = transform;

            sectionBox.set_MinEnabled(0, true);
            sectionBox.set_MinEnabled(1, true);
            sectionBox.set_MinEnabled(2, true);

            sectionBox.set_MaxEnabled(0, true);
            sectionBox.set_MaxEnabled(1, true);
            sectionBox.set_MaxEnabled(2, true);

            sectionBox.Enabled = true;
            return sectionBox;
        }

        /// <summary>
        /// ビュー断面ボックス作成　Y軸沿い
        /// </summary>
        /// <param name="grid"></param>
        /// <param name="gridListX"></param>
        /// <param name="minZ"></param>
        /// <param name="maxZ"></param>
        /// <returns></returns>
        BoundingBoxXYZ CreateSectionBoxForYAxisView(double minY, double maxY, double minZ, double maxZ, double location, double depth/*, BoundingBoxXYZ preBox*/)
        {
            BoundingBoxXYZ sectionBox = new BoundingBoxXYZ();
			Transform transform;

			sectionBox.Min = new XYZ(
				-maxY,
				minZ,
				-location
				);

			sectionBox.Max = new XYZ(
				-minY,
				maxZ,
				-location + depth
				);

			transform = Transform.Identity;
			transform.Origin = new XYZ(
				0,
				0,
				0
				);
			
            transform.BasisX = -XYZ.BasisY;
            transform.BasisY = XYZ.BasisZ;
            transform.BasisZ = transform.BasisX.CrossProduct(XYZ.BasisZ);
            sectionBox.Transform = transform;

            sectionBox.set_MinEnabled(0, true);
            sectionBox.set_MinEnabled(1, true);
            sectionBox.set_MinEnabled(2, true);

            sectionBox.set_MaxEnabled(0, true);
            sectionBox.set_MaxEnabled(1, true);
            sectionBox.set_MaxEnabled(2, true);

            sectionBox.Enabled = true;
            return sectionBox;
        }

		BoundingBoxXYZ UpdateSectionBox(double minX, double maxX, BoundingBoxXYZ preBox, bool bXAxis)
		{
			if (bXAxis)
			{ 
				XYZ origin = preBox.Transform.Origin;

				preBox.Min = new XYZ(minX - origin.X, preBox.Min.Y, preBox.Min.Z);
				preBox.Max = new XYZ(maxX - origin.X, preBox.Max.Y, preBox.Max.Z);
				//Transform transform = new Transform(preBox.Transform);
			}
			else
			{
				XYZ origin = preBox.Transform.Origin;

				preBox.Min = new XYZ(minX - origin.Y, preBox.Min.Y, preBox.Min.Z);
				preBox.Max = new XYZ(maxX - origin.Y, preBox.Max.Y, preBox.Max.Z);
			}


			//transform.Origin = new XYZ(0, preBox.Transform.Origin.Y, preBox.Transform.Origin.Z);
			//preBox.Transform = transform;

			return preBox;
		}


		/// <summary>
		/// シート生成
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="viewXDic"></param>
		/// <param name="viewYDic"></param>
		/// <param name="titleBlock"></param>
		/// <param name="viewTemplate"></param>
		/// <returns></returns>
		bool CreateSheet(
            Document doc,
            ref Dictionary<Grid, List<ViewSection>> viewDic,
            FamilySymbol titleBlock,
            ViewSection viewTemplate,
            DimensionType dimensionType,
            ElementType viewportType,
            int scale,
            ref int size,
            ref int sheetNo,
            List<Grid> gridList,
            List<Level> levels,
            bool bXAxis,
            out List<int> divIndexList,
            int viewNum,
            int startNo)
        {
            divIndexList = new List<int>();
            bool bFirst = true;
            LevelDimensions levelDimensions = null;
            GridDimensions gridDimensions = null;
            int cnt = startNo;
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_FRAMINGELEVATIONVVIEW))
            {
                try
                {
                    if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SHEET, viewNum, ++cnt))
                        return false;

                    Dictionary<Grid, List<ViewSection>>.Enumerator enumerator = viewDic.GetEnumerator();
                    enumerator.MoveNext();

                    bool bFinish = false;
                    while (true)
                    {
                        sheetNo++;

                        // シート作成
                        t.Start();
                        ViewSheet sheet = ViewSheet.Create(doc, titleBlock.Id);
                        t.Commit();

                        // 1つ目のビュー貼り付け
                        if (!PlaceViewport(doc, enumerator.Current.Value.First(), sheet, Const.GetFramingElevationViewSheetPosition(1, size), viewportType, out Viewport viewport, null))
                            return false;

                        // X軸沿いで縮尺と1シートのビュー数決定
                        if (bFirst && bXAxis)
                        {
                            if (!SetScale(doc, scale, viewTemplate, enumerator.Current.Value.First()))
                                return false;

                            // 1シートのビュー数決定
                            size = GetViewNumPerSheet(enumerator.Current.Value.First().Outline);

                            t.Start();
                            // 図面枠の縮尺表示設定
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_SCALESTRING).Set(string.Format(Const.TITLEBLOCK_VAL_SCALEFMT, viewTemplate.Scale));
                            t.Commit();

                            // ビューポートのタイトル位置がおかしくなるので作り直し
                            if (!PlaceViewport(doc, enumerator.Current.Value.First(), sheet, Const.GetFramingElevationViewSheetPosition(1, size), viewportType, out viewport, viewport.Id))
                                return false;
                        }
                        if (bFirst)
                        {
                            // 階高寸法材料
                            levelDimensions = new LevelDimensions(bXAxis, levels, Const.DIMENSION_INTERVAL * viewTemplate.Scale, dimensionType, enumerator.Current.Value.First());
                        }

                        if (bFirst)
                        {
                            // X,Yの最初のシートで、分割する必要があるかを確認する

                            // 一旦レベル間寸法作成→削除
                            if (!levelDimensions.Create(enumerator.Current.Value.First(), out Dimension dimensionAll, out Dimension dimensionEach))
                                return false;

                            divIndexList = GetDivideViewPosition(doc, enumerator.Current.Value.First(), gridList, bXAxis);
                            bFirst = false;

                            t.Start();
                            doc.Delete(new List<ElementId>() { dimensionAll.Id, dimensionEach.Id });
                            t.Commit();

                        }
                        // ビュー分割する必要あり
                        if (divIndexList.Count > 0)
                        {
                            // その分だけビューコピー
                            foreach (int divIndex in divIndexList)
                            {
                                t.Start();
                                ElementId id = enumerator.Current.Value.First().Duplicate(ViewDuplicateOption.WithDetailing);
                                t.Commit();
                                enumerator.Current.Value.Add(doc.GetElement(id) as ViewSection);
                            }

                            int startIndex = 0;
                            int divIndexIndex = 0;
                            // ビューのセクションと名称を更新
                            foreach (ViewSection view in enumerator.Current.Value)
                            {
                                if (!UpdateCropBox(
                                    doc,
                                    view,
                                    enumerator.Current.Key,
                                    gridList[startIndex],
                                    (divIndexIndex >= divIndexList.Count ? gridList.Last() : gridList[divIndexList[divIndexIndex]]),
                                    bXAxis,
                                    true))
                                    return false;

                                startIndex = divIndexIndex >= divIndexList.Count ? gridList.Count - 1 : divIndexList[divIndexIndex];
                                divIndexIndex++;
                            }
                        }

                        {
                            int startIndex = 0;
                            int divIndexIndex = 0;

                            gridDimensions = new GridDimensions(bXAxis, gridList, dimensionType, Const.DIMENSION_INTERVAL * viewTemplate.Scale);
                            foreach (ViewSection view in enumerator.Current.Value)
                            {
                                // 通芯間寸法作成
                                if (!gridDimensions.Create(view, startIndex, (divIndexIndex >= divIndexList.Count ? gridList.Count - 1 : divIndexList[divIndexIndex])))
                                    return false;

								// 階高寸法作成
								if (!levelDimensions.Create(view))
									return false;

								startIndex = divIndexIndex >= divIndexList.Count ? gridList.Count - 1 : divIndexList[divIndexIndex];
                                divIndexIndex++;
                            }
                        }

                        if (enumerator.Current.Value.Count == 1)
                        {
                            // ビュー分割しない場合
                            // →1シートにsize分Gridビュー表示
                            string gridName = enumerator.Current.Key.Name;      // シート名称

                            for (int i = 1; i < size; i++)
                            {
                                if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SHEET, viewNum, cnt++))
                                    return false;

                                if (!enumerator.MoveNext())
                                {
                                    bFinish = true;
                                    break;
                                }

                                // 階高寸法作成
                                if (!levelDimensions.Create(enumerator.Current.Value.First()))
                                    return false;

                                // 通芯間寸法作成
                                if (!gridDimensions.Create(enumerator.Current.Value.First(), 0, gridList.Count - 1))
                                    return false;

                                gridName += "," + enumerator.Current.Key.Name;

                                // 2つ目以降のビュー貼り付け
                                if (!PlaceViewport(doc, enumerator.Current.Value.First(), sheet, Const.GetFramingElevationViewSheetPosition(i + 1, size), viewportType, out Viewport viewport2, null))
                                    return false;
                            }
                            t.Start();
                            sheet.Name = string.Format(Const.FRAMINGELEVATION_SHEETNAME_FMT, sheetNo, gridName);
                            sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.FRAMINGELEVATION_SHEETNO_FMT, sheetNo));
                            sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.FRAMINGELEVATION_SHEET_PURPOSE);
                            t.Commit();
                        }
                        else if (enumerator.Current.Value.Count <= size)
                        {
                            // 1シートのサイズ以下で分割する
                            // →1シートに1Grid　分割分ビュー表示
                            for (int i = 0; i < enumerator.Current.Value.Count; i++)
                            {
                                if (!PlaceViewport(doc, enumerator.Current.Value[i], sheet, Const.GetFramingElevationViewSheetPosition(i + 1, size), viewportType, out Viewport viewport2, i == 0 ? viewport.Id : null))
                                    return false;
                            }

                            t.Start();
                            sheet.Name = string.Format(Const.FRAMINGELEVATION_SHEETNAME_FMT, sheetNo, enumerator.Current.Key.Name);
                            sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.FRAMINGELEVATION_SHEETNO_FMT, sheetNo));
                            sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.FRAMINGELEVATION_SHEET_PURPOSE);
                            t.Commit();
                        }
                        else
                        {
                            // 分割分>size
                            // 複数シートに1Gridのビュー　size分/1シートに表示
                            // 一つ目のビューの位置再調整
                            int i = 0;
                            // 次のシート作成
                            int startIndex = 0;
                            while (i < enumerator.Current.Value.Count)
                            {
                                if (i != 0)
                                {
                                    sheetNo++;
                                    t.Start();
                                    sheet = ViewSheet.Create(doc, titleBlock.Id);
                                    t.Commit();
                                }

                                for (int j = 0; j < size; j++)
                                {
                                    if (!PlaceViewport(doc, enumerator.Current.Value[i], sheet, Const.GetFramingElevationViewSheetPosition(j + 1, size), viewportType, out Viewport viewport2, i == 0 ? viewport.Id : null))
                                        return false;
                                    i++;
                                    if (i >= enumerator.Current.Value.Count)
                                        break;
                                }

                                t.Start();
                                sheet.Name = string.Format(
                                    Const.FRAMINGELEVATION_SHEETNAME_BETWEEN_FMT,
                                    sheetNo,
                                    enumerator.Current.Key.Name,
                                    gridList[startIndex].Name,
                                    i > divIndexList.Count ? gridList.Last().Name : gridList[divIndexList[i - 1]].Name);
                                sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.FRAMINGELEVATION_SHEETNO_FMT, sheetNo));
                                sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.FRAMINGELEVATION_SHEET_PURPOSE);
                                t.Commit();

                                startIndex = i > divIndexList.Count ? gridList.Count - 1 : divIndexList[i - 1];
                            }
                        }

                        if (!_progress.UpdateCurrentNumber((int)FRAMINGELEVATION_SUBTYPE.SHEET, viewNum, cnt++))
                            return false;
                        if (bFinish || !enumerator.MoveNext())
                        {
                            bFinish = true;
                            break;
                        }

                        //// 階高寸法作成
                        //if (!levelDimensions.Create(enumerator.Current.Value.First()))
                        //	return false;

                        // 通芯間寸法作成
                        if (!gridDimensions.Create(enumerator.Current.Value.First(), 0, gridList.Count - 1))
                            return false;
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// ビューポート配置して左揃え
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="sheet"></param>
        /// <param name="pos"></param>
        /// <param name="viewportType"></param>
        /// <param name="viewport"></param>
        /// <param name="existId"></param>
        /// <returns></returns>
        bool PlaceViewport(Document doc, ViewSection view, ViewSheet sheet, XYZ pos, ElementType viewportType, out Viewport viewport, ElementId existId)
        {
            viewport = null;
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_PLACE_VIEWPORT))
            {
                try
                {
                    if (existId != null)
                    {
                        t.Start();
                        doc.Delete(existId);
                        t.Commit();
                    }

                    // このシートに既にビューポートが存在する場合、左揃えにする
                    List<ElementId> viewportIds = sheet.GetAllViewports().ToList();

                    t.Start();
                    viewport = Viewport.Create(doc, sheet.Id, view.Id, pos);
                    if (viewportType != null && viewport.GetTypeId() != viewportType.Id)
                        viewport.ChangeTypeId(viewportType.Id);
                    t.Commit();

                    if (viewportIds.Count > 0)
                    {
                        XYZ otherViewportMinPos = (doc.GetElement(viewportIds.First()) as Viewport).GetBoxOutline().MinimumPoint;
                        XYZ move = new XYZ(otherViewportMinPos.X - viewport.GetBoxOutline().MinimumPoint.X, 0, 0);

                        t.Start();
                        ElementTransformUtils.MoveElement(doc, viewport.Id, move);
                        t.Commit();
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }

#region ビュー表示範囲の調整関連
        /// <summary>
        /// 縮尺決定
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="scale"></param>
        /// <param name="viewTemplate"></param>
        /// <param name="view"></param>
        /// <returns></returns>
        bool SetScale(Document doc, int scale, ViewSection viewTemplate, View view)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_FIND_SCALE))
            {
                try
                {
                    if (scale > 0)
                    {
                        t.Start();
                        viewTemplate.Scale = scale;
                        t.Commit();
                    }
                    else
                    {
                        // 最初のシートでサイズ確認
                        for (int j = 0; j < Const.FRAMINGELEVATION_SCALE_TYPE.Length; j++)
                        {
                            t.Start();
                            viewTemplate.Scale = Const.FRAMINGELEVATION_SCALE_TYPE[j];
                            t.Commit();
                            if (IsViewInsideOfTitleBlock(view.Outline))
                                break;
                        }
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// ビューが図面枠に収まるか
        /// </summary>
        /// <param name="viewSize"></param>
        /// <returns></returns>
        bool IsViewInsideOfTitleBlock(BoundingBoxUV viewSize)
        {
            double viewXSize = viewSize.Max.U - viewSize.Min.U + (Const.DIMENSION_INTERVAL * 2);
            double sheetXSize = Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Max.X - Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Min.X;
            if (viewXSize > sheetXSize)
                return false;

            double viewYSize = viewSize.Max.V - viewSize.Min.V + (Const.DIMENSION_INTERVAL * 2);
            double sheetYSize = Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Max.Y - Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Min.Y;
            if (viewYSize > sheetYSize)
                return false;

            return true;
        }

        /// <summary>
        /// 1シートにいくつビューを貼り付けるか決定
        /// </summary>
        /// <param name="viewSize"></param>
        /// <returns></returns>
        int GetViewNumPerSheet(BoundingBoxUV viewSize)
        {
            int size = 1;

            double viewYSize = viewSize.Max.V - viewSize.Min.V + (Const.DIMENSION_INTERVAL * 2);
            double sheetYSize = Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Max.Y - Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Min.Y;

            // いくつ貼り付けられるか確認
            while (true)
            {
                double viewYTemp = viewYSize * (size + 1) + Const.FRAMINGELEVATION_VIEWHEIGHT_INTERVAL * size;
                if (viewYTemp > sheetYSize)
                    break;
                size += 1;
            }
            return size;
        }

        /// <summary>
        /// 1ビューを分割する通芯位置取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="gridList"></param>
        /// <param name="bXAxis"></param>
        /// <returns></returns>
        List<int> GetDivideViewPosition(Document doc, ViewSection view, List<Grid> gridList, bool bXAxis)
        {
            List<int> dividePos = new List<int>();

            BoundingBoxUV viewSize = view.Outline;
            double viewXSize = viewSize.Max.U - viewSize.Min.U;
            double sheetXSize = Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Max.X - Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Min.X;
            if (viewXSize < sheetXSize)
                return dividePos;       // 分割不要

            int divIndex = 0;
            int startIndex = 0;
            while (divIndex != gridList.Count - 1)
            {
                divIndex = GetDivideViewPosition(doc, view, gridList, startIndex, bXAxis);
                if (divIndex == gridList.Count - 1)
                    break;

                dividePos.Add(divIndex);
                startIndex = divIndex;
            }

            return dividePos;
        }

        /// <summary>
        /// 1ビューを分割する通り芯位置取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="gridList"></param>
        /// <param name="startIndex"></param>
        /// <param name="bXAxis"></param>
        /// <returns></returns>
        int GetDivideViewPosition(Document doc, ViewSection view, List<Grid> gridList, int startIndex, bool bXAxis)
        {
            int divIndex = gridList.Count - 1;

            double sheetXSize = Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Max.X - Const.FRAMINGELEVATION_TITLEBLOCK_BOX.Min.X;

            // 現在のセクションボックス
            BoundingBoxXYZ box = view.get_BoundingBox(null);

            using (TransactionGroup tmpTg = new TransactionGroup(doc, Properties.Resources.TRANS_FIND_VIEWDIVPOS))
            {
                tmpTg.Start();
                while (divIndex > startIndex + 1)
                {
                    UpdateCropBox(doc, view, null, gridList[startIndex], gridList[divIndex], bXAxis);
                    BoundingBoxUV viewSize = view.Outline;
                    double viewXSize = viewSize.Max.U - viewSize.Min.U;

                    if (viewXSize < sheetXSize)
                        return divIndex;
                    divIndex--;
                }
                tmpTg.RollBack();       // 元に戻す
            }
            return divIndex;
        }

        /// <summary>
        /// ビュー表示範囲を更新
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="grid"></param>
        /// <param name="startGrid"></param>
        /// <param name="lastGrid"></param>
        /// <param name="bXAxis"></param>
        /// <param name="bUpdate"></param>
        /// <returns></returns>
        bool UpdateCropBox(Document doc, ViewSection view, Grid grid, Grid startGrid, Grid lastGrid, bool bXAxis, bool bUpdate = false)
        {
            // 現在のセクションボックス
            //BoundingBoxXYZ box = view.get_BoundingBox(null);

            double minX, maxX;
            if (bXAxis)
            {
                minX = (startGrid.Curve as Line).GetEndPoint(0).X - Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
                maxX = (lastGrid.Curve as Line).GetEndPoint(0).X + Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
            }
            else
            {
                minX = (startGrid.Curve as Line).GetEndPoint(0).Y - Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
                maxX = (lastGrid.Curve as Line).GetEndPoint(0).Y + Const.FRAMINGELEVATION_VIEWWIDTH_ADJUST;
            }
			
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CHANGE_VIEWSECTIONBOX))
            {
                try
                {
                    t.Start();

					// 分割位置でセクションボックス再作成
					view.CropBox = UpdateSectionBox(minX, maxX, view.CropBox, bXAxis);
					

                    if (bUpdate)
                    {
                        view.Name = string.Format(
                            Const.FRAMINGELEVATION_VIEWNAME_BETWEEN_FMT, grid.Name, startGrid.Name, lastGrid.Name);

						// 梁符号範囲外のものを削除
						List<Element> framingTags = Utilities.GetElementListOnView(doc, view, BuiltInCategory.OST_StructuralFramingTags);
						List<ElementId> delIds = new List<ElementId>();
						foreach (IndependentTag framingTag in framingTags)
						{
							XYZ pos = framingTag.TagHeadPosition;
							if (minX > pos.X || maxX < pos.X)
								delIds.Add(framingTag.Id);
						}
						if (delIds.Count > 0)
							doc.Delete(delIds);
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

#endregion


        XYZ GetCenter(View view, FamilyInstance instance)
        {
            BoundingBoxXYZ box = instance.get_BoundingBox(view);

            return new XYZ(
                    box.Min.X + box.Max.X == 0 ? 0 : (box.Min.X + box.Max.X) / 2,
                    box.Min.Y + box.Max.Y == 0 ? 0 : (box.Min.Y + box.Max.Y) / 2,
                    box.Min.Z + box.Max.Z == 0 ? 0 : (box.Min.Z + box.Max.Z) / 2);
        }

        XYZ GetAbovePosisiton(View view, FamilyInstance instance)
        {
            BoundingBoxXYZ box = instance.get_BoundingBox(view);

            return new XYZ(
                    box.Min.X + box.Max.X == 0 ? 0 : (box.Min.X + box.Max.X) / 2,
                    box.Min.Y + box.Max.Y == 0 ? 0 : (box.Min.Y + box.Max.Y) / 2,
                    box.Max.Z + (box.Max.Z - box.Min.Z) / 2);
        }

		XYZ GetLeftEndPosition(View view, FamilyInstance instance)
		{
			BoundingBoxXYZ box = instance.get_BoundingBox(view);

			return new XYZ(
					box.Min.X,
					box.Min.Y,
					box.Max.Z + (box.Max.Z - box.Min.Z) / 2);
		}

		/// <summary>
		/// 設定情報を取得→軸組図設定情報が有効か確認
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="columnTagType"></param>
		/// <param name="framingTagType"></param>
		/// <param name="viewLocation"></param>
		/// <param name="viewDepth"></param>
		/// <returns></returns>
		bool CheckViewSettingModel(
            Document doc,
            out FamilySymbol columnMarkTagType, 
            out FamilySymbol framingTagType,
            out double viewLocation,
            out double viewDepth,
            out DimensionType dimensionType,
            out int scale)
        {
			columnMarkTagType = null;
            framingTagType = null;
            viewLocation = 0;
            viewDepth = 0;
            dimensionType = null;
            scale = 0;

            SettingFileXml xml = new SettingFileXml();
            if (!xml.LoadSetting(out SettingModel setting))
                return false;

            viewLocation = UnitUtils.ConvertToInternalUnits(setting.EleViewSetting.ViewLocation, UnitTypeId.Millimeters);
            viewDepth = UnitUtils.ConvertToInternalUnits(setting.EleViewSetting.ViewDepth, UnitTypeId.Millimeters);

            string[] columnTagName = setting.EleViewSetting.ColumnMarkTag.Split(':');
            if (columnTagName.Length != 2)
                return false;

			columnMarkTagType = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_StructuralColumnTags, columnTagName[0], columnTagName[1]);
			if (columnMarkTagType == null)
				return false;

			string[] framingtagName = setting.EleViewSetting.FramingMarkTag.Split(':');
            if (framingtagName.Length != 2)
                return false;
            framingTagType = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_StructuralFramingTags, framingtagName[0], framingtagName[1]);
            if (framingTagType == null)
                return false;

            dimensionType = Utilities.GetLinearDimensionType(doc, setting.EleViewSetting.ViewSetting.DimensionName);
            if (dimensionType == null)
                return false;

            if (setting.EleViewSetting.ScaleType == EleViewSettingModel.SCALE_TYPE.USER)
            {
                scale = setting.EleViewSetting.Scale;
            }

            return true;
        }

        /// <summary>
        /// 図面枠ファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        FamilySymbol GetElevationTitleBlockFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_TitleBlocks, Const.FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME, Const.FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME), Const.FRAMINGELEVATION_TITLEBLOCK_FAMILYNAME);
            }
            return symbol;
        }

        /// <summary>
        /// ビューテンプレート取得
        /// プロジェクトになかったらコピー
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        ViewSection GetViewTemplate(Document doc)
        {
            ViewSection view = Utilities.GetViewSectionTemplate(doc, Const.FRAMINGELEVATION_VIEWTEMPLATENAME);
            if (view == null)
            {
                view = Utilities.CopyViewSectionTemplate(doc, Const.FRAMINGELEVATION_VIEWTEMPLATENAME);
            }
            return view;
        }

        /// <summary>
        /// 柱タグファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        FamilySymbol GetColumnTagFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_StructuralColumnTags, Const.FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME, Const.FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME), Const.FRAMINGELEVATION_COLUMN_TAG_FAMILYNAME);
            }
            return symbol;
        }

        /// <summary>
        /// 床オフセット注釈ファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        FamilySymbol GetFloorOffsetAnnoFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_GenericAnnotation, Const.FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME, Const.FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME), Const.FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME);
            }
            return symbol;
        }


    }
}
