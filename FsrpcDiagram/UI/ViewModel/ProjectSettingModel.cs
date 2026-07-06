using Autodesk.Revit.DB;
using FsrpcDiagram.UI.SourceProvider;
using FsrpcDiagram.Utils;
using System.Collections.Generic;
using System.Runtime.Serialization;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.UI.ViewModel
{
    [DataContract]
    public class MarkSettingModel : BaseViewModel
    {
        /// <summary>
        /// 符号
        /// </summary>
        string _mark;
        [DataMember(Name = nameof(Mark))]
        public string Mark
        {
            get { return _mark; }
            set
            {
                _mark = value;
                OnPropertyChanged(nameof(Mark));
            }
        }

        /// <summary>
        /// 上部チェッカープレート設置
        /// </summary>
        bool _topCheckerPlate;
        [DataMember(Name = nameof(TopCheckerPlate))]
        public bool TopCheckerPlate
        {
            get { return _topCheckerPlate; }
            set
            {
                _topCheckerPlate = value;
                OnPropertyChanged(nameof(TopCheckerPlate));
            }
        }

        /*/// <summary>
		/// 上部シアコッター幅
		/// </summary>
		double _topSheaCotterWidth;
		[DataMember(Name =nameof(TopSheaCotterWidth))]
		public double TopSheaCotterWidth
		{
			get { return _topSheaCotterWidth; }
			set
			{
				_topSheaCotterWidth = value;
				OnPropertyChanged(nameof(TopSheaCotterWidth));
			}
		}
		public double TopSheaCotterWidthInnerUnit { get { return UnitUtils.ConvertToInternalUnits(TopSheaCotterWidth, DisplayUnitType.DUT_MILLIMETERS); } }*/

        /// <summary>
        /// 上部シアコッターテーパ幅
        /// </summary>
        double _topSheaCotterTaper;
        [DataMember(Name = nameof(TopSheaCotterTaper))]
        public double TopSheaCotterTaper
        {
            get { return _topSheaCotterTaper; }
            set
            {
                _topSheaCotterTaper = value;
                OnPropertyChanged(nameof(TopSheaCotterTaper));
            }
        }
        public double TopSheaCotterTaperInnerUnit { get { return UnitUtils.ConvertToInternalUnits(TopSheaCotterTaper, UnitTypeId.Millimeters); } }

        /// <summary>
        /// 上部シアコッター高さ
        /// </summary>
        double _topSheaCotterHeight;
        [DataMember(Name = nameof(TopSheaCotterHeight))]
        public double TopSheaCotterHeight
        {
            get { return _topSheaCotterHeight; }
            set
            {
                _topSheaCotterHeight = value;
                OnPropertyChanged(nameof(TopSheaCotterHeight));
            }
        }
        public double TopSheaCotterHeightInnerUnit { get { return UnitUtils.ConvertToInternalUnits(TopSheaCotterHeight, UnitTypeId.Millimeters); } }

        /*/// <summary>
		/// 下部シアコッタ―幅
		/// </summary>
		double _bottomSheaCotterWidth;
		[DataMember(Name =nameof(BottomSheaCotterWidth))]
		public double BottomSheaCotterWidth
		{
			get { return _bottomSheaCotterWidth; }
			set
			{
				_bottomSheaCotterWidth = value;
				OnPropertyChanged(nameof(BottomSheaCotterWidth));
			}
		}
		public double BottomSheaCotterWidthInnerUnit { get { return UnitUtils.ConvertToInternalUnits(BottomSheaCotterWidth, DisplayUnitType.DUT_MILLIMETERS); } }

		/// <summary>
		/// 下部シアコッターテーパ幅
		/// </summary>
		double _bottomSheaCotterTaper;
		[DataMember(Name =nameof(BottomSheaCotterTaper))]
		public double BottomSheaCotterTaper
		{
			get { return _bottomSheaCotterTaper; }
			set
			{
				_bottomSheaCotterTaper = value;
				OnPropertyChanged(nameof(BottomSheaCotterTaper));
			}
		}
		public double BottomSheaCotterTaperInnerUnit { get { return UnitUtils.ConvertToInternalUnits(BottomSheaCotterTaper, DisplayUnitType.DUT_MILLIMETERS); } }

		/// <summary>
		/// 下部シアコッター深さ
		/// </summary>
		double _bottomSheaCotterHeight;
		[DataMember(Name =nameof(BottomSheaCotterHeight))]
		public double BottomSheaCotterHeight
		{
			get { return _bottomSheaCotterHeight; }
			set
			{
				_bottomSheaCotterHeight = value;
				OnPropertyChanged(nameof(BottomSheaCotterHeight));
			}
		}
		public double BottomSheaCotterHeightInnerUnt { get { return UnitUtils.ConvertToInternalUnits(BottomSheaCotterHeight, DisplayUnitType.DUT_MILLIMETERS); } }*/

        
        // 251008
        /// <summary>
        /// 飲み込み長さ
        /// </summary>
        double _swallowLength;
        [DataMember(Name = nameof(SwallowLength))]
        public double SwallowLength
        {
            get { return _swallowLength; }
            set
            {
                _swallowLength = value;
                OnPropertyChanged(nameof(SwallowLength));
            }
        }
        public double SwallowLengthInnerUnit { get { return UnitUtils.ConvertToInternalUnits(SwallowLength, UnitTypeId.Millimeters); } }


        /// <summary>
        /// 継手タイプ
        /// </summary>
        JOINT_TYPE _jointType;
        [DataMember(Name = nameof(JOINT_TYPE))]
        public JOINT_TYPE JointType
        {
            get { return _jointType; }
            set
            {
                _jointType = value;
                OnPropertyChanged(nameof(JointType));
                OnPropertyChanged(nameof(JointTypeName));
            }
        }
        public string JointTypeName
        {
            get
            {
                return JOINT_TYPE_NAME[(int)JointType];
            }
        }
        public bool SetJointType(string val)
        {
            for (int i = 1; i < JOINT_TYPE_NAME.Length; i++)
            {
                if (JOINT_TYPE_NAME[i] == val)
                {
                    JointType = (JOINT_TYPE)i;
                    return true;
                }
            }
            return false;
        }
        /// <summary>
        /// 2-2塩ビ芯距離
        /// </summary>
        double _centerDistance;
        [DataMember(Name = nameof(CenterDistance))]
        public double CenterDistance
        {
            get { return _centerDistance; }
            set
            {
                _centerDistance = value;
                OnPropertyChanged(nameof(CenterDistance));
            }
        }
        public double CenterDistanceInnerUnit { get { return UnitUtils.ConvertToInternalUnits(CenterDistance, UnitTypeId.Millimeters); } }

        /*
		/// <summary>
		/// 補助筋：設置
		/// </summary>
		bool _supplementRebar;
		[DataMember(Name =nameof(SupplementRebar))]
		public bool SupplementRebar
		{
			get { return _supplementRebar; }
			set
			{
				_supplementRebar = value;
				OnPropertyChanged(nameof(SupplementRebar));
			}
		}
		//*/

        /// <summary>
        /// 補助筋：呼び径
        /// </summary>
        int _supplementRebarDiameter;
        [DataMember(Name = nameof(SupplementRebarDiameter))]
        public int SupplementRebarDiameter
        {
            get { return _supplementRebarDiameter; }
            set
            {
                _supplementRebarDiameter = value;
                OnPropertyChanged(nameof(SupplementRebarDiameter));
            }
        }

        /// <summary>
        /// 補助筋：鉄筋種別
        /// </summary>
        string _supplementRebarType;
        [DataMember(Name = nameof(SupplementRebarType))]
        public string SupplementRebarType
        {
            get { return _supplementRebarType; }
            set
            {
                _supplementRebarType = value;
                OnPropertyChanged(nameof(SupplementRebarType));
            }
        }

        /// <summary>
        /// 上部バンドプレート高さ
        /// ※モデル変換時に設定する項目
        /// デフォルト=120mm
        /// </summary>
        double _topBandPlateHeight;
        [DataMember(Name = nameof(TopBandPlateHeight))]
        public double TopBandPlateHeight
        {
            get { return _topBandPlateHeight; }
            set
            {
                _topBandPlateHeight = value;
                OnPropertyChanged(nameof(TopBandPlateHeight));
                OnPropertyChanged(nameof(IsTopBandPlateHeightSameToDefault));
            }
        }
        /// <summary>
        /// 上部バンドプレート高さがデフォルトと同じか
        /// </summary>
        public bool IsTopBandPlateHeightSameToDefault
        {
            get
            {
                if (_common != null)
                    return _common.TopBandPlateHeightDefault == TopBandPlateHeight;
                else
                    return false;
            }
        }
        public double TopBandPlateHeightInternalUnits
        {
            get { return UnitUtils.ConvertToInternalUnits(TopBandPlateHeight, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 下部バンドプレート高さ
        /// ※モデル変換時に設定する項目
        /// デフォルト=120mm
        /// </summary>
        double _bottomBandPlateHeight;
        [DataMember(Name = nameof(BottomBandPlateHeight))]
        public double BottomBandPlateHeight
        {
            get { return _bottomBandPlateHeight; }
            set
            {
                _bottomBandPlateHeight = value;
                OnPropertyChanged(nameof(BottomBandPlateHeight));
                OnPropertyChanged(nameof(IsBottomBandPlateHeightSameToDefault));
            }
        }
        /// <summary>
        /// 下部バンドプレート高さがデフォルトと同じか
        /// </summary>
        public bool IsBottomBandPlateHeightSameToDefault
        {
            get
            {
                if (_common != null)
                    return _common.BottomBandPlateHeightDefault == BottomBandPlateHeight;
                else
                    return false;
            }
        }
        public double BottomBandPlateHeightInternalUnits
        {
            get { return UnitUtils.ConvertToInternalUnits(BottomBandPlateHeight, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 構造柱のコンクリート上端-バンドプレート下端の逃げ高さ
        /// デフォルト2mm
        /// </summary>
        double _spaceHeight;
        [DataMember(Name = nameof(SpaceHeight))]
        public double SpaceHeight
        {
            get { return _spaceHeight; }
            set
            {
                _spaceHeight = value;
                OnPropertyChanged(nameof(SpaceHeight));
                OnPropertyChanged(nameof(IsSpaceHeightSameToDefault));
            }
        }
        /// <summary>
        /// 逃げ高さがデフォルトと同じか
        /// </summary>
        public bool IsSpaceHeightSameToDefault
        {
            get
            {
                if (_common != null)
                    return _common.SpaceHeightDefault == SpaceHeight;
                else
                    return false;
            }
        }
        public double SpaceHeightInternalUnits
        {
            get { return UnitUtils.ConvertToInternalUnits(SpaceHeight, UnitTypeId.Millimeters); }
        }


        /// <summary>
        /// 床とのクリアランス
        /// デフォルト15mm
        /// </summary>
        double _slabClearance;
        [DataMember(Name = nameof(SlabClearance))]
        public double SlabClearance
        {
            get { return _slabClearance; }
            set
            {
                _slabClearance = value;
                OnPropertyChanged(nameof(SlabClearance));
                OnPropertyChanged(nameof(IsSlabClearanceSameToDefault));
            }
        }
        public bool IsSlabClearanceSameToDefault
        {
            get
            {
                if (_common != null)
                    return _common.SlabClearanceDefault == SlabClearance;
                else
                    return false;
            }
        }
        public double SlabClearanceInternalUnits
        {
            get { return UnitUtils.ConvertToInternalUnits(SlabClearance, UnitTypeId.Millimeters); }
        }

        /// <summary>
        /// 符号以外をコピー
        /// </summary>
        /// <param name="src"></param>
        public void CopyData(MarkSettingModel src)
        {
            this.TopCheckerPlate = src.TopCheckerPlate;
            //this.TopSheaCotterWidth = src.TopSheaCotterWidth;
            this.TopSheaCotterTaper = src.TopSheaCotterTaper;
            this.TopSheaCotterHeight = src.TopSheaCotterHeight;
            /*this.BottomSheaCotterWidth = src.BottomSheaCotterWidth;
			this.BottomSheaCotterTaper = src.BottomSheaCotterTaper;
			this.BottomSheaCotterHeight = src.BottomSheaCotterHeight;*/
            this.CenterDistance = src.CenterDistance;
            //this.SupplementRebar = src.SupplementRebar;
            this.SupplementRebarDiameter = src.SupplementRebarDiameter;
            this.SupplementRebarType = src.SupplementRebarType;

            this.JointType = src.JointType;

            // 251008
            this.SwallowLength = src.SwallowLength;
        }

        public void DefaultUpdated()
        {
            OnPropertyChanged(nameof(IsTopBandPlateHeightSameToDefault));
            OnPropertyChanged(nameof(IsBottomBandPlateHeightSameToDefault));
            OnPropertyChanged(nameof(IsSlabClearanceSameToDefault));
            OnPropertyChanged(nameof(IsSpaceHeightSameToDefault));
        }

        CommonSettingModel _common;
        public CommonSettingModel Common { set { _common = value; } }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public MarkSettingModel(CommonSettingModel common)
        {
            // 初期値設定
            TopBandPlateHeight = MARK_TOPBANDPLATEHEIGHT_DEFAULT;
            BottomBandPlateHeight = MARK_BOTTOMBANDPLATEHEIGHT_DEFAULT;
            SpaceHeight = MARK_SPACEHEIGHT_DEFAULT;
            SlabClearance = MARK_SLABCLEARANCE_DEFAULT;

            JointType = MARK_JOINTTYPE_DEFAULT;

            SupplementRebarType = MARK_SUPPLEMENTREBARTYPE_DEFAULT;

            //TopSheaCotterWidth = MARK_TOPSHEACOTTERWIDTH_DEFAULT;
            TopSheaCotterTaper = MARK_TOPSHEACOTTERTAPER_DEFAULT;
            TopSheaCotterHeight = MARK_TOPSHEACOTTERHEIGHT_DEFAULT;

            /*BottomSheaCotterWidth = MARK_BOTTOMSHEACOTTERWIDTH_DEFAULT;
			BottomSheaCotterTaper = MARK_BOTTOMSHEACOTTERTAPER_DEFAULT;
			BottomSheaCotterHeight = MARK_BOTTOMSHEACOTTERHEIGHT_DEFAULT;*/

            CenterDistance = MARK_CENTERDISTANCE_DEFAULT;
            SupplementRebarDiameter = MARK_SUPPLEMENTREBARDIAMETER_DEFAULT;

            //251008
            SwallowLength = MARK_SWALLOWLENGTH_DEFAULT;


            _common = common;
        }
    }

    [DataContract]
    public class CommonSettingModel : BaseViewModel
    {
        /// <summary>
        /// 面取り
        /// </summary>
        bool _chamfering;
        [DataMember(Name = nameof(Chamfering))]
        public bool Chamfering
        {
            get { return _chamfering; }
            set
            {
                _chamfering = value;
                OnPropertyChanged(nameof(Chamfering));
            }
        }

        /// <summary>
        /// コーナーガード-コンクリート下端
        /// mm
        /// </summary>
        double _cornerGuardBottom;
        [DataMember(Name = nameof(CornerGuardBottom))]
        public double CornerGuardBottom
        {
            get { return _cornerGuardBottom; }
            set
            {
                _cornerGuardBottom = value;
                OnPropertyChanged(nameof(CornerGuardBottom));
            }
        }
        public double CornerGuardBottomInnerUnit
        {
            get
            {
                return ConvertUtilities.MilliToFeet(CornerGuardBottom);
            }
        }


        /// <summary>
        /// 帯筋：PC上端かぶり厚
        /// デフォルト50mm
        /// </summary>
        double _hoopTopCoverWidth;
        [DataMember(Name = nameof(HoopTopCoverWidth))]
        public double HoopTopCoverWidth
        {
            get { return _hoopTopCoverWidth; }
            set
            {
                _hoopTopCoverWidth = value;
                OnPropertyChanged(nameof(HoopTopCoverWidth));
            }
        }
        public double HoopTopCoverWidthInnerUnit 
        { 
            get 
            { 
                return ConvertUtilities.MilliToFeet(HoopTopCoverWidth); 
            } 
        }


        /// <summary>
        /// 帯筋：継手上端からの離隔
        /// デフォルト20mm
        /// </summary>
        double _hoopJointTopSeparation;
        [DataMember(Name = nameof(HoopJointTopSeparation))]
        public double HoopJointTopSeparation
        {
            get { return _hoopJointTopSeparation; }
            set
            {
                _hoopJointTopSeparation = value;
                OnPropertyChanged(nameof(HoopJointTopSeparation));
            }
        }
        public double HoopJointTopSeparationInnerUnit 
        { 
            get 
            {
                return ConvertUtilities.MilliToFeet(HoopJointTopSeparation); 
            } 
        }

        /// <summary>
        /// 帯筋：継手部_外曲げR
        /// </summary>
        int _hoopJointOuterRadius;
        [DataMember(Name = nameof(HoopJointOuterRadius))]
        public int HoopJointOuterRadius
        {
            get { return _hoopJointOuterRadius; }
            set
            {
                _hoopJointOuterRadius = value;
                OnPropertyChanged(nameof(HoopJointOuterRadius));
            }
        }

        /// <summary>
        /// 帯筋：継手部_中曲げR
        /// </summary>
        int _hoopJointInnerRadius;
        [DataMember(Name = nameof(HoopJointInnerRadius))]
        public int HoopJointInnerRadius
        {
            get { return _hoopJointInnerRadius; }
            set
            {
                _hoopJointInnerRadius = value;
                OnPropertyChanged(nameof(HoopJointInnerRadius));
            }
        }

        /// <summary>
        /// 帯筋：継手部_中子フック余長
        /// </summary>
        int _hoopJointHookExtraLength;
        [DataMember(Name = nameof(HoopJointHookExtraLength))]
        public int HoopJointHookExtraLength
        {
            get { return _hoopJointHookExtraLength; }
            set
            {
                _hoopJointHookExtraLength = value;
                OnPropertyChanged(nameof(HoopJointHookExtraLength));
            }
        }

        /// <summary>
        /// 帯筋：（高強度）継手部_中子フック余長
        /// </summary>
        int _highStrengthHoopJointHookExtraLength;
        [DataMember(Name = nameof(HighStrengthHoopJointHookExtraLength))]
        public int HighStrengthHoopJointHookExtraLength
        {
            get { return _highStrengthHoopJointHookExtraLength; }
            set
            {
                _highStrengthHoopJointHookExtraLength = value;
                OnPropertyChanged(nameof(HighStrengthHoopJointHookExtraLength));
            }
        }

        /// <summary>
        /// 帯筋：最下部～2枚目の距離
        /// </summary>
        double _hoopBottomToSecondLength;
        [DataMember(Name = nameof(HoopBottomToSecondLength))]
        public double HoopBottomToSecondLength
        {
            get { return _hoopBottomToSecondLength; }
            set
            {
                _hoopBottomToSecondLength = value;
                OnPropertyChanged(nameof(HoopBottomToSecondLength));
            }
        }

        /// <summary>
        /// 帯筋：最下部_せん断補強筋W本数
        /// デフォルト2
        /// </summary>
        int _hoopBottomShearRebarW;
        [DataMember(Name = nameof(HoopBottomShearRebarW))]
        public int HoopBottomShearRebarW
        {
            get { return _hoopBottomShearRebarW; }
            set
            {
                _hoopBottomShearRebarW = value;
                OnPropertyChanged(nameof(HoopBottomShearRebarW));
            }
        }

        /// <summary>
        /// 帯筋：最下部_せん断補強筋D本数
        /// デフォルト2
        /// </summary>
        int _hoopBottomShearRebarD;
        [DataMember(Name = nameof(HoopBottomShearRebarD))]
        public int HoopBottomShearRebarD
        {
            get { return _hoopBottomShearRebarD; }
            set
            {
                _hoopBottomShearRebarD = value;
                OnPropertyChanged(nameof(HoopBottomShearRebarD));
            }
        }

        /// <summary>
        /// 帯筋：PC下端かぶり厚
        /// </summary>
        double _hoopBottomCoverWidth;
        [DataMember(Name = nameof(HoopBottomCoverWidth))]
        public double HoopBottomCoverWidth
        {
            get { return _hoopBottomCoverWidth; }
            set
            {
                _hoopBottomCoverWidth = value;
                OnPropertyChanged(nameof(HoopBottomCoverWidth));
            }
        }

        /// <summary>
        /// 帯筋：形状
        /// </summary>
        HOOPSHAPE_TYPE _hoopShapeType;
        [DataMember(Name = nameof(HoopShapeType))]
        public HOOPSHAPE_TYPE HoopShapeType
        {
            get { return _hoopShapeType; }
            set
            {
                _hoopShapeType = value;
                OnPropertyChanged(nameof(HoopShapeType));
            }
        }

        /// <summary>
        /// 定着板：呼び名
        /// </summary>
        string _fixedPlateName;
        [DataMember(Name = nameof(FixedPlateName))]
        public string FixedPlateName
        {
            get { return _fixedPlateName; }
            set
            {
                _fixedPlateName = value;
                OnPropertyChanged(nameof(FixedPlateName));
            }
        }

        /// <summary>
        /// 構造柱のコンクリート上端-バンドプレート下端の逃げ高さ　プロジェクトデフォルト
        /// デフォルト2mm
        /// </summary>
        double _spaceHeightDefault;
        [DataMember(Name = nameof(SpaceHeightDefault))]
        public double SpaceHeightDefault
        {
            get { return _spaceHeightDefault; }
            set
            {
                _spaceHeightDefault = value;
                OnPropertyChanged(nameof(SpaceHeightDefault));
                DefaultUpdated();
            }
        }

        /// <summary>
        /// 床とのクリアランスプロジェクトデフォルト
        /// デフォルト15mm
        /// </summary>
        double _slabClearanceDefault;
        [DataMember(Name = nameof(SlabClearanceDefault))]
        public double SlabClearanceDefault
        {
            get { return _slabClearanceDefault; }
            set
            {
                _slabClearanceDefault = value;
                OnPropertyChanged(nameof(SlabClearanceDefault));
                DefaultUpdated();
            }
        }

        /// <summary>
        /// 上部バンドプレート高さプロジェクトデフォルト
        /// 120mm
        /// </summary>
        double _topBandPlateHeightDefault;
        [DataMember(Name = nameof(TopBandPlateHeightDefault))]
        public double TopBandPlateHeightDefault
        {
            get { return _topBandPlateHeightDefault; }
            set
            {
                _topBandPlateHeightDefault = value;
                OnPropertyChanged(nameof(TopBandPlateHeightDefault));
                DefaultUpdated();
            }
        }

        /// <summary>
        /// 下部バンドプレート高さプロジェクトデフォルト
        /// 120mm
        /// </summary>
        double _bottomBandPlateHeightDefault;
        [DataMember(Name = nameof(BottomBandPlateHeightDefault))]
        public double BottomBandPlateHeightDefault
        {
            get { return _bottomBandPlateHeightDefault; }
            set
            {
                _bottomBandPlateHeightDefault = value;
                OnPropertyChanged(nameof(BottomBandPlateHeightDefault));
                DefaultUpdated();
            }
        }

        /// <summary>
        /// フカシサイズ
        /// </summary>
        double _fukashiSize;
        [DataMember(Name = nameof(FukashiSize))]
        public double FukashiSize
        {
            get { return _fukashiSize; }
            set
            {
                _fukashiSize = value;
                OnPropertyChanged(nameof(FukashiSize));
                DefaultUpdated();
            }
        }


        /// <summary>
        /// コンストラクタ
        /// </summary>
        public CommonSettingModel(List<MarkSettingModel> markSettingList)
        {
            // 初期値設定
            HoopTopCoverWidth = PROJECT_HOOPTOPCOVERWIDTH_DEFAULT;
            HoopJointTopSeparation = PROJECT_HOOPJOINTSEPARATION_DEFAULT;
            HoopBottomShearRebarW = PROJECT_HOOPBOTTOMSHEARREBARW_DEFAULT;
            HoopBottomShearRebarD = PROJECT_HOOPBOTTOMSHEARREBARD_DEFAULT;

            HoopJointOuterRadius = PROJECT_HOOPJOINTOUTERRADIUS_DEFAULT;
            HoopJointInnerRadius = PROJECT_HOOPJOINTINNERRADIUS_DEFAULT;
            HoopJointHookExtraLength = PROJECT_HOOPJOINTEXTRALENGTH_DEFAULT;
            HighStrengthHoopJointHookExtraLength = PROJECT_HIGHSTRENGTHHOOPJOINTEXTRALENGTH_DEFAULT;

            HoopShapeType = HOOPSHAPE_TYPE.TIE;

            // 符号単位と初期値は同じ
            TopBandPlateHeightDefault = MARK_TOPBANDPLATEHEIGHT_DEFAULT;
            BottomBandPlateHeightDefault = MARK_BOTTOMBANDPLATEHEIGHT_DEFAULT;
            SpaceHeightDefault = MARK_SPACEHEIGHT_DEFAULT;
            SlabClearanceDefault = MARK_SLABCLEARANCE_DEFAULT;

            FixedPlateName = PROJECT_FIXEDPLATENAME_DEFAULT;

            _markList = markSettingList;
        }

        void DefaultUpdated()
        {
            if (_markList != null)
                _markList.ForEach(x => x.DefaultUpdated());
        }

        List<MarkSettingModel> _markList;
        public List<MarkSettingModel> MarkSettingList { set { _markList = value; } }
    }


    public class ProjectSettingModel : BaseViewModel
    {
        List<MarkSettingModel> _markSettingList;
        public List<MarkSettingModel> MarkSettingList
        {
            get { return _markSettingList; }
            set
            {
                _markSettingList = value;
                OnPropertyChanged(nameof(MarkSettingList));
            }
        }

        // プロジェクト単位で設定項目
        CommonSettingModel _commonSetting;
        public CommonSettingModel CommonSetting
        {
            get { return _commonSetting; }
            set
            {
                _commonSetting = value;
                OnPropertyChanged(nameof(CommonSetting));
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ProjectSettingModel()
        {
            MarkSettingList = new List<MarkSettingModel>();
            CommonSetting = new CommonSettingModel(MarkSettingList);
        }

        /// <summary>
        /// コンストラクタ
        /// ドキュメント指定
        /// </summary>
        /// <param name="doc"></param>
        public ProjectSettingModel(Document doc)
        {
            MarkSettingList = new List<MarkSettingModel>();
            CommonSetting = new CommonSettingModel(MarkSettingList);

            // 変換対象柱の符号一覧取得
            List<string> markList = Utilities.GetConvertTargetColumnMarkList(doc);

            foreach (string mark in markList)
            {
                MarkSettingModel markSetting = new MarkSettingModel(CommonSetting) { Mark = mark };
                MarkSettingList.Add(markSetting);
            }
        }

        public void AddMarkSettingListIfNotExist(Document doc)
        {
            // 変換対象柱の符号一覧取得
            List<string> markList = Utilities.GetConvertTargetColumnMarkList(doc);

            foreach (string mark in markList)
            {
                if (MarkSettingList.FindIndex(x => x.Mark == mark) < 0)
                {
                    MarkSettingList.Add(new MarkSettingModel(CommonSetting) { Mark = mark });
                }
            }
        }
    }
}
