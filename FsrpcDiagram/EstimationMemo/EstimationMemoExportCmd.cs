#region ライブラリ参照
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.ManagePcColumnPlan;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static FsrpcDiagram.Utils.Const;
using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
#endregion ライブラリ参照

namespace FsrpcDiagram.EstimationMemo
{
    /// <summary>
    /// 「部材図情報出力」コマンドの実装
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    class EstimationMemoExportCmd : IExternalCommand
    {
        private const string FILENAME_FORMAT = "積算メモ_{0}";
        private const string DATETIME_FORMAT = "yyyyMMddHHmmss";
        private const double WEILD_POS = 200;
        private string[] PARAMS =
        {
            "帯筋_呼び径",               // [0]
            "f帯筋枚数",                 // [1]
            "帯筋_直径",                 // [2]
            "主筋：芯1～芯2",            // [3]
            "せん断補強筋本数_W",        // [4]
            "せん断補強筋本数_D",        // [5]
            "f呼び名",                   // [6]
            "呼び径",                    // [7]
            "f継手本数",                 // [8]
        };
        ProgressManager _progress;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document doc = uidoc.Document;

            if (Utilities.IsParentDocument(doc) == false)
                return Result.Cancelled;

            // 部材図作成済みか確認
            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (opFlag != null && opFlag.CreatePcColumnPlan == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_UPDATEPCCOLUMNPLAN_FALSE);
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            // テンプレートファイルの確認
            string filePath = Path.Combine(FileManager.GetSettingFolderPath(), Const.ESTIMATIONMEMOTEMPLATE_FILENAME);
            if (File.Exists(filePath) == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ESTIMATIONMEMOEXPORT_TEMPLATENOTEXIST);
                return Result.Cancelled;
            }

            if (doc.IsWorkshared && doc.IsDetached == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PARENTMODEL_IS_NOTDETACTH);
                return Result.Cancelled;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog()
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                RestoreDirectory = true,
                OverwritePrompt = true,
                AddExtension = true,
                CheckPathExists = true,
                Filter = "Excel マクロ有効ブック|*.xlsm",
                FilterIndex = 1,
                FileName = string.Format(FILENAME_FORMAT, System.DateTime.Now.ToString(DATETIME_FORMAT)),
            };
            if (saveFileDialog.ShowDialog() != DialogResult.OK)
                return Result.Cancelled;

            // 既存ファイルの削除
            if (File.Exists(saveFileDialog.FileName))
            {
                while (true)
                {
                    try
                    {
                        File.Delete(saveFileDialog.FileName);
                        break;
                    }
                    catch (Exception)
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_ESTIMATIONMEMOEXPORT_UNABLEDELETEEXISTEDFILE);
                    }
                }
            }

            // 時間取得
            DateTime startTime = DateTime.Now;
            _progress = new ProgressManager(OPERATIONTYPE.ESTIMATIONMEMOEXPORT);
            _progress.Execute();
            FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
            ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);

            // 部材図情報を出力用情報に変換
            List<PcColumnPlanGroupSaveModel> groups = App.thisApp.FsrpcRelDiagram.GetChildList(doc);
            List<EstimationMemoColumnModel> memos = new List<EstimationMemoColumnModel>();
            if (ConvertData(uiapp, projectSetting, groups, memos) == false)
            {
                _progress.CloseProcess();
                Utilities.SetStatusText(Properties.Resources.MSG_OPERATION_CANCELED);
                return Result.Cancelled;
            }
            File.Copy(filePath, saveFileDialog.FileName, true);
            // 出力用情報をファイルに出力
            if (ExportData(saveFileDialog.FileName, memos) == false)
            {
                _progress.CloseProcess();
                Utilities.SetStatusText(Properties.Resources.MSG_OPERATION_CANCELED);
                return Result.Cancelled;
            }
            _progress.CloseProcess();
            DateTime endTime = DateTime.Now;
#if DEBUG
            TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif
            // 正常終了
            Utilities.ShowMessage(
                Properties.Resources.MSG_TITLE_INFO,
                Properties.Resources.MSG_ESTIMATIONMEMOEXPORT_FINISH,
                WINDLG.TaskDialogStandardButtons.Ok,
                WINDLG.TaskDialogStandardIcon.Information);
            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
            return Result.Succeeded;
        }

        /// <summary>
        /// PC部材ドキュメントから部材図情報の取得
        /// </summary>
        /// <param name="uiapp">UIアプリケーション</param>
        /// <param name="projectSetting">プロジェクト設定情報</param>
        /// <param name="groups">PC柱グループ一覧</param>
        /// <param name="memos">部材図情報</param>
        /// <returns>取得した部材図情報</returns>
        private bool ConvertData(UIApplication uiapp, ProjectSettingModel projectSetting, List<PcColumnPlanGroupSaveModel> groups, List<EstimationMemoColumnModel> memos)
        {
            Document doc = uiapp.ActiveUIDocument.Document;
            List<Level> levels = Utilities.GetLevelList(doc);
            for (int j = 0; j < groups.Count; j++)
            {
                Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_ESTIMATIONMEMOEXPORT_SUB_GETEXPORTDATA, j + 1, groups.Count));
                if (_progress.UpdateCurrentNumber((int)ESTIMATIONMEMOEXPORT_SUBTYPE.GET_EXPORT_DATA, groups.Count, j + 1) == false)
                    return false;
                PcColumnPlanGroupSaveModel child = groups[j];
                FamilyInstance firstColInstance = doc.GetElement(new ElementId(child.ColumnIdList.First())) as FamilyInstance;
                string mark = firstColInstance.Symbol.LookupParameter(Const.COLUMN_PARAM_MARK)?.AsString() ?? string.Empty;
                ElementId levelId = firstColInstance.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();
                Level level = levels.Find(x => x.Id == levelId);
                string levelName = Utilities.GetLevelNo(level?.Name) ?? string.Empty;
                string location = ColumnUtilities.GetLocationMark(firstColInstance) ?? string.Empty;
                int layerType = firstColInstance.LookupParameter(Const.REBAR_PARAM_LAYERTYPE).AsInteger();
                double throughLen = UnitUtils.ConvertFromInternalUnits(firstColInstance.LookupParameter(Const.REBAR_PARAM_THROUGHLENGTH).AsDouble(), UnitTypeId.Millimeters);
                double cutoffLen = UnitUtils.ConvertFromInternalUnits(firstColInstance.LookupParameter(Const.REBAR_PARAM_CUTOFFLENGTH).AsDouble(), UnitTypeId.Millimeters);

                // シート名用のインデックス
                string folder = FileManager.GetPcColumnPlanFolder(doc.PathName);
                string path = Path.Combine(folder, child.PcColumnFilePath);
                if (File.Exists(path) == false)
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_SHOW_NOTEXIST);
                    return false;
                }
                Document pcDoc = uiapp.Application.OpenDocumentFile(path);
                FamilyInstance pcColumn = Utilities.GetFamilyInstanceList(pcDoc, BuiltInCategory.OST_StructuralColumns, Const.PCCOLUMNPLAN_COLUMN_FAMILYNAME).First();
                PcColumnPlanGlobalParam globalParams = new PcColumnPlanGlobalParam(pcDoc);
                GetColumnData(pcDoc, projectSetting, pcColumn, globalParams, layerType, throughLen, cutoffLen
                    , out EstimationMemoRebarModel throughCol, out EstimationMemoRebarModel cutoffCol
                    , out EstimationMemoHoopModel rebarOuterHoop, out EstimationMemoHoopModel rebarInnerHoop1, out EstimationMemoHoopModel rebarInnerHoop2
                    , out EstimationMemoHoopModel jointOuterHoop, out EstimationMemoHoopModel jointInnerHoop1, out EstimationMemoHoopModel jointInnerHoop2
                    , out EstimationMemoFixedPlateModel joint, out EstimationMemoFixedPlateModel fixedPlate);
                pcDoc.Close(false);

                string groupId = Utilities.GetPcColumnGroupId(child.PcColumnGroupName);
                EstimationMemoColumnModel memo = new EstimationMemoColumnModel()
                {
                    SheetName = groupId,
                    PcName = groupId,
                    Mark = mark,
                    LevelName = levelName,
                    Location = location,
                    Rebars = new List<EstimationMemoRebarModel>()
                        {
                            throughCol,
                        },
                    Hoops = new List<EstimationMemoHoopModel>()
                        {
                            rebarOuterHoop,
                        },
                    Joints = null,
                    FixedPlates = new List<EstimationMemoFixedPlateModel>()
                        {
                            joint,
                        },
                    ShearRebars = null,
                };
                if (cutoffCol != null)
                    memo.Rebars.Add(cutoffCol);
                if (rebarInnerHoop1 != null)
                    memo.Hoops.Add(rebarInnerHoop1);
                if (rebarInnerHoop2 != null)
                    memo.Hoops.Add(rebarInnerHoop2);
                memo.Hoops.Add(jointOuterHoop);
                if (jointInnerHoop1 != null)
                    memo.Hoops.Add(jointInnerHoop1);
                if (jointInnerHoop2 != null)
                    memo.Hoops.Add(jointInnerHoop2);
                if (fixedPlate != null)
                    memo.FixedPlates.Add(fixedPlate);
                for (int i = 0; i < child.ColumnIdList.Count; i++)
                {
                    if (i == 0)
                        memos.Add(memo);
                    else
                    {
                        string sheetName = string.Format("{0}({1})", groupId, i + 1);
                        FamilyInstance instance = doc.GetElement(new ElementId(child.ColumnIdList[i])) as FamilyInstance;
                        location = ColumnUtilities.GetLocationMark(instance) ?? string.Empty;
                        memos.Add(new EstimationMemoColumnModel(sheetName, location, memo));
                    }
                }
            }
            return true;
        }

        private void GetColumnData(Document pcDoc, ProjectSettingModel projectSetting
            , FamilyInstance pcInstance, PcColumnPlanGlobalParam globalParams, int layerType, double throughLen, double cutoffLen
            , out EstimationMemoRebarModel throughColumn, out EstimationMemoRebarModel cutoffColumn
            , out EstimationMemoHoopModel rebarOuterHoop, out EstimationMemoHoopModel rebarInnerHoop1, out EstimationMemoHoopModel rebarInnerHoop2
            , out EstimationMemoHoopModel jointOuterHoop, out EstimationMemoHoopModel jointInnerHoop1, out EstimationMemoHoopModel jointInnerHoop2
            , out EstimationMemoFixedPlateModel joint, out EstimationMemoFixedPlateModel fixedPlate)
        {
            #region 主筋情報
            string rebarType = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[2]);   // "主筋：鉄筋種別"
            int iDiameter = globalParams.GetIntVal(PcColumnPlanGlobalParam.REBAR[1]);         // "主筋：呼び径"
            int noOfThroughCol = pcInstance.LookupParameter(PcColumnPlanInstanceParam.COLUMN_THROUGH_COUNT).AsInteger();
            throughColumn = new EstimationMemoRebarModel()
            {
                Shape = string.Empty,
                Part = string.Empty,
                RebarType = rebarType,
                Diameter = iDiameter.ToString(),
                Dimension1 = throughLen.ToString(),
                Dimension2 = string.Empty,
                Dimension3 = string.Empty,
                Dimension4 = string.Empty,
                Mark1 = string.Empty,
                Mark2 = string.Empty,
                Quantity = noOfThroughCol.ToString(),
            };
            int noOfCutoffCol = pcInstance.LookupParameter(PcColumnPlanInstanceParam.COLUMN_CUTOFF_COUNT).AsInteger();
            cutoffColumn = noOfCutoffCol == 0 ? null : new EstimationMemoRebarModel()
            {
                Shape = string.Empty,
                Part = string.Empty,
                RebarType = rebarType,
                Diameter = iDiameter.ToString(),
                Dimension1 = cutoffLen.ToString(),
                Dimension2 = string.Empty,
                Dimension3 = string.Empty,
                Dimension4 = string.Empty,
                Mark1 = string.Empty,
                Mark2 = string.Empty,
                Quantity = noOfCutoffCol.ToString(),
            };
            #endregion 主筋情報
            #region 帯筋（HOOP）情報
            List<ElementId> ids = pcInstance.GetSubComponentIds().ToList();
            FamilyInstance rebarHoop = null, jointHoop = null, lowestHoop = null, jointInstance = null;
            for (int i = 0; i < ids.Count; i++)
            {
                ElementId id = ids[i];
                FamilyInstance subInstance = pcDoc.GetElement(id) as FamilyInstance;
                if (Const.PCCOLUMNPLAN_HOOP_MAINREBARSET_TYPENAME == subInstance.Name)
                    rebarHoop = subInstance;
                else if (Const.PCCOLUMNPLAN_HOOP_JOINT_TYPENAME == subInstance.Name)
                    jointHoop = subInstance;
                else if (Const.PCCOLUMNPLAN_HOOP_BOTTOM_JOINT_TYPENAME == subInstance.Name)
                    lowestHoop = subInstance;
                else if (Const.PCCOLUMNPLAN_JOINTSET_TYPENAME == subInstance.Name)
                    jointInstance = subInstance;
            }
            bool isClose = globalParams.GetIntVal(PcColumnPlanGlobalParam.REBAR[11]) == default(int);     // "帯筋：形状_中子筋"
            int iRebarName = rebarHoop.LookupParameter(PARAMS[0]).AsInteger();                            // "帯筋_呼び径"
            double rebarHoopWidth = UnitUtils.ConvertFromInternalUnits(rebarHoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_WIDTH).AsDouble(), UnitTypeId.Millimeters);  // "帯筋_W"
            double rebarHoopDepth = UnitUtils.ConvertFromInternalUnits(rebarHoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_DEPTH).AsDouble(), UnitTypeId.Millimeters);  // "帯筋_D"
            bool isWidthEqualDepth = Utilities.IsNearlyEqual(rebarHoopWidth, rebarHoopDepth);
            int noOfRebarHoop = rebarHoop.LookupParameter(PARAMS[1]).AsInteger();                         // "f帯筋枚数"
            double rebarHoopDiameter = UnitUtils.ConvertFromInternalUnits(rebarHoop.LookupParameter(PARAMS[2]).AsDouble(), UnitTypeId.Millimeters);          // f直径         // "帯筋_直径" 
            rebarOuterHoop = new EstimationMemoHoopModel()
            {
                Type = EstimationMemoColumnModel.HOOPTYPE_CLOSE,
                Part = EstimationMemoColumnModel.HOOPPART_GENERAL,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[17]),  // "帯筋：主筋部_鉄筋種別"
                Diameter = iRebarName.ToString(),
                CornerR = PcColumnPlanGlobalParam.OUTER_R_VAL.ToString(),   // 帯筋：主筋部_外曲げR
                DimensionA = Math.Min(rebarHoopWidth, rebarHoopDepth).ToString(),   // Min(帯筋_W, 帯筋_W)
                DimensionB = Math.Max(rebarHoopWidth, rebarHoopDepth).ToString(),   // Max(帯筋_W, 帯筋_W)
                DimensionC = string.Empty,
                DimensionD = string.Empty,
                DimensionE = WEILD_POS.ToString(),                          // 200 (固定)
                DimensionF = string.Empty,
                Quantity = noOfRebarHoop.ToString(),                        // f帯筋枚数
            };
            double depth = UnitUtils.ConvertFromInternalUnits(globalParams.GetDoubleVal(PcColumnPlanGlobalParam.CONSTRUCTURE[4]), UnitTypeId.Millimeters);    // "PC：奥行"
            double width = UnitUtils.ConvertFromInternalUnits(globalParams.GetDoubleVal(PcColumnPlanGlobalParam.CONSTRUCTURE[3]), UnitTypeId.Millimeters);    // "PC：幅"
            double fukashi = UnitUtils.ConvertFromInternalUnits(globalParams.GetDoubleVal(PcColumnPlanGlobalParam.CONSTRUCTURE[6]), UnitTypeId.Millimeters);  // "PC：フカシ"
            double distanceBetweenRebar12 = UnitUtils.ConvertFromInternalUnits(globalParams.GetDoubleVal(PARAMS[3]), UnitTypeId.Millimeters);                 // "主筋：芯1～芯2"
            int noOfRebarHoopW = rebarHoop.LookupParameter(PARAMS[4]).AsInteger() - 2; // "せん断補強筋本数_W"
            if (noOfRebarHoopW > 2)
                noOfRebarHoopW = 2;
            int noOfRebarHoopD = rebarHoop.LookupParameter(PARAMS[5]).AsInteger() - 2; // "せん断補強筋本数_D"
            if (noOfRebarHoopD > 2)
                noOfRebarHoopD = 2;
            // 【F構造接合_帯筋(主筋部)セット】中：曲げR_〇d = 【F構造柱_PC柱】帯筋：主筋部_中子曲げR_〇d = 【グローバルパラメータ】帯筋：主筋部_中曲げR
            // 中：内曲げ半径 = (f呼び径 * 中：曲げR_〇d * 1 mm) / 2
            int iRebarInnerRadius = iRebarName * PcColumnPlanGlobalParam.INNER_R_VAL / 2;
            // 【F構造接合_帯筋(主筋部)セット】外：曲げR_〇d = 【F構造柱_PC柱】帯筋：主筋部_曲げR_〇d = 【グローバルパラメータ】帯筋：主筋部_外曲げR = OUTER_R_VAL
            // 外：内曲げ半径 = (f呼び径 * 外：曲げR_〇d * 1 mm) / 2
            int iRebarOuterRadius = iRebarName * PcColumnPlanGlobalParam.OUTER_R_VAL / 2;
            // B = PC_D - (主筋位置D + 主筋管距離D1 - 中：内曲げ半径 - f直径) * 2
            double iRebarDimB1 = noOfRebarHoopW == 0 ? 0 : noOfRebarHoopW == 1
                ? depth - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iRebarInnerRadius - rebarHoopDiameter) - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi - iRebarOuterRadius - rebarHoopDiameter)
                : depth - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iRebarInnerRadius - rebarHoopDiameter) * noOfRebarHoopW;
            double iRebarDimB2 = noOfRebarHoopD == 0 ? 0 : noOfRebarHoopD == 1
                ? width - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iRebarInnerRadius - rebarHoopDiameter) - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi - iRebarOuterRadius - rebarHoopDiameter)
                : width - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iRebarInnerRadius - rebarHoopDiameter) * noOfRebarHoopD;
            // C = f呼び径 * フック余長_〇d = 帯筋_呼び径 * 中：フック余長_〇d
            int iRebarHoopExtraLen = pcInstance.LookupParameter(PcColumnPlanInstanceParam.COLUMN_HOOP_TOP_HOOK_EXTRALENGTH).AsInteger();    // 中：フック余長_〇d
            int iRebarDimC = iRebarName * iRebarHoopExtraLen;                                                                               // フック長さ
            // D = 中：内曲げ半径 + f直径 + フック長
            double iRebarDimD = iRebarInnerRadius + rebarHoopDiameter + iRebarDimC;
            // F＝ (中：内曲げ半径 + f直径) * 2 
            double iRebarDimF = (iRebarInnerRadius + rebarHoopDiameter) * 2;
            bool isRebarHoopWidthDuplicateDepth = isWidthEqualDepth && (isClose == false || noOfRebarHoopW == noOfRebarHoopD);
            int iNoOfRebarInnerHoop1 = isRebarHoopWidthDuplicateDepth
                ? isClose ? ((int)Math.Floor((double)noOfRebarHoopW / 2 + 0.5)) * 2 : noOfRebarHoopW + noOfRebarHoopD
                : isClose ? (int)Math.Floor((double)noOfRebarHoopW / 2 + 0.5) : noOfRebarHoopW;
            int iNoOfRebarInnerHoop2 = isRebarHoopWidthDuplicateDepth
                ? 0
                : isClose ? (int)Math.Floor((double)noOfRebarHoopD / 2 + 0.5) : noOfRebarHoopD;
            rebarInnerHoop1 = iNoOfRebarInnerHoop1 == 0 ? null : new EstimationMemoHoopModel()
            {
                Type = isClose ? EstimationMemoColumnModel.HOOPTYPE_CLOSE : EstimationMemoColumnModel.HOOPTYPE_TIE,
                Part = EstimationMemoColumnModel.HOOPPART_GENERAL,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[17]), // "帯筋：主筋部_鉄筋種別"
                Diameter = iRebarName.ToString(),
                CornerR = PcColumnPlanGlobalParam.INNER_R_VAL.ToString(),                           // 帯筋：主筋部_中曲げR
                DimensionA = (isClose ? Math.Min(iRebarDimB1, rebarHoopWidth) : rebarHoopWidth).ToString(), // Min(帯筋_W, 帯筋_D)
                DimensionB = isClose ? Math.Max(iRebarDimB1, rebarHoopWidth).ToString() : string.Empty,     // Max(帯筋_W, 帯筋_D)
                DimensionC = isClose ? string.Empty : iRebarDimC.ToString(),
                DimensionD = isClose ? string.Empty : iRebarDimD.ToString(),
                DimensionE = isClose ? WEILD_POS.ToString() : string.Empty,       // 200（固定)
                DimensionF = isClose ? string.Empty : iRebarDimF.ToString(),
                Quantity = (noOfRebarHoop * iNoOfRebarInnerHoop1).ToString(),
            };
            rebarInnerHoop2 = iNoOfRebarInnerHoop2 == 0 ? null : new EstimationMemoHoopModel()
            {
                Type = isClose ? EstimationMemoColumnModel.HOOPTYPE_CLOSE : EstimationMemoColumnModel.HOOPTYPE_TIE,
                Part = EstimationMemoColumnModel.HOOPPART_GENERAL,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[17]),  // "帯筋：主筋部_鉄筋種別"
                Diameter = iRebarName.ToString(),
                CornerR = PcColumnPlanGlobalParam.INNER_R_VAL.ToString(),                           // 帯筋：主筋部_中曲げR
                DimensionA = (isClose ? Math.Min(iRebarDimB2, rebarHoopDepth) : rebarHoopDepth).ToString(), // Min(帯筋_W,帯筋_D) 
                DimensionB = isClose ? Math.Max(iRebarDimB2, rebarHoopDepth).ToString() : string.Empty,     // Max(帯筋_W,帯筋_D)
                DimensionC = isClose ? string.Empty : iRebarDimC.ToString(),
                DimensionD = isClose ? string.Empty : iRebarDimD.ToString(),
                DimensionE = isClose ? WEILD_POS.ToString() : string.Empty,       // 200 (固定)
                DimensionF = isClose ? string.Empty : iRebarDimF.ToString(),
                Quantity = (noOfRebarHoop * iNoOfRebarInnerHoop2).ToString(),
            };
            int iJointName = jointHoop.LookupParameter(PARAMS[0]).AsInteger();        // "帯筋_呼び径"
            double jointHoopWidth = UnitUtils.ConvertFromInternalUnits(jointHoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_WIDTH).AsDouble(), UnitTypeId.Millimeters);  // "帯筋_W"
            double jointHoopDepth = UnitUtils.ConvertFromInternalUnits(jointHoop.LookupParameter(Const.PCCOLUMNPLAN_HOOPREBARPARAM_DEPTH).AsDouble(), UnitTypeId.Millimeters);  // "帯筋_D"
            int noOfJointHoop = jointHoop.LookupParameter(PARAMS[1]).AsInteger();     // "f帯筋枚数"
            double jointHoopDiameter = UnitUtils.ConvertFromInternalUnits(jointHoop.LookupParameter(PARAMS[2]).AsDouble(), UnitTypeId.Millimeters);   // "帯筋_直径"  // f直径
            int noOfLowestHoop = lowestHoop.LookupParameter(PARAMS[1]).AsInteger();   // "f帯筋枚数"
            jointOuterHoop = new EstimationMemoHoopModel()
            {
                Type = EstimationMemoColumnModel.HOOPTYPE_CLOSE,
                Part = EstimationMemoColumnModel.HOOPPART_JOINT,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[25]), // "帯筋：継手部_鉄筋種別"
                Diameter = iJointName.ToString(),
                CornerR = projectSetting.CommonSetting.HoopJointOuterRadius.ToString(),     // 帯筋：継手部_外曲げR
                DimensionA = Math.Min(jointHoopWidth, jointHoopDepth).ToString(),           // Min(帯筋_W, 帯筋_D)
                DimensionB = Math.Max(jointHoopWidth, jointHoopDepth).ToString(),           // Max(帯筋_W, 帯筋_D)
                DimensionC = string.Empty,
                DimensionD = string.Empty,
                DimensionE = WEILD_POS.ToString(),                                          // 100 (固定)
                DimensionF = string.Empty,
                Quantity = (noOfJointHoop + noOfLowestHoop).ToString(),                     // f帯筋枚数（帯筋 ＋ 帯筋(最下部)）
            };
            int noOfJointHoopW = jointHoop.LookupParameter(PARAMS[4]).AsInteger() - 2; // "せん断補強筋本数_W"
            if (noOfJointHoopW > 2)
                noOfJointHoopW = 2;
            int noOfJointHoopD = jointHoop.LookupParameter(PARAMS[5]).AsInteger() - 2; // "せん断補強筋本数_D"
            if (noOfJointHoopD > 2)
                noOfJointHoopD = 2;
            int iJointHoopExtraLen = pcInstance.LookupParameter(PcColumnPlanInstanceParam.COLUMN_HOOP_JOINT_HOOK_EXTRALENGTH).AsInteger(); // 中：フック余長_〇d
            int iJointHookLen = iJointName * iJointHoopExtraLen;                    // フック長さ
            // 【F構造接合_帯筋(継手部)セット】中：曲げR_〇d = 【F構造柱_PC柱】帯筋：継手部_中子曲げR_〇d = 【グローバルパラメータ】帯筋：継手部_中曲げR
            // 中：内曲げ半径 = (f呼び径 * 中：曲げR_〇d * 1 mm) / 2
            int iJointInnerRadius = iJointName * projectSetting.CommonSetting.HoopJointInnerRadius / 2;
            // 【F構造接合_帯筋(継手部)セット】外：曲げR_〇d = 【F構造柱_PC柱】帯筋：継手部_曲げR_〇d = 【グローバルパラメータ】帯筋：継手部_外曲げR = 共有設定
            // 外：内曲げ半径 = (f呼び径 * 外：曲げR_〇d * 1 mm) / 2
            int iJointOuterRadius = iJointName * projectSetting.CommonSetting.HoopJointOuterRadius / 2;
            // B = PC_D - (主筋位置D + 主筋管距離D1 - 中：内曲げ半径 - f直径) * 2
            double iJointDimB1 = noOfJointHoopW == 0 ? 0 : noOfJointHoopW == 1
                ? depth - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iJointInnerRadius - jointHoopDiameter) - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi - iJointOuterRadius - jointHoopDiameter)
                : depth - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iJointInnerRadius - jointHoopDiameter) * noOfJointHoopW;
            double iJointDimB2 = noOfJointHoopD == 0 ? 0 : noOfJointHoopD == 1
                ? width - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iJointInnerRadius - jointHoopDiameter) - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi - iJointOuterRadius - jointHoopDiameter)
                : width - (Const.WINDPROOFBEAM_COLUMNMAINREBAR_TO_COLUMN + fukashi + distanceBetweenRebar12 - iJointInnerRadius - jointHoopDiameter) * noOfJointHoopD;
            // D = 中：内曲げ半径 + f直径 + フック長
            double iJointDimD = iJointInnerRadius + jointHoopDiameter + iJointHookLen;
            // F＝ (中：内曲げ半径 + f直径) * 2 
            double iJointDimF = (iJointInnerRadius + jointHoopDiameter) * 2;
            bool isJointHoopWidthDuplicateDepth = isWidthEqualDepth && (isClose == false || noOfJointHoopW == noOfJointHoopD);
            int noOfLowestHoopW = lowestHoop.LookupParameter(PARAMS[4]).AsInteger() - 2; // "せん断補強筋本数_W"
            if (noOfLowestHoopW > 2)
                noOfLowestHoopW = 2;
            int noOfLowestHoopD = lowestHoop.LookupParameter(PARAMS[5]).AsInteger() - 2; // "せん断補強筋本数_D"
            if (noOfLowestHoopD > 2)
                noOfLowestHoopD = 2;
            int iNoOfJointInnerHoop1 = isJointHoopWidthDuplicateDepth
                ? isClose ? ((int)Math.Floor((double)noOfJointHoopW / 2 + 0.5)) * 2 : noOfJointHoopW + noOfJointHoopD
                : isClose ? (int)Math.Floor((double)noOfJointHoopW / 2 + 0.5) : noOfJointHoopW;
            // 帯筋(最下部)の枚数を帯筋に統合
            iNoOfJointInnerHoop1 += isJointHoopWidthDuplicateDepth
                ? isClose ? ((int)Math.Floor((double)noOfLowestHoopW / 2 + 0.5)) * 2 : noOfLowestHoopW + noOfLowestHoopD
                : isClose ? (int)Math.Floor((double)noOfLowestHoopW / 2 + 0.5) : noOfLowestHoopW;
            int iNoOfJointInnerHoop2 = isJointHoopWidthDuplicateDepth
                ? 0
                : isClose ? (int)Math.Floor((double)noOfJointHoopD / 2 + 0.5) : noOfJointHoopD;
            // 帯筋(最下部)の枚数を帯筋に統合
            iNoOfJointInnerHoop2 += isJointHoopWidthDuplicateDepth
                ? 0
                : isClose ? (int)Math.Floor((double)noOfLowestHoopD / 2 + 0.5) : noOfLowestHoopD;
            jointInnerHoop1 = iNoOfJointInnerHoop1 == 0 ? null : new EstimationMemoHoopModel()
            {
                Type = isClose
                    ? EstimationMemoColumnModel.HOOPTYPE_CLOSE
                    : EstimationMemoColumnModel.HOOPTYPE_TIE,
                Part = EstimationMemoColumnModel.HOOPPART_JOINT,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[25]),  // "帯筋：継手部_鉄筋種別"
                Diameter = iJointName.ToString(),
                CornerR = projectSetting.CommonSetting.HoopJointInnerRadius.ToString(),             // "帯筋：継手部_中曲げR"
                DimensionA = (isClose ? Math.Min(iJointDimB1, jointHoopWidth) : jointHoopWidth).ToString(),
                DimensionB = isClose ? Math.Max(iJointDimB1, jointHoopWidth).ToString() : string.Empty,
                DimensionC = isClose ? string.Empty : iJointHookLen.ToString(),
                DimensionD = isClose ? string.Empty : iJointDimD.ToString(),
                DimensionE = isClose ? WEILD_POS.ToString() : string.Empty,             // 200 (固定)
                DimensionF = isClose ? string.Empty : iJointDimF.ToString(),
                Quantity = (noOfJointHoop * iNoOfJointInnerHoop1).ToString(),
            };
            jointInnerHoop2 = iNoOfJointInnerHoop2 == 0 ? null : new EstimationMemoHoopModel()
            {
                Type = isClose ? EstimationMemoColumnModel.HOOPTYPE_CLOSE : EstimationMemoColumnModel.HOOPTYPE_TIE,
                Part = EstimationMemoColumnModel.HOOPPART_JOINT,
                Material = globalParams.GetStringVal(PcColumnPlanGlobalParam.REBAR[25]),  // "帯筋：継手部_鉄筋種別"
                Diameter = iJointName.ToString(),
                CornerR = projectSetting.CommonSetting.HoopJointInnerRadius.ToString(),             // "帯筋：継手部_中曲げR"
                DimensionA = (isClose ? Math.Min(iJointDimB2, jointHoopDepth) : jointHoopDepth).ToString(),
                DimensionB = isClose ? Math.Max(iJointDimB2, jointHoopDepth).ToString() : string.Empty,
                DimensionC = isClose ? string.Empty : iJointHookLen.ToString(),
                DimensionD = isClose ? string.Empty : iJointDimD.ToString(),
                DimensionE = isClose ? WEILD_POS.ToString() : string.Empty,             // 200 (固定)
                DimensionF = isClose ? string.Empty : iJointDimF.ToString(),
                Quantity = (noOfJointHoop * iNoOfJointInnerHoop2).ToString(),
            };
            #endregion 帯筋（HOOP）情報
            #region 定着PL情報
            // 定着PLの設定
            joint = null;
            if (jointInstance != null)
                joint = new EstimationMemoFixedPlateModel()
                {
                    Type = jointInstance.LookupParameter(PARAMS[6]).AsString(),
                    Diameter = jointInstance.LookupParameter(PARAMS[7]).AsInteger().ToString(),
                    Quantity = jointInstance.LookupParameter(PARAMS[8]).AsInteger().ToString(),
                };
            fixedPlate = null;
            if (layerType == (int)LAYER_TYPE.TOP || layerType == (int)LAYER_TYPE.BOTTOMANDTOP)
                fixedPlate = new EstimationMemoFixedPlateModel()
                {
                    Type = projectSetting.CommonSetting.FixedPlateName,
                    Diameter = iDiameter.ToString(),
                    Quantity = noOfThroughCol.ToString(),
                };
            #endregion 定着PL情報
        }

        private bool ExportData(string filePath, List<EstimationMemoColumnModel> memos)
        {
            EstimationMemoExcelBookOperator bookOperator = new EstimationMemoExcelBookOperator();
            if (bookOperator.Open(filePath, Utilities.GetMainWindowHandle()) == false)
                return false;
            if (bookOperator.ExportSheets(_progress, memos) == false)
            {
                bookOperator.Close(false);
                File.Delete(filePath);
                return false;
            }
            bookOperator.Close(true);
            return true;
        }
    }
}
