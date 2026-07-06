using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace FsrpcDiagram.Models
{
    [DataContract]
    public class ColumnBaseConvertModel
    {
        public enum BASEELEM_TYPE
        {
            FLOOR = 0,          // 床
            FOUNDATIONGIRDER,   // 基礎梁
            DIAPHRAGM,          // ダイヤフラム
            BOTTOMCOLUMN,       // 下層柱(上下分割された場合の上層柱)
        }

        /// <summary>
        /// 下端を決定した要素のID
        /// 床
        /// 大梁
        /// 下階のダイヤフラム
        /// </summary>
        int _baseElementId;
        [DataMember(Name = nameof(BaseElementId))]
        public int BaseElementId
        {
            get { return _baseElementId; }
            set { _baseElementId = value; }
        }

        BASEELEM_TYPE _baseElemType;
        [DataMember(Name = nameof(BaseElemType))]
        public BASEELEM_TYPE BaseElemType
        {
            get { return _baseElemType; }
            set { _baseElemType = value; }
        }

        /// <summary>
        /// 基礎レベルからのオフセット高さ
        /// internal unit
        /// </summary>
        double _offset;
        [DataMember(Name = nameof(Offset))]
        public double Offset
        {
            get { return _offset; }
            set { _offset = value; }
        }

        /// <summary>
        /// 基礎要素の厚さ(高さ)
        /// </summary>
        double _thickness;
        [DataMember(Name = nameof(Thickness))]
        public double Thickness
        {
            get { return _thickness; }
            set { _thickness = value; }
        }

        public double BottomOffset
        {
            get { return Offset - Thickness; }
        }

        /// <summary>
        /// 1階層下の柱のId
        /// </summary>
        int _columnBelowElementId;
        [DataMember(Name = nameof(ColumnBelowElementId))]
        public int ColumnBelowElementId
        {
            get { return _columnBelowElementId; }
            set { _columnBelowElementId = value; }
        }

        /// <summary>
        /// 構造柱の基準レベルオフセット
        /// </summary>
        double _columnBaseLevelOffset;
        [DataMember(Name = nameof(ColumnBaselevelOffset))]
        public double ColumnBaselevelOffset
        {
            get { return _columnBaseLevelOffset; }
            set { _columnBaseLevelOffset = value; }
        }

        /// <summary>
        /// 構造柱上部レベルからのオフセット
        /// </summary>
        double _columnTopLevelOffset;
        [DataMember(Name = nameof(ColumnToplevelOffset))]
        public double ColumnToplevelOffset
        {
            get { return _columnTopLevelOffset; }
            set { _columnTopLevelOffset = value; }
        }

        /// <summary>
        /// 柱断面幅
        /// </summary>
        double _columnWidth;
        [DataMember(Name = nameof(ColumnWidth))]
        public double ColumnWidth
        {
            get { return _columnWidth; }
            set { _columnWidth = value; }
        }

        /// <summary>
        /// 柱断面奥行
        /// </summary>
        double _columnDepth;
        [DataMember(Name = nameof(ColumnDepth))]
        public double ColumnDepth
        {
            get { return _columnDepth; }
            set { _columnDepth = value; }
        }

        /// <summary>
        /// スチフナ高さ
        /// </summary>
        double _stiffenerHeight;
        [DataMember(Name = nameof(StiffenerHeight))]
        public double StiffenerHeight
        {
            get { return _stiffenerHeight; }
            set { _stiffenerHeight = value; }
        }

        /// <summary>
        /// ダイヤフラム基礎レベルからのオフセット
        /// </summary>
        double _diaphramBaseLevelOffset;
        [DataMember(Name = nameof(BaseLevelOffset))]
        public double BaseLevelOffset
        {
            get { return _diaphramBaseLevelOffset; }
            set { _diaphramBaseLevelOffset = value; }
        }

        /// <summary>
        /// 旧構造柱の基準レベルオフセット
        /// </summary>
        double _oldColumnBaselevelOffset;
        [DataMember(Name = nameof(OldColumnBaselevelOffset))]
        public double OldColumnBaselevelOffset
        {
            get { return _oldColumnBaselevelOffset; }
            set { _oldColumnBaselevelOffset = value; }
        }

        public void DeepCopy(ColumnBaseConvertModel src)
        {
            BaseElementId = src.BaseElementId;
            BaseElemType = src.BaseElemType;
            Offset = src.Offset;
            Thickness = src.Thickness;
            ColumnBelowElementId = src.ColumnBelowElementId;
            ColumnBaselevelOffset = src.ColumnBaselevelOffset;
            ColumnToplevelOffset = src.ColumnToplevelOffset;
            ColumnWidth = src.ColumnWidth;
            ColumnDepth = src.ColumnDepth;
            BaseLevelOffset = src.BaseLevelOffset;
            StiffenerHeight = src.StiffenerHeight;
            OldColumnBaselevelOffset = src.OldColumnBaselevelOffset;
        }
    }

    [DataContract]
    public class ColumnGirderConvertModel
    {
        /// <summary>
        /// 取り付く梁の要素ID
        /// -1の場合は、その方向に梁がなかった
        /// </summary>
        int _girderId;
        [DataMember(Name = nameof(GirderId))]
        public int GirderId
        {
            get { return _girderId; }
            set { _girderId = value; }
        }

        /// <summary>
        /// 参照レベルからのオフセット
        /// internal unit
        /// </summary>
        double _offset;
        [DataMember(Name = nameof(Offset))]
        public double Offset
        {
            get { return _offset; }
            set { _offset = value; }
        }

        /// <summary>
        /// 梁せい
        /// internal unit
        /// </summary>
        double _height;
        [DataMember(Name = nameof(Height))]
        public double Height
        {
            get { return _height; }
            set { _height = value; }
        }

        /// <summary>
        /// 参照レベルからの下端位置
        /// internal unit
        /// </summary>
        public double Bottom { get { return Offset - Height; } }

        /// <summary>
        /// 片持ち梁か否か
        /// </summary>
        bool _isCantilever;
        [DataMember(Name = nameof(IsCantilever))]
        public bool IsCantilever
        {
            get { return _isCantilever; }
            set { _isCantilever = value; }
        }

        /// <summary>
        /// 柱が梁の始端と接続しているフラグ（true：梁の始端と接続している、false：梁の終端と接続している）
        /// </summary>
        bool _isStart;
        [DataMember(Name = nameof(IsStart))]
        public bool IsStart
        {
            get { return _isStart; }
            set { _isStart = value; }
        }

        /// <summary>
        /// 継手距離
        /// </summary>
        double _jointLength;
        [DataMember(Name = nameof(JointLength))]
        public double JointLength
        {
            get { return _jointLength; }
            set { _jointLength = value; }
        }

        public void DeepCopy(ColumnGirderConvertModel src)
        {
            GirderId = src.GirderId;
            Offset = src.Offset;
            Height = src.Height;
            IsCantilever = src.IsCantilever;
            IsStart = src.IsStart;
            JointLength = src.JointLength;
        }
    }

    [DataContract]
    public class ColumnDiaphragmConvertModel
    {
        /// <summary>
        /// 柱の上に配置したダイヤフラムの要素ID
        /// </summary>
        int _diaphragmId;
        [DataMember(Name = nameof(DiaphragmId))]
        public int DiaphragmId
        {
            get { return _diaphragmId; }
            set { _diaphragmId = value; }
        }

        public void DeepCopy(ColumnDiaphragmConvertModel src)
        {
            DiaphragmId = src.DiaphragmId;
        }
    }

    public class ColumnConvertModel
    {
        /// <summary>
        /// 下端を決定した要素情報
        /// </summary>
        public ColumnBaseConvertModel BaseModel;

        /// <summary>
        /// 四方向に取り付く梁情報
        /// </summary>
        public List<ColumnGirderConvertModel> ColumnGirderConvertArray = new List<ColumnGirderConvertModel>();

        /// <summary>
        /// 柱の上に配置したダイヤフラム要素情報
        /// </summary>
        public ColumnDiaphragmConvertModel DiaphragmModel;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public ColumnConvertModel()
        {
            BaseModel = null;
        }

        public void DeepCopy(ColumnConvertModel src)
        {
            BaseModel = new ColumnBaseConvertModel();
            BaseModel.DeepCopy(src.BaseModel);

            ColumnGirderConvertArray = new List<ColumnGirderConvertModel>();
            foreach (ColumnGirderConvertModel girderModel in src.ColumnGirderConvertArray)
            {
                ColumnGirderConvertModel copy = new ColumnGirderConvertModel();
                if (girderModel != null)
                {
                    copy.DeepCopy(girderModel);
                    ColumnGirderConvertArray.Add(copy);
                }
                else
                    ColumnGirderConvertArray.Add(null);
            }
            DiaphragmModel = new ColumnDiaphragmConvertModel();
            DiaphragmModel.DeepCopy(src.DiaphragmModel);
        }

        /// <summary>
        /// 結合情報から作成
        /// </summary>
        /// <param name="src"></param>
        public ColumnConvertModel(ColumnGirderJointModel src, Document doc)
        {
            if (src.BaseElementId != null && src.BaseElementId != ElementId.InvalidElementId)
            {
                BaseModel = new ColumnBaseConvertModel()
                {
                    BaseElementId = src.BaseElementId.IntegerValue,
                    Offset = src.BaseFloorOffset,
                    BaseElemType = src.BaseElemType,
                };
                Element baseElem = doc.GetElement(src.BaseElementId);
                switch (BaseModel.BaseElemType)
                {
                    case ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR:
                        BaseModel.Thickness = baseElem.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM).AsDouble();
                        break;
                    case ColumnBaseConvertModel.BASEELEM_TYPE.FOUNDATIONGIRDER:
                        BaseModel.Thickness = baseElem.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_TOP).AsDouble() - baseElem.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_BOTTOM).AsDouble();
                        break;
                    case ColumnBaseConvertModel.BASEELEM_TYPE.DIAPHRAGM:
                        BaseModel.Thickness = Utils.DiaphragmUtilities.GetThickness(baseElem);
                        break;
                }
            }
            else
            {
                BaseModel = new ColumnBaseConvertModel()
                {
                    BaseElementId = -1,
                    Offset = src.ColumnBaseLevelOffset,
                    Thickness = src.ColumnBaseLevelOffset
                };
            }

            BaseModel.ColumnBelowElementId = src.ColumnBelowId == null ? -1 : src.ColumnBelowId.IntegerValue;
            BaseModel.ColumnBaselevelOffset = src.ColumnBaseLevelOffset;
            BaseModel.ColumnToplevelOffset = src.ColumnTopLevelOffset;
            BaseModel.ColumnWidth = src.ColumnWidth;
            BaseModel.ColumnDepth = src.ColumnDepth;
            BaseModel.StiffenerHeight = src.StiffenerHeight;
            BaseModel.BaseLevelOffset = src.BaseLevelOffset;
            BaseModel.OldColumnBaselevelOffset = src.OldColumnBaseLevelOffset;

            for (int i = 0; i < src.GirderJointArray.Length; i++)
            {
                if (src.GirderJointArray[i] != null && src.GirderJointArray[i].Girder != null)
                {
                    ColumnGirderConvertArray.Add(new ColumnGirderConvertModel()
                    {
                        GirderId = src.GirderJointArray[i].Girder.Id.IntegerValue,
                        Offset = src.GirderJointArray[i].Offset,
                        Height = src.GirderJointArray[i].Height,
                        IsCantilever = src.GirderJointArray[i].Girder.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.PARAM_NAME_BEAMTYPE)).AsString() == Const.PARAM_VAL_BEAMTYPELIST[1],
                        IsStart = src.GirderJointArray[i].IsStart,
                        JointLength = src.GirderJointArray[i].JointLength
                    });
                }
                else
                {
                    ColumnGirderConvertArray.Add(new ColumnGirderConvertModel()
                    {
                        GirderId = -1,
                    });
                }
            }

            DiaphragmModel = new ColumnDiaphragmConvertModel()
            {
                DiaphragmId =
                src.DigphragmId != null ? src.DigphragmId.IntegerValue : -1
            };
        }

        /// <summary>
        /// 上下分割された場合の、上層柱の変換モデル
        /// 下層柱の変換モデルと下層柱から作成
        /// ベースモデルは下層柱となる
        /// </summary>
        /// <param name="bottomConvertModel"></param>
        /// <param name="bottomColumn"></param>
        public ColumnConvertModel(ColumnConvertModel bottomConvertModel, FamilyInstance bottomColumn)
        {
            DeepCopy(bottomConvertModel);

            // 基礎要素の書き換え
            BaseModel.BaseElementId = bottomColumn.Id.IntegerValue;
            BaseModel.BaseElemType = ColumnBaseConvertModel.BASEELEM_TYPE.BOTTOMCOLUMN;
            BaseModel.Offset = ColumnUtilities.GetBaseLevelOffset(bottomColumn);
        }
    }
}
