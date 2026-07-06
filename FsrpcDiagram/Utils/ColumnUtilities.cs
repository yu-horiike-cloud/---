using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.Utils
{
    public static class ColumnUtilities
    {
        #region 部材名称名前決定
        /// <summary>
        /// 部材名称決定
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static string DefinePcName(FamilyInstance column)
        {
            string[] locationMark = GetLocationMark(column).Split('-');
            return Utilities.GetLevelNo(GetBaseLevel(column).Name) + "C" + locationMark[0] + locationMark[1];
        }

        /// <summary>
        /// 上下分割される場合の上層柱の部材名称決定
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static string GetPcNameTop(FamilyInstance column)
        {
            return DefinePcName(column) + Const.PCNAME_UPPER_COLUMN;
        }

        /// <summary>
        /// 上下分割される場合の下層柱の部材名称決定
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static string DefinePcNameBottom(FamilyInstance column)
        {
            return DefinePcName(column) + Const.PCNAME_LOWER_COLUMN;
        }

        #endregion


        /// <summary>
        /// 部材名称取得
        /// モデル変換処理後に有効
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static string GetPcName(FamilyInstance column)
        {
            return column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString();
        }

        /// <summary>
        /// グリッド名称取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static string GetLocationMark(Element column)
        {
            return column.get_Parameter(BuiltInParameter.COLUMN_LOCATION_MARK).AsString();
        }

        /// <summary>
        /// 基礎レベル取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static Level GetBaseLevel(FamilyInstance column)
        {
            return column.Document.GetElement(column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId()) as Level;
        }

        /// <summary>
        /// 基礎レベルオフセット取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static double GetBaseLevelOffset(FamilyInstance column)
        {
            return column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble();
        }

        /// <summary>
        /// 基礎レベルオフセット設定
        /// </summary>
        /// <param name="column"></param>
        /// <param name="val"></param>
        /// <returns></returns>
        public static bool SetBaseLevelOffset(FamilyInstance column, double val)
        {
            return column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).Set(val);
        }

        /// <summary>
        /// 上部レベル取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static Level GetTopLevel(FamilyInstance column)
        {
            return column.Document.GetElement(column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId()) as Level;
        }

        /// <summary>
        /// 上部レベルオフセット取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static double GetTopLevelOffset(FamilyInstance column)
        {
            return column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).AsDouble();
        }

        /// <summary>
        /// 上部レベルオフセット設定
        /// </summary>
        /// <param name="column"></param>
        /// <param name="val"></param>
        /// <returns></returns>
        public static bool SetTopLevelOffset(FamilyInstance column, double val)
        {
            return column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).Set(val);
        }

        /// <summary>
        /// 柱のZ=0からのオフセット
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        public static double GetAbsoluteOffest(FamilyInstance column)
        {
            return GetBaseLevel(column).Elevation + GetBaseLevelOffset(column);
        }

        public static double GetWidth(FamilyInstance column, bool bFukashiInclude = true)
        {
            double width = column.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH).AsDouble();

            if (bFukashiInclude)
            {
                width +=
                    column.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_FUKASHI[2])).AsDouble() +
                    column.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_FUKASHI[3])).AsDouble();
            }
            return width;
        }

        public static double GetDepth(FamilyInstance column, bool bFukashiInclde = true)
        {
            double depth = column.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT).AsDouble();

            if (bFukashiInclde)
            {
                depth +=
                    column.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_FUKASHI[0])).AsDouble() +
                    column.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_FUKASHI[1])).AsDouble();
            }
            return depth;
        }

        public static double GetHeight(FamilyInstance column)
        {
            return column.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble();
        }

        /// <summary>
        /// 高強度帯筋の判定
        /// </summary>
        /// <param name="column">対象構造柱インスタンス</param>
        /// <returns>true：高強度帯筋である、false：高強度帯筋ではない</returns>
        public static bool IsHighStrengthHoop(FamilyInstance column)
        {
            string diameter = column.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_HOOPDIAMETER))?.AsString();
            if (string.IsNullOrEmpty(diameter))
                return false;
            int iDiameter = Utilities.GetRebarDiameter(diameter);
            string diameterPrefix = diameter.Replace(iDiameter.ToString(), string.Empty);
            return Const.HIGH_STRENGTH_HOOP == diameterPrefix;
        }

        /// <summary>
        /// COLUMN_FACE列挙型の順に面を取得
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        //public enum COLUMN_FACE
        //{
        //	TOP,
        //	BOTTOM,
        //	SIDE1,
        //	SIDE2,
        //	SIDE3,
        //	SIDE4
        //};
        public static List<PlanarFace> GetColumnFaces(FamilyInstance column)
        {
            List<PlanarFace> faces = GeomUtilities.GetPlanarFaces(column, true);

            return new List<PlanarFace>()
            {
                GetFace(faces, Const.COLUMN_FACE.TOP),		// TOP
				GetFace(faces, Const.COLUMN_FACE.BOTTOM),	// BOTTOM
				GetFace(faces, Const.COLUMN_FACE.SIDE1),	// SIDE1
				GetFace(faces, Const.COLUMN_FACE.SIDE2),		// SIDE2
				GetFace(faces, Const.COLUMN_FACE.SIDE3),		// SIDE3
				GetFace(faces, Const.COLUMN_FACE.SIDE4),	// SIDE4
			};
        }

        static PlanarFace GetFace(List<PlanarFace> faces, Const.COLUMN_FACE faceType)
        {
            try
            {
                XYZ normal = XYZ.Zero;
                switch (faceType)
                {
                    case Const.COLUMN_FACE.TOP:
                        normal = XYZ.BasisZ;
                        break;
                    case Const.COLUMN_FACE.BOTTOM:
                        normal = -XYZ.BasisZ;
                        break;
                    case Const.COLUMN_FACE.SIDE1:
                        normal = -XYZ.BasisY;
                        break;
                    case Const.COLUMN_FACE.SIDE2:
                        normal = XYZ.BasisX;
                        break;
                    case Const.COLUMN_FACE.SIDE3:
                        normal = XYZ.BasisY;
                        break;
                    case Const.COLUMN_FACE.SIDE4:
                        normal = -XYZ.BasisX;
                        break;
                }

                List<PlanarFace> facesOnDir = faces.FindAll(x => Utilities.IsNearlyEqual(x.FaceNormal, normal)).ToList();
                if (facesOnDir.Count == 1)
                    return facesOnDir.First();
                else
                {
                    switch (faceType)
                    {
                        case Const.COLUMN_FACE.TOP:
                            return facesOnDir.OrderByDescending(x => x.Origin.Z).First();
                        case Const.COLUMN_FACE.BOTTOM:
                            return facesOnDir.OrderBy(x => x.Origin.Z).First();
                        case Const.COLUMN_FACE.SIDE1:
                            return facesOnDir.OrderBy(x => x.Origin.Y).First();
                        case Const.COLUMN_FACE.SIDE2:
                            return facesOnDir.OrderByDescending(x => x.Origin.X).First();
                        case Const.COLUMN_FACE.SIDE3:
                            return facesOnDir.OrderByDescending(x => x.Origin.Y).First();
                        case Const.COLUMN_FACE.SIDE4:
                            return facesOnDir.OrderBy(x => x.Origin.X).First();
                        default:
                            return null;
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static List<ElementId> CheckSplitColumnError(Document doc)
        {
            List<ElementId> ids = null;

            // 分割柱設定で小さいものがないか
            List<FamilyInstance> columnWithSmallSplit = Utilities.GetConvertTargetColumnList(doc).FindAll(column => column.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 1 && column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble() < Const.SPLITCOLUMN_MIN_HEIGHT);
            if (columnWithSmallSplit.Count > 0)
            {
                // エラーの柱を選択状態にする
                ids = (from FamilyInstance column in columnWithSmallSplit select column.Id).ToList();
                //uidoc.Selection.SetElementIds(ids);
                string msg = string.Empty;
                for (int i = 0; i < 10 && i < columnWithSmallSplit.Count; i++)
                {
                    if (msg != string.Empty)
                        msg += "\r\n";
                    msg += ColumnUtilities.GetBaseLevel(columnWithSmallSplit[i]).Name + " " + ColumnUtilities.GetLocationMark(columnWithSmallSplit[i]);
                }
                if (columnWithSmallSplit.Count > 10)
                {
                    msg += string.Format(Properties.Resources.ERRMSG_MORETHAN_10, columnWithSmallSplit.Count - 10);
                }
                msg = string.Format(Properties.Resources.ERRMSG_CONVERT_SPLIT_SMALLSETTING, msg);
                Utilities.ShowErrorMessage(msg);
            }

            return ids;
        }
    }

}
