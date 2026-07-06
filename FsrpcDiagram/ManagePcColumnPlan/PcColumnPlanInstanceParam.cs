using Autodesk.Revit.DB;
using FsrpcDiagram.ManagePcColumnPlan.Failure;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Linq;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    /// <summary>
    /// 部材図内インスタンスパラメータ設定クラス
    /// </summary>
    public class PcColumnPlanInstanceParam : PcColumnPlanOpeationBase
    {
        readonly string COLUMN_LOWER_REBARDIAMETER = "下階主筋：呼び径";

        readonly string COLUMN_REBAR_X1COUNT = "主筋：X1段筋本数";
        readonly string COLUMN_REBAR_X2COUNT = "主筋：X2段筋本数";
        readonly string COLUMN_REBAR_Y1COUNT = "主筋：Y1段筋本数";
        readonly string COLUMN_REBAR_Y2COUNT = "主筋：Y2段筋本数";

        public static readonly string COLUMN_THROUGH_COUNT = "主筋：通し筋本数";
        public static readonly string COLUMN_CUTOFF_COUNT = "主筋：中止まり筋本数";

        readonly string COLUMN_TOP_CUTOFF_EXIST = "主筋：最上層中止まり筋存在";

        public static readonly string COLUMN_HOOP_TOP_HOOK_EXTRALENGTH = "帯筋：主筋部_中子フック余長_〇d";
        public static readonly string COLUMN_HOOP_JOINT_HOOK_EXTRALENGTH = "帯筋：継手部_中子フック余長_〇d";

        readonly string COLUMN_SUBREBAR_YLENGTH = "補助：上下長さ";
        readonly string COLUMN_SUBREBAR_XLENGTH = "補助：左右長さ";
        readonly string COLUMN_SUBREBAR_YBOTTOM = "補助：上下下端";
        readonly string COLUMN_SUBREBAR_XBOTTOM = "補助：左右下端";

        readonly string COLUMN_CUTOFF_LENGTH = "カットオフ長さ";
        readonly string COLUMN_THROUGH_LENGTH = "通し筋長さ";

        readonly string COLUMN_IS_LOWERCOLUMN = "下層柱";
        readonly string COLUMN_IS_UPPERCOLUMN = "上層柱";

        readonly string COLUMN_IS_LOWESTCOLUMN_REBAR = "最下層柱_主筋用";
        readonly string COLUMN_IS_HIGHESTCOLUMN_REBAR = "最上層柱_主筋用";

        readonly string COLUMN_IS_CUTFFISFROMTOP = "中止まり筋上";


        readonly string COLUMN_UPPERCOLUMN_LENGTH = "上層柱高さ";
        readonly string COLUMN_LOWERCOLUMN_LENGTH = "下層柱高さ";

        readonly string COLUMN_CLEARANCE = "クリアランス";

        readonly string COLUMN_SUBREBAR_TOPCOUNT = "補助筋柱頭本数";
        readonly string COLUMN_SUBREBAR_BOTTOMCOUNT = "補助筋柱脚本数";

        readonly int COLUMN_HOOP_JOINT_HOOK_EXTRALENGTH_VAL = 4;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public PcColumnPlanInstanceParam(Document doc) : base(doc)
        {
        }

        public bool SetInstanceParameter(PcColumnPlanColumnModel columnData, CommonSettingModel commonSetting, string groupName)
        {
            // 柱に設定
            if (!SetColumnInstanceParameter(columnData, commonSetting))
                return false;

            // 打設方向が横向きなら通芯のXYを更新
            if (!SetGridName(columnData.CastDirection))
                return false;

            // シートの番号・コンクリート強度を更新
            string concreteStrength = Utilities.GetConcreteStrength(columnData.Column.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM).AsValueString());
            if (!SetSheetParameter(groupName, concreteStrength))
                return false;

            return true;
        }

        /// <summary>
        /// 更新時処理
        /// </summary>
        /// <param name="groupName"></param>
        /// <returns></returns>
        public bool SetInstanceParameter(string groupName)
        {
            // シートの番号を更新
            return SetSheetParameter(groupName);
        }



        /// <summary>
        /// 柱設定
        /// </summary>
        /// <param name="columnData"></param>
        /// <param name="commonSetting"></param>
        /// <returns></returns>
        bool SetColumnInstanceParameter(PcColumnPlanColumnModel columnData, CommonSettingModel commonSetting)
        {
            Level sleeveLevel = Utilities.GetLevelList(_doc).Find(x => x.Name == Const.PCCOLUMNPLAN_TEMP_SLEELEVELNAME);
            if (sleeveLevel == null)
                return false;

            try
            {
                using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SET_COLUMNPARAM))
                {
                    FailureHandlingOptions failureOpt = t.GetFailureHandlingOptions();
                    UpdatePcColumnPlanFailure failure = new UpdatePcColumnPlanFailure();
                    failureOpt.SetFailuresPreprocessor(failure);
                    t.SetFailureHandlingOptions(failureOpt);
                    t.Start();

                    // 基準レベルオフセット
                    double offset = GetOffset(columnData);
                    //if(columnData.IsSplitTopColumn)
                    //{
                    //	// 分割されている柱の上層柱→「分割高さ」+「床クリアランス」*2 -15mm
                    //	offset =
                    //		columnData.Column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble() +
                    //		columnData.MarkSetting.SlabClearanceInternalUnits * 2 - UnitUtils.ConvertToInternalUnits(Const.MARK_SLABCLEARANCE_DEFAULT, DisplayUnitType.DUT_MILLIMETERS);
                    //}
                    //else
                    //{
                    //	// 分割されていない、もしくは下層柱→「床クリアランス」-15mm
                    //	offset = columnData.MarkSetting.SlabClearanceInternalUnits - UnitUtils.ConvertToInternalUnits(Const.MARK_SLABCLEARANCE_DEFAULT, DisplayUnitType.DUT_MILLIMETERS);	
                    //}
                    ColumnUtilities.SetBaseLevelOffset(_column, offset);

                    // スラブ断面図レベルの高さをoffset+300mmとする
                    sleeveLevel.Elevation = offset + Const.PCCOLUMNPLAN_SLEEVELEVELHEIGHT_FROMCOLUMNBOTTOM;

                    // 下階主筋：呼び径
                    _column.LookupParameter(COLUMN_LOWER_REBARDIAMETER).Set(columnData.RebarDiameterForSleeve);

                    // 主筋本数
                    // X/Yは打設方向によって取得済み
                    _column.LookupParameter(COLUMN_REBAR_X1COUNT).Set(columnData.OriginalLayerType == Const.LAYER_TYPE.TOP ? columnData.X1TopRebar : columnData.X1BottomRebar);
                    _column.LookupParameter(COLUMN_REBAR_X2COUNT).Set(columnData.OriginalLayerType == Const.LAYER_TYPE.TOP ? columnData.X2TopRebar : columnData.X2BottomRebar);
                    _column.LookupParameter(COLUMN_REBAR_Y1COUNT).Set(columnData.OriginalLayerType == Const.LAYER_TYPE.TOP ? columnData.Y1TopRebar : columnData.Y1BottomRebar);
                    _column.LookupParameter(COLUMN_REBAR_Y2COUNT).Set(columnData.OriginalLayerType == Const.LAYER_TYPE.TOP ? columnData.Y2TopRebar : columnData.Y2BottomRebar);

                    // 通し筋本数
                    _column.LookupParameter(COLUMN_THROUGH_COUNT).Set(columnData.ThroughCount);

                    // 中止まり筋本数
                    _column.LookupParameter(COLUMN_CUTOFF_COUNT).Set(columnData.CutoffCount);


                    // 最上層中止まり筋存在
                    _column.LookupParameter(COLUMN_TOP_CUTOFF_EXIST).Set((columnData.LayerType == Const.LAYER_TYPE.TOP && columnData.HasCutOff) ? 1 : 0);

                    // 帯筋：主筋部_中子フック余長_〇d
                    _column.LookupParameter(COLUMN_HOOP_TOP_HOOK_EXTRALENGTH).Set(COLUMN_HOOP_JOINT_HOOK_EXTRALENGTH_VAL);

                    // 帯筋：継手部_中子フック余長_〇d
                    _column.LookupParameter(COLUMN_HOOP_JOINT_HOOK_EXTRALENGTH).Set(
                        ColumnUtilities.IsHighStrengthHoop(columnData.Column) ? commonSetting.HighStrengthHoopJointHookExtraLength : commonSetting.HoopJointHookExtraLength);

                    // 補助筋　上下左右長さ、下端
                    _column.LookupParameter(COLUMN_SUBREBAR_XLENGTH).Set(columnData.SubRebar_XLength);
                    _column.LookupParameter(COLUMN_SUBREBAR_YLENGTH).Set(columnData.SubRebar_YLength);
                    _column.LookupParameter(COLUMN_SUBREBAR_XBOTTOM).Set(columnData.SubRebar_XBottom);
                    _column.LookupParameter(COLUMN_SUBREBAR_YBOTTOM).Set(columnData.SubRebar_YBottom);

                    // 中止まり筋長さ
                    _column.LookupParameter(COLUMN_CUTOFF_LENGTH).Set(columnData.Column.LookupParameter(Const.REBARFAMILY_PARAM_CUTOFFLENGTH).AsDouble());
                    // 通し筋長さ
                    _column.LookupParameter(COLUMN_THROUGH_LENGTH).Set(columnData.Column.LookupParameter(Const.REBARFAMILY_PARAM_THROUGHLENGTH).AsDouble());

                    // 下層柱
                    _column.LookupParameter(COLUMN_IS_LOWERCOLUMN).Set(columnData.IsSplitBottomColumn ? 1 : 0);
                    // 上層柱
                    _column.LookupParameter(COLUMN_IS_UPPERCOLUMN).Set(columnData.IsSplitTopColumn ? 1 : 0);

                    // 最下層柱_主筋用
                    _column.LookupParameter(COLUMN_IS_LOWESTCOLUMN_REBAR).Set((columnData.LayerType == Const.LAYER_TYPE.BOTTOM || columnData.LayerType == Const.LAYER_TYPE.BOTTOMANDTOP) ? 1 : 0);

                    // 最上層柱_主筋用
                    // 最上層で分割されている下層柱でもTRUE
                    bool isTop = columnData.LayerType == Const.LAYER_TYPE.TOP || (columnData.SplitTopColumn != null && columnData.SplitTopColumn.LayerType == Const.LAYER_TYPE.TOP);
                    _column.LookupParameter(COLUMN_IS_HIGHESTCOLUMN_REBAR).Set(isTop ? 1 : 0);

                    // 中止まり筋上
                    bool isCutoffFromTop = columnData.OriginalLayerType == Const.LAYER_TYPE.TOP;
                    _column.LookupParameter(COLUMN_IS_CUTFFISFROMTOP).Set(isCutoffFromTop ? 1 : 0);

                    // 上層柱高さ
                    if (columnData.SplitTopColumn != null)
                        _column.LookupParameter(COLUMN_UPPERCOLUMN_LENGTH).Set(ColumnUtilities.GetHeight(columnData.SplitTopColumn.Column));

                    // 下層柱高さ
                    if (columnData.SplitBottomColumn != null)
                        _column.LookupParameter(COLUMN_LOWERCOLUMN_LENGTH).Set(ColumnUtilities.GetHeight(columnData.SplitBottomColumn.Column));


                    // クリアランス
                    _column.LookupParameter(COLUMN_CLEARANCE).Set(columnData.MarkSetting.SlabClearanceInternalUnits);

                    // 補助筋柱頭本数
                    _column.LookupParameter(COLUMN_SUBREBAR_TOPCOUNT).Set(/*columnData.MarkSetting.SupplementRebar ? */columnData.SubRebar_TopCount/* : 0*/);

                    // 補助筋柱脚本数
                    _column.LookupParameter(COLUMN_SUBREBAR_BOTTOMCOUNT).Set(/*columnData.MarkSetting.SupplementRebar ? */columnData.SubRebar_BottomCount/* : 0*/);

                    // 250829
                    if (_column.LookupParameter("最大本数(X)") != null) {
                        _column.LookupParameter("最大本数(X)").Set(columnData.MaxXCount);
                        _column.LookupParameter("最大本数(Y)").Set(columnData.MaxYCount);

                        _column.LookupParameter("Dx_2").Set(columnData.Width);
                        _column.LookupParameter("Dy_2").Set(columnData.Depth);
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
        /// 通芯名称更新
        /// </summary>
        /// <param name="direction"></param>
        /// <returns></returns>
        bool SetGridName(Const.CASTDIRECTION_TYPE direction)
        {
            if (direction == Const.CASTDIRECTION_TYPE.LEFT ||
                direction == Const.CASTDIRECTION_TYPE.RIGHT)
            {

                Grid horiGrid = Utilities.GetGridList(_doc, true, false).Find(x => x.Name == "Y");
                Grid verGrid = Utilities.GetGridList(_doc, false, false).Find(x => x.Name == "X");

                try
                {
                    using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_UPDATE_GRIDNAME))
                    {
                        // 一旦テンポラリ名称
                        t.Start();
                        verGrid.Name = "Y_temp";
                        t.Commit();

                        t.Start();
                        horiGrid.Name = "X";
                        verGrid.Name = "Y";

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

        bool SetSheetParameter(string groupName, string concreteStrength = null)
        {
            // シートの番号を更新
            ViewSheet sheet = Utilities.GetViewByName(_doc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_SET_SHEETPARAM))
            {
                try
                {
                    t.Start();
                    sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(groupName);

                    if (concreteStrength != null)
                    {
                        Element titleBlock = Utilities.GetTitleBlock(_doc, sheet);
                        titleBlock.LookupParameter(Const.PCCOLUMNPLAN_SHEETPARAM_CONCRETESTRENGTH).Set(string.Format(Const.PCCOLUMNPLAN_SHEETPARAM_CONCRETESTRENGTH_VALFMT, concreteStrength));
                    }
                    t.Commit();
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }


            return true;
        }
    }
}
