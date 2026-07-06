using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;

using System;
using System.Collections.Generic;
using System.Linq;

using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.ManagePcColumnPlan.EventHandler
{
    public class SetWindproofAttachedPartsEventHandler : IExternalEventHandler
    {
        UIApplication _uiapp;
        UIDocument _uidoc;
        Autodesk.Revit.ApplicationServices.Application _app;
        Document _doc;
        ProgressManager _progress;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public SetWindproofAttachedPartsEventHandler()
        {

        }

        /// <summary>
        /// 外部イベント実行
        /// </summary>
        /// <param name="uiapp"></param>
        public void Execute(UIApplication uiapp)
        {
            _uiapp = uiapp;
            _uidoc = uiapp.ActiveUIDocument;
            _app = uiapp.Application;
            _doc = uiapp.ActiveUIDocument.Document;

            if (Utilities.IsParentDocument(_doc) == false)
                return;

            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(_doc);
            if (opFlag == null || opFlag.MainRebar == false)
            {
                // 主筋計画図作成前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_MAINREBAR_FALSE);
                return;
            }
            else if (opFlag.RegisterAttach == false)
            {
                // 先付部品登録前
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_REGISTERATTACH_FALSE);
                return;
            }
            else if (opFlag.SetWindproofAttach)
            {
                // 耐風梁のインサートを自動配置済み場合
                if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_SET_WINDPROOF_ATTACHEDPARTS) != WINDLG.TaskDialogResult.Ok)
                    return;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return;

            // 耐風梁のインサートを自動配置
            // 画面表示
            _progress = new ProgressManager(OPERATIONTYPE.WINDPROOFBEAMINSERT);
            _progress.Execute();
            App.thisApp.EnableManagePcColumnPlanPane(false);
            App.thisApp.IsPlacingInsert = true;
            bool bRet = SetWindproofAttachedPart(opFlag);
            App.thisApp.EnableManagePcColumnPlanPane(true);
            App.thisApp.IsPlacingInsert = false;
            _progress.CloseProcess();

            if (bRet)
            {
                // 正常終了
                Utilities.ShowMessage(
                Properties.Resources.MSG_TITLE_INFO,
                Properties.Resources.MSG_WINDPROOF_FINISH,
                WINDLG.TaskDialogStandardButtons.Ok,
                WINDLG.TaskDialogStandardIcon.Information);
            }
            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
        }

        /// <summary>
        /// 耐風梁のインサートを自動配置
        /// </summary>
        /// <param name="opFlag"></param>
        /// <returns></returns>
        private bool SetWindproofAttachedPart(OperationFlagModel opFlag)
        {
            EditAttachedPartsDlgViewModel vm = new EditAttachedPartsDlgViewModel(_doc);
            List<EditAttachedPartsColumnViewModel> lst_Columns = vm.ColumnDic.Values.SelectMany(x => x).ToList();

            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_WINDPROOF_PLACE_INSERT))
            {
                tg.Start();
                try
                {
#if DEBUG
                    /*lst_Columns = lst_Columns.Where(x => new List<int>()
                    {
                        5075516, // 1FL X02Y01 C5
                        5076396, // 2FL X02Y01 C5
                        5077206, // 3FL X02Y01 C5
                        5077918, // 4FL X02Y01 C5
                        5076176, // 1FL X02Y15 C5
                        5076963, // 2FL X02Y15 C5
                        5077768, // 3FL X02Y15 C5
                        5078482, // 4FL X02Y15 C5
                        5076002, // 1FL X03Y11 C2
                        5076813, // 2FL X03Y11 C2
                        5077620, // 3FL X03Y11 C2
                        5078332, // 4FL X03Y11 C2
                        5075697, // 1FL X12Y05 C1
                        5076580, // 2FL X12Y05 C1
                        5077390, // 3FL X12Y05 C1
                        5078102, // 4FL X12Y05 C1
                        5075902, // 1FL X12Y09 C1
                        5076740, // 2FL X12Y09 C1
                        5077546, // 3FL X12Y09 C1
                        5078269, // 4FL X12Y09 C1
                    }.Contains(x.Column.Id.IntegerValue)).ToList();*/
#endif

                    // 自動配置済み耐風梁インサートフラグをチェック
                    if (opFlag.SetWindproofAttach)
                    {
                        // 自動配置済み耐風梁のインサートを削除
                        if (DeleteWindproofBeamInserts(lst_Columns) == false)
                        {
                            tg.RollBack();
                            return false;
                        }
                    }

                    // 耐風梁を取得・チェックし、インサート情報を設定
                    if (CheckAndSetWindproofInfo(lst_Columns) == false)
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 耐風梁のインサートを自動配置
                    if (CreateWindproofBeamInserts(lst_Columns) == false)
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 拡張ストレージに耐風梁のインサート情報を格納
                    if (UpdateWindproofPlacedInsertInfo(lst_Columns) == false)
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 自動配置済み耐風梁インサートフラグを更新
                    opFlag.SetWindproofAttach = true;
                    App.thisApp.FsrpcOperationFlag.SetOperationFlag(_doc, opFlag);

                    tg.Assimilate();
                }
                catch (Exception)
                {
                    tg.RollBack();
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_FAILED_WINDPROOF_ATTACHEDPARTS);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 耐風梁を取得・チェックし、インサート情報を設定
        /// </summary>
        /// <param name="lst_Columns"></param>
        /// <returns></returns>
        private bool CheckAndSetWindproofInfo(List<EditAttachedPartsColumnViewModel> lst_Columns)
        {
            bool result = true;
            try
            {
                ElementId baseLevelId = null;
                ElementId topLevelId = null;
                ElementId baseLevelId_old = null;
                ElementId topLevelId_old = null;
                List<FamilyInstance> level_windproofBeam = null;
                BoundingBoxXYZ box = null;
                List<FamilyInstance> windproofBeamAtEnd0 = null;
                List<FamilyInstance> windproofBeamAtEnd1 = null;
                double level_dis = 0;
                int cnt = 0;
                int size = lst_Columns.Count;

                List<FamilyInstance> windproofBeamList = Utilities.GetConvertTargetWindproofBeamList(_doc);
                List<FamilyInstance> lst_ErrorWindproof = new List<FamilyInstance>();
#if DEBUG
                LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                    , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                    , LogUtility.DAYS_LIMIT);
#endif
                foreach (EditAttachedPartsColumnViewModel item in lst_Columns)
                {
                    // ステータス表示
                    Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CHECK_WINDPROOFBEAM_INSERT, ++cnt, size));
                    if (!_progress.UpdateCurrentNumber((int)WINDPROOFBEAM_SUBTYPE.CHECKANDGETINFO_WINDPROOFINSERT, size, cnt))
                    {
                        return false;
                    }

                    baseLevelId = item.Column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();
                    topLevelId = item.Column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId();

                    if (baseLevelId != baseLevelId_old && topLevelId != topLevelId_old)
                    {
                        // 該当フロアを参照レベルとする小梁リスト取得
                        level_windproofBeam = windproofBeamList.FindAll(x =>
                                            ((x.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId() == baseLevelId) &&
                                            (x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble() > 0 ||
                                                x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble() > 0)) ||
                                                ((x.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId() == topLevelId) &&
                                            (x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble() < 0 ||
                                                x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble() < 0)));

                        level_dis = item.TopLevelElevationInnerUnit - item.BaseLevelElevationInnerUnit;
                        baseLevelId_old = baseLevelId;
                        topLevelId_old = topLevelId;
                    }

                    // 250831
                    // 許容範囲を300ｍｍに変更
                    box = item.Column.get_BoundingBox(null);
                    windproofBeamAtEnd0 = level_windproofBeam.FindAll(x =>
                        GeomUtilities.IsPointInsideOfBoundingBox(GeomUtilities.AdjustLocationOfWindproofBeam(x, true, true), box, false, UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters)));

                    windproofBeamAtEnd1 = level_windproofBeam.FindAll(x =>
                        GeomUtilities.IsPointInsideOfBoundingBox(GeomUtilities.AdjustLocationOfWindproofBeam(x, false, true), box, false, UnitUtils.ConvertToInternalUnits(300, UnitTypeId.Millimeters)));

                    if (windproofBeamAtEnd0 != null && windproofBeamAtEnd0.Count > 0)
                    {
                        CheckWindproofBeamDuplicate(windproofBeamAtEnd0, true, lst_ErrorWindproof);

                        if (lst_ErrorWindproof.Count <= 0)
                        {
                            SetWindproofBeamInfo(item, windproofBeamAtEnd0, level_dis, true);
                        }
                    }

                    if (windproofBeamAtEnd1 != null && windproofBeamAtEnd1.Count > 0)
                    {
                        CheckWindproofBeamDuplicate(windproofBeamAtEnd1, false, lst_ErrorWindproof);

                        if (lst_ErrorWindproof.Count <= 0)
                        {
                            SetWindproofBeamInfo(item, windproofBeamAtEnd1, level_dis, false);
                        }
                    }
                }

                if (lst_ErrorWindproof.Count > 0)
                {
                    // エラーの耐風梁を選択状態にする
                    List<ElementId> ids = (from FamilyInstance windproofBeam in lst_ErrorWindproof select windproofBeam.Id).ToList();
                    _uidoc.Selection.SetElementIds(ids);
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_WINDPROOF_CHECK_POSITION);
                    result = false;
                }
            }
            catch (Exception)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_FAILED_WINDPROOF_ATTACHEDPARTS);
                result = false;
            }

            return result;
        }

        /// <summary>
        /// 構造柱の同じ位置に複数の耐風梁が存在するかどうかチェック
        /// </summary>
        /// <param name="windproofBeamList"></param>
        /// <param name="bJointAtE0"></param>
        /// <param name="lst_Error"></param>
        private void CheckWindproofBeamDuplicate(List<FamilyInstance> windproofBeamList, bool bJointAtE0, List<FamilyInstance> lst_Error)
        {
            List<FamilyInstance> lst_tmp = null;

            foreach (FamilyInstance windproofBeam in windproofBeamList)
            {
                XYZ beamPos = GeomUtilities.AdjustLocationOfWindproofBeam(windproofBeam, bJointAtE0, true);
                lst_tmp = windproofBeamList.FindAll(x => windproofBeam.Id.IntegerValue != x.Id.IntegerValue &&
                    Utilities.IsNearlyEqual(beamPos, GeomUtilities.AdjustLocationOfWindproofBeam(x, bJointAtE0, true))).ToList();

                if (lst_tmp != null && lst_tmp.Count > 0)
                {
#if DEBUG
                    Utilities.ShowInfoMessage(string.Format("耐風梁位置が重複されます。元梁ID：{0}、元梁の位置：({1}; {2} ; {3})、重複梁ID：{4}",
                        windproofBeam.Id,
                        UnitUtils.ConvertFromInternalUnits(beamPos.X, UnitTypeId.Millimeters).ToString("N0"),
                        UnitUtils.ConvertFromInternalUnits(beamPos.Y, UnitTypeId.Millimeters).ToString("N0"),
                        UnitUtils.ConvertFromInternalUnits(beamPos.Z, UnitTypeId.Millimeters).ToString("N0"),
                        string.Join("; ", lst_tmp.Select(x => x.Id))));
#endif
                    lst_Error.Add(windproofBeam);
                }
            }
        }

        /// <summary>
        /// 耐風梁のインサート情報を設定
        /// </summary>
        /// <param name="colViewModel"></param>
        /// <param name="windproofBeamList"></param>
        /// <param name="level_dis"></param>
        /// <param name="bJointAtE0"></param>
        private void SetWindproofBeamInfo(EditAttachedPartsColumnViewModel colViewModel, List<FamilyInstance> windproofBeamList, double level_dis, bool bJointAtE0)
        {
            Const.CASTDIRECTION_TYPE castType = Const.GetCastDirection(colViewModel.Column.LookupParameter(Const.COLUMN_PARAM_CASTDIRECTION).AsString());

            double col_width = (castType == Const.CASTDIRECTION_TYPE.TOP || castType == Const.CASTDIRECTION_TYPE.BOTTOM) ?
                            colViewModel.WidthInnerUnit : colViewModel.DepthInnerUnit;

            int insert_offset = (int)((Const.WINDPROOFBEAM_COLUMNMAINREBAR_DISTANCE / 2) +
                            Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN +
                            ConvertUtilities.FeetToMilli(colViewModel.Column.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_FUKASHI[0])).AsDouble()));

            double position = ColumnUtilities.GetHeight(colViewModel.Column) + ColumnUtilities.GetBaseLevelOffset(colViewModel.Column);

            PlanarFace face1 = colViewModel.Faces[(int)Const.COLUMN_FACE.SIDE1];
            PlanarFace face2 = colViewModel.Faces[(int)Const.COLUMN_FACE.SIDE2];
            PlanarFace face3 = colViewModel.Faces[(int)Const.COLUMN_FACE.SIDE3];
            PlanarFace face4 = colViewModel.Faces[(int)Const.COLUMN_FACE.SIDE4];

            foreach (FamilyInstance windproofBeam in windproofBeamList)
            {
                string mark = windproofBeam.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_MARK)).AsString();
                mark = mark.Substring(0, 5);
                List<string> beam = Const.LIST_WINDPROOF_BEAM[mark];
                double windproof_offset = windproofBeam.get_Parameter(bJointAtE0 ?
                            BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION : BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble();

                if (windproof_offset < 0)
                {
                    windproof_offset = level_dis + windproof_offset;
                }

                if (position - windproof_offset < 0)
                {
                    continue;
                }

                XYZ beamPos = GeomUtilities.AdjustLocationOfWindproofBeam(windproofBeam, bJointAtE0, true);
                double dis1 = 0;
                double dis2 = 0;
                string direction = GetWindproofBeamDirection(windproofBeam, bJointAtE0);

                EditInsertViewModel model = new EditInsertViewModel();
                model.FaceType = (int)Const.ATTACHEDPARTS_FACE_TYPE.SIDE;
                model.AutoInsertType = (int)Const.AUTO_INSERT_TYPE.WINDPROOFBEAM;
                model.FamilyName = beam[0];
                model.TypeName = beam[1];
                model.SidePlaceType = (int)Const.INSERT_SIDE_PLACE_TYPE.MULTI;

                #region Set SideInput
                model.Side1 = false;
                model.Side2 = false;
                model.Side3 = false;
                model.Side4 = false;

                model.SideInput.VerType = 0;
                model.SideInput.VerSize = int.Parse(beam[2]);
                model.SideInput.VerInterval = int.Parse(beam[5]);
                model.SideInput.VerPos = (int)ConvertUtilities.FeetToMilli(windproof_offset) - (model.SideInput.VerInterval / 2);

                model.SideInput.HoriType = 0;
                model.SideInput.HoriSize = int.Parse(beam[3]);
                model.SideInput.HoriInterval = int.Parse(beam[4]);

                model.SideInput.HoriPos = ConvertUtilities.FeetToMilli(col_width) - model.SideInput.HoriInterval - insert_offset;

                if (beam[3] == "3")
                {
                    model.SideInput.HoriPos -= model.SideInput.HoriInterval;
                }

                switch (direction)
                {
                    case "北":
                        model.Side3 = true;
                        dis1 = GeomUtilities.GetDistance(face2, beamPos);
                        dis2 = GeomUtilities.GetDistance(face4, beamPos);
                        if (dis1 < dis2)
                        {
                            model.SideInput.HoriPos = insert_offset;
                        }
                        break;

                    case "南":
                        model.Side1 = true;
                        dis1 = GeomUtilities.GetDistance(face2, beamPos);
                        dis2 = GeomUtilities.GetDistance(face4, beamPos);
                        if (dis1 > dis2)
                        {
                            model.SideInput.HoriPos = insert_offset;
                        }
                        break;

                    case "東":
                        model.Side2 = true;
                        dis1 = GeomUtilities.GetDistance(face1, beamPos);
                        dis2 = GeomUtilities.GetDistance(face3, beamPos);
                        if (dis1 < dis2)
                        {
                            model.SideInput.HoriPos = insert_offset;
                        }
                        break;

                    case "西":
                        model.Side4 = true;
                        dis1 = GeomUtilities.GetDistance(face1, beamPos);
                        dis2 = GeomUtilities.GetDistance(face3, beamPos);
                        if (dis1 > dis2)
                        {
                            model.SideInput.HoriPos = insert_offset;
                        }
                        break;
                    default:
                        break;
                }
                #endregion

                colViewModel.PlacedInsertDataList.Add(model);
            }
        }

        /// <summary>
        /// 耐風梁方向を取得
        /// </summary>
        /// <param name="windproofBeam"></param>
        /// <param name="bJointAtE0"></param>
        /// <returns></returns>
        private string GetWindproofBeamDirection(FamilyInstance windproofBeam, bool bJointAtE0)
        {
            XYZ dir = ((windproofBeam.Location as LocationCurve).Curve as Line).Direction;
            if (Utilities.IsSameDirectionOnPlane(dir, XYZ.BasisX))
            {
                return bJointAtE0 ? "東" : "西";
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, -XYZ.BasisX))
            {
                return bJointAtE0 ? "西" : "東";
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, XYZ.BasisY))
            {
                return bJointAtE0 ? "北" : "南";
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, -XYZ.BasisY))
            {
                return bJointAtE0 ? "南" : "北";
            }
            else
            {
                return "";
            }
        }

        /// <summary>
        /// 耐風梁のインサートを作成・自動配置
        /// </summary>
        /// <param name="lst_Columns"></param>
        /// <returns></returns>
        private bool CreateWindproofBeamInserts(List<EditAttachedPartsColumnViewModel> lst_Columns)
        {
            EditAttachedPartViewModel insertData_M16 = new EditAttachedPartViewModel(_doc, Const.WINDPROOFBEAM_FAMILYNAME_M16, Const.WINDPROOFBEAM_TYPENAME, Const.ATTACHEDPARTS_TYPE.INSERT);
            EditAttachedPartViewModel insertData_M20 = new EditAttachedPartViewModel(_doc, Const.WINDPROOFBEAM_FAMILYNAME_M20, Const.WINDPROOFBEAM_TYPENAME, Const.ATTACHEDPARTS_TYPE.INSERT);

            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_WINDPROOF_PLACE_INSERT))
            {
                try
                {
                    t.Start();

                    if (!insertData_M16.Symbol.IsActive)
                        insertData_M16.Symbol.Activate();

                    if (!insertData_M20.Symbol.IsActive)
                        insertData_M20.Symbol.Activate();

                    int cnt = 0;
                    int size = lst_Columns.Count;

#if DEBUG
                    LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                        , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                        , LogUtility.DAYS_LIMIT);
#endif
                    foreach (EditAttachedPartsColumnViewModel columnData in lst_Columns)
                    {
                        // ステータス表示
                        Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CREATING_WINDPROOFBEAM_INSERT, ++cnt, size));
                        if (!_progress.UpdateCurrentNumber((int)WINDPROOFBEAM_SUBTYPE.PLACE_WINDPROOFINSERT, size, cnt))
                        {
                            return false;
                        }

                        List<EditInsertViewModel> lst_vm = columnData.PlacedInsertDataList.FindAll(x => x.AutoInsertType == (int)Const.AUTO_INSERT_TYPE.WINDPROOFBEAM).ToList();
                        if (lst_vm == null || lst_vm.Count <= 0)
                        {
                            continue;
                        }

                        foreach (EditInsertViewModel vm in lst_vm)
                        {
                            List<int> elementIdList = new List<int>();
                            EditAttachedPartViewModel insertData = vm.FamilyName == Const.WINDPROOFBEAM_FAMILYNAME_M16 ? insertData_M16 : insertData_M20;
                            int verTypeMulti = vm.SideInput.VerType == (int)Const.INSERT_SIDE_VERTICAL_TYPE.FROMLOWER || vm.SideInput.VerType == (int)Const.INSERT_SIDE_VERTICAL_TYPE.FROMCOLBOTTOM ? 1 : -1;

                            #region 1面インサート配置
                            // 1面
                            if (vm.Side1)
                            {
                                PlanarFace face = columnData.Faces[(int)Const.COLUMN_FACE.SIDE1];
                                GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, Const.COLUMN_FACE.SIDE1, out XYZ refDir, out XYZ offset);

                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        FamilyInstance instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X + i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Y,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
#if DEBUG
                                        log?.WriteLog(string.Format("インサート\"{0}\"(ID={1})が構造柱（ID={2}）の側面1(座標=({3}, {4}, {5}), 方向=({6}, {7}, {8}))に配置されました。"
                                            , insertData.Symbol.FamilyName
                                            , instance.Id
                                            , columnData.Column.Id
                                            , UnitUtils.ConvertFromInternalUnits(offset.X + i * vm.SideInput.HoriIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Y, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , refDir.X.ToString()
                                            , refDir.Y.ToString()
                                            , refDir.Z.ToString()));
#endif
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
#endregion

                            #region 2面インサート配置
                            // 2面
                            if (vm.Side2)
                            {
                                PlanarFace face = columnData.Faces[(int)Const.COLUMN_FACE.SIDE2];
                                GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, Const.COLUMN_FACE.SIDE2, out XYZ refDir, out XYZ offset);

                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        FamilyInstance instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X,
                                                offset.Y + i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
#if DEBUG
                                        log?.WriteLog(string.Format("インサート\"{0}\"(ID={1})が構造柱（ID={2}）の側面2(座標=({3}, {4}, {5}), 方向=({6}, {7}, {8}))に配置されました。"
                                            , insertData.Symbol.FamilyName
                                            , instance.Id
                                            , columnData.Column.Id
                                            , UnitUtils.ConvertFromInternalUnits(offset.X, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Y + i * vm.SideInput.HoriIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , refDir.X.ToString()
                                            , refDir.Y.ToString()
                                            , refDir.Z.ToString()));
#endif
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
#endregion

                            #region 3面インサート配置
                            // 3面
                            if (vm.Side3)
                            {
                                PlanarFace face = columnData.Faces[(int)Const.COLUMN_FACE.SIDE3];
                                GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, Const.COLUMN_FACE.SIDE3, out XYZ refDir, out XYZ offset);
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        FamilyInstance instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X - i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Y,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
#if DEBUG
                                        log?.WriteLog(string.Format("インサート\"{0}\"(ID={1})が構造柱（ID={2}）の側面3(座標=({3}, {4}, {5}), 方向=({6}, {7}, {8}))に配置されました。"
                                            , insertData.Symbol.FamilyName
                                            , instance.Id
                                            , columnData.Column.Id
                                            , UnitUtils.ConvertFromInternalUnits(offset.X - i * vm.SideInput.HoriIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Y, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , refDir.X.ToString()
                                            , refDir.Y.ToString()
                                            , refDir.Z.ToString()));
#endif
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
#endregion

                            #region 4面インサート配置
                            // 4面
                            if (vm.Side4)
                            {
                                PlanarFace face = columnData.Faces[(int)Const.COLUMN_FACE.SIDE4];
                                GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, Const.COLUMN_FACE.SIDE4, out XYZ refDir, out XYZ offset);
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        FamilyInstance instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X,
                                                offset.Y - i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
#if DEBUG
                                        log?.WriteLog(string.Format("インサート\"{0}\"(ID={1})が構造柱（ID={2}）の側面4(座標=({3}, {4}, {5}), 方向=({6}, {7}, {8}))に配置されました。"
                                            , insertData.Symbol.FamilyName
                                            , instance.Id
                                            , columnData.Column.Id
                                            , UnitUtils.ConvertFromInternalUnits(offset.X, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Y - i * vm.SideInput.HoriIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , UnitUtils.ConvertFromInternalUnits(offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit, UnitTypeId.Millimeters).ToString("N0")
                                            , refDir.X.ToString()
                                            , refDir.Y.ToString()
                                            , refDir.Z.ToString()));
#endif
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
#endregion

                            // 配置済みインサート情報作成
                            EditInsertViewModel placedInsertData = new EditInsertViewModel();
                            placedInsertData.DeepCopy(vm);
                            placedInsertData.AttachedPartsNo = insertData.AttachedPartsNo;
                            placedInsertData.ElementIdList = elementIdList;
                            columnData.PlacedInsertDataList.Remove(vm);
                            columnData.PlacedInsertDataList.Add(placedInsertData);
                        }
                    }

                    t.Commit();

                    if (App.thisApp.PlaceInsertDuplicateDetected)
                    {
                        App.thisApp.PlaceInsertDuplicateDetected = false;
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PLACEINSERT_DUPLICATE);
                        return false;
                    }

                    return true;
                }
                catch (Exception)
                {
                    t.RollBack();
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_FAILED_WINDPROOF_ATTACHEDPARTS);
                    return false;
                }
            }
        }

        /// <summary>
        /// 自動配置済み耐風梁のインサートを削除
        /// </summary>
        /// <param name="lst_Columns"></param>
        /// <returns></returns>
        private bool DeleteWindproofBeamInserts(List<EditAttachedPartsColumnViewModel> lst_Columns)
        {
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_WINDPROOF_DELETE_INSERT))
            {
                try
                {
                    t.Start();

                    int cnt = 0;
                    int size = lst_Columns.Count;

                    foreach (EditAttachedPartsColumnViewModel columnData in lst_Columns)
                    {
                        // ステータス表示
                        Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_DELETING_WINDPROOFBEAM_INSERT, ++cnt, size));
                        if (!_progress.UpdateCurrentNumber((int)WINDPROOFBEAM_SUBTYPE.DELETE_WINDPROOFINSERT, size, cnt))
                        {
                            return false;
                        }

                        List<EditInsertViewModel> delItem = columnData.PlacedInsertDataList.FindAll(x => x.AutoInsertType == (int)Const.AUTO_INSERT_TYPE.WINDPROOFBEAM).ToList();
                        if (delItem == null || delItem.Count <= 0)
                        {
                            continue;
                        }

                        List<ElementId> delIds = new List<ElementId>();
                        foreach (EditInsertViewModel item in delItem)
                        {
                            foreach (int id in item.ElementIdList)
                            {
                                ElementId elemId = new ElementId(id);
                                Element elem = _doc.GetElement(elemId);
                                if (elem != null && elem.IsValidObject)
                                    delIds.Add(elemId);
                            }

                            columnData.PlacedInsertDataList.Remove(item);
                        }

                        _doc.Delete(delIds);
                    }

                    t.Commit();

                    return true;
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
        }

        /// <summary>
        /// 拡張ストレージ更新
        /// </summary>
        /// <param name="columnList"></param>
        /// <returns></returns>
        private bool UpdateWindproofPlacedInsertInfo(List<EditAttachedPartsColumnViewModel> lst_Columns)
        {
            int cnt = 0;
            int size = lst_Columns.Count;

            foreach (EditAttachedPartsColumnViewModel columnData in lst_Columns)
            {
                // ステータス表示
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_STORAGE_WINDPROOFBEAM_INSERT, ++cnt, size));
                if (!_progress.UpdateCurrentNumber((int)WINDPROOFBEAM_SUBTYPE.STORAGE_WINDPROOFINSERT, size, cnt))
                {
                    return false;
                }
                if (columnData.PlacedInsertDataList != null && columnData.PlacedInsertDataList.Count > 0)
                {
                    App.thisApp.FsrpcColumnData.SetInsertData(_doc, columnData.Column, columnData.PlacedInsertDataList);
                }
            }

            return true;
        }

        /// <summary>
        /// インサート配置先の面情報を取得
        /// </summary>
        /// <param name="sideFace"></param>
        /// <param name="vm"></param>
        /// <param name="baseLevel"></param>
        /// <param name="topLevel"></param>
        /// <param name="sideFaceType"></param>
        /// <param name="refDir"></param>
        /// <param name="offset"></param>
        private void GetSideFaceInfo(PlanarFace sideFace, EditInsertViewModel vm, double baseLevel, double topLevel, Const.COLUMN_FACE sideFaceType, out XYZ refDir, out XYZ offset)
        {
            BoundingBoxUV box = sideFace.GetBoundingBox();
            UV centerUV = (box.Max + box.Min) / 2;
            XYZ min = sideFace.Evaluate(box.Min);
            XYZ max = sideFace.Evaluate(box.Max);
            XYZ center = sideFace.Evaluate(centerUV);
            XYZ normal = sideFace.ComputeNormal(centerUV);
            XYZ tmp = normal.CrossProduct(XYZ.BasisZ);
            refDir = new XYZ(-tmp.X, -tmp.Y, tmp.Z);

            offset = GetSideFaceOffset(vm, baseLevel, topLevel, sideFaceType, min, max, center);
        }

        /// <summary>
        /// インサート配置先の面オフセットを取得
        /// </summary>
        /// <param name="vm"></param>
        /// <param name="baseLevel"></param>
        /// <param name="topLevel"></param>
        /// <param name="sideFaceType"></param>
        /// <param name="min"></param>
        /// <param name="max"></param>
        /// <param name="center"></param>
        /// <returns></returns>
        private XYZ GetSideFaceOffset(EditInsertViewModel vm, double baseLevel, double topLevel, Const.COLUMN_FACE sideFaceType, XYZ min, XYZ max, XYZ center)
        {
            double x = 0, y = 0, z = 0;

            switch (sideFaceType)
            {
                case Const.COLUMN_FACE.SIDE1:
                    if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        x = min.X + vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        x = max.X - vm.SideInput.HoriPosInnerUnit;
                    else
                        x = center.X + vm.SideInput.HoriPosInnerUnit;

                    y = center.Y;
                    break;
                case Const.COLUMN_FACE.SIDE2:
                    x = center.X;

                    if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        y = min.Y + vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        y = max.Y - vm.SideInput.HoriPosInnerUnit;
                    else
                        y = center.Y + vm.SideInput.HoriPosInnerUnit;
                    break;
                case Const.COLUMN_FACE.SIDE3:
                    if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        x = min.X - vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        x = max.X + vm.SideInput.HoriPosInnerUnit;
                    else
                        x = center.X - vm.SideInput.HoriPosInnerUnit;

                    y = center.Y;
                    break;
                case Const.COLUMN_FACE.SIDE4:
                    x = center.X;

                    if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        y = min.Y - vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)Const.INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        y = max.Y + vm.SideInput.HoriPosInnerUnit;
                    else
                        y = center.Y - vm.SideInput.HoriPosInnerUnit;

                    break;
            }
            // Zは共通
            if (vm.SideInput.VerType == (int)Const.INSERT_SIDE_VERTICAL_TYPE.FROMLOWER)
                z = baseLevel + vm.SideInput.VerPosInnerUnit;
            else
                z = topLevel - vm.SideInput.VerPosInnerUnit;

            return new XYZ(x, y, z);
        }

        public string GetName()
        {
            return nameof(SetWindproofAttachedPartsEventHandler);
        }
    }
}
