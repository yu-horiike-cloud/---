using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.Models
{

    public class MainRebarColumnModel
    {
        /// <summary>
        /// 構造柱
        /// </summary>
        public FamilyInstance Column;

        /// <summary>
        /// 鉄筋
        /// </summary>
        public FamilyInstance Rebar;

        public int LayerTypeRebar;

        /// <summary>
        /// 変換時に拡張ストレージに保存したデータ
        /// </summary>
        public ColumnConvertModel ConvertModel;

        /// <summary>
        /// 上部レベルからのオフセット
        /// </summary>
        public double UpperLevelOffset;

        public double UpperLevelElevation;

        public ElementId UpperLevelId;

        /// <summary>
        /// 基準レベルからのオフセット
        /// </summary>
        public double BaseLevelOffset;

        public double BaseLevelElevation;

        public ElementId BaseLevelId;

        /// <summary>
        /// 下端を決定した要素が床の場合、その床厚
        /// </summary>
        public double FloorThickness = 0;

        #region タグ用に一時保存用
        public List<string> MemberNameList;

        #endregion


        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="column"></param>
        public MainRebarColumnModel(FamilyInstance column)
        {
            Column = column;
            ConvertModel = App.thisApp.FsrpcColumnData.GetColumnData(column.Document, column);

            UpperLevelOffset = ColumnUtilities.GetTopLevelOffset(Column);
            UpperLevelId = ColumnUtilities.GetTopLevel(Column).Id;
            UpperLevelElevation = ColumnUtilities.GetTopLevel(Column).Elevation;

            BaseLevelOffset = ColumnUtilities.GetBaseLevelOffset(Column);
            BaseLevelId = ColumnUtilities.GetBaseLevel(Column).Id;
            BaseLevelElevation = ColumnUtilities.GetBaseLevel(Column).Elevation;

            if (ConvertModel.BaseModel.BaseElementId != -1 && ConvertModel.BaseModel.BaseElemType == ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR)
            {
                Element floor = column.Document.GetElement(new ElementId(ConvertModel.BaseModel.BaseElementId));
                FloorThickness = floor.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM).AsDouble();
            }
        }

        /// <summary>
        /// 同じグループに属す構造柱か(レベル単位で比較)
        /// </summary>
        /// <param name="comp"></param>
        /// <returns></returns>
        public bool IsSameGroup(MainRebarColumnModel comp, bool bLast)
        {
            // 最後の柱→最上層の柱→主筋高さが同じか
            if (bLast)
            {
                if (!IsRebarTopHeightSame(comp))
                    return false;
            }

            return
                Utilities.IsNearlyEqual(UpperLevelOffset, comp.UpperLevelOffset, 5) &&        // 上端が同じ
                UpperLevelId == comp.UpperLevelId &&                // 上端レベルが同じ
                Utilities.IsNearlyEqual(BaseLevelOffset, comp.BaseLevelOffset, 5) &&          // 下端が同じ
                BaseLevelId == comp.BaseLevelId &&                  // 下端レベルが同じ

                // 下端を決定した要素について
                ConvertModel.BaseModel.BaseElemType == comp.ConvertModel.BaseModel.BaseElemType &&  // 要素タイプが同じ
                Utilities.IsNearlyEqual(FloorThickness, comp.FloorThickness, 5);                // 床厚が同じ(床じゃない場合は0)
        }

        /// <summary>
        /// 主筋高さが同じになるか
        /// </summary>
        /// <param name="comp"></param>
        /// <returns></returns>
        bool IsRebarTopHeightSame(MainRebarColumnModel comp)
        {
            double rebarTopHeight = ConvertModel.ColumnGirderConvertArray.FindAll(x => x.GirderId > 0 && !x.IsCantilever).Max(x => x.Bottom + x.Height * Const.MAINREBARPLAN_GIRDERHEIGHT_COEFFICIENT);

            double compareRebarTopHeight = comp.ConvertModel.ColumnGirderConvertArray.FindAll(x => x.GirderId > 0 && !x.IsCantilever).Max(x => x.Bottom + x.Height * Const.MAINREBARPLAN_GIRDERHEIGHT_COEFFICIENT);

            return Utilities.IsNearlyEqual(rebarTopHeight, compareRebarTopHeight, 5);
        }

    }

    public class MainRebarGridLocationModel
    {
        /// <summary>
        /// 配置 通芯
        /// </summary>
        public string GridLocation;

        /// <summary>
        /// 符号
        /// </summary>
        public string Mark;

        /// <summary>
        /// 構造柱情報リスト
        /// 最下層からの順
        /// </summary>
        public List<MainRebarColumnModel> ColumnList;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="gridLocation"></param>
        /// <param name="columnList">最下層からの順</param>
        public MainRebarGridLocationModel(string gridLocation, List<FamilyInstance> columnList)
        {
            GridLocation = gridLocation;

            // 符号は最下層の構造柱で決定→全部同じなはず。
            Mark = columnList[0].Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_MARK)).AsString();

            ColumnList = new List<MainRebarColumnModel>();
            foreach (FamilyInstance column in columnList)
            {
                ColumnList.Add(new MainRebarColumnModel(column));
            }
        }

        public bool IsSameGroup(MainRebarGridLocationModel comp)
        {
            if (Mark != comp.Mark || ColumnList.Count != comp.ColumnList.Count)
                return false;

            for (int i = 0; i < ColumnList.Count; i++)
            {

                if (!ColumnList[i].IsSameGroup(comp.ColumnList[i], i == ColumnList.Count - 1))
                    return false;
            }
            return true;
        }
    }


    public class MainRebarGroupModel
    {
        public string GroupNo;
        public ViewSection View;
        public List<MainRebarGridLocationModel> GridLocationList;

    }
}
