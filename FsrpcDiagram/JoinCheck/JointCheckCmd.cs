#region ライブラリ参照
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;

using System;
using System.Collections.Generic;
using System.Linq;

using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
#endregion

namespace FsrpcDiagram.JointCheck
{
    [Transaction(TransactionMode.Manual)]
    class JointCheckCmd : IExternalCommand
    {
        ProgressManager _progress;

        public Result Execute(
        ExternalCommandData commandData,
        ref string message,
        ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document doc = uidoc.Document;

            if (!Utilities.IsParentDocument(doc))
                return Result.Cancelled;


            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (opFlag == null || opFlag.KeyPlan == false)
            {
                // キープラン作成前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_KEYPLAN_FALSE);
                return Result.Cancelled;
            }
            else if (opFlag.Convert)
            {
                // モデル変換済み
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_CONVERT_TRUE);

                // モデル変換済みのため、柱脚高さ確認パネル表示のみ
                App.thisApp.ShowJointCheckPane(uiapp);
                App.thisApp.SetJointCheckPanel(doc);
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            // 分割柱設定で小さいものをチェック
            List<ElementId> ids = ColumnUtilities.CheckSplitColumnError(doc);

            if (ids != null)
            {
                uidoc.Selection.SetElementIds(ids);
                return Result.Cancelled;
            }
            // 時間取得
            DateTime startTime = DateTime.Now;

            FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;

            ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);
            if (projectSetting == null)
            {
                // デフォルト情報生成
                projectSetting = new ProjectSettingModel(doc);
            }
            else
            {
                // 足りない符号がないか
                projectSetting.AddMarkSettingListIfNotExist(doc);
            }

            // 設定画面表示
            ModelConvertSettingDlg modelConvertSettingDlg = new ModelConvertSettingDlg(projectSetting);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(modelConvertSettingDlg);
            x.Owner = Utils.Utilities.GetMainWindowHandle();
            modelConvertSettingDlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;

            if (modelConvertSettingDlg.ShowDialog() == true)
            {
                // 柱脚高さ確認開始
                _progress = new ProgressManager(OPERATIONTYPE.JOINCHECKCOLUMN);
                _progress.Execute();
                bool bRet = JoinCheckColumn(doc, projectSetting, opFlag);
                _progress.CloseProcess();
                App.thisApp.ShowJointCheckPane(uiapp);
                App.thisApp.SetJointCheckPanel(doc);

                DateTime endTime = DateTime.Now;
#if DEBUG
                TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif

                if (bRet)
                {
                    // 正常終了
                    Utilities.ShowMessage(
                        Properties.Resources.MSG_TITLE_INFO,
                        Properties.Resources.MSG_JOINCHECK_FINISH,
                        WINDLG.TaskDialogStandardButtons.Ok,
                        WINDLG.TaskDialogStandardIcon.Information);
                }
                Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
            }

            return Result.Succeeded;
        }

        bool JoinCheckColumn(Document doc, ProjectSettingModel projectSetting, OperationFlagModel opFlag)
        {
            int cnt = 0;
            int max_cnt = 6;

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            // 梁天端フロア用のレベルタイプ取得
            LevelType levelType = GetBeamTopLevelType(doc);
            if (levelType == null)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_CONVERT_LEVELTYPE_MISSING);
                return false;
            }

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByTopLevel(doc);

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            List<FamilyInstance> girderAllList = Utilities.GetConvertTargetGirderList(doc);

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            Dictionary<ElementId, List<Element>> floorMap = Utilities.GetFloorListByLevel(doc);

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            List<FamilyInstance> fGirderList = Utilities.GetFoundationGirderList(doc);

            // ステータス表示
            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_GETTARGETELEMENT, ++cnt, max_cnt));
            if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.GETTARGETELEMENT, max_cnt, cnt))
            {
                return false;
            }

            List<Level> levelList = Utilities.GetLevelList(doc, false);

            List<LevelJointModel> levelJointList = new List<LevelJointModel>();

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_JOINCHECK_MODEL))
            {
                if (tg.Start() == TransactionStatus.Started)
                {
                    // プロジェクト設定
                    App.thisApp.FsrpcConstructionData.SetProjectSetting(doc, projectSetting);

                    // 共有パラメータ設定
                    SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
                    sharedParameterManager.SetConvertModelParam();
                    // 情報保存
                    FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;

                    List<ColumnGirderJointModel> preJointList = null;

                    int columnSize = columnMap.Values.Sum(x => x.Count);
                    double minTopBandPlate = 0;
                    double elevation = 0;
                    cnt = 0;

                    foreach (KeyValuePair<Level, List<FamilyInstance>> item in columnMap)
                    {
                        List<Element> topLevelFloorList = floorMap[item.Key.Id];

                        // 該当フロアを参照レベルとする大梁リスト取得
                        List<FamilyInstance> girderList = girderAllList.FindAll(x => x.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId() == item.Key.Id);

                        bool IsJointModelList = GetJointModelList(item.Value,
                                                                  girderList,
                                                                  floorMap,
                                                                  topLevelFloorList,
                                                                  fGirderList,
                                                                  projectSetting,
                                                                  out List<ColumnGirderJointModel> jointList);

                        // 結合情報作成					
                        if (!IsJointModelList)
                        {
                            tg.RollBack();
                            return false;
                        }

                        if (jointList.Count != 0)
                        {
                            // 梁天端フロア作成
                            string levelName = string.Format(Const.BEAMTOP_LEVEL_NAMEFMT, item.Key.Name);
                            Level topLevel = levelList.FindAll(x => x.Name.Equals(levelName)).FirstOrDefault();
                            minTopBandPlate = jointList.Min(x => x.MarkSettingModel.TopBandPlateHeightInternalUnits);

                            if (topLevel == null)
                            {
                                topLevel = CreateBeamTopLevel(doc, levelType, item.Key, minTopBandPlate);
                            }
                            else
                            {
                                elevation = item.Key.Elevation - minTopBandPlate;

                                if (topLevel.Elevation != elevation)
                                {
                                    UpdateBeamTopLevel(doc, ref topLevel, elevation);
                                }
                            }

                            levelJointList.Add(new LevelJointModel(item.Key, topLevel, jointList));

                            foreach (ColumnGirderJointModel jointModel in jointList)
                            {
                                // ステータス表示
                                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_JOINCHECK_COLUMN, ++cnt, columnSize));
                                if (!_progress.UpdateCurrentNumber((int)JOINCHECKMODEL_SUBTYPE.JOINCHECK, columnSize, cnt))
                                {
                                    tg.RollBack();
                                    return false;
                                }

                                if (jointModel.BaseElementId != null)
                                {
                                    jointModel.ColumnBelowId = jointModel.BaseElementId;
                                }

                                ColumnGirderJointModel preJointModel = null;

                                // 現在決定中のOffsetより下のダイヤフラムの方が高くないか
                                if (preJointList != null)
                                {
                                    preJointModel = GetJointModelBelow(jointModel.Column, preJointList);
                                }

                                if (preJointModel != null)
                                {
                                    CheckAndUpdateBelow(doc, fsrpcColumnData, jointModel, preJointModel);
                                }

                                ColumnConvertModel convertModel = new ColumnConvertModel(jointModel, doc);
                                fsrpcColumnData.SetColumnData(doc, jointModel.Column, convertModel);
                            }

                            preJointList = jointList;
                        }
                    }
                }
                tg.Assimilate();
            }

            opFlag.JoinCheck = true;
            App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);
            App.thisApp._levelDataList[doc.PathName] = levelJointList;
            return true;
        }

        /// <summary>
        /// 梁天端レベルタイプを取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        LevelType GetBeamTopLevelType(Document doc)
        {
            try
            {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Levels).OfClass(typeof(LevelType));

                return (from LevelType levelType in collector
                        where levelType.Name == Const.BEAMTOP_LEVEL_TYPE
                        select levelType).First();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 梁天端レベル作成
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="levelType"></param>
        /// <param name="level"></param>
        /// <param name="diff"></param>
        /// <returns>作成した梁天端レベル</returns>
        Level CreateBeamTopLevel(Document doc, LevelType levelType, Level level, double diff)
        {
            if (diff == 0)
                return null;

            Level topLevel = null;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CREATE_BEAMTOPLEVEL))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    ICollection<ElementId> ids = ElementTransformUtils.CopyElement(doc, level.Id, new XYZ(0, 0, -diff));
                    topLevel = doc.GetElement(ids.First()) as Level;

                    topLevel.Elevation = level.Elevation - diff;

                    topLevel.Name = string.Format(Const.BEAMTOP_LEVEL_NAMEFMT, level.Name);
                    topLevel.ChangeTypeId(levelType.Id);
                }
                t.Commit();
            }

            return topLevel;
        }

        /// <summary>
        /// 梁天端レベルを更新
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="topLevel"></param>
        /// <param name="elevation"></param>
        void UpdateBeamTopLevel(Document doc, ref Level topLevel, double elevation)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_UPDATE_BEAMTOPLEVEL))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    topLevel.Elevation = elevation;
                }
                t.Commit();
            }
        }

        /// <summary>
        /// 1階層下の柱の情報があるか
        /// </summary>
        /// <param name="column"></param>
        /// <param name="preJointModel"></param>
        /// <returns>1階層下の柱の情報</returns>
        ColumnGirderJointModel GetJointModelBelow(FamilyInstance column, List<ColumnGirderJointModel> preJointModel)
        {
            if (preJointModel == null)
                return null;

            string gridPos = ColumnUtilities.GetLocationMark(column);

            return preJointModel.Find(x => ColumnUtilities.GetLocationMark(x.Column) == gridPos);

        }

        /// <summary>
        /// 柱-梁結合情報リスト作成
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="girderList"></param>
        /// <param name="floorMap"></param>
        /// <param name="topLevelFloorList"></param>
        /// <param name="fGirderList"></param>
        /// <param name="projectSetting"></param>
        /// <param name="jointList"></param>
        /// <returns>作成結果</returns>
        bool GetJointModelList(List<FamilyInstance> columnList,
                               List<FamilyInstance> girderList,
                               Dictionary<ElementId, List<Element>> floorMap,
                               List<Element> topLevelFloorList,
                               List<FamilyInstance> fGirderList,
                               ProjectSettingModel projectSetting,
                               out List<ColumnGirderJointModel> jointList)
        {
            LogUtility log = new LogUtility(FileManager.GetInstallFolderPath(),
                                            string.Format(LogUtility.FILENAME_FORMAT,
                                            nameof(FsrpcDiagram),
                                            DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT)),
                                            LogUtility.DAYS_LIMIT);

            jointList = new List<ColumnGirderJointModel>();
#if DEBUG
            // デバッグしたい構造柱IDをここに更新
            /*
            List<int> debugCols = new List<int>()
            {
                5712831,5712835,5712839,5712847,5712851,5712855,5712863,5712866,5712868,5712926,5712930,5712934,5713035,5713037,5713039
            };
            //*/
#endif
            foreach (FamilyInstance column in columnList)
            {
                int id = column.Id.IntegerValue;
#if DEBUG
                /*
                if (debugCols.Contains(id) == false)
                    continue;
                //*/
#endif
                BoundingBoxXYZ box = column.get_BoundingBox(null);

                // 四隅の点取得
                List<XYZ> points = new List<XYZ>
                {
                    new XYZ(box.Min.X, box.Min.Y, 0),
                    new XYZ(box.Min.X, box.Max.Y, 0),
                    new XYZ(box.Max.X, box.Min.Y, 0),
                    new XYZ(box.Max.X, box.Max.Y, 0)
                };

                ElementId baseLevelId = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();

                // 上下で接続する床検索
                List<Element> baseFloorList = floorMap[baseLevelId].FindAll(x => GeomUtilities.IsPointInsideOfBoundingBox(points, x.get_BoundingBox(null), true, UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters)));

                List<Element> topFloorList = topLevelFloorList.FindAll(x => GeomUtilities.IsPointInsideOfBoundingBox(points, x.get_BoundingBox(null), true, UnitUtils.ConvertToInternalUnits(10, UnitTypeId.Millimeters)));

                // 接続する梁検索

                // 250831
                // 柱と梁は接していれば接続判定する
                List<FamilyInstance> jointGirderAtEnd0 = girderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBoxAtJointCheck(x,
                                                                     (x.Location as LocationCurve).Curve.GetEndPoint(0),
                                                                     box,
                                                                     UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters),
                                                                     x.get_Parameter(x.get_Parameter(BuiltInParameter.YZ_JUSTIFICATION).AsInteger() == 0 ? BuiltInParameter.Z_OFFSET_VALUE : BuiltInParameter.START_Z_OFFSET_VALUE).AsDouble()));

                List<FamilyInstance> jointGirderAtEnd1 = girderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBoxAtJointCheck(x,
                                                                     (x.Location as LocationCurve).Curve.GetEndPoint(1),
                                                                     box,
                                                                     UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters),
                                                                     x.get_Parameter(x.get_Parameter(BuiltInParameter.YZ_JUSTIFICATION).AsInteger() == 0 ?　BuiltInParameter.Z_OFFSET_VALUE : BuiltInParameter.END_Z_OFFSET_VALUE).AsDouble()));

                // 接続する基礎梁検索
                List<FamilyInstance> jointFGirderAtEnd0 = fGirderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBoxAtJointCheck(x,
                                                                     (x.Location as LocationCurve).Curve.GetEndPoint(0),
                                                                     box,
                                                                     UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters)));

                List<FamilyInstance> jointFGirderAtEnd1 = fGirderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBoxAtJointCheck(x,
                                                                     (x.Location as LocationCurve).Curve.GetEndPoint(1),
                                                                     box,
                                                                     UnitUtils.ConvertToInternalUnits(5, UnitTypeId.Millimeters)));

                // 接続する梁が2本以下→エラー
                if (jointGirderAtEnd0.Count + jointGirderAtEnd1.Count < 2)
                {
                    Utilities.ShowErrorMessage(
                        string.Format(Properties.Resources.ERRMSG_CONVERT_JOINGIRDER_IS_LESSTHAN2,
                        ColumnUtilities.GetBaseLevel(column).Name,
                        ColumnUtilities.GetLocationMark(column),
                        column.Id));

                    return false;
                }

                // 2020-12-15 修正by ThanhHuy 接続する床も基礎梁もない場合、対象となる(Phase2)
                /*
				// 接続する床も基礎梁もない→エラー
				if (baseFloorList.Count == 0 && jointFGirderAtEnd0.Count == 0 && jointFGirderAtEnd1.Count == 0)
				{
					Utilities.ShowErrorMessage(
						string.Format(Properties.Resources.ERRMSG_CONVERT_BASEELEMENT_MISSING,
						ColumnUtilities.GetBaseLevel(column).Name,
						ColumnUtilities.GetLocationMark(column)));

					return false;
				}
				*/

                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                string mark = column.Symbol.Name;
                MarkSettingModel markSetting = projectSetting.MarkSettingList.Find(x => x.Mark == mark);

                ColumnGirderJointModel jointModel = new ColumnGirderJointModel(
                    column,
                    column.Document.GetElement(baseLevelId) as Level,
                    jointGirderAtEnd0,
                    jointGirderAtEnd1,
                    baseFloorList,
                    jointFGirderAtEnd0,
                    jointFGirderAtEnd1,
                    markSetting,
                    log);

                jointList.Add(jointModel);
            }
            return true;
        }

        /// <summary>
        /// 接続している下端をチェックし、更新する
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="fsrpcColumnData"></param>
        /// <param name="jointModel"></param>
        /// <param name="preJointModel"></param>
        private void CheckAndUpdateBelow(Document doc, FsrpcColumnData fsrpcColumnData, ColumnGirderJointModel jointModel, ColumnGirderJointModel preJointModel)
        {
            // 一番高い梁取得
            GirderJointModel girder = preJointModel.GirderJointArray.ToList().Where(x => x != null).OrderByDescending(x => x.Offset).First();
            double belowOffset = girder.Offset + preJointModel.MarkSettingModel.TopBandPlateHeightInternalUnits;

            if (jointModel.BaseFloorOffset < belowOffset)
            {
                jointModel.ColumnBelowId = girder.Girder.Id;

                jointModel.ColumnBaseLevelOffset = belowOffset + preJointModel.MarkSettingModel.SlabClearanceInternalUnits;
                jointModel.OldColumnBaseLevelOffset = jointModel.ColumnBaseLevelOffset;

                ColumnConvertModel convertModel = new ColumnConvertModel(preJointModel, doc);
                fsrpcColumnData.SetColumnData(doc, preJointModel.Column, convertModel);
            }
        }
    }
}
