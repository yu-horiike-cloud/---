using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcDiagram.Models.ColumnBaseConvertModel;

namespace FsrpcDiagram.Models
{
    /// <summary>
    /// 梁結合情報
    /// </summary>
    public class GirderJointModel
    {
        public FamilyInstance Girder;

        /// <summary>
        /// 梁の始端に接続しているフラグ（）
        /// </summary>
        public bool IsStart;

        /// <summary>
        /// 参照レベルからのオフセット
        /// </summary>
        public double Offset;

        /// <summary>
        /// 梁成
        /// </summary>
        public double Height;

        /// <summary>
        /// 参照レベルからの下端位置
        /// </summary>
        public double Bottom
        {
            get
            {
                return Offset - Height;
            }
        }

        /// <summary>
        /// 継手長さ
        /// </summary>
        public double JointLength;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="girder"></param>
        public GirderJointModel(FamilyInstance girder, bool bStart, LogUtility log)
        {
            Girder = girder;

            IsStart = bStart;

            Offset = girder.get_Parameter(bStart ? BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION : BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble()
               + (girder.get_Parameter(BuiltInParameter.YZ_JUSTIFICATION).AsInteger() == 0 
                    ? girder.get_Parameter(BuiltInParameter.Z_OFFSET_VALUE).AsDouble() 
                    : girder.get_Parameter(bStart ? BuiltInParameter.START_Z_OFFSET_VALUE : BuiltInParameter.END_Z_OFFSET_VALUE).AsDouble());

            Height = girder.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT).AsDouble();

            //251008
            Parameter jointLengthParam = girder.LookupParameter(Utilities.GetMappingTableValue(
                    bStart ? Const.BEAM_PARAM_START_JOINTLENGTH : Const.BEAM_PARAM_END_JOINTLENGTH));

            if (jointLengthParam != null) {
                JointLength = jointLengthParam.AsDouble();
            }
            else {
                JointLength = girder.LookupParameter(Const.BEAM_PARAM_JOINTLENGTH).AsDouble();
            }

            //JointLength = girder.LookupParameter(Utilities.GetMappingTableValue(
            //    bStart ? Const.BEAM_PARAM_START_JOINTLENGTH : Const.BEAM_PARAM_END_JOINTLENGTH)).AsDouble();

#if DEBUG
            log.WriteLog(string.Format("柱と梁(ID={0})の{1}と接続している梁情報は下記となります。\r\n・オフセット={2}+{3}={4}\r\n・高さ={5}\r\n・{1}の継手距離={6}"
                , girder.Id
                , bStart ? "始端" : "終端"
                , UnitUtils.ConvertFromInternalUnits(girder.get_Parameter(bStart ? BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION : BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble(), UnitTypeId.Millimeters)
                , UnitUtils.ConvertFromInternalUnits(girder.get_Parameter(BuiltInParameter.YZ_JUSTIFICATION).AsInteger() == 0
                    ? girder.get_Parameter(BuiltInParameter.Z_OFFSET_VALUE).AsDouble()
                    : girder.get_Parameter(bStart ? BuiltInParameter.START_Z_OFFSET_VALUE : BuiltInParameter.END_Z_OFFSET_VALUE).AsDouble(), UnitTypeId.Millimeters)
                , UnitUtils.ConvertFromInternalUnits(Offset, UnitTypeId.Millimeters)
                , UnitUtils.ConvertFromInternalUnits(Height, UnitTypeId.Millimeters)
                , UnitUtils.ConvertFromInternalUnits(JointLength, UnitTypeId.Millimeters)));
#endif
        }

        public GirderJointModel()
        {

        }
    }

    /// <summary>
    /// 構造柱と梁の結合情報
    /// </summary>
    public class ColumnGirderJointModel
    {
        public FamilyInstance Column;

        /// <summary>
        /// 上下分割する場合、上層柱の格納先
        /// </summary>
        public FamilyInstance TopColumn = null;

        Level _baseLevel;

        public ElementId BaseElementId = null;

        public BASEELEM_TYPE BaseElemType;

        public ElementId DigphragmId = null;

        public ElementId ColumnBelowId;

        // 柱に取り付く梁情報
        public GirderJointModel[] GirderJointArray = new GirderJointModel[(int)Const.DIRECTION_TYPE.NUM];

        /// <summary>
        /// 柱断面幅
        /// </summary>
        double _columnWidth;
        public double ColumnWidth { get { return _columnWidth; } set { _columnWidth = value; } }

        /// <summary>
        /// 柱断面奥行
        /// </summary>
        double _columnDepth;
        public double ColumnDepth { get { return _columnDepth; } set { _columnDepth = value; } }

        /// <summary>
        /// スチフナ高さ
        /// </summary>
        double _stiffenerHeight;
        public double StiffenerHeight { get { return _stiffenerHeight; } set { _stiffenerHeight = value; } }

        /// <summary>
        /// 構造柱上部レベルからのオフセット
        /// </summary>
        double _columnTopLevelOffset;
        public double ColumnTopLevelOffset { get { return _columnTopLevelOffset; } set { _columnTopLevelOffset = value; } }

        /// <summary>
        /// 構造柱基礎レベルからのオフセット
        /// </summary>
        double _columnBaseLevelOffset;
        public double ColumnBaseLevelOffset { get { return _columnBaseLevelOffset; } set { _columnBaseLevelOffset = value; } }

        /// <summary>
        /// 上部に取り付く床のオフセットで一番高いもの
        /// </summary>
        //double _topFloorOffset;

        /// <summary>
        /// 下部に取り付く床のオフセットで一番高いもの
        /// </summary>
        double _baseFloorOffset;
        public double BaseFloorOffset { get { return _baseFloorOffset; } set { _baseFloorOffset = value; } }

        /// <summary>
        /// ダイヤフラム基礎レベルからのオフセット
        /// </summary>
        double _diaphramBaseLevelOffset;
        public double BaseLevelOffset { get { return _diaphramBaseLevelOffset; } set { _diaphramBaseLevelOffset = value; } }

        /// <summary>
        /// 旧構造柱基礎レベルからのオフセット
        /// </summary>
        double _oldColumnBaseLevelOffset;
        public double OldColumnBaseLevelOffset { get { return _oldColumnBaseLevelOffset; } set { _oldColumnBaseLevelOffset = value; } }

        public MarkSettingModel MarkSettingModel { get; set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ColumnGirderJointModel(
            FamilyInstance column,
            Level baseLevel,
            List<FamilyInstance> jointAtE0List,
            List<FamilyInstance> jointAtE1List,
            List<Element> baseFloorList,
            List<FamilyInstance> fGirderAtE0List,
            List<FamilyInstance> fGirderAtE1List,
            //ColumnGirderJointModel jointModelBelow,
            MarkSettingModel markSetting,
            LogUtility log)
        {
            Column = column;
            _baseLevel = baseLevel;     // 構造柱の基礎レベル

            _columnWidth = ColumnUtilities.GetWidth(Column, false);
            _columnDepth = ColumnUtilities.GetDepth(Column, false);

            foreach (FamilyInstance girder in jointAtE0List)
            {
                SetGirderDirection(girder, true, log);
#if DEBUG
                log.WriteLog(string.Format("柱(ID={0})と梁(ID={1})が梁の始端に接続しています。", column.Id, girder.Id));
#endif
            }
            foreach (FamilyInstance girder in jointAtE1List)
            {
                SetGirderDirection(girder, false, log);
#if DEBUG
                log.WriteLog(string.Format("柱(ID={0})と梁(ID={1})が梁の終端に接続しています。", column.Id, girder.Id));
#endif
            }
            MarkSettingModel = markSetting;

            //_topFloorOffset = topFloorList.Count == 0 ? 0 : topFloorList.Max(x => x.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM).AsDouble());

            // 下端要素決定
            SetBaseElement(baseLevel, baseFloorList, fGirderAtE0List, fGirderAtE1List/*, jointModelBelow*/);

            SetStiffenerHeight();

            SetColumnBaseLevelOffset();

            SetBaseLevelOffset();
        }

        public ColumnGirderJointModel()
        {

        }

        /// <summary>
        /// コンクリート下端を決定する要素の決定とオフセット取得
        /// </summary>
        void SetBaseElement(Level baseLevel, List<Element> baseFloorList, List<FamilyInstance> fGirderAtE0List, List<FamilyInstance> fGirderAtE1List/*, ColumnGirderJointModel jointModelBelow*/)
        {
            Dictionary<Element, double> topElemDic = new Dictionary<Element, double>();

            if (baseFloorList.Count > 0)
            {
                // 床が一つ以上ある
                double topHeight = GeomUtilities.GetTopHeightOfFloor(baseFloorList.First(), (Column.Location as LocationPoint).Point);
                Element topBaseFloor = baseFloorList.First();
                for (int i = 1; i < baseFloorList.Count; i++)
                {
                    double height = GeomUtilities.GetTopHeightOfFloor(baseFloorList[i], (Column.Location as LocationPoint).Point);
                    if (height > topHeight)
                    {
                        topHeight = height;
                        topBaseFloor = baseFloorList[i];
                    }
                }

                // 基準レベルからのオフセットを保存
                topElemDic.Add(topBaseFloor, topHeight - baseLevel.Elevation);

            }

            if (fGirderAtE0List.Count > 0)
            {
                double offset = fGirderAtE0List.Max(x => x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble());
                FamilyInstance topElem = fGirderAtE0List.Find(x => x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble() == offset);

                topElemDic.Add(topElem, offset);
            }
            if (fGirderAtE1List.Count > 0)
            {
                double offset = fGirderAtE1List.Max(x => x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble());
                FamilyInstance topElem = fGirderAtE1List.Find(x => x.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble() == offset);

                topElemDic.Add(topElem, offset);
            }

            if (topElemDic.Count > 0)
            {
                // 一番高い高さ取得
                KeyValuePair<Element, double> top = topElemDic.OrderByDescending(x => x.Value).First();
                _baseFloorOffset = top.Value;
                BaseElementId = top.Key.Id;
                if (top.Key.GetType() == typeof(FamilyInstance))
                    BaseElemType = BASEELEM_TYPE.FOUNDATIONGIRDER;
                else
                    BaseElemType = BASEELEM_TYPE.FLOOR;
            }
            else
            {
                BaseElementId = null;
                _baseFloorOffset = 0;
            }
        }

        /// <summary>
        /// 取り付く梁の方向設定
        /// </summary>
        /// <param name="girder"></param>
        /// <param name="bJointAtE0"></param>
        void SetGirderDirection(FamilyInstance girder, bool bJointAtE0, LogUtility log)
        {
            XYZ dir = ((girder.Location as LocationCurve).Curve as Line).Direction;
            if (Utilities.IsSameDirectionOnPlane(dir, XYZ.BasisX))
            {
                if (bJointAtE0)
                {
                    // C
#if DEBUG
                    log.WriteLog("ダイヤフラムのC方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.C] = new GirderJointModel(girder, bJointAtE0, log);
                }
                else
                {
                    // B
#if DEBUG
                    log.WriteLog("ダイヤフラムのB方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.B] = new GirderJointModel(girder, bJointAtE0, log);
                }
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, -XYZ.BasisX))
            {
                if (bJointAtE0)
                {
                    // B
#if DEBUG
                    log.WriteLog("ダイヤフラムのB方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.B] = new GirderJointModel(girder, bJointAtE0, log);
                }
                else
                {
                    // C
#if DEBUG
                    log.WriteLog("ダイヤフラムのC方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.C] = new GirderJointModel(girder, bJointAtE0, log);
                }
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, XYZ.BasisY))
            {
                if (bJointAtE0)
                {
                    // A1
#if DEBUG
                    log.WriteLog("ダイヤフラムのA1方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.A1] = new GirderJointModel(girder, bJointAtE0, log);
                }
                else
                {
                    // A2
#if DEBUG
                    log.WriteLog("ダイヤフラムのA2方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.A2] = new GirderJointModel(girder, bJointAtE0, log);
                }
            }
            else if (Utilities.IsSameDirectionOnPlane(dir, -XYZ.BasisY))
            {
                if (bJointAtE0)
                {
                    // A2
#if DEBUG
                    log.WriteLog("ダイヤフラムのA2方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.A2] = new GirderJointModel(girder, bJointAtE0, log);
                }
                else
                {
                    // A1
#if DEBUG
                    log.WriteLog("ダイヤフラムのA1方向の梁情報を取得します。");
#endif
                    GirderJointArray[(int)Const.DIRECTION_TYPE.A1] = new GirderJointModel(girder, bJointAtE0, log);
                }
            }
        }

        /// <summary>
        /// スチフナ高さ取得
        /// </summary>
        /// <returns></returns>
        void SetStiffenerHeight()
        {
            double bottom = 0;
            double top = 0;

            bool bFound = false;

            foreach (GirderJointModel joint in GirderJointArray)
            {
                if (joint != null)
                {
                    if (!bFound)
                    {
                        top = joint.Offset;
                        bottom = joint.Bottom;
                        bFound = true;

                    }
                    else
                    {
                        top = Math.Max(top, joint.Offset);
                        bottom = Math.Min(bottom, joint.Bottom);
                    }
                }
            }

            // スチフナ高さ
            _stiffenerHeight = top - bottom;

            // 構造柱上部オフセット
            _columnTopLevelOffset = bottom - MarkSettingModel.BottomBandPlateHeightInternalUnits - MarkSettingModel.SpaceHeightInternalUnits;
        }

        void SetColumnBaseLevelOffset()
        {
            _columnBaseLevelOffset = _baseFloorOffset + MarkSettingModel.SlabClearanceInternalUnits;
            _oldColumnBaseLevelOffset = _columnBaseLevelOffset;
        }

        void SetBaseLevelOffset()
        {
            bool bFound = false;

            double offset = 0;

            foreach (GirderJointModel joint in GirderJointArray)
            {
                if (joint != null)
                {
                    if (!bFound)
                    {
                        offset = joint.Offset;
                        bFound = true;
                    }
                    else
                    {
                        offset = Math.Max(offset, joint.Offset);
                    }
                }
            }
            _diaphramBaseLevelOffset = offset;
        }

        /// <summary>
        /// ダイヤフラム要素の更新
        /// </summary>
        /// <param name="preDiaphragm">ダイヤフラム要素</param>
        public void UpdateBaseElement(Element preDiaphragm)
        {
            // 下階のダイヤフラムの基礎レベルからのオフセット
            double preDiaphragmOffset = DiaphragmUtilities.GetOffsetFromRefLevel(preDiaphragm);
            //-preDiaphragm.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble()
            //+preDiaphragm.LookupParameter(Const.DIAPHRAGM_PARAM_BANDPLATETOP_HEIGHT).AsDouble();

            if (_baseFloorOffset < preDiaphragmOffset)
            {
                _baseFloorOffset = preDiaphragmOffset;
                BaseElementId = preDiaphragm.Id;
                BaseElemType = BASEELEM_TYPE.DIAPHRAGM;
            }
        }
    }
}