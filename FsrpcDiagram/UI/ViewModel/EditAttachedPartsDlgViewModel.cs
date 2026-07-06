using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.UI.ViewModel
{
    /// <summary>
    /// 編集先付部品モデル
    /// </summary>
    public class EditAttachedPartViewModel : BaseViewModel
    {
        /// <summary>
        /// ファミリシンボル
        /// </summary>
        public FamilySymbol Symbol;

        /// <summary>
        /// ファミリ名
        /// </summary>
        public string FamilyName
        {
            get
            {
                try
                {
                    return Symbol.FamilyName;
                }
                catch (Exception)
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// ファミリタイプ名
        /// </summary>
        public string TypeName
        {
            get
            {
                try
                {
                    return Symbol.Name;
                }
                catch (Exception)
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// 部品番号
        /// </summary>
        public string AttachedPartsNo
        {
            get
            {
                try
                {
                    return Symbol.LookupParameter(Const.ATTACHEDPARTS_PARAM_PARTSNO).AsInteger().ToString();
                }
                catch (Exception)
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// 先付部品タイプ
        /// </summary>
        public ATTACHEDPARTS_TYPE AttachedType { get; set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="src"></param>
        public EditAttachedPartViewModel(Document doc, AttachedPartModel src)
        {
            Symbol = Utilities.GetLoadedFamilySymbol(doc,
                src.AttachedType == ATTACHEDPARTS_TYPE.CONDUCTOR ? BuiltInCategory.OST_ElectricalEquipment : BuiltInCategory.OST_GenericModel,
                src.FamilyName,
                src.TypeName);
            AttachedType = src.AttachedType;
        }

        public EditAttachedPartViewModel(Document doc, string familyName, string typeName, ATTACHEDPARTS_TYPE attahcedType)
        {
            Symbol = Utilities.GetLoadedFamilySymbol(doc,
                attahcedType == ATTACHEDPARTS_TYPE.CONDUCTOR ? BuiltInCategory.OST_ElectricalEquipment : BuiltInCategory.OST_GenericModel,
                familyName, typeName);
            AttachedType = attahcedType;
        }
    }

    /// <summary>
    /// 入力モデルベース
    /// </summary>
    [DataContract]
    public class InputViewModel : BaseViewModel
    {
        /// <summary>
        /// 配置したファミリシンボル情報
        /// </summary>
        [DataMember(Name = nameof(FamilyName))]
        public string FamilyName { get; set; }
        [DataMember(Name = nameof(TypeName))]
        public string TypeName { get; set; }
        [DataMember(Name = nameof(AttachedPartsNo))]
        public string AttachedPartsNo { get; set; }
        [DataMember(Name = nameof(ElementIdList))]
        public List<int> ElementIdList { get; set; }
    }

    /// <summary>
    /// インサート上下面入力情報モデル
    /// </summary>
    [DataContract]
    public class EditInsertTopBottomInputViewModel : BaseViewModel
    {
        /// <summary>
        /// mm
        /// </summary>
        double _horiPos;
        [DataMember(Name = nameof(HoriPos))]
        public double HoriPos
        {
            get { return _horiPos; }
            set
            {
                _horiPos = value;
                OnPropertyChanged(nameof(HoriPos));
            }
        }
        /// <summary>
        /// 内部ユニット
        /// </summary>
        public double HoriPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(HoriPos, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// mm
        /// </summary>
        double _verPos;
        [DataMember(Name = nameof(VerPos))]
        public double VerPos
        {
            get { return _verPos; }
            set
            {
                _verPos = value;
                OnPropertyChanged(nameof(VerPos));
            }
        }
        /// <summary>
        /// 内部ユニット
        /// </summary>
        public double VerPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(VerPos, UnitTypeId.Millimeters); }
        }

        public void DeepCopy(EditInsertTopBottomInputViewModel src)
        {
            HoriPos = src.HoriPos;
            VerPos = src.VerPos;
        }


        public bool IsSame(EditInsertTopBottomInputViewModel compare)
        {
            return
                (HoriPos == compare.HoriPos &&
                VerPos == compare.VerPos);
        }

        ///// <summary>
        ///// 比較対象が90°回転している場合で同じか
        ///// this	：HoriPos→　VerPos↑
        ///// 比較対象：HoriPos↑　VerPos←
        ///// </summary>
        ///// <param name="compare"></param>
        ///// <returns></returns>
        //public bool IsSame_90Degree(EditInsertTopBottomInputViewModel compare)
        //{
        //	return
        //		(HoriPos == -compare.VerPos &&
        //		VerPos == compare.HoriPos);
        //}

        /// <summary>
        /// 比較対象が180°回転している場合で同じか
        /// this	：HoriPos→　VerPos↑
        /// 比較対象：HoriPos←　VerPos↓
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        public bool IsSame_180Degree(INSERT_TOPBOTTOM_PLACE_TYPE topBottomPlaceType, EditInsertTopBottomInputViewModel compare)
        {
            switch (topBottomPlaceType)
            {
                case INSERT_TOPBOTTOM_PLACE_TYPE.ONE:
                    return
                        (HoriPos == -compare.HoriPos &&
                        VerPos == -compare.VerPos);
                case INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI:
                    return
                        (HoriPos == compare.HoriPos &&
                        VerPos == -compare.VerPos);
                case INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER:
                    return
                        (HoriPos == -compare.HoriPos &&
                        VerPos == compare.VerPos);
                case INSERT_TOPBOTTOM_PLACE_TYPE.FOUR:
                    return
                        (HoriPos == compare.HoriPos &&
                        VerPos == compare.VerPos);
            }
            return false;
        }

        ///// <summary>
        ///// 比較対象が270°回転している場合で同じか
        ///// this	：HoriPos→　VerPos↑
        ///// 比較対象：HoriPos↓　VerPos→
        ///// </summary>
        ///// <param name="compare"></param>
        ///// <returns></returns>
        //public bool IsSame_270Degree(EditInsertTopBottomInputViewModel compare)
        //{
        //	return
        //		(HoriPos == compare.VerPos &&
        //		VerPos == -compare.HoriPos);
        //}

        public void ConvertForPcColumnPlan(CASTDIRECTION_TYPE castDirection)
        {
            double horiPos = HoriPos;
            double verPos = VerPos;

            switch (castDirection)
            {
                case CASTDIRECTION_TYPE.TOP:
                    // HoriPos←　VerPos↓
                    HoriPos = -horiPos;
                    VerPos = -verPos;
                    break;
                case CASTDIRECTION_TYPE.LEFT:
                    // HoriPos↑　VerPos←
                    HoriPos = -verPos;
                    VerPos = horiPos;
                    break;
                case CASTDIRECTION_TYPE.BOTTOM:
                    // HoriPos→　VerPos↑
                    // 変更無し
                    HoriPos = horiPos;
                    VerPos = verPos;
                    break;
                case CASTDIRECTION_TYPE.RIGHT:
                    // HoriPos↓　VerPos→
                    HoriPos = verPos;
                    VerPos = -horiPos;
                    break;
            }
        }
    }

    /// <summary>
    /// インサート側面入力情報モデル
    /// </summary>
    [DataContract]
    public class EditInsertSideInputViewModel : BaseViewModel
    {
        /// <summary>
        /// 左右基準タイプ
        /// </summary>
        INSERT_SIDE_HORIZONTAL_TYPE _horiType;
        [DataMember(Name = nameof(HoriType))]
        public int HoriType
        {
            get { return (int)_horiType; }
            set
            {
                _horiType = (INSERT_SIDE_HORIZONTAL_TYPE)value;
                OnPropertyChanged(nameof(HoriType));
            }
        }

        /// <summary>
        /// 左右距離
        /// mm
        /// </summary>
        double _horiPos;
        [DataMember(Name = nameof(HoriPos))]
        public double HoriPos
        {
            get { return _horiPos; }
            set
            {
                _horiPos = value;
                OnPropertyChanged(nameof(HoriPos));
            }
        }
        /// <summary>
        /// 内部ユニット
        /// </summary>
        public double HoriPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(HoriPos, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 上下基準タイプ
        /// </summary>
        INSERT_SIDE_VERTICAL_TYPE _verType;
        [DataMember(Name = nameof(VerType))]
        public int VerType
        {
            get { return (int)_verType; }
            set
            {
                _verType = (INSERT_SIDE_VERTICAL_TYPE)value;
                OnPropertyChanged(nameof(VerType));
            }
        }

        /// <summary>
        /// 上下距離
        /// mm
        /// </summary>
        double _verPos;
        [DataMember(Name = nameof(VerPos))]
        public double VerPos
        {
            get { return _verPos; }
            set
            {
                _verPos = value;
                OnPropertyChanged(nameof(VerPos));
            }
        }
        /// <summary>
        /// 内部ユニット
        /// </summary>
        public double VerPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(VerPos, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 列数
        /// </summary>
        int _horiSize;
        [DataMember(Name = nameof(HoriSize))]
        public int HoriSize
        {
            get { return _horiSize; }
            set
            {
                _horiSize = value;
                OnPropertyChanged(nameof(HoriSize));
            }
        }

        /// <summary>
        /// 段数
        /// </summary>
        int _verSize;
        [DataMember(Name = nameof(VerSize))]
        public int VerSize
        {
            get { return _verSize; }
            set
            {
                _verSize = value;
                OnPropertyChanged(nameof(VerSize));
            }
        }

        /// <summary>
        /// 左右間隔
        /// </summary>
        double _horiInterval;
        [DataMember(Name = nameof(HoriInterval))]
        public double HoriInterval
        {
            get { return _horiInterval; }
            set
            {
                _horiInterval = value;
                OnPropertyChanged(nameof(HoriInterval));
            }
        }
        public double HoriIntervalInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(HoriInterval, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 上下間隔
        /// </summary>
        double _verInterval;
        [DataMember(Name = nameof(VerInterval))]
        public double VerInterval
        {
            get { return _verInterval; }
            set
            {
                _verInterval = value;
                OnPropertyChanged(nameof(VerInterval));
            }
        }
        public double VerIntervalInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(VerInterval, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditInsertSideInputViewModel()
        {
            HoriType = (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT;
            VerType = (int)INSERT_SIDE_VERTICAL_TYPE.FROMLOWER;

            HoriSize = EDITINSERT_SIDE_HORISIZE_DEFAULT;
            VerSize = EDITINSERT_SIDE_VERSIZE_DEFAULT;
            HoriInterval = EDITINSERT_SIDE_HORIINTERVAL_DEFAULT;
            VerInterval = EDITINSERT_SIDE_VERINTERVAL_DEFAULT;
        }

        public void DeepCopy(EditInsertSideInputViewModel src)
        {
            HoriType = src.HoriType;
            HoriPos = src.HoriPos;
            VerType = src.VerType;
            VerPos = src.VerPos;
            HoriSize = src.HoriSize;
            VerSize = src.VerSize;
            HoriInterval = src.HoriInterval;
            VerInterval = src.VerInterval;
        }

        public bool IsSame(EditInsertSideInputViewModel compare, INSERT_SIDE_PLACE_TYPE sidePlaceType)
        {
            if (HoriType != compare.HoriType ||
                HoriPos != compare.HoriPos ||
                VerType != compare.VerType ||
                VerPos != compare.VerPos)
                return false;

            if (sidePlaceType == INSERT_SIDE_PLACE_TYPE.MULTI)
            {
                if (HoriSize != compare.HoriSize ||
                    VerSize != compare.VerSize ||
                    HoriInterval != compare.HoriInterval ||
                    VerInterval != compare.VerInterval)
                    return false;
            }
            return true;
        }
    }

    /// <summary>
    /// インサート編集情報モデル
    /// </summary>
    [DataContract]
    public class EditInsertViewModel : InputViewModel
    {
        #region 配置面

        /// <summary>
        /// 上面・下面・側面選択
        /// </summary>
        ATTACHEDPARTS_FACE_TYPE _faceType;
        [DataMember(Name = nameof(FaceType))]
        public int FaceType
        {
            get { return (int)_faceType; }
            set
            {
                _faceType = (ATTACHEDPARTS_FACE_TYPE)value;
                OnPropertyChanged(nameof(FaceType));
                OnPropertyChanged(nameof(FaceTypeName));
                OnPropertyChanged(nameof(IsSideSelected));
                OnPropertyChanged(nameof(IsNotSideSelected));
            }
        }
        public string FaceTypeName { get { return ATTACHEDPARTS_FACE_TYPE_NAME[FaceType]; } }
        public bool IsSideSelected { get { return FaceType == (int)ATTACHEDPARTS_FACE_TYPE.SIDE; } }
        public bool IsNotSideSelected { get { return FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP || FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM; } }

        /// <summary>
        /// 自動配置インサートタイプ
        /// </summary>
        AUTO_INSERT_TYPE _autoInsertType = AUTO_INSERT_TYPE.OTHER;
        [DataMember(Name = nameof(AutoInsertType))]
        public int AutoInsertType
        {
            get { return (int)_autoInsertType; }
            set
            {
                _autoInsertType = (AUTO_INSERT_TYPE)value;
            }
        }

        /// <summary>
        /// 側面選択時に4面のうちどれに対してか
        /// </summary>
        bool _side1;
        [DataMember(Name = nameof(Side1))]
        public bool Side1
        {
            get { return _side1; }
            set
            {
                _side1 = value;
                OnPropertyChanged(nameof(Side1));
            }
        }
        bool _side2;
        [DataMember(Name = nameof(Side2))]
        public bool Side2
        {
            get { return _side2; }
            set
            {
                _side2 = value;
                OnPropertyChanged(nameof(Side2));
            }
        }
        bool _side3;
        [DataMember(Name = nameof(Side3))]
        public bool Side3
        {
            get { return _side3; }
            set
            {
                _side3 = value;
                OnPropertyChanged(nameof(Side3));
            }
        }
        bool _side4;
        [DataMember(Name = nameof(Side4))]
        public bool Side4
        {
            get { return _side4; }
            set
            {
                _side4 = value;
                OnPropertyChanged(nameof(Side4));
            }
        }
        public string SideFaceNames
        {
            get
            {
                string str = string.Empty;
                if (FaceType != (int)ATTACHEDPARTS_FACE_TYPE.SIDE)
                    return "-";

                if (Side1)
                    str += Properties.Resources.NAME_FACE_SIDE1;
                if (Side2)
                    str += (str != string.Empty ? "," : string.Empty) + Properties.Resources.NAME_FACE_SIDE2;
                if (Side3)
                    str += (str != string.Empty ? "," : string.Empty) + Properties.Resources.NAME_FACE_SIDE3;
                if (Side4)
                    str += (str != string.Empty ? "," : string.Empty) + Properties.Resources.NAME_FACE_SIDE4;
                return str;
            }
        }

        #endregion 配置面

        #region 配置数

        /// <summary>
        /// 上面・下面の配置数
        /// </summary>
        INSERT_TOPBOTTOM_PLACE_TYPE _topBottomPlaceType;
        [DataMember(Name = nameof(TopBottomPlaceType))]
        public int TopBottomPlaceType
        {
            get { return (int)_topBottomPlaceType; }
            set
            {
                _topBottomPlaceType = (INSERT_TOPBOTTOM_PLACE_TYPE)value;
                OnPropertyChanged(nameof(TopBottomPlaceType));
            }
        }

        /// <summary>
        /// 側面の配置数
        /// </summary>
        INSERT_SIDE_PLACE_TYPE _sidePlaceType;
        [DataMember(Name = nameof(SidePlaceType))]
        public int SidePlaceType
        {
            get { return (int)_sidePlaceType; }
            set
            {
                _sidePlaceType = (INSERT_SIDE_PLACE_TYPE)value;
                OnPropertyChanged(nameof(SidePlaceType));
                OnPropertyChanged(nameof(IsSidePlaceMultiSelected));
            }
        }
        public bool IsSidePlaceMultiSelected { get { return SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.MULTI; } }

        /// <summary>
        /// 上下面の数・位置入力
        /// </summary>
        EditInsertTopBottomInputViewModel _topBottomInput;
        [DataMember(Name = nameof(TopBottomInput))]
        public EditInsertTopBottomInputViewModel TopBottomInput
        {
            get { return _topBottomInput; }
            set
            {
                _topBottomInput = value;
                OnPropertyChanged(nameof(TopBottomInput));
            }
        }

        /// <summary>
        /// 側面の数・位置入力
        /// </summary>
        EditInsertSideInputViewModel _sideInput;
        [DataMember(Name = nameof(SideInput))]
        public EditInsertSideInputViewModel SideInput
        {
            get { return _sideInput; }
            set
            {
                _sideInput = value;
                OnPropertyChanged(nameof(SideInput));
            }
        }

        public string PlaceTypeName
        {
            get
            {
                if (FaceType != (int)ATTACHEDPARTS_FACE_TYPE.SIDE)
                    return INSERT_TOPBOTTOM_PLACE_TYPE_NAME[TopBottomPlaceType];
                else
                    return INSERT_SIDE_PLACE_TYPE_NAME[SidePlaceType];
            }
        }

        #endregion 配置数

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditInsertViewModel()
        {
            FaceType = (int)ATTACHEDPARTS_FACE_TYPE.TOP;

            TopBottomPlaceType = (int)INSERT_TOPBOTTOM_PLACE_TYPE.ONE;
            SidePlaceType = (int)INSERT_SIDE_PLACE_TYPE.ONE;

            TopBottomInput = new EditInsertTopBottomInputViewModel();
            SideInput = new EditInsertSideInputViewModel();
        }

        public void DeepCopy(EditInsertViewModel src)
        {
            FaceType = src.FaceType;
            Side1 = src.Side1;
            Side2 = src.Side2;
            Side3 = src.Side3;
            Side4 = src.Side4;
            TopBottomPlaceType = src.TopBottomPlaceType;
            SidePlaceType = src.SidePlaceType;

            TopBottomInput.DeepCopy(src.TopBottomInput);
            SideInput.DeepCopy(src.SideInput);

            FamilyName = src.FamilyName;
            TypeName = src.TypeName;
            AttachedPartsNo = src.AttachedPartsNo;
            if (src.ElementIdList != null)
                ElementIdList = new List<int>(src.ElementIdList);

            AutoInsertType = src.AutoInsertType;
        }

        /// <summary>
        /// 同じ角度として同じか
        /// 編集画面での確認用
        /// </summary>
        /// <param name="compare"></param>
        /// <param name="bIgnoreSymbol"></param>
        /// <returns></returns>
        public bool IsSame(EditInsertViewModel compare, bool bIgnoreSymbol = false)
        {
            if (!bIgnoreSymbol)
            {
                if (FamilyName != compare.FamilyName ||
                    TypeName != compare.TypeName ||
                    FaceType != compare.FaceType)
                    return false;
            }

            // 上面・下面の場合
            if (FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP ||
                FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
            {
                if (FaceType != compare.FaceType ||
                    TopBottomPlaceType != compare.TopBottomPlaceType ||
                    !TopBottomInput.IsSame(compare.TopBottomInput))
                    return false;
            }
            // 側面の場合
            else
            {
                if (Side1 != compare.Side1 ||
                    Side2 != compare.Side2 ||
                    Side3 != compare.Side3 ||
                    Side4 != compare.Side4 ||
                    SidePlaceType != compare.SidePlaceType ||
                    !SideInput.IsSame(compare.SideInput, (INSERT_SIDE_PLACE_TYPE)SidePlaceType))
                    return false;
            }
            return true;
        }

        ///// <summary>
        ///// 比較対象が90°回転している場合で同じか
        ///// </summary>
        //public bool IsSame_90Degree(EditInsertViewModel compare, bool bIgnoreSymbol = false)
        //{
        //	if (!bIgnoreSymbol)
        //	{
        //		if (FamilyName != compare.FamilyName ||
        //			TypeName != compare.TypeName ||
        //			FaceType != compare.FaceType)
        //			return false;
        //	}

        //	// 上面・下面の場合
        //	if (FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP ||
        //		FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
        //	{   
        //		if (TopBottomPlaceType != compare.TopBottomPlaceType ||
        //			!TopBottomInput.IsSame_90Degree(compare.TopBottomInput))
        //			return false;
        //	}
        //	// 側面の場合
        //	else
        //	{
        //		if (Side1 != compare.Side2 ||
        //			Side2 != compare.Side3 ||
        //			Side3 != compare.Side4 ||
        //			Side4 != compare.Side1 ||
        //			SidePlaceType != compare.SidePlaceType ||
        //			!SideInput.IsSame(compare.SideInput, (INSERT_SIDE_PLACE_TYPE)SidePlaceType))
        //			return false;
        //	}
        //	return true;
        //}

        /// <summary>
        /// 比較対象が180°回転している場合で同じか
        /// </summary>
        /// <param name="compare"></param>
        /// <param name="bIgnoreSymbol"></param>
        /// <returns></returns>
        public bool IsSame_180Degree(EditInsertViewModel compare, bool bIgnoreSymbol = false)
        {
            if (!bIgnoreSymbol)
            {
                if (FamilyName != compare.FamilyName ||
                    TypeName != compare.TypeName ||
                    FaceType != compare.FaceType)
                    return false;
            }

            // 上面・下面の場合
            if (FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP ||
                FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
            {
                if (TopBottomPlaceType != compare.TopBottomPlaceType ||
                    !TopBottomInput.IsSame_180Degree((INSERT_TOPBOTTOM_PLACE_TYPE)TopBottomPlaceType, compare.TopBottomInput))
                    return false;
            }
            // 側面の場合
            else
            {
                if (Side1 != compare.Side3 ||
                    Side2 != compare.Side4 ||
                    Side3 != compare.Side1 ||
                    Side4 != compare.Side2 ||
                    SidePlaceType != compare.SidePlaceType ||
                    !SideInput.IsSame(compare.SideInput, (INSERT_SIDE_PLACE_TYPE)SidePlaceType))
                    return false;
            }
            return true;
        }

        ///// <summary>
        ///// 比較対象が270°回転している場合で同じか
        ///// </summary>
        ///// <param name="compare"></param>
        ///// <param name="bIgnoreSymbol"></param>
        ///// <returns></returns>
        //public bool IsSame_270Degree(EditInsertViewModel compare, bool bIgnoreSymbol = false)
        //{
        //	if (!bIgnoreSymbol)
        //	{
        //		if (FamilyName != compare.FamilyName ||
        //			TypeName != compare.TypeName ||
        //			FaceType != compare.FaceType)
        //			return false;
        //	}

        //	// 上面・下面の場合
        //	if (FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP ||
        //		FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
        //	{
        //		if (TopBottomPlaceType != compare.TopBottomPlaceType ||
        //			!TopBottomInput.IsSame_270Degree(compare.TopBottomInput))
        //			return false;
        //	}
        //	// 側面の場合
        //	else
        //	{
        //		if (Side1 != compare.Side4 ||
        //			Side2 != compare.Side1 ||
        //			Side3 != compare.Side2 ||
        //			Side4 != compare.Side3 ||
        //			SidePlaceType != compare.SidePlaceType ||
        //			!SideInput.IsSame(compare.SideInput, (INSERT_SIDE_PLACE_TYPE)SidePlaceType))
        //			return false;
        //	}
        //	return true;
        //}


        /// <summary>
        /// 部材図用に角度を変換
        /// </summary>
        /// <param name="castDirection"></param>
        public void ConvertForPcColumnPlan(CASTDIRECTION_TYPE castDirection)
        {
            // 上面・下面の場合
            if (FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP ||
                FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
            {
                TopBottomInput.ConvertForPcColumnPlan(castDirection);

                if (castDirection == CASTDIRECTION_TYPE.LEFT || castDirection == CASTDIRECTION_TYPE.RIGHT)
                {
                    if (TopBottomPlaceType == (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI)
                    {
                        TopBottomPlaceType = (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER;
                    }
                    else if (TopBottomPlaceType == (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER)
                    {
                        TopBottomPlaceType = (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI;
                    }
                }
            }
            else
            {
                // 側面
                bool side1 = Side1;
                bool side2 = Side2;
                bool side3 = Side3;
                bool side4 = Side4;

                switch (castDirection)
                {
                    case CASTDIRECTION_TYPE.TOP:
                        Side1 = side3;
                        Side2 = side4;
                        Side3 = side1;
                        Side4 = side2;
                        break;
                    case CASTDIRECTION_TYPE.LEFT:
                        Side1 = side4;
                        Side2 = side1;
                        Side3 = side2;
                        Side4 = side3;
                        break;
                    case CASTDIRECTION_TYPE.BOTTOM:
                        // 変更無し
                        break;
                    case CASTDIRECTION_TYPE.RIGHT:
                        Side1 = side2;
                        Side2 = side3;
                        Side3 = side4;
                        Side4 = side1;
                        break;
                }
            }
        }
    }

    /// <summary>
    /// 避雷導体用電線入力情報モデル
    /// </summary>
    [DataContract]
    public class EditConductorViewModel : InputViewModel
    {
        /// <summary>
        /// X軸中心から
        /// mm
        /// </summary>
        double _horiPos;
        [DataMember(Name = nameof(HoriPos))]
        public double HoriPos
        {
            get { return _horiPos; }
            set
            {
                _horiPos = value;
                OnPropertyChanged(nameof(HoriPos));
            }
        }
        public double HoriPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(HoriPos, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// Y軸中心から
        /// mm
        /// </summary>
        double _verPos;
        [DataMember(Name = nameof(VerPos))]
        public double VerPos
        {
            get { return _verPos; }
            set
            {
                _verPos = value;
                OnPropertyChanged(nameof(VerPos));
            }
        }
        public double VerPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(VerPos, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 上部突き出し長さ
        /// mm
        /// </summary>
        double _topLength;
        [DataMember(Name = nameof(TopLength))]
        public double TopLength
        {
            get { return _topLength; }
            set
            {
                _topLength = value;
                OnPropertyChanged(nameof(TopLength));
            }
        }
        public double TopLengthInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(TopLength, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 下部突き出し長さ
        /// mm
        /// </summary>
        double _bottomLength;
        [DataMember(Name = nameof(BottomLength))]
        public double BottomLength
        {
            get { return _bottomLength; }
            set
            {
                _bottomLength = value;
                OnPropertyChanged(nameof(BottomLength));
            }
        }
        public double BottomLengthInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(BottomLength, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 避雷導体用電線長さ
        /// mm
        /// </summary>
        double _conductorLength;
        [DataMember(Name = nameof(ConductorLength))]
        public double ConductorLength
        {
            get { return _conductorLength; }
            set
            {
                _conductorLength = value;
                OnPropertyChanged(nameof(ConductorLength));
            }
        }

        public void DeepCopy(EditConductorViewModel src)
        {
            HoriPos = src.HoriPos;
            VerPos = src.VerPos;
            TopLength = src.TopLength;
            BottomLength = src.BottomLength;

            FamilyName = src.FamilyName;
            TypeName = src.TypeName;
            if (src.ElementIdList != null)
                ElementIdList = new List<int>(src.ElementIdList);

            ConductorLength = src.ConductorLength;
        }

        /// <summary>
        /// 同じ角度として同じか
        ///編集画面での確認用
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        public bool IsSame(EditConductorViewModel compare)
        {
            if (HoriPos != compare.HoriPos ||
                VerPos != compare.VerPos ||
                TopLength != compare.TopLength ||
                BottomLength != compare.BottomLength ||
                FamilyName != compare.FamilyName ||
                TypeName != compare.TypeName)
                return false;
            return true;
        }

        /// <summary>
        /// 比較対象が90°回転している場合で同じか
        /// this	：HoriPos→　VerPos↑
        /// 比較対象：HoriPos↑　VerPos←
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        public bool IsSame_90Degree(EditConductorViewModel compare)
        {
            if (HoriPos != -compare.VerPos ||
                VerPos != compare.HoriPos ||
                TopLength != compare.TopLength ||
                BottomLength != compare.BottomLength ||
                FamilyName != compare.FamilyName ||
                TypeName != compare.TypeName)
                return false;
            return true;
        }

        /// <summary>
        /// 比較対象が180°回転している場合で同じか
        /// this	：HoriPos→　VerPos↑
        /// 比較対象：HoriPos←　VerPos↓
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        public bool IsSame_180Degree(EditConductorViewModel compare)
        {
            if (HoriPos != -compare.HoriPos ||
                VerPos != -compare.VerPos ||
                TopLength != compare.TopLength ||
                BottomLength != compare.BottomLength ||
                FamilyName != compare.FamilyName ||
                TypeName != compare.TypeName)
                return false;
            return true;
        }

        /// <summary>
        /// 比較対象が270°回転している場合で同じか
        /// this	：HoriPos→　VerPos↑
        /// 比較対象：HoriPos↓　VerPos→
        /// </summary>
        /// <param name="compare"></param>
        /// <returns></returns>
        public bool IsSame_270Degree(EditConductorViewModel compare)
        {
            if (HoriPos != compare.VerPos ||
                VerPos != -compare.HoriPos ||
                TopLength != compare.TopLength ||
                BottomLength != compare.BottomLength ||
                FamilyName != compare.FamilyName ||
                TypeName != compare.TypeName)
                return false;
            return true;
        }

        public void ConvertForPcColumnPlan(CASTDIRECTION_TYPE castDirection)
        {
            double horiPos = HoriPos;
            double verPos = VerPos;
            switch (castDirection)
            {

                case CASTDIRECTION_TYPE.TOP:
                    // 180°回転
                    // HoriPos←	VerPos↓
                    HoriPos = -horiPos;
                    VerPos = -verPos;
                    break;
                case CASTDIRECTION_TYPE.LEFT:
                    // 270°回転
                    // HoriPos↑　VerPos←
                    HoriPos = -verPos;
                    VerPos = horiPos;
                    break;
                case CASTDIRECTION_TYPE.BOTTOM:
                default:
                    // 回転無し
                    break;
                case CASTDIRECTION_TYPE.RIGHT:
                    // 90°回転
                    // HoriPos↓　VerPos→
                    HoriPos = verPos;
                    VerPos = -horiPos;
                    break;
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditConductorViewModel()
        {
            TopLength = CONDUCTOR_TOPLENGTH_DEFAULT;
            BottomLength = CONDUCTOR_BOTTOMLENGTH_DEFAULT;
        }
    }

    /// <summary>
    /// コーナーガード入力情報モデル
    /// </summary>
    public class EditCornerguardViewModel : BaseViewModel
    {
        /// <summary>
        /// コンクリート下端からの高さ
        /// </summary>
        double _verPos;
        public double VerPos
        {
            get { return _verPos; }
            set
            {
                _verPos = value;
                OnPropertyChanged(nameof(VerPos));
            }

        }
        public double VerPosInnerUnit
        {
            get { return UnitUtils.ConvertToInternalUnits(VerPos, UnitTypeId.Millimeters); }
        }
    }

    /// <summary>
    /// 新規タブモデル
    /// </summary>
    public class NewAttachedPartsViewModel : BaseViewModel
    {
        /// <summary>
        /// 先付部品リスト
        /// インサート・避雷導体用電線
        /// </summary>
        List<EditAttachedPartViewModel> _attachedPartsList;
        public List<EditAttachedPartViewModel> AttachedPartsList
        {
            get { return _attachedPartsList; }
            set
            {
                _attachedPartsList = value;
                OnPropertyChanged(nameof(AttachedPartsList));
                OnPropertyChanged(nameof(InsertList));
                OnPropertyChanged(nameof(ConductorList));
            }
        }

        /// <summary>
        /// インサートリスト
        /// </summary>
        public List<EditAttachedPartViewModel> InsertList
        {
            get { return _attachedPartsList.FindAll(x => x.AttachedType == ATTACHEDPARTS_TYPE.INSERT).ToList(); }
        }

        /// <summary>
        /// 避雷導体用電線リスト(1つのみ)
        /// </summary>
        public List<EditAttachedPartViewModel> ConductorList
        {
            get { return _attachedPartsList.FindAll(x => x.AttachedType == ATTACHEDPARTS_TYPE.CONDUCTOR).ToList(); }
        }

        /// <summary>
        /// インサート配置編集
        /// </summary>
        EditInsertViewModel _editInsertData;
        public EditInsertViewModel EditInsertData
        {
            get { return _editInsertData; }
            set
            {
                _editInsertData = value;
                OnPropertyChanged(nameof(EditInsertData));
            }
        }

        /// <summary>
        /// 避雷導体用電線編集
        /// </summary>
        EditConductorViewModel _editConductorData;
        public EditConductorViewModel EditConductorData
        {
            get { return _editConductorData; }
            set
            {
                _editConductorData = value;
                OnPropertyChanged(nameof(EditConductorData));
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NewAttachedPartsViewModel()
        {
            AttachedPartsList = new List<EditAttachedPartViewModel>();
            EditInsertData = new EditInsertViewModel();
            EditConductorData = new EditConductorViewModel();
        }

    }

    /// <summary>
    /// 編集タブモデル
    /// </summary>
    public class EditAttachedPartsViewModel : BaseViewModel
    {
        /// <summary>
        /// インサート配置編集
        /// </summary>
        EditInsertViewModel _editInsertData;
        public EditInsertViewModel EditInsertData
        {
            get { return _editInsertData; }
            set
            {
                _editInsertData = value;
                OnPropertyChanged(nameof(EditInsertData));
            }
        }
        bool _isEditInsertEnable;
        public bool IsEditInsertEnable
        {
            get { return _isEditInsertEnable; }
            set
            {
                _isEditInsertEnable = value;
                OnPropertyChanged(nameof(IsEditInsertEnable));
            }
        }

        /// <summary>
        /// 避雷導体用電線編集
        /// </summary>
        EditConductorViewModel _editConductorData;
        public EditConductorViewModel EditConductorData
        {
            get { return _editConductorData; }
            set
            {
                _editConductorData = value;
                OnPropertyChanged(nameof(EditConductorData));
            }
        }
        bool _isEditConductorEnable;
        public bool IsEditCondutorEnable
        {
            get { return _isEditConductorEnable; }
            set
            {
                _isEditConductorEnable = value;
                OnPropertyChanged(nameof(IsEditCondutorEnable));
            }
        }

        /// <summary>
        /// コーナーガード編集
        /// </summary>
        EditCornerguardViewModel _editCornerguardData;
        public EditCornerguardViewModel EditCornerguardData
        {
            get { return _editCornerguardData; }
            set
            {
                _editCornerguardData = value;
                OnPropertyChanged(nameof(EditCornerguardData));
            }
        }

        /// <summary>
        /// 選択中柱に共通して配置されているインサート情報
        /// </summary>
        List<EditInsertViewModel> _editInsertDataList;
        public List<EditInsertViewModel> EditInsertDataList
        {
            get { return _editInsertDataList; }
            set
            {
                _editInsertDataList = value;
                OnPropertyChanged(nameof(EditInsertDataList));
            }
        }

        /// <summary>
        /// 選択中柱に共通して配置されている避雷導体用電線情報
        /// 常に1つ
        /// </summary>
        List<EditConductorViewModel> _editConductorDataList;
        public List<EditConductorViewModel> EditConductorDataList
        {
            get { return _editConductorDataList; }
            set
            {
                _editConductorDataList = value;
                OnPropertyChanged(nameof(EditConductorDataList));
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditAttachedPartsViewModel()
        {
            EditInsertData = new EditInsertViewModel();
            EditConductorData = new EditConductorViewModel();
            EditCornerguardData = new EditCornerguardViewModel();

            EditInsertDataList = new List<EditInsertViewModel>();

            IsEditInsertEnable = false;
            IsEditCondutorEnable = false;
        }
    }

    /// <summary>
    /// 柱モデル
    /// </summary>
    public class EditAttachedPartsColumnViewModel : BaseViewModel
    {
        public FamilyInstance Column;

        /// <summary>
        /// 符号
        /// </summary>
        public string Mark { get; set; }

        /// <summary>
        /// 部材図ID
        /// </summary>
        public string PcColumnPlanId { get; set; }

        /// <summary>
        /// 配置 通芯
        /// </summary>
        public string GridLocation { get; set; }

        /// <summary>
        /// 部材名称
        /// </summary>
        public string PcName { get; set; }

        /// <summary>
        /// コンクリート長 mm
        /// </summary>
        public double ConcreteLength
        {
            get { return UnitUtils.ConvertFromInternalUnits(ConcreteLengthInnerUnit, UnitTypeId.Millimeters); }
        }

        public double ConcreteLengthInnerUnit { get; set; }

        /// <summary>
        /// 基礎レベルオフセット mm
        /// </summary>
        public double BaseLevelOffset { get; set; }

        /// <summary>
        /// 上位レベルオフセット mm
        /// </summary>
        public double TopLevelOffset { get; set; }

        /// <summary>
        /// 打設方向
        /// </summary>
        public string CastDirection { get; set; }

        /// <summary>
        /// コーナーガード4隅有無
        /// </summary>
        public bool CornerRightTop { get; set; }
        public bool CornerRightBottom { get; set; }
        public bool CornerLeftTop { get; set; }
        public bool CornerLeftBottom { get; set; }

        /// <summary>
        /// コーナーガード高さ mm
        /// </summary>
        double _cornerHeight;
        public double CornerHeight
        {
            get { return _cornerHeight; }
            set
            {
                _cornerHeight = value;
                OnPropertyChanged(nameof(CornerHeight));
            }
        }

        /// <summary>
        /// コーナーガード下端からの高さ
        /// </summary>
        double _cornerBottomHeight;
        public double CornerBottomHeight
        {
            get { return _cornerBottomHeight; }
            set
            {
                _cornerBottomHeight = value;
                OnPropertyChanged(nameof(CornerBottomHeight));
                OnPropertyChanged(nameof(CornerBottomHeightToShow));
            }
        }
        public string CornerBottomHeightToShow
        {
            get
            {
                if (CornerBottomHeight == -1)
                    return Properties.Resources.LABEL_CORNERGUARDBOTTOMHEIGHT_DEFAULT;
                else
                {
                    return Math.Round(CornerBottomHeight, 0, MidpointRounding.AwayFromZero).ToString();
                }
            }
        }

        #region 配置済み先付部品情報

        /// <summary>
        /// 配置済みインサート情報リスト
        /// </summary>
        public List<EditInsertViewModel> PlacedInsertDataList { get; set; }

        /// <summary>
        /// 配置済み避雷導体用電線
        /// 1つのみ
        /// </summary>
        public EditConductorViewModel PlacedConductorData { get; set; }

        #endregion

        #region 内部計算用

        /// <summary>
        /// 柱幅
        /// </summary>
        public double WidthInnerUnit { get; set; }
        public double Width
        {
            get { return UnitUtils.ConvertFromInternalUnits(WidthInnerUnit, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 柱奥行
        /// </summary>
        public double DepthInnerUnit { get; set; }
        public double Depth
        {
            get { return UnitUtils.ConvertFromInternalUnits(DepthInnerUnit, UnitTypeId.Millimeters); }
        }


        public List<PlanarFace> Faces { get; set; }

        public Level BaseLevel { get; set; }
        public double BaseLevelElevationInnerUnit { get; set; }
        public double TopLevelElevationInnerUnit { get; set; }

        /// <summary>
        /// 下端を決定した要素の基準レベルからのオフセット高さ
        /// </summary>
        public double BaseElementOffsetInnerUnit { get; set; }

        #endregion

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="column"></param>
        public EditAttachedPartsColumnViewModel(FamilyInstance column, string pcColumnPlanId)
        {
            Column = column;

            Mark = column.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_MARK)).AsString();

            // 部材図
            PcColumnPlanId = pcColumnPlanId;

            GridLocation = ColumnUtilities.GetLocationMark(column);
            PcName = ColumnUtilities.GetPcName(column);

            BaseLevelOffset = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetBaseLevelOffset(column), UnitTypeId.Millimeters);
            TopLevelOffset = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetTopLevelOffset(column), UnitTypeId.Millimeters);

            ConcreteLengthInnerUnit = ColumnUtilities.GetHeight(column);

            CastDirection = column.LookupParameter(Const.COLUMN_PARAM_CASTDIRECTION).AsString();
            CornerRightTop = column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTTOP).AsInteger() == 1;
            CornerRightBottom = column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM).AsInteger() == 1;
            CornerLeftTop = column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTTOP).AsInteger() == 1;
            CornerLeftBottom = column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTBOTTOM).AsInteger() == 1;

            CornerHeight = UnitUtils.ConvertFromInternalUnits(column.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).AsDouble(), UnitTypeId.Millimeters);

            // コーナーガード下端からの高さ取得
            CornerBottomHeight = App.thisApp.FsrpcColumnData.GetCornerGuardData(Column.Document, Column);

            WidthInnerUnit = ColumnUtilities.GetWidth(Column);
            DepthInnerUnit = ColumnUtilities.GetDepth(Column);
            //HeightInnerUnit = Column.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble();

            SetFace();

            BaseLevel = Column.Document.GetElement(Column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId()) as Level;
            BaseLevelElevationInnerUnit = BaseLevel.Elevation;
            TopLevelElevationInnerUnit = ColumnUtilities.GetTopLevel(Column).Elevation;

            // 柱の下端を決定した要素の上端高さ
            ColumnConvertModel convertData = App.thisApp.FsrpcColumnData.GetColumnData(column.Document, column);
            BaseElementOffsetInnerUnit = convertData.BaseModel.Offset;

            PlacedInsertDataList = App.thisApp.FsrpcColumnData.GetInsertData(Column.Document, Column);
            if (PlacedInsertDataList == null)
            {
                PlacedInsertDataList = new List<EditInsertViewModel>();
            }
            PlacedConductorData = App.thisApp.FsrpcColumnData.GetConductorData(Column.Document, Column);
        }

        void SetFace()
        {
            Faces = ColumnUtilities.GetColumnFaces(Column);
            //List<PlanarFace> faces = GeomUtilities.GetPlanarFaces(Column, true);

            //Faces = new List<PlanarFace>()
            //{
            //	GetFace(faces, XYZ.BasisZ),		// TOP
            //	GetFace(faces, -XYZ.BasisZ),	// BOTTOM
            //	GetFace(faces, -XYZ.BasisY),	// SIDE1
            //	GetFace(faces, XYZ.BasisX),		// SIDE2
            //	GetFace(faces, XYZ.BasisY),		// SIDE3
            //	GetFace(faces, -XYZ.BasisX),	// SIDE4
            //};
        }

        //PlanarFace GetFace(List<PlanarFace> faces, XYZ normal)
        //{
        //	try
        //	{
        //		return faces.Find(x => Utilities.IsNearlyEqual(x.FaceNormal, normal));
        //	}
        //	catch (Exception)
        //	{
        //		return null;
        //	}
        //}
    }

    /// <summary>
    /// 編集画面全体モデル
    /// </summary>
    public class EditAttachedPartsDlgViewModel : BaseViewModel
    {
        /// <summary>
        /// ビューリスト
        /// Key：ビューID
        /// Value：ビュータイトル
        /// </summary>
        Dictionary<ElementId, string> _viewDic;
        public Dictionary<ElementId, string> ViewDic
        {
            get { return _viewDic; }
            set
            {
                _viewDic = value;
                OnPropertyChanged(nameof(ViewDic));
            }
        }

        /// <summary>
        /// レベル情報
        /// Key：レベルID
        /// Value：レベル名称
        /// </summary>
        Dictionary<ElementId, string> _levelDic;
        public Dictionary<ElementId, string> LevelDic
        {
            get { return _levelDic; }
            set
            {
                _levelDic = value;
                OnPropertyChanged(nameof(LevelDic));
            }
        }

        /// <summary>
        /// 構造柱情報
        /// Key：基準レベル
        /// Value：構造柱表示情報
        /// </summary>
        Dictionary<ElementId, List<EditAttachedPartsColumnViewModel>> _columnDic;
        public Dictionary<ElementId, List<EditAttachedPartsColumnViewModel>> ColumnDic
        {
            get { return _columnDic; }
            set
            {
                _columnDic = value;
                OnPropertyChanged(nameof(ColumnDic));
            }
        }

        /// <summary>
        /// 選択中レベルID
        /// </summary>
        ElementId _selectedLevelId;
        public ElementId SelectedLevelId
        {
            get { return _selectedLevelId; }
            set
            {
                _selectedLevelId = value;
                OnPropertyChanged(nameof(SelectedLevelId));
                OnPropertyChanged(nameof(SelectedLevelColumnList));
            }
        }

        /// <summary>
        /// 選択中レベルの構造柱リスト→表示用
        /// </summary>
        public List<EditAttachedPartsColumnViewModel> SelectedLevelColumnList
        {
            get
            {
                if (ColumnDic == null || ColumnDic.Count == 0)
                    return null;
                if (!ColumnDic.ContainsKey(_selectedLevelId))
                    return ColumnDic.First().Value;
                return ColumnDic[_selectedLevelId];
            }
        }


        /// <summary>
        /// 新規配置タブデータ
        /// </summary>
        NewAttachedPartsViewModel _newAttacedPartsData;
        public NewAttachedPartsViewModel NewAttahedPartsData
        {
            get { return _newAttacedPartsData; }
            set
            {
                _newAttacedPartsData = value;
                OnPropertyChanged(nameof(NewAttachedPartsViewModel));
            }
        }

        /// <summary>
        /// 編集タブデータ
        /// </summary>
        EditAttachedPartsViewModel _editAttachedPartsData;
        public EditAttachedPartsViewModel EditAttachedPartsData
        {
            get { return _editAttachedPartsData; }
            set
            {
                _editAttachedPartsData = value;
                OnPropertyChanged(nameof(EditAttachedPartsViewModel));
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public EditAttachedPartsDlgViewModel()
        {
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="doc"></param>
        public EditAttachedPartsDlgViewModel(Document doc)
        {
            // ビューリスト取得
            List<ElementId> viewIdList = Utilities.GetModelViewIdList(doc).OrderBy(x => (doc.GetElement(x) as View).Title).ToList();
            ViewDic = viewIdList.ToDictionary(x => x, x => (doc.GetElement(x) as View).Title);

            // 構造柱リスト取得
            Dictionary<Level, List<FamilyInstance>> allColumnMap = Utilities.GetConvertTargetColumnListByBaseLevel(doc);
            LevelDic = allColumnMap.ToDictionary(x => x.Key.Id, x => x.Key.Name);

            // 部材部作成済みか
            List<PcColumnPlanGroupSaveModel> pcColumnPlanList = App.thisApp.FsrpcRelDiagram.GetChildList(doc);

            ColumnDic = new Dictionary<ElementId, List<EditAttachedPartsColumnViewModel>>();
            foreach (KeyValuePair<Level, List<FamilyInstance>> item in allColumnMap)
            {
                List<EditAttachedPartsColumnViewModel> columnList = new List<EditAttachedPartsColumnViewModel>();
                item.Value.ForEach(x => columnList.Add(new EditAttachedPartsColumnViewModel(x, GetPcColumnPlanId(pcColumnPlanList, x))));
                ColumnDic.Add(item.Key.Id, columnList);
            }

            // レベルは一番下を選択
            SelectedLevelId = ColumnDic.First().Key;

            // 先付部品リスト取得
            List<AttachedPartModel> registeredAttachList = App.thisApp.FsrpcConstructionData.GetAttachedPartsInfo(doc);
            NewAttahedPartsData = new NewAttachedPartsViewModel();
            foreach (AttachedPartModel item in registeredAttachList)
            {
                NewAttahedPartsData.AttachedPartsList.Add(new EditAttachedPartViewModel(doc, item));
            }

            EditAttachedPartsData = new EditAttachedPartsViewModel();
        }

        string GetPcColumnPlanId(List<PcColumnPlanGroupSaveModel> pcColumnPlanList, FamilyInstance column)
        {
            if (pcColumnPlanList == null)
                return string.Empty;
            return pcColumnPlanList.Find(x => x.ColumnIdList.FindIndex(y => y == column.Id.IntegerValue) >= 0).PcColumnGroupName;
        }
    }
}
