using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.Models
{
    public class PcColumnPlanColumnModel : MainRebarColumnModel
    {
        /// <summary>
        /// 柱の配置タイプ
        /// </summary>
        public enum POSITION_TYPE
        {
            CORNER = 0,     // コーナー
            INNER,          // 内部
            SIDE_TOP,       // 上側の端
            SIDE_BOTTOM,    // 下側の端
            SIDE_LEFT,      // 左側の端
            SIDE_RIGHT,     // 右側の端
        }

        public POSITION_TYPE PositionType;

        /// <summary>
        /// 塩ビ向きが上下か(構造モデル内で。部材図では打設方向によって変わる)
        /// </summary>
        public bool IsVinylDirectionTopAndBottom
        {
            get
            {
                switch (PositionType)
                {
                    // コーナーか内部なら打設方向と同じ方法
                    case POSITION_TYPE.CORNER:
                    case POSITION_TYPE.INNER:
                    default:
                        return IsCastTopOrBottom;

                    // 左右端なら上下
                    case POSITION_TYPE.SIDE_LEFT:
                    case POSITION_TYPE.SIDE_RIGHT:
                        return true;

                    // 上下端なら左右
                    case POSITION_TYPE.SIDE_TOP:
                    case POSITION_TYPE.SIDE_BOTTOM:
                        return false;
                }
            }
        }

        /// <summary>
        /// 部材図で塩ビ向きが上下か
        /// </summary>
        public bool IsVinylDirectionTopAndBottomPcColumnPlan
        {
            get
            {
                //return (IsCastTopOrBottom ? IsVinylDirectionTopAndBottom : !IsVinylDirectionTopAndBottom);
                // フェーズ2：上下に変更
                return true;
            }
        }

        /// <summary>
        /// 2‐2主筋の塩ビ向きが内側向きか
        /// X1 = 4 && X2 = 4 && Y1 = 4 && Y2 = 4の場合、2‐2の塩ビ向きが内向き
        /// 上記以外は外向き
        /// </summary>
        public bool Is22VinylDirectionInside
        {
            get
            {
                return (X1BottomRebar == 4 && X2BottomRebar == 4 && Y1BottomRebar == 4 && Y2BottomRebar == 4);
            }
        }


        /// <summary>
        /// 打設方向
        /// </summary>
        public CASTDIRECTION_TYPE CastDirection;

        public bool IsCastTopOrBottom
        {
            get { return CastDirection == CASTDIRECTION_TYPE.TOP || CastDirection == CASTDIRECTION_TYPE.BOTTOM; }
        }

        public bool IsChamfering;
        /// <summary>
        /// コーナーガード4隅有無
        /// </summary>
        public bool CornerGuardLeftTop;
        public bool CornerGuardRightTop;
        public bool CornerGuardLeftBottom;
        public bool CornerGuardRightBottom;

        /// <summary>
        /// コーナーガード高さ
        /// </summary>
        public double CornerGuardHeightInnerUnit;

        /// <summary>
        /// コーナーガード下端高さ
        /// mm
        /// </summary>
        public double CornerGuardBottomHeight;
        public double CornerGuardBottomHeightInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(CornerGuardBottomHeight, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 符号
        /// </summary>
        public string Mark;

        /// <summary>
        /// 部材名称
        /// </summary>
        public string PcName;

        /// <summary>
        /// 分割された上層柱か
        /// </summary>
        public bool IsSplitTopColumn;

        /// <summary>
        /// 分割された上層柱の場合、下層柱の情報
        /// </summary>
        public PcColumnPlanColumnModel SplitBottomColumn = null;

        /// <summary>
        /// 分割された下層柱か
        /// </summary>
        public bool IsSplitBottomColumn;

        /// <summary>
        /// 分割された下層柱の場合、上層柱の情報
        /// </summary>
        public PcColumnPlanColumnModel SplitTopColumn = null;

        /// <summary>
        /// 符号単位の設定
        /// </summary>
        public MarkSettingModel MarkSetting;

        /// <summary>
        /// 層タイプ
        /// </summary>
        public LAYER_TYPE LayerType;

        /// <summary>
        /// 変換前の層タイプ
        /// </summary>
        public LAYER_TYPE OriginalLayerType;

        /// <summary>
        /// 下階の柱頭主筋径
        /// 最下層の場合は自身の径
        /// 最下層で上下分割している場合は
        /// </summary>
        public int RebarDiameterForSleeve;

        /// <summary>
        /// 配置インサート情報
        /// </summary>
        public List<EditInsertViewModel> PlacedInsertList;

        /// <summary>
        /// 配置避雷導体用電線情報
        /// </summary>
        public EditConductorViewModel PlacedConductorData;


        #region 符号で同じ情報
        /// <summary>
        /// 部材図のXYで保持する。
        /// 打設方向による
        /// </summary>
        public int X1TopRebar;
        public int X2TopRebar;
        public int Y1TopRebar;
        public int Y2TopRebar;

        public int X1BottomRebar;
        public int X2BottomRebar;
        public int Y1BottomRebar;
        public int Y2BottomRebar;

        //250829
        public int MaxXCount;
        public int MaxYCount;
        public double Width;
        public double Depth;

        /// <summary>
        /// 主筋2-2が中止まり筋か否か
        /// </summary>
        public bool? Is2_2Cut
        {
            get
            {
                if (X2TopRebar >= 4 && X2BottomRebar >= 4)
                    return false;       // 通し筋
                if ((X2TopRebar >= 4 && X2BottomRebar < 4) ||
                    (X2TopRebar < 4 && X2BottomRebar >= 4))
                    return true;        // 中止まり筋

                // 2-2がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋1-3が中止まり筋か否か
        /// </summary>
        public bool? Is1_3Cut
        {
            get
            {
                if (X1TopRebar >= 6 && X1BottomRebar >= 6)
                    return false;       // 通し筋
                if ((X1TopRebar >= 6 && X1BottomRebar < 6) ||
                    (X1TopRebar < 6 && X1BottomRebar >= 6))
                    return true;        // 中止まり筋

                // 1-3がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋1-4が中止まり筋か否か
        /// </summary>
        public bool? Is1_4Cut
        {
            get
            {
                if (X1TopRebar >= 8 && X1BottomRebar >= 8)
                    return false;       // 通し筋
                if ((X1TopRebar >= 8 && X1BottomRebar < 8) ||
                    (X1TopRebar < 8 && X1BottomRebar >= 8))
                    return true;        // 中止まり筋

                // 1-4がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋2-3が中止まり筋か否か
        /// </summary>
        public bool? Is2_3Cut
        {
            get
            {
                if (X2TopRebar >= 6 && X2BottomRebar >= 6)
                    return false;      // 通し筋
                if ((X2TopRebar >= 6 && X2BottomRebar < 6) ||
                    (X2TopRebar < 6 && X2BottomRebar >= 6))
                    return true;        // 中止まり筋

                // 2-3がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋2-4が中止まり筋か否か
        /// </summary>
        public bool? Is2_4Cut
        {
            get
            {
                if (X2TopRebar >= 8 && X2BottomRebar >= 8)
                    return false;      // 通し筋
                if ((X2TopRebar >= 8 && X2BottomRebar < 8) ||
                    (X2TopRebar < 8 && X2BottomRebar >= 8))
                    return true;        // 中止まり筋

                // 2-4がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋3-1が中止まり筋か否か
        /// </summary>
        public bool? Is3_1Cut
        {
            get
            {
                if (Y1TopRebar >= 6 && Y1BottomRebar >= 6)
                    return false;       // 通し筋
                if ((Y1TopRebar >= 6 && Y1BottomRebar < 6) ||
                    (Y1TopRebar < 6 && Y1BottomRebar >= 6))
                    return true;        // 中止まり筋

                // 3-1がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋3-2が中止まり筋か否か
        /// </summary>
        public bool? Is3_2Cut
        {
            get
            {
                if (Y2TopRebar >= 6 && Y2BottomRebar >= 6)
                    return false;       // 通し筋
                if ((Y2TopRebar >= 6 && Y2BottomRebar < 6) ||
                    (Y2TopRebar < 6 && Y2BottomRebar >= 6))
                    return true;        // 中止まり筋

                // 3-2がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋4-1が中止まり筋か否か
        /// </summary>
        public bool? Is4_1Cut
        {
            get
            {
                if (Y1TopRebar >= 8 && Y1BottomRebar >= 8)
                    return false;       // 通し筋
                if ((Y1TopRebar >= 8 && Y1BottomRebar < 8) ||
                    (Y1TopRebar < 8 && Y1BottomRebar >= 8))
                    return true;        // 中止まり筋

                // 4-1がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// 主筋4-2が中止まり筋か否か
        /// </summary>
        public bool? Is4_2Cut
        {
            get
            {
                if (Y2TopRebar >= 8 && Y2BottomRebar >= 8)
                    return false;       // 通し筋
                if ((Y2TopRebar >= 8 && Y2BottomRebar < 8) ||
                    (Y2TopRebar < 8 && Y2BottomRebar >= 8))
                    return true;        // 中止まり筋

                // 4-2がない
                //return false;
                return null;
            }
        }

        /// <summary>
        /// X1方向の中央が中止まり筋か
        /// </summary>
        public bool? IsX1CenterCut
        {
            get
            {
                // 上が奇数で、下が偶数　もしくは
                // 上が偶数で、下が奇数→中止まり筋
                if ((X1TopRebar % 2 == 0 && X1BottomRebar % 2 == 1) ||
                    (X1TopRebar % 2 == 1 && X1BottomRebar % 2 == 0))
                    return true;
                // 上下とも奇数→通し筋(分割柱で存在する)
                else if (X1TopRebar % 2 == 1 && X1BottomRebar % 2 == 1)
                    return false;

                // X1中央が存在しない
                return null;
            }
        }

        /// <summary>
        /// X2方向の中央が中止まり筋か
        /// </summary>
        public bool? IsX2CenterCut
        {
            get
            {
                // 上が奇数で、下が偶数　もしくは
                // 上が偶数で、下が奇数→中止まり筋
                if ((X2TopRebar % 2 == 0 && X2BottomRebar % 2 == 1) ||
                    (X2TopRebar % 2 == 1 && X2BottomRebar % 2 == 0))
                    return true;
                // 上下とも奇数→通し筋(分割柱で存在する)
                else if (X2TopRebar % 2 == 1 && X2BottomRebar % 2 == 1)
                    return false;

                // X2中央が存在しない
                return null;
            }
        }

        /// <summary>
        /// Y1方向の中央が中止まり筋か
        /// </summary>
        public bool? IsY1CenterCut
        {
            get
            {
                // 上が奇数で、下が偶数　もしくは
                // 上が偶数で、下が奇数→中止まり筋
                if ((Y1TopRebar % 2 == 0 && Y1BottomRebar % 2 == 1) ||
                    (Y1TopRebar % 2 == 1 && Y1BottomRebar % 2 == 0))
                    return true;
                // 上下とも奇数→通し筋(分割柱で存在する)
                else if (Y1TopRebar % 2 == 1 && Y1BottomRebar % 2 == 1)
                    return false;

                // Y1中央が存在しない
                return null;
            }
        }

        /// <summary>
        /// Y2方向の中央が中止まり筋か
        /// </summary>
        public bool? IsY2CenterCut
        {
            get
            {
                // 上が奇数で、下が偶数　もしくは
                // 上が偶数で、下が奇数→中止まり筋
                if ((Y2TopRebar % 2 == 0 && Y2BottomRebar % 2 == 1) ||
                    (Y2TopRebar % 2 == 1 && Y2BottomRebar % 2 == 0))
                    return true;
                // 上下とも奇数→通し筋(分割柱で存在する)
                else if (Y2TopRebar % 2 == 1 && Y2BottomRebar % 2 == 1)
                    return false;

                // Y2中央が存在しない
                return null;
            }
        }


        /// <summary>
        /// 中止まり筋が存在するか
        /// </summary>
        public bool HasCutOff
        {
            get
            {
                return
                    (Is2_2Cut == true) ||
                    (Is1_3Cut == true) ||
                    (Is1_4Cut == true) ||
                    (Is2_3Cut == true) ||
                    (Is2_4Cut == true) ||
                    (Is3_1Cut == true) ||
                    (Is3_2Cut == true) ||
                    (Is4_1Cut == true) ||
                    (Is4_2Cut == true) ||
                    (IsX1CenterCut == true) ||
                    (IsX2CenterCut == true) ||
                    (IsY1CenterCut == true) ||
                    (IsY2CenterCut == true);
            }
        }

        /// <summary>
        /// 中止まり筋本数
        /// </summary>
        public int CutoffCount
        {
            get
            {
                return
                    (Is1_3Cut == true ? 4 : 0) +
                    (Is1_4Cut == true ? 4 : 0) +
                    (Is2_2Cut == true ? 4 : 0) +
                    (Is2_3Cut == true ? 4 : 0) +
                    (Is2_4Cut == true ? 4 : 0) +
                    (Is3_1Cut == true ? 4 : 0) +
                    (Is3_2Cut == true ? 4 : 0) +
                    (Is4_1Cut == true ? 4 : 0) +
                    (Is4_2Cut == true ? 4 : 0) +
                    (IsX1CenterCut == true ? 2 : 0) +
                    (IsX2CenterCut == true ? 2 : 0) +
                    (IsY1CenterCut == true ? 2 : 0) +
                    (IsY2CenterCut == true ? 2 : 0);
            }
        }

        /// <summary>
        /// 通し筋本数
        /// </summary>
        public int ThroughCount
        {
            get
            {
                return
                    12 +
                    (Is2_2Cut == false ? 4 : 0) +
                    (Is1_3Cut == false ? 4 : 0) +
                    (Is1_4Cut == false ? 4 : 0) +
                    (Is2_3Cut == false ? 4 : 0) +
                    (Is2_4Cut == false ? 4 : 0) +
                    (Is3_1Cut == false ? 4 : 0) +
                    (Is3_2Cut == false ? 4 : 0) +
                    (Is4_1Cut == false ? 4 : 0) +
                    (Is4_2Cut == false ? 4 : 0) +
                    (IsX1CenterCut == false ? 2 : 0) +
                    (IsX2CenterCut == false ? 2 : 0) +
                    (IsY1CenterCut == false ? 2 : 0) +
                    (IsY2CenterCut == false ? 2 : 0);
            }
        }

        public double SubRebar_XLength
        {
            get
            {
                return Column.LookupParameter(IsCastTopOrBottom ? REBAR_PARAM_SUBREBAR_XLENGTH : REBAR_PARAM_SUBREBAR_YLENGTH).AsDouble();
            }
        }

        public double SubRebar_YLength
        {
            get
            {
                return Column.LookupParameter(IsCastTopOrBottom ? REBAR_PARAM_SUBREBAR_YLENGTH : REBAR_PARAM_SUBREBAR_XLENGTH).AsDouble();
            }
        }

        public double SubRebar_XBottom
        {
            get
            {
                return Column.LookupParameter(IsCastTopOrBottom ? REBAR_PARAM_SUBREBAR_BOTTOMX : REBAR_PARAM_SUBREBAR_BOTTOMY).AsDouble();
            }
        }

        public double SubRebar_YBottom
        {
            get
            {
                return Column.LookupParameter(IsCastTopOrBottom ? REBAR_PARAM_SUBREBAR_BOTTOMY : REBAR_PARAM_SUBREBAR_BOTTOMX).AsDouble();
            }
        }

        public int SubRebar_TopCount;
        public int SubRebar_BottomCount;

        #endregion

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="column"></param>
        public PcColumnPlanColumnModel(
            bool isChamfering,
            FamilyInstance column,
            List<MarkSettingModel> markSettingList,
            List<FamilyInstance> levelColumnList,
            //List<PcColumnPlanGroupModel> currentLevelGroupModel,
            List<PcColumnPlanColumnModel> currentLevelModelList,
            List<FamilyInstance> lowerLevelColumnList) : base(column)
        {
            IsChamfering = isChamfering;
            CastDirection = GetCastDirection(Column.LookupParameter(COLUMN_PARAM_CASTDIRECTION).AsString());
            CornerGuardLeftTop = Column.LookupParameter(COLUMN_PARAM_CORNER_LEFTTOP).AsInteger() == 1;
            CornerGuardRightTop = Column.LookupParameter(COLUMN_PARAM_CORNER_RIGHTTOP).AsInteger() == 1;
            CornerGuardLeftBottom = Column.LookupParameter(COLUMN_PARAM_CORNER_LEFTBOTTOM).AsInteger() == 1;
            CornerGuardRightBottom = Column.LookupParameter(COLUMN_PARAM_CORNER_RIGHTBOTTOM).AsInteger() == 1;

            CornerGuardHeightInnerUnit = Column.LookupParameter(KEYPLAN_PARAM_CORNER_HEIGHT).AsDouble();


            CornerGuardBottomHeight = App.thisApp.FsrpcColumnData.GetCornerGuardData(Column.Document, column);

            // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
            Mark = Column.Symbol.Name;

            PcName = ColumnUtilities.GetPcName(Column);
            IsSplitTopColumn = PcName.EndsWith(Const.PCNAME_UPPER_COLUMN);
            IsSplitBottomColumn = PcName.EndsWith(Const.PCNAME_LOWER_COLUMN);

            if (IsSplitTopColumn)
            {
                // 上層柱の場合、下層柱の情報取得
                int index = currentLevelModelList.FindIndex(x => x.PcName == PcName.Substring(0, PcName.Length - 1) + Const.PCNAME_LOWER_COLUMN);
                if (index >= 0)
                {
                    SplitBottomColumn = currentLevelModelList[index];

                    // 下層柱の情報に、上層柱の情報追加
                    currentLevelModelList[index].SplitTopColumn = this;
                }
            }
            else if (IsSplitBottomColumn)
            {
                // 下層柱→上層柱の順で来ると思うので、ここでは引っかからないと思うけど念のため

                // 下層柱の場合、上層柱の情報取得
                int index = currentLevelModelList.FindIndex(x => x.PcName == PcName.Substring(0, PcName.Length - 1) + Const.PCNAME_UPPER_COLUMN);
                if (index >= 0)
                {
                    SplitTopColumn = currentLevelModelList[index];

                    // 上層柱の情報に、下層柱の情報追加
                    currentLevelModelList[index].SplitTopColumn = this;

                }
            }

            MarkSetting = markSettingList.Find(x => x.Mark == Mark);

            LayerType = (LAYER_TYPE)column.LookupParameter(REBAR_PARAM_LAYERTYPE).AsInteger();

            SetPositionType(levelColumnList);

            //タイプパラメータでなく、主筋計画図で属する主筋のX1段筋・Y1段筋・X2段筋・Y1段筋を設定
            ColumnRebarModel rebarInfo = App.thisApp.FsrpcColumnData.GetRebarInfo(column.Document, column);
            X1TopRebar = IsCastTopOrBottom ? rebarInfo.TopX1Count : rebarInfo.TopY1Count;
            X2TopRebar = IsCastTopOrBottom ? rebarInfo.TopX2Count : rebarInfo.TopY2Count;
            Y1TopRebar = IsCastTopOrBottom ? rebarInfo.TopY1Count : rebarInfo.TopX1Count;
            Y2TopRebar = IsCastTopOrBottom ? rebarInfo.TopY2Count : rebarInfo.TopX2Count;

            X1BottomRebar = IsCastTopOrBottom ? rebarInfo.BottomX1Count : rebarInfo.BottomY1Count;
            X2BottomRebar = IsCastTopOrBottom ? rebarInfo.BottomX2Count : rebarInfo.BottomY2Count;
            Y1BottomRebar = IsCastTopOrBottom ? rebarInfo.BottomY1Count : rebarInfo.BottomX1Count;
            Y2BottomRebar = IsCastTopOrBottom ? rebarInfo.BottomY2Count : rebarInfo.BottomX2Count;

            SubRebar_TopCount = rebarInfo.SubRebarTopCount;
            SubRebar_BottomCount = rebarInfo.SubRebarBottomCount;

            OriginalLayerType = rebarInfo.OriginalLayerType;

            // 250829
            MaxXCount = rebarInfo.MaxXCount;
            MaxYCount = rebarInfo.MaxYCount;

            Width = rebarInfo.Width;
            Depth = rebarInfo.Depth;

            // インサート情報取得
            PlacedInsertList = App.thisApp.FsrpcColumnData.GetInsertData(column.Document, column);

            // 避雷導体用電線情報取得
            PlacedConductorData = App.thisApp.FsrpcColumnData.GetConductorData(column.Document, column);

            SetLowerRebarDiameter(lowerLevelColumnList);
        }

        void SetPositionType(List<FamilyInstance> levelColumnList)
        {
            // 配置したダイアフラムの梁先の有無でコーナーか端を決定
            //Element diaphragm = Column.Document.GetElement(new ElementId(ConvertModel.DiaphragmModel.DiaphragmId));
            //bool bTop = diaphragm.LookupParameter(DIAPHRAGM_PARAM_DIR_SHOW[(int)DIRECTION_TYPE.A1]).AsInteger() == 0;
            //bool bBottom = diaphragm.LookupParameter(DIAPHRAGM_PARAM_DIR_SHOW[(int)DIRECTION_TYPE.A2]).AsInteger() == 0;
            //bool bLeft = diaphragm.LookupParameter(DIAPHRAGM_PARAM_DIR_SHOW[(int)DIRECTION_TYPE.B]).AsInteger() == 0;
            //bool bRight = diaphragm.LookupParameter(DIAPHRAGM_PARAM_DIR_SHOW[(int)DIRECTION_TYPE.C]).AsInteger() == 0;

            bool bTop =
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A1] == null ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A1].GirderId == -1 ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A1].IsCantilever;

            bool bBottom =
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A2] == null ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A2].GirderId == -1 ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.A2].IsCantilever;

            bool bLeft =
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.B] == null ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.B].GirderId == -1 ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.B].IsCantilever;

            bool bRight =
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.C] == null ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.C].GirderId == -1 ||
                ConvertModel.ColumnGirderConvertArray[(int)DIRECTION_TYPE.C].IsCantilever;



            if (!bLeft && !bRight && !bBottom && !bTop)
            {
                PositionType = POSITION_TYPE.INNER;
            }
            else if ((bLeft && bTop) ||
                (bLeft && bBottom) ||
                (bRight && bTop) ||
                (bRight && bBottom))
                PositionType = POSITION_TYPE.CORNER;
            else if (bLeft)
                PositionType = POSITION_TYPE.SIDE_LEFT;
            else if (bRight)
                PositionType = POSITION_TYPE.SIDE_RIGHT;
            else if (bTop)
                PositionType = POSITION_TYPE.SIDE_TOP;
            else if (bBottom)
                PositionType = POSITION_TYPE.SIDE_BOTTOM;
        }

        void SetLowerRebarDiameter(List<FamilyInstance> lowerLevelColumnList)
        {
            switch (LayerType)
            {
                case LAYER_TYPE.BOTTOM:
                case LAYER_TYPE.BOTTOMANDTOP:
                    // 一番下→自身の柱脚径
                    RebarDiameterForSleeve = Utilities.GetRebarDiameter(Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(COLUMN_PARAM_BOTTOM_REBARDIAMETER)).AsString());
                    break;
                case LAYER_TYPE.MIDDLE:
                case LAYER_TYPE.TOP:
                    if (IsSplitTopColumn)
                    {
                        // 上層柱なら自身の自身の柱脚径
                        RebarDiameterForSleeve = Utilities.GetRebarDiameter(Column.Symbol.LookupParameter(Utilities.GetMappingTableValue(COLUMN_PARAM_BOTTOM_REBARDIAMETER)).AsString());
                    }
                    else
                    {
                        FamilyInstance lowerColumn = lowerLevelColumnList.Find(
                            x => ColumnUtilities.GetLocationMark(x) == ColumnUtilities.GetLocationMark(Column) &&
                            (ColumnUtilities.GetPcName(x).EndsWith(Const.PCNAME_UPPER_COLUMN) || x.LookupParameter(KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 0));

                        RebarDiameterForSleeve = Utilities.GetRebarDiameter(lowerColumn.Symbol.LookupParameter(Utilities.GetMappingTableValue(COLUMN_PARAM_TOP_REBARDIAMETER)).AsString());
                    }
                    break;
            }
        }

        public bool IsSameGroup(PcColumnPlanColumnModel compare)
        {
            if (BaseLevelId.IntegerValue != compare.BaseLevelId.IntegerValue ||     // 基準レベル
                BaseLevelOffset != compare.BaseLevelOffset ||                       // 基準レベルオフセット
                UpperLevelId.IntegerValue != compare.UpperLevelId.IntegerValue ||   // 上部レベル
                UpperLevelOffset != compare.UpperLevelOffset ||                     // 上部レベルオフセット
                Mark != compare.Mark ||                                             // 柱符号
                IsVinylDirectionTopAndBottom != compare.IsVinylDirectionTopAndBottom || // 塩ビ向き
                RebarDiameterForSleeve != compare.RebarDiameterForSleeve)           // スリーブ長さ決定用径
                return false;

            // 通し筋長さが同じか
            if (!Utilities.IsNearlyEqual(
                Column.LookupParameter(REBAR_PARAM_THROUGHLENGTH).AsDouble(),
                compare.Column.LookupParameter(REBAR_PARAM_THROUGHLENGTH).AsDouble(), 5))
                return false;

            // 層タイプが同じか
            if (LayerType != compare.LayerType)
                return false;

            // 分割タイプが同じか
            if (IsSplitTopColumn != compare.IsSplitTopColumn ||
                IsSplitBottomColumn != compare.IsSplitBottomColumn)
                return false;

            // 上層柱だった場合
            if (IsSplitTopColumn)
            {
                // 分割前の層タイプのどちらかが最上層で、同じか
                if ((OriginalLayerType == LAYER_TYPE.TOP && compare.OriginalLayerType != LAYER_TYPE.TOP) ||
                    (OriginalLayerType != LAYER_TYPE.TOP && compare.OriginalLayerType == LAYER_TYPE.TOP))
                    return false;
            }

            // 下層柱だった場合
            if (IsSplitBottomColumn)
            {
                // 分割前の層タイプのどちらかが最上層で、同じか
                if ((OriginalLayerType == LAYER_TYPE.TOP && compare.OriginalLayerType != LAYER_TYPE.TOP) ||
                    (OriginalLayerType != LAYER_TYPE.TOP && compare.OriginalLayerType == LAYER_TYPE.TOP))
                    return false;
            }

            // 分割しない場合で最下層の場合、もとの柱の層タイプが同じか
            if (!IsSplitBottomColumn && !IsSplitTopColumn && LayerType == LAYER_TYPE.BOTTOM)
            {
                if (OriginalLayerType != compare.OriginalLayerType)
                    return false;
            }

            // コーナーガードと打設方向
            if (!IsSameCornerGuardAndCastDirection(compare))
                return false;


            // 下端を決定した要素確認
            if (ConvertModel.BaseModel.BaseElemType != compare.ConvertModel.BaseModel.BaseElemType)
                return false;

            //// 下端を決定した要素が床なら床高さ確認
            //if (ConvertModel.BaseModel.BaseElemType == ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR &&
            //	FloorThickness != compare.FloorThickness)
            //	return false;

            // 先付部品確認
            if (!IsSameAttachedParts(compare))
                return false;

            return true;
        }

        /// <summary>
        /// コーナーガードと打設方向が同じか
        /// 打設方向が逆向きならコーナーガード有無は逆向きで確認する
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        bool IsSameCornerGuardAndCastDirection(PcColumnPlanColumnModel compare)
        {
            // 同じ方向
            if (CastDirection == compare.CastDirection)
            {
                // 上層柱ならコーナーガードは関係ない
                if (IsSplitTopColumn && compare.IsSplitTopColumn)
                    return true;

                // コーナーガード有無が同じ位置で一緒か
                if (CornerGuardLeftTop != compare.CornerGuardLeftTop ||
                    CornerGuardLeftBottom != compare.CornerGuardLeftBottom ||
                    CornerGuardRightTop != compare.CornerGuardRightTop ||
                    CornerGuardRightBottom != compare.CornerGuardRightBottom)
                    return false;
            }
            // 逆向き
            else if (Math.Abs((int)CastDirection - (int)compare.CastDirection) == 2)
            {
                // 上層柱ならコーナーガードは関係ない
                if (IsSplitTopColumn && compare.IsSplitTopColumn)
                    return true;

                // 逆向きのコーナーガード有無が一緒か
                if (CornerGuardLeftTop != compare.CornerGuardRightBottom ||
                    CornerGuardLeftBottom != compare.CornerGuardRightTop ||
                    CornerGuardRightTop != compare.CornerGuardLeftBottom ||
                    CornerGuardRightBottom != compare.CornerGuardLeftTop)
                    return false;
            }
            else
                return false;

            // コーナーガードが全部OFFなら高さ関係なし
            if (!CornerGuardLeftTop &&
                !CornerGuardLeftBottom &&
                !CornerGuardRightTop &&
                !CornerGuardRightBottom)
                return true;

            // コーナーガード高さと下端高さ
            if (!Utilities.IsNearlyEqual(CornerGuardHeightInnerUnit, compare.CornerGuardHeightInnerUnit, 5) ||
                !Utilities.IsNearlyEqual(CornerGuardBottomHeight, compare.CornerGuardBottomHeight))
                return false;

            return true;
        }

        /// <summary>
        /// 先付部品情報が同じか
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        bool IsSameAttachedParts(PcColumnPlanColumnModel compare)
        {
            if (!IsSameInsert(compare))
                return false;

            if (!IsSameConductor(compare))
                return false;

            return true;
        }

        /// <summary>
        /// 先付部品の配置が同じか
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        bool IsSameInsert(PcColumnPlanColumnModel compare)
        {
            // 1つも配置されていない
            if (PlacedInsertList == null || PlacedInsertList.Count == 0)
            {
                if (compare.PlacedInsertList == null || compare.PlacedInsertList.Count == 0)
                    return true;
                else
                    return false;
            }
            else if (compare.PlacedInsertList == null || compare.PlacedInsertList.Count == 0)
                return false;

            // 数が異なる
            if (PlacedInsertList.Count != compare.PlacedInsertList.Count)
                return false;

            int castDiff = (int)compare.CastDirection - (int)CastDirection;


            List<EditInsertViewModel> sameFoundList = new List<EditInsertViewModel>();

            foreach (EditInsertViewModel insertData in PlacedInsertList)
            {
                List<EditInsertViewModel> insertCompareList = compare.PlacedInsertList.FindAll(x =>
                x.FamilyName == insertData.FamilyName &&
                x.TypeName == insertData.TypeName &&
                x.FaceType == insertData.FaceType &&
                sameFoundList.FindIndex(y => y == x) < 0);
                if (insertCompareList.Count == 0)
                    return false;

                bool bFound = false;
                foreach (EditInsertViewModel insertCompare in insertCompareList)
                {
                    // 打設方向90°回転・270°回転は同じものではないので確認不要。
                    switch (castDiff)
                    {
                        case 0:
                            bFound = insertData.IsSame(insertCompare);
                            break;
                        //case 1:
                        //case -3:
                        //	bFound = insertData.IsSame_90Degree(insertCompare);
                        //	break;
                        case 2:
                        case -2:
                            bFound = insertData.IsSame_180Degree(insertCompare);
                            break;
                        //case 3:
                        //case -1:
                        //	bFound = insertData.IsSame_270Degree(insertCompare);
                        //	break;
                        default:
                            break;
                    }
                    if (bFound)
                    {
                        sameFoundList.Add(insertCompare);
                        break;
                    }
                }
                if (!bFound)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 避雷導体用電線配置が同じか
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        bool IsSameConductor(PcColumnPlanColumnModel compare)
        {
            // 配置されていない
            if (PlacedConductorData == null)
            {
                if (compare.PlacedConductorData == null)
                    return true;
                else
                    return false;
            }
            else if (compare.PlacedConductorData == null)
                return false;


            int castDiff = (int)compare.CastDirection - (int)CastDirection;

            // 打設方向は同じか、180°違いのみ確認する
            switch (castDiff)
            {
                case 0:
                    return PlacedConductorData.IsSame(compare.PlacedConductorData);
                //case 1:
                //case -3:
                //	return PlacedConductorData.IsSame_90Degree(compare.PlacedConductorData);
                case 2:
                case -2:
                    return PlacedConductorData.IsSame_180Degree(compare.PlacedConductorData);
                    //case 3:
                    //case -1:
                    //	return PlacedConductorData.IsSame_270Degree(compare.PlacedConductorData);
            }
            return false;
        }
    }

    public class PcColumnPlanGroupModel
    {
        public List<PcColumnPlanColumnModel> ColumnMemberList;
        public List<PcColumnPlanHistoryDataViewModel> HistoryData;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public PcColumnPlanGroupModel()
        {
            ColumnMemberList = new List<PcColumnPlanColumnModel>();
            HistoryData = new List<PcColumnPlanHistoryDataViewModel>();
        }

    }
}
