#region
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using FsrpcDiagram.ConvertModel.Failure;
using FsrpcDiagram.ConvertModel.Updater;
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

namespace FsrpcDiagram.ConvertModel
{
    /// <summary>
    /// FSRPC変換コマンド
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    class ConvertModelCmd : IExternalCommand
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


            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (opFlag == null || opFlag.KeyPlan == false)
            {
                // キープラン作成前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_KEYPLAN_FALSE);
                return Result.Cancelled;
            }
            else if (opFlag.JoinCheck == false)
            {
                // 柱脚高さ確認未実行
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_JOINCHECK_FALSE);
                return Result.Cancelled;
            }
            else if (opFlag.Convert)
            {
                // モデル変換済み
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_CONVERT_TRUE);
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            /*			
			// 分割柱設定で小さいものがないか
			List<FamilyInstance> columnWithSmallSplit = Utilities.GetConvertTargetColumnList(doc).FindAll(column => column.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 1 && column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble() < Const.SPLITCOLUMN_MIN_HEIGHT);
			if(columnWithSmallSplit.Count > 0)
			{
				// エラーの柱を選択状態にする
				List<ElementId> ids = (from FamilyInstance column in columnWithSmallSplit select column.Id).ToList();
				uidoc.Selection.SetElementIds(ids);
				string msg = string.Empty;
				for(int i = 0; i < 10 && i < columnWithSmallSplit.Count; i++)
				{
					if (msg != string.Empty)
						msg += "\r\n";
					msg += ColumnUtilities.GetBaseLevel(columnWithSmallSplit[i]).Name + " " + ColumnUtilities.GetLocationMark(columnWithSmallSplit[i]);
				}
				if(columnWithSmallSplit.Count > 10)
				{
					msg += string.Format(Properties.Resources.ERRMSG_MORETHAN_10, columnWithSmallSplit.Count - 10);
				}
				msg = string.Format(Properties.Resources.ERRMSG_CONVERT_SPLIT_SMALLSETTING, msg);
				Utilities.ShowErrorMessage(msg);
				return Result.Cancelled;
			}
			*/

            // 分割柱設定で小さいものをチェック
            List<ElementId> ids = ColumnUtilities.CheckSplitColumnError(doc);

            if (ids != null)
            {
                uidoc.Selection.SetElementIds(ids);
                return Result.Cancelled;
            }

            FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;

            ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);

            // 2020-12-15 修正by ThanhHuy 柱脚高さ確認機能でこの処理が実行されたため、モデル変換を実行必要ないと思っています。
            /*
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
				// TransactionGroupの中に入れる
				//fsrpcConstructionData.SetProjectSetting(doc, projectSetting);
			*/

            // 時間取得
            DateTime startTime = DateTime.Now;

            App.thisApp.IsConvertingModel = true;

            // Updater登録
            //App.thisApp.EnableStructuralFoundationUpdater(doc);

            // モデル変換開始
            _progress = new ProgressManager(OPERATIONTYPE.CONVERTMODEL);
            _progress.Execute();
            bool bRet = ConvertModel(doc, projectSetting, opFlag);
            _progress.CloseProcess();
            // Updater削除
            //App.thisApp.DisableStructuralFoundationUpdater();

            App.thisApp.IsConvertingModel = false;


            DateTime endTime = DateTime.Now;
#if DEBUG
            TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif

            if (bRet)
            {
                // 正常終了
                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_CONVERT_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information);

                // 柱脚高さ確認パネルを更新
                App.thisApp.ShowJointCheckPane(uiapp);
                App.thisApp.SetJointCheckPanel(doc);
            }
            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
            //}

            return Result.Succeeded;
        }

        /// <summary>
        /// 既存構造接合の削除
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        bool DeleteExistedStructConnections(Document doc)
        {
            ICollection<ElementId> ids = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructConnections).OfClass(typeof(FamilyInstance)).ToElementIds();
            if (ids.Any())
            {
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_DELETE_STRUCTCONNECTIONS))
                {
                    t.Start();
                    doc.Delete(ids);
                    t.Commit();
                }
            }
            return true;
        }

        bool ConvertModel(Document doc, ProjectSettingModel projectSetting, OperationFlagModel opFlag)
        {
            // 梁天端フロア用のレベルタイプ取得
            LevelType levelType = GetBeamTopLevelType(doc);
            if (levelType == null)
            {
                _progress.CloseProcess();
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_CONVERT_LEVELTYPE_MISSING);
                return false;
            }

            Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByTopLevel(doc);

            //int size = columnMap.Count;

            //List<FamilyInstance> girderAllList = Utilities.GetConvertTargetGirderList(doc);

            //Dictionary<ElementId, List<Element>> floorMap = Utilities.GetFloorListByLevel(doc);

            //List<FamilyInstance> fGirderList = Utilities.GetFoundationGirderList(doc);

            List<FamilyInstance> sfList = Utilities.GetStructuralFoundationList(doc);
            //List<FamilyInstance> sframeList = Utilities.GetStructuralFrameList(doc);

            //List<Level> levelList = Utilities.GetLevelList(doc, false);

            // 格納したモデル変換用のデータを取得
            List<LevelJointModel> levelJointList = new List<LevelJointModel>();
            if (!App.thisApp._levelDataList.ContainsKey(doc.PathName))
            {
                App.thisApp.SetJointCheckPanel(doc);
            }

            levelJointList = App.thisApp._levelDataList[doc.PathName];
            if (levelJointList == null || levelJointList.Count <= 0)
            {
                return false;
            }

            // ユーザーがオフセットを変更したかどかチェックし、モデル変換用のデータを更新
            CheckAndUpdateColumnBaseLevelOffset(ref levelJointList);

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_CONVERT_MODEL))
            {
                if (tg.Start() == TransactionStatus.Started)
                {

                    // プロジェクト設定
                    //App.thisApp.FsrpcConstructionData.SetProjectSetting(doc, projectSetting);

                    // 既存構造接合の削除
                    DeleteExistedStructConnections(doc);

                    // 共有パラメータ設定
                    SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
                    sharedParameterManager.SetConvertModelParam();

                    int cnt = 0;

                    // 2020-12-15 修正by ThanhHuy 柱脚高さ確認機能でこの処理が実行されたため、モデル変換を実行必要ないと思っています。
                    /*
					foreach(KeyValuePair<Level, List<FamilyInstance>> item in columnMap)
					{
						List<Element> topLevelFloorList = floorMap[item.Key.Id];

						// ステータス表示
						Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CREATING_BEAMTOPLEVEL, ++cnt, size));
						if (!_progress.UpdateCurrentNumber((int)CONVERTMODEL_SUBTYPE.BEAMTOPLEVEL, size, cnt))
						{
							tg.RollBack();
							return false;
						}

						// 該当フロアを参照レベルとする大梁リスト取得
							List<FamilyInstance> girderList = girderAllList.FindAll(x => x.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId() == item.Key.Id);

						// 結合情報作成					
						if (!GetJointModelList(item.Value, girderList, floorMap, topLevelFloorList, fGirderList, projectSetting, out List<ColumnGirderJointModel> jointList))
						{
							tg.RollBack();
							return false;
						}
						if (jointList.Count != 0)
						{
							// 梁天端フロア作成
							//Level topLevel = CreateBeamTopLevel(doc, levelType, item.Key, jointList.Min(x => x.MarkSettingModel.TopBandPlateHeightInternalUnits));

							// 梁天端フロア作成
							string levelName = string.Format(Const.BEAMTOP_LEVEL_NAMEFMT, item.Key.Name);
							Level topLevel = levelList.FindAll(x => x.Name.Equals(levelName)).FirstOrDefault();

							if (topLevel == null)
							{
								topLevel = CreateBeamTopLevel(doc, levelType, item.Key, jointList.Min(x => x.MarkSettingModel.TopBandPlateHeightInternalUnits));
							}

							levelJointList.Add(new LevelJointModel(item.Key, topLevel, jointList));
						}							
				
					}
					*/
                    int columnSize = levelJointList.Sum(x => x.JointModelList.Count);

#if DEBUG
                    //// CSV出力
                    //FileWriter writer = new FileWriter(@"G:\work\2019\14_テクノマテリアル\test\convert\test.csv");

                    //writer.WriteCsv(new string[] 
                    //{
                    //"Level",
                    //"梁天端レベル",
                    //"柱ID",
                    //"スチフナ高さ",
                    //"レベル高さ差分",
                    //"A1オフセット",
                    //"A1高さ",
                    //"A1継手",
                    //"A2オフセット",
                    //"A2高さ",
                    //"A2継手",
                    //"Bオフセット",
                    //"B高さ",
                    //"B継手",
                    //"Cオフセット",
                    //"C高さ",
                    //"C継手",

                    //}, false);

                    //foreach(LevelJointModel levelJoint in levelJointList)
                    //{
                    //	foreach (ColumnGirderJointModel columnModel in levelJoint.JointModelList)
                    //		writer.WriteCsv(new string[]
                    //		{
                    //		levelJoint.ExistLevel.Name,
                    //		levelJoint.BeamTopLevel.Name,
                    //		columnModel.Column.Id.ToString(),
                    //		UnitUtils.ConvertFromInternalUnits(columnModel.StiffenerHeight, DisplayUnitType.DUT_MILLIMETERS).ToString(),
                    //		UnitUtils.ConvertFromInternalUnits(levelJoint.ExistLevel.Elevation-levelJoint.BeamTopLevel.Elevation, DisplayUnitType.DUT_MILLIMETERS).ToString(),


                    //		(columnModel.GirderJointArray[0] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[0].Offset, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[0] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[0].Height, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[0] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[0].JointLength, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[1] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[1].Offset, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[1] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[1].Height, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[1] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[1].JointLength, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[2] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[2].Offset, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[2] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[2].Height, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[2] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[2].JointLength, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[3] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[3].Offset, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[3] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[3].Height, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		(columnModel.GirderJointArray[3] != null) ? UnitUtils.ConvertFromInternalUnits(columnModel.GirderJointArray[3].JointLength, DisplayUnitType.DUT_MILLIMETERS).ToString() : "null",
                    //		});
                    //}
                    //writer.Dispose();

#endif
                    // ダイヤフラムファミリ配置
                    FamilySymbol diaphragm = GetDiaphragmFamilySymbol(doc);

                    // ダイヤフラムファミリが取得出来ない場合、
                    if (diaphragm == null)
                    {
                        tg.RollBack();
                        return false;
                    }

                    int columnCnt = 0;
                    List<ColumnGirderJointModel> preJointList = null;

                    int size = levelJointList.Count * 2;
                    cnt = 0;
                    bool bLowest = true;
                    foreach (LevelJointModel levelJointModel in levelJointList)
                    {
                        if (!_progress.UpdateCurrentNumber((int)CONVERTMODEL_SUBTYPE.PLACEDIAPHRAGM, size, ++cnt))
                        {
                            tg.RollBack();
                            return false;
                        }
                        if (!DetachColumnEnd(doc, levelJointModel.JointModelList, bLowest ? sfList : null))
                        {
                            tg.RollBack();
                            return false;
                        }

                        bLowest = false;

                        if (!_progress.UpdateCurrentNumber((int)CONVERTMODEL_SUBTYPE.PLACEDIAPHRAGM, size, ++cnt))
                        {
                            tg.RollBack();
                            return false;
                        }

                        if (!PlaceDiaphragmInstance(doc, levelJointModel, diaphragm, columnSize, ref columnCnt, preJointList))
                        {
                            tg.RollBack();
                            return false;
                        }

                        preJointList = levelJointModel.JointModelList;
                    }

                    opFlag.Convert = true;
                    App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);
                }
                tg.Assimilate();
            }

            return true;
        }


        /// <summary>
        /// ダイヤフラムファミリ配置
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="levelJointModel"></param>
        /// <param name="diaphragm"></param>
        /// <param name="columnSize"></param>
        /// <param name="cnt"></param>
        /// <param name="preJointList"></param>
        /// <returns></returns>
        bool PlaceDiaphragmInstance(Document doc, LevelJointModel levelJointModel, FamilySymbol diaphragm, int columnSize, ref int cnt, List<ColumnGirderJointModel> preJointList)
        {
            double diff = levelJointModel.ExistLevel.Elevation - levelJointModel.BeamTopLevel.Elevation;
            try
            {
#if DEBUG
                LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                    , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                    , LogUtility.DAYS_LIMIT);
#endif
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CONVERT_MODEL))
                {
                    //FailureHandlingOptions failureOpt = t.GetFailureHandlingOptions();
                    //JoinGeometryFailure failure = new JoinGeometryFailure();
                    //failureOpt.SetFailuresPreprocessor(failure);

                    if (t.Start() == TransactionStatus.Started)
                    {
                        if (!diaphragm.IsActive)
                        {
                            diaphragm.Activate();
                        }

                        List<int> diaphragmIdList = new List<int>();
                        foreach (ColumnGirderJointModel jointModel in levelJointModel.JointModelList)
                        {
                            // ステータス
                            Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_PLACING_DIAPHRAM, ++cnt, columnSize));

                            // 構造柱高さ更新
                            ColumnUtilities.SetTopLevelOffset(jointModel.Column, jointModel.ColumnTopLevelOffset);

                            // 現在決定中のOffsetより下のダイヤフラムの方が高くないか
                            ColumnGirderJointModel preJointModel = GetJointModelBelow(jointModel.Column, preJointList);
                            if (preJointModel != null)
                            {
                                jointModel.UpdateBaseElement(doc.GetElement(preJointModel.DigphragmId));
                            }

                            ColumnUtilities.SetBaseLevelOffset(jointModel.Column, jointModel.ColumnBaseLevelOffset);

                            // ダイヤフラムファミリ配置
                            XYZ pos = (jointModel.Column.Location as LocationPoint).Point;
                            FamilyInstance instance = doc.Create.NewFamilyInstance(pos, diaphragm, levelJointModel.BeamTopLevel, StructuralType.Column);

                            // 梁天端レベルからのオフセット
                            double offsetFromGirderTop = jointModel.BaseLevelOffset + diff;
                            ColumnUtilities.SetBaseLevelOffset(instance, offsetFromGirderTop);

                            // 上部バンドプレート高さ
                            instance.LookupParameter(Const.DIAPHRAGM_PARAM_BANDPLATETOP_HEIGHT).Set(jointModel.MarkSettingModel.TopBandPlateHeightInternalUnits);

                            // スチフナ高さ
                            instance.LookupParameter(Const.DIAPHRAGM_PARAM_STIFFENER_HEIGHT).Set(jointModel.StiffenerHeight);

                            // 下部バンドプレート高さ
                            instance.LookupParameter(Const.DIAPHRAGM_PARAM_BANDPLATEBOTTOM_HEIGHT).Set(jointModel.MarkSettingModel.BottomBandPlateHeightInternalUnits);

                            instance.LookupParameter(Const.DIAPHRAGM_PARAM_STIFFENER_WIDTH).Set(jointModel.ColumnWidth);
                            instance.LookupParameter(Const.DIAPHRAGM_PARAM_STIFFENER_DEPTH).Set(jointModel.ColumnDepth);


                            for (int i = 0; i < (int)Const.DIRECTION_TYPE.NUM; i++)
                            {
                                if (jointModel.GirderJointArray[i] != null && jointModel.GirderJointArray[i].Girder != null)
                                {
#if DEBUG
                                    log.WriteLog(string.Format("構造柱(ID={0})・構造フレーム(ID={1})の{7}と接続しているダイヤフラム（ID={2}）の「{3}」属性を「{4}+{5}={6}」に設定します。"
                                        , jointModel.Column.Id
                                        , jointModel.GirderJointArray[i].Girder.Id
                                        , instance.Id
                                        , Const.DIAPHRAGM_PARAM_DIR_OFFSET[i]
                                        , UnitUtils.ConvertFromInternalUnits(-jointModel.GirderJointArray[i].Offset, UnitTypeId.Millimeters)
                                        , UnitUtils.ConvertFromInternalUnits(jointModel.BaseLevelOffset, UnitTypeId.Millimeters)
                                        , UnitUtils.ConvertFromInternalUnits(-jointModel.GirderJointArray[i].Offset + jointModel.BaseLevelOffset, UnitTypeId.Millimeters)
                                        , jointModel.GirderJointArray[i].IsStart ? "始端" : "終端"));
#endif
                                    instance.LookupParameter(Const.DIAPHRAGM_PARAM_DIR_OFFSET[i]).Set(-jointModel.GirderJointArray[i].Offset + jointModel.BaseLevelOffset);
#if DEBUG
                                    log.WriteLog(string.Format("構造柱(ID={0})・構造フレーム(ID={1})の{5}と接続しているダイヤフラム（ID={2}）の「{3}」属性を「{4}」に設定します。"
                                        , jointModel.Column.Id
                                        , jointModel.GirderJointArray[i].Girder.Id
                                        , instance.Id
                                        , Const.DIAPHRAGM_PARAM_DIR_HEIGHT[i]
                                        , UnitUtils.ConvertFromInternalUnits(jointModel.GirderJointArray[i].Height, UnitTypeId.Millimeters)
                                        , jointModel.GirderJointArray[i].IsStart ? "始端" : "終端"));
#endif
                                    instance.LookupParameter(Const.DIAPHRAGM_PARAM_DIR_HEIGHT[i]).Set(jointModel.GirderJointArray[i].Height);
#if DEBUG
                                    log.WriteLog(string.Format("構造柱(ID={0})・構造フレーム(ID={1})の{5}と接続しているダイヤフラム（ID={2}）の「{3}」属性を「{4}」に設定します。"
                                        , jointModel.Column.Id
                                        , jointModel.GirderJointArray[i].Girder.Id
                                        , instance.Id
                                        , Const.DIAPHRAGM_PARAM_DIR_BEAMLENGTH[i]
                                        , UnitUtils.ConvertFromInternalUnits(jointModel.GirderJointArray[i].JointLength, UnitTypeId.Millimeters)
                                        , jointModel.GirderJointArray[i].IsStart ? "始端" : "終端"));
#endif
                                    instance.LookupParameter(Const.DIAPHRAGM_PARAM_DIR_BEAMLENGTH[i]).Set(jointModel.GirderJointArray[i].JointLength);
                                    // 2021版の追加対応
#if DEBUG
                                    log.WriteLog(string.Format("構造柱(ID={0})と接続している{3}側に構造フレーム(ID={1})の「{2}」属性を「0」に設定します。"
                                        , jointModel.Column.Id
                                        , jointModel.GirderJointArray[i].Girder.Id
                                        , jointModel.GirderJointArray[i].IsStart ? Const.BEAM_PARAM_START_JOINTLENGTH : Const.BEAM_PARAM_END_JOINTLENGTH
                                        , jointModel.GirderJointArray[i].IsStart ? "始端" : "終端"));
#endif
                                    //251008
                                    Parameter jointLengthParam = jointModel.GirderJointArray[i].Girder.LookupParameter(Utilities.GetMappingTableValue(jointModel.GirderJointArray[i].IsStart ? Const.BEAM_PARAM_START_JOINTLENGTH : Const.BEAM_PARAM_END_JOINTLENGTH));

                                    if (jointLengthParam != null) {
                                        jointLengthParam.Set(0);
                                    }
                                    else {
                                        jointModel.GirderJointArray[i].Girder.LookupParameter(Const.BEAM_PARAM_JOINTLENGTH).Set(0);
                                    }
                                    //jointModel.GirderJointArray[i].Girder.LookupParameter(Utilities.GetMappingTableValue(jointModel.GirderJointArray[i].IsStart ? Const.BEAM_PARAM_START_JOINTLENGTH : Const.BEAM_PARAM_END_JOINTLENGTH)).Set(0);
                                }
                                else
                                {
#if DEBUG
                                    log.WriteLog(string.Format("構造柱(ID={0})と接続しているダイヤフラム（ID={1}）の「{2}」属性を「0」に設定します。"
                                        , jointModel.Column.Id
                                        , instance.Id
                                        , Const.DIAPHRAGM_PARAM_DIR_SHOW[i]));
#endif
                                    instance.LookupParameter(Const.DIAPHRAGM_PARAM_DIR_SHOW[i]).Set(0);
                                }
                            }
                            jointModel.DigphragmId = instance.Id;
                        }
                    }

                    t.Commit();

                    // 上下分割
                    if (!SplitColumns(doc, ref levelJointModel.JointModelList))
                    {
                        return false;
                    }

                    // 情報保存
                    FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;
                    foreach (ColumnGirderJointModel jointModel in levelJointModel.JointModelList)
                    {
                        ColumnConvertModel convertModel = new ColumnConvertModel(jointModel, doc);
                        fsrpcColumnData.SetColumnData(doc, jointModel.Column, convertModel);

                        if (jointModel.TopColumn != null)
                        {
                            ColumnConvertModel topConvertModel = new ColumnConvertModel(convertModel, jointModel.Column);
                            topConvertModel.BaseModel.ColumnBelowElementId = jointModel.Column.Id.IntegerValue;
                            topConvertModel.BaseModel.ColumnBaselevelOffset = ColumnUtilities.GetBaseLevelOffset(jointModel.TopColumn);
                            topConvertModel.BaseModel.OldColumnBaselevelOffset = topConvertModel.BaseModel.ColumnBaselevelOffset;

                            fsrpcColumnData.SetColumnData(doc, jointModel.TopColumn, topConvertModel);
                        }
                    }
                }
            }
            catch (Exception e)
            {
#if DEBUG
                Utilities.ShowExceptionMessage(e.Message + Environment.NewLine + e.StackTrace);
#else
                Utilities.ShowExceptionMessage(e.Message);
#endif
                return false;
            }
            return true;
        }

        bool SplitColumns(Document doc, ref List<ColumnGirderJointModel> jointModelList)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SPLIT_COLUMN))
            {
                t.Start();
                try
                {
                    foreach (ColumnGirderJointModel jointModel in jointModelList)
                    {
                        if (jointModel.Column.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 1)
                        {
                            // 分割高さ取得
                            double splitHeight = jointModel.Column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble();

                            double baseOffset = ColumnUtilities.GetBaseLevelOffset(jointModel.Column);
                            double topOffset = ColumnUtilities.GetTopLevelOffset(jointModel.Column);
                            Level baseLevel = ColumnUtilities.GetBaseLevel(jointModel.Column);
                            Level topLevel = ColumnUtilities.GetTopLevel(jointModel.Column);

                            // 上層柱の下部レベルオフセット
                            double topColumnBaseOffset = baseOffset + splitHeight + jointModel.MarkSettingModel.SlabClearanceInternalUnits;

                            // 下層柱の上部レベルオフセット
                            double bottomColumnTopOffset = -(topLevel.Elevation - baseLevel.Elevation - topColumnBaseOffset) - jointModel.MarkSettingModel.SlabClearanceInternalUnits;

                            ElementId topColumnId = ElementTransformUtils.CopyElement(doc, jointModel.Column.Id, XYZ.Zero).ToList().First();

                            // 下層柱の上端を下げる
                            ColumnUtilities.SetTopLevelOffset(jointModel.Column, bottomColumnTopOffset);

                            // 上層柱の下端を上げる
                            FamilyInstance topColumn = doc.GetElement(topColumnId) as FamilyInstance;
                            ColumnUtilities.SetBaseLevelOffset(topColumn, topColumnBaseOffset);

                            // 上層柱の情報保存
                            jointModel.TopColumn = topColumn;

                            jointModel.Column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).Set(ColumnUtilities.DefinePcNameBottom(jointModel.Column));
                            jointModel.TopColumn.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).Set(ColumnUtilities.GetPcNameTop(jointModel.Column));

                            // 上層柱のコーナーガードはすべてOFF
                            topColumn.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTTOP).Set(0);
                            topColumn.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTTOP).Set(0);
                            topColumn.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTBOTTOM).Set(0);
                            topColumn.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM).Set(0);

                            // 上層柱の高さ確認
                            double topColumnHeight = ColumnUtilities.GetHeight(topColumn);
                            if (topColumnHeight < Const.SPLITCOLUMN_MIN_HEIGHT)
                            {
                                t.RollBack();
                                string msg = ColumnUtilities.GetBaseLevel(jointModel.Column).Name + " " + ColumnUtilities.GetLocationMark(jointModel.Column);
                                msg = string.Format(Properties.Resources.ERRMSG_CONVERT_SPLIT_SMALLSETTING, msg);
                                Utilities.ShowErrorMessage(msg);
                                return false;
                            }

                        }
                        else
                        {
                            jointModel.Column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).Set(ColumnUtilities.DefinePcName(jointModel.Column));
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

        /// <summary>
        /// 1階層下の柱の情報があるか
        /// </summary>
        /// <param name="column"></param>
        /// <param name="oreJointModel"></param>
        /// <returns></returns>
        ColumnGirderJointModel GetJointModelBelow(FamilyInstance column, List<ColumnGirderJointModel> preJointModel)
        {
            if (preJointModel == null)
                return null;

            string gridPos = ColumnUtilities.GetLocationMark(column);

            return preJointModel.Find(x => ColumnUtilities.GetLocationMark(x.Column) == gridPos);

        }

        /// <summary>
        /// 柱上端・下端のデタッチ
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="jointModels"></param>
        /// <returns></returns>
        bool DetachColumnEnd(Document doc, List<ColumnGirderJointModel> jointModels, List<FamilyInstance> sfList)
        {
            try
            {
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CONVERT_MODEL))
                {
                    t.Start();
                    foreach (ColumnGirderJointModel jointModel in jointModels)
                    {
                        // 下部アタッチ
                        ColumnAttachment baseAttachment = ColumnAttachment.GetColumnAttachment(jointModel.Column, 0);
                        if (baseAttachment != null)
                        {
                            ColumnAttachment.RemoveColumnAttachment(jointModel.Column, baseAttachment.TargetId);
                        }
                        else if (sfList != null)
                        {
                            XYZ locationPos = (jointModel.Column.Location as LocationPoint).Point;
                            XYZ pos = new XYZ(locationPos.X, locationPos.Y, ColumnUtilities.GetAbsoluteOffest(jointModel.Column));
                            FamilyInstance foundation = sfList.Find(x => GeomUtilities.IsPointInsideOfBoundingBox(pos, x.get_BoundingBox(null), true));
                            if (foundation != null)
                            {
                                ColumnAttachment.AddColumnAttachment(doc, jointModel.Column, foundation, 0, ColumnAttachmentCutStyle.None, ColumnAttachmentJustification.Minimum, 0);
                                ColumnAttachment.RemoveColumnAttachment(jointModel.Column, foundation.Id);
                            }
                        }

                        // 上部アタッチ
                        ColumnAttachment topAttachment = ColumnAttachment.GetColumnAttachment(jointModel.Column, 1);
                        if (topAttachment != null)
                        {
                            ColumnAttachment.RemoveColumnAttachment(jointModel.Column, topAttachment.TargetId);
                        }
                    }
                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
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
        /// <returns></returns>
        /*Level CreateBeamTopLevel(Document doc, LevelType levelType, Level level, double diff)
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
        /// 柱-梁結合情報リスト作成
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="girderList"></param>
        /// <returns></returns>
        bool GetJointModelList(
            List<FamilyInstance> columnList,
            List<FamilyInstance> girderList,
            Dictionary<ElementId, List<Element>> floorMap,
            List<Element> topLevelFloorList,
            List<FamilyInstance> fGirderList,
            ProjectSettingModel projectSetting,
            out List<ColumnGirderJointModel> jointList)
        {
            jointList = new List<ColumnGirderJointModel>();
            foreach (FamilyInstance column in columnList)
            {
                int id = column.Id.IntegerValue;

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
                List<FamilyInstance> jointGirderAtEnd0 = girderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBox((x.Location as LocationCurve).Curve.GetEndPoint(0), box));

                List<FamilyInstance> jointGirderAtEnd1 = girderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBox((x.Location as LocationCurve).Curve.GetEndPoint(1), box));

                // 接続する基礎梁検索
                List<FamilyInstance> jointFGirderAtEnd0 = fGirderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBox((x.Location as LocationCurve).Curve.GetEndPoint(0), box));

                List<FamilyInstance> jointFGirderAtEnd1 = fGirderList.FindAll(x =>
                GeomUtilities.IsPointInsideOfBoundingBox((x.Location as LocationCurve).Curve.GetEndPoint(1), box));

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
                // 接続する床も基礎梁もない→エラー
                if (baseFloorList.Count == 0 && jointFGirderAtEnd0.Count == 0 && jointFGirderAtEnd1.Count == 0)
                {
                    Utilities.ShowErrorMessage(
                        string.Format(Properties.Resources.ERRMSG_CONVERT_BASEELEMENT_MISSING,
                        ColumnUtilities.GetBaseLevel(column).Name,
                        ColumnUtilities.GetLocationMark(column)));

                    return false;
                }


                //if (jointGirderAtEnd0.Count == 0 && jointGirderAtEnd1.Count == 0)
                //{
                //	//Utilities.ShowErrorMessage(column.get_Parameter(BuiltInParameter.COLUMN_LOCATION_MARK).AsString());
                //}
                //else
                {
                    // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                    string mark = column.Symbol.Name;
                    MarkSettingModel markSetting = projectSetting.MarkSettingList.Find(x => x.Mark == mark);

                    ColumnGirderJointModel jointModel =
                        new ColumnGirderJointModel(
                            column,
                            column.Document.GetElement(baseLevelId) as Level,
                            jointGirderAtEnd0,
                            jointGirderAtEnd1,
                            baseFloorList,
                            topFloorList,
                            jointFGirderAtEnd0,
                            jointFGirderAtEnd1,
                            markSetting);

                    jointList.Add(jointModel);
                }
            }
            return true;
        }*/


        /// <summary>
        /// ダイヤフラムファミリシンボル取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        FamilySymbol GetDiaphragmFamilySymbol(Document doc)
        {
            // ロードされていなかったらロード
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_StructuralColumns, Const.DIAPHRAGM_FAMILYNAME, Const.DIAPHRAGM_FAMILYNAME);
            if (symbol == null)
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.DIAPHRAGM_FAMILYNAME), Const.DIAPHRAGM_FAMILYNAME);

            return symbol;
        }

        /// <summary>
        /// ユーザーがオフセットを変更したかどかチェックし、モデル変換用のデータを更新
        /// </summary>
        /// <param name="levelJointList"></param>
        private void CheckAndUpdateColumnBaseLevelOffset(ref List<LevelJointModel> levelJointList)
        {
            JointCheckViewModel data = App.thisApp._jointCheckPanel.dg_ColumnList.DataContext as JointCheckViewModel;
            List<JointCheckColumnViewModel> lst_jointCheck = data.JointCheckColumnList.FindAll(x => !x.IsBottomOffsetSameToDefault).ToList();

            if (lst_jointCheck.Count > 0)
            {
                Dictionary<ElementId, double> changeValues = new Dictionary<ElementId, double>();

                foreach (JointCheckColumnViewModel jvm in lst_jointCheck)
                {
                    changeValues.Add(jvm.ColumnId, ConvertUtilities.MilliToFeet(jvm.Bottom));
                }

                foreach (var item in changeValues)
                {
                    int idx = -1;
                    for (int i = 0; i < levelJointList.Count; i++)
                    {
                        idx = levelJointList[i].JointModelList.FindIndex(x => x.Column.Id.Equals(item.Key));

                        if (idx != -1)
                        {
                            levelJointList[i].JointModelList[idx].ColumnBaseLevelOffset = item.Value;
                            break;
                        }
                    }
                }
            }
        }
    }
}
