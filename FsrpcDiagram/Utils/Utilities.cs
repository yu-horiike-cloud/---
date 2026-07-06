#region Namespaces

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.MappingTable;
using FsrpcDiagram.Models;
using FsrpcDiagram.Utils.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

#endregion Namespaces

namespace FsrpcDiagram.Utils
{
    public static class Utilities
    {
        public static int MAX_LENGTH = 30;
        #region メッセージ関連
        /// <summary>
        /// 例外メッセージ表示
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="parent"></param>
        /// <returns></returns>
        public static WINDLG.TaskDialogResult ShowExceptionMessage(string msg, IntPtr parent)
        {
            WINDLG.TaskDialog dialog = new WINDLG.TaskDialog() {
                Caption = Properties.Resources.MSG_TITLE_EXCEPTION,
                Text = msg,
                Icon = WINDLG.TaskDialogStandardIcon.Error,
                StandardButtons = WINDLG.TaskDialogStandardButtons.Ok,
                Cancelable = true,
            };

            if (parent != IntPtr.Zero)
                dialog.OwnerWindowHandle = parent;
            else
                dialog.OwnerWindowHandle = GetMainWindowHandle();

            return dialog.Show();
        }

        public static WINDLG.TaskDialogResult ShowExceptionMessage(string msg)
        {
            return ShowExceptionMessage(msg, GetMainWindowHandle());
        }

        public static WINDLG.TaskDialogResult ShowErrorMessage(string msg, IntPtr parent)
        {
            WINDLG.TaskDialog dialog = new WINDLG.TaskDialog() {
                Caption = Properties.Resources.MSG_TITLE_ERROR,
                InstructionText = msg,
                Icon = WINDLG.TaskDialogStandardIcon.Warning,
                StandardButtons = WINDLG.TaskDialogStandardButtons.Ok,
                Cancelable = true,
            };

            if (parent != IntPtr.Zero)
                dialog.OwnerWindowHandle = parent;
            else
                dialog.OwnerWindowHandle = GetMainWindowHandle();

            return dialog.Show();
        }

        public static WINDLG.TaskDialogResult ShowErrorMessage(string msg)
        {
            return ShowErrorMessage(msg, GetMainWindowHandle());
        }

        /// <summary>
        /// 情報メッセージ表示
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="parent"></param>
        /// <returns></returns>
        public static WINDLG.TaskDialogResult ShowInfoMessage(string msg, IntPtr parent)
        {
            WINDLG.TaskDialog dialog = new WINDLG.TaskDialog() {
                Caption = Properties.Resources.MSG_TITLE_INFO,
                Text = msg,
                Icon = WINDLG.TaskDialogStandardIcon.Information,
                StandardButtons = WINDLG.TaskDialogStandardButtons.Ok,
                Cancelable = true,
            };

            if (parent != IntPtr.Zero)
                dialog.OwnerWindowHandle = parent;
            else
                dialog.OwnerWindowHandle = GetMainWindowHandle();

            return dialog.Show();
        }

        public static WINDLG.TaskDialogResult ShowInfoMessage(string msg)
        {
            return ShowInfoMessage(msg, GetMainWindowHandle());
        }

        /// <summary>
        /// 確認メッセージ表示
        /// ボタン=OK/キャンセル
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="parent"></param>
        /// <returns></returns>
        public static WINDLG.TaskDialogResult ShowConfirmMessage(string msg, IntPtr parent)
        {
            WINDLG.TaskDialog dialog = new WINDLG.TaskDialog() {
                Caption = Properties.Resources.MSG_TITLE_CONFIRM,
                Text = msg,
                Icon = WINDLG.TaskDialogStandardIcon.Information,
                StandardButtons = WINDLG.TaskDialogStandardButtons.Ok | WINDLG.TaskDialogStandardButtons.Cancel,
                Cancelable = true,
            };

            if (parent != IntPtr.Zero)
                dialog.OwnerWindowHandle = parent;
            else
                dialog.OwnerWindowHandle = GetMainWindowHandle();

            return dialog.Show();
        }

        public static WINDLG.TaskDialogResult ShowConfirmMessage(string msg)
        {
            return ShowConfirmMessage(msg, GetMainWindowHandle());
        }


        /// <summary>
        /// メッセージ表示
        /// </summary>
        /// <param name="title"></param>
        /// <param name="msg"></param>
        /// <param name="buttons"></param>
        /// <param name="icon"></param>
        /// <param name="parent"></param>
        /// <returns></returns>
        public static WINDLG.TaskDialogResult ShowMessage(
            string title,
            string msg,
            WINDLG.TaskDialogStandardButtons buttons,
            WINDLG.TaskDialogStandardIcon icon,
            IntPtr parent)
        {
            WINDLG.TaskDialog dialog = new WINDLG.TaskDialog() {
                Caption = title,
                Text = msg,
                Icon = icon,
                StandardButtons = buttons,
                Cancelable = true,
            };

            if (parent != IntPtr.Zero)
                dialog.OwnerWindowHandle = parent;
            else
                dialog.OwnerWindowHandle = GetMainWindowHandle();

            return dialog.Show();
        }

        public static WINDLG.TaskDialogResult ShowMessage(
            string title,
            string msg,
            WINDLG.TaskDialogStandardButtons buttons,
            WINDLG.TaskDialogStandardIcon icon)
        {
            return ShowMessage(title, msg, buttons, icon, GetMainWindowHandle());
        }

        public static WINDLG.TaskDialogResult ShowCancelMessage()
        {
            return ShowMessage(
                Properties.Resources.MSG_TITLE_INFO,
                Properties.Resources.MSG_OPERATION_CANCELED,
                WINDLG.TaskDialogStandardButtons.Ok,
                WINDLG.TaskDialogStandardIcon.Information);
        }

        /// <summary>
        /// ステータスにテキスト設定
        /// </summary>
        /// <param name="text"></param>
        public static void SetStatusText(string text)
        {
            IntPtr mainWindowHandle = GetMainWindowHandle();

            IntPtr statusBar = FindWindowEx(
                mainWindowHandle, IntPtr.Zero,
                "msctls_statusbar32", "");

            if (statusBar != IntPtr.Zero) {
                SetWindowText(statusBar, text);
            }
        }

        public static string SplitDisplayString(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;
            string[] input = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            List<string> output = new List<string>();
            foreach (string s in input) {
                if (s.Length > MAX_LENGTH) {
                    int div = s.Length / MAX_LENGTH;
                    for (int i = 0; i < div; i++) {
                        output.Add(s.Substring(i * MAX_LENGTH, MAX_LENGTH));
                    }
                }
                else
                    output.Add(s);
            }
            return string.Join(Environment.NewLine, output);
        }

        #endregion メッセージ関連

        /// <summary>
        /// 構造モデルか否か
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static bool IsParentDocument(Document doc)
        {
            // ファミリファイルか
            if (doc.IsFamilyDocument) {
                ShowErrorMessage(Properties.Resources.ERRMSG_CURRENTDOC_ISFAMILY);
                return false;
            }

            // 親ファイルかの確認
            FsrpcRelDiagram fsrpcRelDiagram = App.thisApp.FsrpcRelDiagram;
            if (!fsrpcRelDiagram.GetIsParent(doc)) {
                ShowErrorMessage(Properties.Resources.ERRMSG_CURRENTDOC_NOTPARENT);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 最大主筋本数が7本の判定
        /// </summary>
        /// <param name="columnSize">構造柱の幅・奥行</param>
        /// <param name="diam">主筋の直径</param>
        /// <returns>true：最大主筋本数が7本である、false：最大主筋本数が7本ではない</returns>
        public static bool IsMax7Rebar(double columnSize, int diam)
        {
            return (diam == Const.MAINREBARPLAN_MAX7REBAR_DIAM
                && UnitUtils.ConvertFromInternalUnits(columnSize, UnitTypeId.Millimeters) == Const.MAINREBARPLAN_MAX7REBAR_COLUMNSIZE);
        }

        /// <summary>
        /// 履歴機能が有効かどうか
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>true：履歴機能が有効, false：履歴が無効</returns>
        public static bool IsHistoryEnabled(Document doc)
        {
            return doc != null
                && doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG) != null
                && doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG).AsInteger() == 1
                && doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG) != null
                && doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_APPROVEDIAGRAMFLAG).AsInteger() == 1;
        }

        #region 要素取得関連

        /// <summary>
        /// 階リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<Level> GetLevelList(Document doc, bool bWoutBeamTopLevel = true)
        {
            List<Level> result = new List<Level>();

            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Levels).WhereElementIsNotElementType();

            if (!bWoutBeamTopLevel)
                return (from Level level in collector
                        select level).ToList().OrderBy(x => x.Elevation).ToList();
            else
                return (from Level level in collector
                        where level.Name.IndexOf(Const.BEAMTOP_LEVEL_NAME) < 0      // 梁天端レベルを除外
                        select level).ToList().OrderBy(x => x.Elevation).ToList();
        }

        /// <summary>
        /// 通り芯一覧取得
        /// X軸沿いかY軸沿いのみ
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="bXaxis"></param>
        /// <returns></returns>
        public static List<Grid> GetGridList(Document doc, bool bXaxis, bool bOnlyWColumn)
        {
            try {
                List<FamilyInstance> columns = GetConvertTargetColumnList(doc);
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Grids).WhereElementIsNotElementType();

                if (bXaxis) {
                    List<Grid> gridList = (from Grid grid in collector
                                           where (grid.Curve as Line) != null &&
                                           ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisX, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisX, 0.1))
                                           select grid).OrderBy(x => (x.Curve as Line).Origin.Y).ToList();

                    if (bOnlyWColumn)
                        return gridList.FindAll(x => columns.FindIndex(y => IsColumnOnGrid(y, x.Name)) >= 0);
                    else
                        return gridList;
                }
                else {
                    List<Grid> gridList = (from Grid grid in collector
                                           where (grid.Curve as Line) != null &&
                                           ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisY, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisY, 0.1))
                                           select grid).OrderBy(x => (x.Curve as Line).Origin.X).ToList();

                    if (bOnlyWColumn)
                        return gridList.FindAll(x => columns.FindIndex(y => IsColumnOnGrid(y, x.Name)) >= 0);
                    else
                        return gridList;
                }
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 通芯要素を名称正規表現で取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="bXaxis"></param>
        /// <param name="nameRegex"></param>
        /// <returns></returns>
        public static List<Grid> GetGridListByNameRegex(Document doc, bool bXaxis, string nameRegex)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Grids).WhereElementIsNotElementType();

                if (bXaxis) {
                    return (from Grid grid in collector
                            where (grid.Curve as Line) != null &&
                            ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisX, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisX, 0.1)) &&
                            Regex.Match(grid.Name, nameRegex).Success
                            select grid).OrderBy(x => (x.Curve as Line).Origin.Y).ToList();
                }
                else {
                    return (from Grid grid in collector
                            where (grid.Curve as Line) != null &&
                            ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisY, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisY, 0.1)) &&
                            Regex.Match(grid.Name, nameRegex).Success
                            select grid).OrderBy(x => (x.Curve as Line).Origin.X).ToList();
                }
            }
            catch (Exception) {
                return null;
            }

        }

        /// <summary>
        /// X軸・Y軸沿いでない通り芯一覧取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<Grid> GetGridNotParallelToAxisList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Grids).WhereElementIsNotElementType();

                return (from Grid grid in collector
                        where
                        ((grid.Curve as Line) != null &&
                        (!(grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisX, 0.1) &&
                        !(grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisX, 0.1) &&
                        !(grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisY, 0.1) &&
                        !(grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisY, 0.1))) ||
                        (grid.Curve as Line) == null
                        select grid).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 変換対象の構造柱が一つも存在しない通芯一覧取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<Grid> GetGridWoutTargetColumnList(Document doc)
        {
            List<FamilyInstance> columns = GetConvertTargetColumnList(doc);

            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Grids).WhereElementIsNotElementType();

                return (from Grid grid in collector
                        where
                        columns.FindIndex(x => IsColumnOnGrid(x, grid.Name)) < 0
                        select grid).ToList();
            }
            catch (Exception) {
                return null;
            }
        }


        public static ElementType GetViewportTypeByName(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).WhereElementIsElementType();

                return (from ElementType elementType in collector
                        where elementType.FamilyName == Properties.Resources.NAME_VIEWPORT && elementType.Name == name
                        select elementType).First();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 「非表示」のビューポートタイプ取得
        /// なければ変更しない
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static ElementType GetViewportTypeWithNothing(Document doc)
        {
            return GetViewportTypeByName(doc, Properties.Resources.NAME_VIEWPORT_TYPENAME_NONE);
        }


        /// <summary>
        /// 「タイトル」のビューポートタイプ取得　→軸組図用
        /// なければ変更しない
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static ElementType GetViewportTypeWithTitle(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).WhereElementIsElementType();

                return (from ElementType elementType in collector
                        where elementType.FamilyName == Properties.Resources.NAME_VIEWPORT && elementType.Name == Properties.Resources.NAME_VIEWPORT_TYPENAME_TITLE
                        select elementType).First();
            }
            catch (Exception) {
                return null;
            }
        }

        public static Viewport GetViewportOfView(Document doc, string typeName, View view, ViewSheet ownerSheet)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Viewports).WhereElementIsNotElementType();

                return (from Viewport vp in collector
                        where vp.Name == typeName && vp.ViewId == view.Id && vp.OwnerViewId == ownerSheet.Id
                        select vp).First();
            }
            catch (Exception) {
                return null;
            }
        }

        #region 意匠モデル
        /// <summary>
        /// 意匠モデルから対象構造柱の取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>対象構造柱一覧</returns>
        public static List<FamilyInstance> GetDesignConvertTargetColumnList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralColumns).WhereElementIsNotElementType();

                return (from FamilyInstance instance in collector
                        where instance.StructuralMaterialType == StructuralMaterialType.Concrete
                        select instance).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        #endregion 意匠モデル

        #region 部材図モデル

        /// <summary>
        /// 部材図モデルのキープラン用構造柱インスタンス取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetPCColumnPlanKeyplanColumnList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralColumns).WhereElementIsNotElementType();
                return (from FamilyInstance instance in collector
                        where instance.Symbol.FamilyName == Const.PCCOLUMNPLAN_KEYPLANCOLUMN_FAMILYNAME
                        select instance).ToList();
            }
            catch (Exception) {
                return null;
            }
        }


        #endregion 部材図モデル

        /// <summary>
        /// 構造柱リスト取得(基準レベル単位)
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="baseLevel"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetColumnListByBaseLevel(Document doc, Level baseLevel)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralColumns).WhereElementIsNotElementType();

                return (from FamilyInstance instance in collector
                        where ColumnUtilities.GetBaseLevel(instance).Id == baseLevel.Id
                        select instance).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 変換対象構造柱リスト取得
        /// マテリアル：プレキャスト
        /// 柱種別=「Column」
        /// ファミリタイプ「根巻き」は対象外
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetConvertTargetColumnList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralColumns).WhereElementIsNotElementType();

                return (from FamilyInstance instance in collector
                        where IsColumnConvertTarget(instance)
                        select instance).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        public static bool IsColumnConvertTarget(FamilyInstance instance)
        {
            return instance.StructuralMaterialType == StructuralMaterialType.Concrete
                    && instance.Symbol.LookupParameter(GetMappingTableValue(Const.PARAM_NAME_COLUMNTYPE))?.AsString() == Const.PARAM_VAL_COLUMNTYPE_COLUMN
                    && instance.Symbol.Name != Const.COLUMN_IGNORE_TYPE
                    // 「NameMembers」の代わりに基準レベルと上部レベルが同じ物が対象外（条件変更）
                    && instance.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId() != instance.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM).AsElementId()
                    && (instance.GroupId == null || instance.GroupId.IntegerValue < 0);
        }


        /// <summary>
        /// 変換対象構造柱リスト取得(ベースレベル単位)
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="baseLevel">基準レベル</param>
        /// <returns>変換対象構造柱リスト</returns>
        public static List<FamilyInstance> GetConvertTargetColumnListByBaseLevel(Document doc, Level baseLevel)
        {
            try {
                List<FamilyInstance> allList = GetConvertTargetColumnList(doc);
                if (allList == null)
                    return null;

                return allList.FindAll(x => ColumnUtilities.GetBaseLevel(x).Id == baseLevel.Id).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 変換対象構造柱リスト取得(上部レベル単位)
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="topLevel">上部レベル</param>
        /// <returns>変換対象構造柱リスト</returns>
        public static List<FamilyInstance> GetConvertTargetColumnListByTopLevel(Document doc, Level topLevel)
        {
            try {
                List<FamilyInstance> allList = GetConvertTargetColumnList(doc);
                if (allList == null)
                    return null;

                return allList.FindAll(x => ColumnUtilities.GetTopLevel(x).Id == topLevel.Id).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 変換対象構造リスト取得(基準レベルのマップ)
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static Dictionary<Level, List<FamilyInstance>> GetConvertTargetColumnListByBaseLevel(Document doc)
        {
            List<FamilyInstance> allList = GetConvertTargetColumnList(doc);
            List<Level> levels = GetLevelList(doc);

            Dictionary<Level, List<FamilyInstance>> data = new Dictionary<Level, List<FamilyInstance>>();

            foreach (Level level in levels) {
                List<FamilyInstance> columns = allList.FindAll(x => ColumnUtilities.GetBaseLevel(x).Id == level.Id).ToList();
                if (columns.Count > 0) {
                    data.Add(level, columns);
                }
            }

            return data;
        }

        /// <summary>
        /// 変換対象構造リスト取得(上部レベルのマップ)
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static Dictionary<Level, List<FamilyInstance>> GetConvertTargetColumnListByTopLevel(Document doc)
        {
            List<FamilyInstance> allList = GetConvertTargetColumnList(doc);
            List<Level> levels = GetLevelList(doc);

            Dictionary<Level, List<FamilyInstance>> data = new Dictionary<Level, List<FamilyInstance>>();

            foreach (Level level in levels) {
                List<FamilyInstance> columns = allList.FindAll(x => ColumnUtilities.GetTopLevel(x).Id == level.Id).ToList();
                if (columns.Count > 0) {
                    data.Add(level, columns);
                }
            }

            return data;
        }

        /// <summary>
        /// 変換対象柱を通芯・レベル単位で取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="gridListX"></param>
        /// <param name="gridListY"></param>
        /// <param name="levels"></param>
        /// <returns></returns>
        public static Dictionary<Grid, Dictionary<Level, List<FamilyInstance>>> GetConvertTargetColumnListByLevelByGrid(Document doc, List<Grid> gridListX, List<Grid> gridListY, List<Level> levels)
        {
            try {
                List<FamilyInstance> columnList = GetConvertTargetColumnList(doc);

                Dictionary<Grid, Dictionary<Level, List<FamilyInstance>>> data = new Dictionary<Grid, Dictionary<Level, List<FamilyInstance>>>();

                foreach (Grid grid in gridListX) {
                    List<FamilyInstance> columnsOnGrid = columnList.FindAll(x => IsColumnOnGrid(x, grid.Name));
                    foreach (Level level in levels) {
                        List<FamilyInstance> columnsOnLevel = columnsOnGrid.FindAll(x => ColumnUtilities.GetBaseLevel(x).Id == level.Id);
                        if (columnsOnLevel == null || columnsOnLevel.Count == 0)
                            continue;

                        if (!data.ContainsKey(grid))
                            data.Add(grid, new Dictionary<Level, List<FamilyInstance>>());
                        data[grid].Add(level, columnsOnLevel);
                    }
                }
                foreach (Grid grid in gridListY) {
                    List<FamilyInstance> columnsOnGrid = columnList.FindAll(x => IsColumnOnGrid(x, grid.Name));
                    foreach (Level level in levels) {
                        List<FamilyInstance> columnsOnLevel = columnsOnGrid.FindAll(x => ColumnUtilities.GetBaseLevel(x).Id == level.Id);
                        if (columnsOnLevel == null || columnsOnLevel.Count == 0)
                            continue;

                        if (!data.ContainsKey(grid))
                            data.Add(grid, new Dictionary<Level, List<FamilyInstance>>());
                        data[grid].Add(level, columnsOnLevel);
                    }
                }
                return data;
            }
            catch (Exception) {
                return null;
            }
        }

        public static Dictionary<string, List<FamilyInstance>> GetColumnListMapByGridName(Document doc)
        {
            Dictionary<string, List<FamilyInstance>> data = new Dictionary<string, List<FamilyInstance>>();

            List<FamilyInstance> allColumnList = GetConvertTargetColumnList(doc);

            List<Grid> gridXList = GetGridList(doc, true, true);    // Y通芯
            List<Grid> gridYList = GetGridList(doc, false, true);   // X通芯

            for (int i = 0; i < gridYList.Count; i++) {
                for (int j = 0; j < gridXList.Count; j++) {
                    List<FamilyInstance> columnList = allColumnList.FindAll(x => IsColumnOnGrid(x, gridYList[i].Name) && IsColumnOnGrid(x, gridXList[j].Name));

                    // 柱のZ=0からのオフセットで並べ替え
                    columnList = columnList.OrderBy(x => ColumnUtilities.GetAbsoluteOffest(x)).ToList();

                    if (columnList != null && columnList.Count > 0)
                        data.Add(ColumnUtilities.GetLocationMark(columnList.First()), columnList);
                }
            }

            return data;
        }


        /// <summary>
        /// 通り芯名ごとに分けた構造柱リストのマップを取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="gridNameList"></param>
        /// <returns></returns>
        public static Dictionary<string, List<FamilyInstance>> GetColumnListMapByGridName(Document doc, out IList<string> gridNameList)
        {
            List<FamilyInstance> allColumnList = GetConvertTargetColumnList(doc);
            allColumnList.OrderBy(x => ColumnUtilities.GetLocationMark(x));
            gridNameList = new List<string>();

            string locationName = "";
            Dictionary<string, List<FamilyInstance>> data = new Dictionary<string, List<FamilyInstance>>();
            List<FamilyInstance> columnListSameGridName = new List<FamilyInstance>();
            foreach (FamilyInstance column in allColumnList) {
                if (column == allColumnList.First()) {
                    locationName = ColumnUtilities.GetLocationMark(column);
                    gridNameList.Add(locationName);
                }
                if (column == allColumnList.Last()) {
                    if (locationName == ColumnUtilities.GetLocationMark(column)) {
                        columnListSameGridName.Add(column);
                        data.Add(locationName, columnListSameGridName);
                        continue;
                    }
                    //リストの最後の柱が単独グループのとき
                    else {
                        //そこまでのデータをマップに加えてから最後の分も加える
                        data.Add(locationName, columnListSameGridName);
                        locationName = ColumnUtilities.GetLocationMark(column);
                        data.Add(locationName, new List<FamilyInstance>() { column });
                        gridNameList.Add(locationName);
                    }
                }

                if (locationName != ColumnUtilities.GetLocationMark(column)) {
                    data.Add(locationName, columnListSameGridName);
                    columnListSameGridName = new List<FamilyInstance>();
                    locationName = ColumnUtilities.GetLocationMark(column);
                    gridNameList.Add(locationName);
                }

                columnListSameGridName.Add(column);
            }
            return data;
        }

        /// <summary>
        /// 変換対象構造柱の符号リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetConvertTargetColumnMarkList(Document doc)
        {
            List<FamilyInstance> columnList = GetConvertTargetColumnList(doc);
            // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
            return (from FamilyInstance column in columnList
                    select column.Symbol.Name).ToList().Distinct().ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 変換対象大梁リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetConvertTargetGirderList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralFraming).WhereElementIsNotElementType();

                //251008
                List<FamilyInstance> filteredInstances = new List<FamilyInstance>();

                foreach (FamilyInstance instance in collector) {

                    // Location が LocationCurve であるか
                    if (instance.Location.GetType() != typeof(LocationCurve)) {
                        continue;
                    }

                    // 大梁かどうか（IsGirder 関数で判定）
                    if (!IsGirder(instance)) {
                        continue;
                    }

                    // 鉄骨かどうか
                    if (instance.StructuralMaterialType != StructuralMaterialType.Steel) {
                        continue;
                    }

                    // STRUCTURAL_BEAM_END0_ELEVATION パラメータが null でないか
                    if (instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION) == null) {
                        continue;
                    }

                    // STRUCTURAL_BEAM_END1_ELEVATION パラメータが null でないか
                    if (instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION) == null) {
                        continue;
                    }

                    if (instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_START_JOINTLENGTH)) == null &&
                        instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_END_JOINTLENGTH)) == null) {
                        if (instance.LookupParameter(Const.BEAM_PARAM_JOINTLENGTH) == null) {
                            continue;
                        }
                    }
                    // BEAM_PARAM_START_JOINTLENGTH パラメータが存在するか
                    else {
                        if (instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_START_JOINTLENGTH)) == null) {
                            continue;
                        }

                        // BEAM_PARAM_END_JOINTLENGTH パラメータが存在するか
                        if (instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_END_JOINTLENGTH)) == null) {
                            continue;
                        }
                    }

                    // すべての条件をクリアした場合、リストに追加
                    filteredInstances.Add(instance);
                }
                return filteredInstances;
                //return (from FamilyInstance instance in collector
                //        where
                //        instance.Location.GetType() == typeof(LocationCurve)
                //        && IsGirder(instance)
                //        //&& instance.get_Parameter(BuiltInParameter.INSTANCE_STRUCT_USAGE_PARAM).AsInteger() == 3 // 大梁
                //        && instance.StructuralMaterialType == StructuralMaterialType.Steel                          // 鉄骨
                //        && instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION) != null
                //        && instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION) != null
                //        //instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble() ==
                //        //instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble()      // 勾配がない
                //        && instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_START_JOINTLENGTH)) != null
                //        && instance.LookupParameter(GetMappingTableValue(Const.BEAM_PARAM_END_JOINTLENGTH)) != null
                //        select instance).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 対象耐風梁リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetConvertTargetWindproofBeamList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralFraming).WhereElementIsNotElementType();

                return (from FamilyInstance instance in collector
                        where
                        instance.get_Parameter(BuiltInParameter.ELEM_FAMILY_PARAM).AsValueString().Contains(Const.WINDPROOFBEAM_FAMILY_TYPE)
                        && instance.Location.GetType() == typeof(LocationCurve)
                        && instance.StructuralMaterialType == StructuralMaterialType.Steel                          // 鉄骨
                        && instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION) != null
                        && instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION) != null
                        && IsWindproofBeam(instance)
                        select instance).ToList();
            }
            catch (Exception ex) {
#if DEBUG
                ShowExceptionMessage(ex.Message + Environment.NewLine + ex.StackTrace);
#endif
                return null;
            }
        }

        /// <summary>
        /// 大梁を通り芯単位で取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="gridListX"></param>
        /// <param name="gridListY"></param>
        /// <returns></returns>
        public static Dictionary<Grid, List<FamilyInstance>> GetConvertTargetGirderListByGrid(Document doc, List<Grid> gridListX, List<Grid> gridListY)
        {
            Dictionary<Grid, List<FamilyInstance>> data = new Dictionary<Grid, List<FamilyInstance>>();

            List<double> gridListXPos = new List<double>();
            foreach (Grid grid in gridListX) {
                data.Add(grid, new List<FamilyInstance>());

                gridListXPos.Add((grid.Curve as Line).Origin.Y);
            }
            List<double> gridListYPos = new List<double>();
            foreach (Grid grid in gridListY) {
                data.Add(grid, new List<FamilyInstance>());
                gridListYPos.Add((grid.Curve as Line).Origin.X);
            }

            List<FamilyInstance> girderList = GetConvertTargetGirderList(doc);

            List<FamilyInstance> girderXList = girderList.FindAll(x => IsGirderParallelToAxis(x, true));
            foreach (FamilyInstance girder in girderXList) {
                double y = ((girder.Location as LocationCurve).Curve as Line).Origin.Y;

                if (gridListXPos.First() >= y) {
                    data[gridListX.First()].Add(girder);
                    continue;
                }
                else if (gridListXPos.Last() <= y) {
                    data[gridListX.Last()].Add(girder);
                    continue;
                }

                for (int i = 0; i < gridListXPos.Count - 1; i++) {
                    if (y <= gridListXPos[i + 1]) {
                        if (Math.Abs(y - gridListXPos[i]) < Math.Abs(y - gridListXPos[i + 1]))
                            data[gridListX[i]].Add(girder);
                        else
                            data[gridListX[i + 1]].Add(girder);

                        break;
                    }
                }
            }

            List<FamilyInstance> girderYList = girderList.FindAll(x => IsGirderParallelToAxis(x, false));
            foreach (FamilyInstance girder in girderYList) {
                double x = ((girder.Location as LocationCurve).Curve as Line).Origin.X;

                if (gridListYPos.First() >= x) {
                    data[gridListY.First()].Add(girder);
                    continue;
                }
                else if (gridListYPos.Last() <= x) {
                    data[gridListY.Last()].Add(girder);
                    continue;
                }

                for (int i = 0; i < gridListYPos.Count - 1; i++) {
                    if (x <= gridListYPos[i + 1]) {
                        if (Math.Abs(x - gridListYPos[i]) < Math.Abs(x - gridListYPos[i + 1]))
                            data[gridListY[i]].Add(girder);
                        else
                            data[gridListY[i + 1]].Add(girder);

                        break;
                    }
                }
            }

            return data;
        }

        /// <summary>
        /// 大梁か否か
        /// </summary>
        /// <param name="instance"></param>
        /// <returns></returns>
        private static bool IsGirder(FamilyInstance instance)
        {
            FamilySymbol symbol = instance.Symbol;

            Parameter param = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.PARAM_NAME_BEAMTYPE));
            if (param == null) {
                return false;
            }

            string val = param.AsString();
            if (val == null) {
                return false;
            }

            for (int i = 0; i < Const.PARAM_VAL_BEAMTYPELIST.Length; i++) {
                if (val == Const.PARAM_VAL_BEAMTYPELIST[i]) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 耐風梁か否か
        /// </summary>
        /// <param name="instance"></param>
        /// <returns></returns>
        private static bool IsWindproofBeam(FamilyInstance instance)
        {
            FamilySymbol symbol = instance.Symbol;
            Parameter param = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.PARAM_NAME_BEAMTYPE));
            if (param == null) {
                return false;
            }

            string val = param.AsString();
            if (string.IsNullOrEmpty(val) || val != Const.WINDPROOFBEAM_BEAM_NAME) {
                return false;
            }

            string mark = symbol.LookupParameter(Const.WINDPROOFBEAM_PARAM_MARK).AsString();
            if (string.IsNullOrEmpty(mark)) {
                return false;
            }
            if (mark.Length < 5) {
                return false;
            }

            mark = mark.Substring(0, 5);


            return Const.LIST_WINDPROOF_BEAM.ContainsKey(mark);
        }

        /// <summary>
        /// 基礎梁リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetFoundationGirderList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralFraming).WhereElementIsNotElementType();

            return (from FamilyInstance instance in collector
                    where instance.StructuralMaterialType == StructuralMaterialType.Concrete &&
                    instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION) != null &&
                    instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION) != null &&
                    IsGirder(instance)
                    select instance).ToList();
        }

        /// <summary>
        /// 基礎梁リストを参照レベル単位で取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static Dictionary<ElementId, List<FamilyInstance>> GetFoundationGirderListByRefLevel(Document doc)
        {
            List<Level> levels = GetLevelList(doc);
            List<FamilyInstance> allFGs = GetFoundationGirderList(doc);

            Dictionary<ElementId, List<FamilyInstance>> fgMap = new Dictionary<ElementId, List<FamilyInstance>>();

            foreach (Level level in levels) {
                fgMap.Add(level.Id, allFGs.FindAll(x => x.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId() == level.Id));
            }
            return fgMap;
        }

        /// <summary>
        /// 床(すべて)取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<Element> GetFloorList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType();

            return (from Element floor in collector
                    where floor.get_Parameter(BuiltInParameter.LEVEL_PARAM) != null &&
                    floor.Name.IndexOf(Const.SLAB_IGNORE_TYPE_INCLUDE) < 0      //　土間スラブを対象外とする
                    select floor).ToList();
        }

        /// <summary>
        /// 床をレベル単位で取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static Dictionary<ElementId, List<Element>> GetFloorListByLevel(Document doc)
        {
            List<Level> levels = GetLevelList(doc);
            List<Element> allFloors = GetFloorList(doc);

            Dictionary<ElementId, List<Element>> floorMap = new Dictionary<ElementId, List<Element>>();

            foreach (Level level in levels) {
                List<Element> floors = allFloors.FindAll(x => x.get_Parameter(BuiltInParameter.LEVEL_PARAM).AsElementId() == level.Id);
                //if (floors.Count > 0)
                floorMap.Add(level.Id, floors);
            }
            return floorMap;
        }

        /// <summary>
        /// 構造基礎(すべて)取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetStructuralFoundationList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_StructuralFoundation).WhereElementIsNotElementType();

            return (from Element instance in collector
                    where instance.GetType() == typeof(FamilyInstance) &&
                    instance.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM) != null   // 基準レベルオフセットがある
                    select instance as FamilyInstance).ToList();
        }

        #region ビュー関連取得
        /// <summary>
        /// 名前で平面図ビューテンプレート取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static ViewPlan GetViewPlanTemplate(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan));

                return (from ViewPlan viewPlan in collector
                        where (viewPlan.IsTemplate && viewPlan.Name == name)
                        select viewPlan).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// ビューを名称から取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static View GetViewByName(Document doc, string name, Type viewType = null)
        {
            try {
                FilteredElementCollector collector;
                if (viewType != null) {
                    collector = new FilteredElementCollector(doc).OfClass(viewType);
                }
                else {
                    collector = new FilteredElementCollector(doc).OfClass(typeof(View));
                }

                return (from View view in collector
                        where (view.Name == name)
                        select view).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// 断面図ビューテンプレートを名称から取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static ViewSection GetViewSectionTemplate(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewSection));

                return (from ViewSection viewSection in collector
                        where (viewSection.IsTemplate && viewSection.Name == name)
                        select viewSection).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// 集計表ビューテンプレートを名称から取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static ViewSchedule GetViewScheduleTemplate(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule));

                return (from ViewSchedule viewSchedule in collector
                        where (viewSchedule.IsTemplate && viewSchedule.Name == name)
                        select viewSchedule).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// 製図ビューテンプレートを名称から取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static ViewDrafting GetViewDraftingTemplate(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewDrafting));

                return (from ViewDrafting viewDrafting in collector
                        where (viewDrafting.IsTemplate && viewDrafting.Name == name)
                        select viewDrafting).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// フロアプランファミリタイプを取得（最初に見つかったタイプ）
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static ViewFamilyType GetViewFamilyFloorPlanType(Document doc)
        {
            return GetViewFamilyType(doc, ViewFamily.FloorPlan);
        }

        /// <summary>
        /// 断面図ビューファミリタイプを取得（最初に見つかったタイプ）
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static ViewFamilyType GetViewFamilySectionType(Document doc)
        {
            return GetViewFamilyType(doc, ViewFamily.Section);
        }

        /// <summary>
        /// 製図ビューファミリタイプを取得（最初に見つかったタイプ）
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static ViewFamilyType GetViewDraftingFamilyType(Document doc)
        {
            return GetViewFamilyType(doc, ViewFamily.Drafting);
        }

        /// <summary>
        /// 指定のビューファミリタイプを取得（最初に見つかったタイプ）
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="viewFamily"></param>
        /// <returns></returns>
        private static ViewFamilyType GetViewFamilyType(Document doc, ViewFamily viewFamily)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType));

            return (from ViewFamilyType viewFamilyType in collector
                    where (viewFamilyType.ViewFamily == viewFamily)
                    select viewFamilyType).ToList().First();
        }

        /// <summary>
        /// ビューIDリスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<ElementId> GetModelViewIdList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(View)).WhereElementIsNotElementType();

            return (from View view in collector
                    where !view.IsTemplate &&
                    view.IsValidObject &&
                    (view.GetType() == typeof(View3D) ||
                    view.GetType() == typeof(ViewSection) ||
                    view.GetType() == typeof(ViewPlan))
                    select view.Id).ToList();
        }

        /// <summary>
        /// 指定ビューに存在する指定カテゴリ要素
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="category"></param>
        /// <returns></returns>
        public static List<Element> GetElementListOnView(Document doc, View view, BuiltInCategory category)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).WhereElementIsNotElementType();

                return (from Element elem in collector
                        where elem.OwnerViewId == view.Id
                        select elem).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        public static List<IndependentTag> GetIndependentTagListOnView(Document doc, View view, BuiltInCategory category)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).WhereElementIsNotElementType();

                return (from IndependentTag elem in collector
                        where elem.OwnerViewId == view.Id
                        select elem).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        public static List<Dimension> GetDimensionListOnView(Document doc, View view)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Dimensions).WhereElementIsNotElementType();

                return (from Dimension elem in collector
                        where elem.OwnerViewId == view.Id
                        select elem).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        public static List<Dimension> GetDimensionList(Document doc)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Dimensions).WhereElementIsNotElementType();

                return (from Dimension elem in collector
                        select elem).ToList();
            }
            catch (Exception) {
                return null;
            }
        }

        public static List<View> GetViewList(Document doc, Type viewType)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(viewType);

                return (from View view in collector
                        select view).ToList();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }

        /// <summary>
        /// ビューポートをビュー名称から取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="sheet"></param>
        /// <param name="viewName"></param>
        /// <returns></returns>
        public static Viewport GetViewportByViewName(Document doc, ViewSheet sheet, string viewName)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Viewports).WhereElementIsNotElementType();

                return (from Viewport viewport in collector
                        where viewport.SheetId == sheet.Id &&
                        doc.GetElement(viewport.ViewId).Name == viewName
                        select viewport).ToList().First();
            }
            catch (Exception) {
                // 見つからなかった
                return null;
            }
        }


        #endregion ビュー関連取得

        /// <summary>
        /// 図面枠要素取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="sheet"></param>
        /// <returns></returns>
        public static Element GetTitleBlock(Document doc, ViewSheet sheet)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OwnedByView(sheet.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).WhereElementIsNotElementType();
                return collector.ToElements().First();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 特定ファミリタイプのインスタンス一覧取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="category"></param>
        /// <param name="familyName"></param>
        /// <param name="typeName"></param>
        /// <returns></returns>
        public static List<FamilyInstance> GetFamilyInstanceList(Document doc, BuiltInCategory category, string familyName, string typeName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).OfClass(typeof(FamilyInstance));

            return (from FamilyInstance instance in collector
                    where (instance.Symbol.FamilyName == familyName && instance.Symbol.Name == typeName)
                    select instance).ToList();
        }

        public static List<FamilyInstance> GetFamilyInstanceList(Document doc, BuiltInCategory category, string familyName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).OfClass(typeof(FamilyInstance));

            return (from FamilyInstance instance in collector
                    where (instance.Symbol.FamilyName == familyName)
                    select instance).ToList();
        }

        public static List<FamilyInstance> GetFamilyInstanceListByTypeName(Document doc, BuiltInCategory category, string typeName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).OfClass(typeof(FamilyInstance));

            return (from FamilyInstance instance in collector
                    where (instance.Symbol.Name == typeName)
                    select instance).ToList();
        }

        public static ElementId GatPhaseIdByName(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Phases);

                return (from Phase phase in collector
                        where (phase.Name == name)
                        select phase).First().Id;
            }
            catch (Exception) {
                return null;
            }
        }

        #endregion 要素取得関連

        #region 設定画面

        /// <summary>
        /// 平面図ビューテンプレート名前リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetViewPlanTemplateNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan));

            return (from ViewPlan viewPlan in collector
                    where (viewPlan.IsTemplate)
                    select viewPlan.Name).ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 断面図ビューテンプレート名前リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetViewSectionTemplateNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(ViewSection));

            return (from ViewSection viewSection in collector
                    where (viewSection.IsTemplate)
                    select viewSection.Name).ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 図面枠名前リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetTitleBlockNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_TitleBlocks);

            return (from FamilySymbol symbol in collector
                    select symbol.FamilyName + ":" + symbol.Name).ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 構造柱タグ名称リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetColumnTagNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_StructuralColumnTags);

            return (from FamilySymbol symbol in collector
                    select symbol.FamilyName + ":" + symbol.Name).ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 構造フレームタグ名称リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetFramingTagNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_StructuralFramingTags);

            return (from FamilySymbol symbol in collector
                    select symbol.FamilyName + ":" + symbol.Name).ToList().OrderBy(x => x).ToList();
        }

        /// <summary>
        /// 寸法名称リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetLinearDimensionNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(DimensionType));

            return (from DimensionType type in collector
                    where type.StyleType == DimensionStyleType.Linear &&
                    !type.ParametersMap.IsEmpty
                    select type.Name).ToList().OrderBy(x => x).ToList();
        }

        public static DimensionType GetLinearDimensionType(Document doc, string dimensionTypeName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(DimensionType));

            try {
                return (from DimensionType type in collector
                        where (type.StyleType == DimensionStyleType.Linear && type.Name == dimensionTypeName)
                        select type).First();
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// 印刷設定名称リスト取得
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static List<string> GetPrintSettingNameList(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(PrintSetting));

            return (from PrintSetting setting in collector
                    select setting.Name).ToList().OrderBy(x => x).ToList();
        }

        public static PrintSetting GetPrintSettingByName(Document doc, string name)
        {
            try {
                FilteredElementCollector collector = new FilteredElementCollector(doc).OfClass(typeof(PrintSetting));

                return (from PrintSetting setting in collector
                        where setting.Name == name
                        select setting).First();

            }
            catch (Exception) {
                return null;
            }

        }

        #endregion 設定画面

        #region ファミリ関連
        /// <summary>
        /// ファミリシンボル検索
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="category"></param>
        /// <param name="familyName"></param>
        /// <param name="typeName"></param>
        /// <returns></returns>
        public static FamilySymbol GetLoadedFamilySymbol(Document doc, BuiltInCategory category, string familyName, string typeName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).OfClass(typeof(FamilySymbol));
            List<Element> symbols = collector.WhereElementIsElementType().ToElements().ToList();

            int index = symbols.FindIndex(x => (x as FamilySymbol).FamilyName == familyName && (x as FamilySymbol).Name == typeName);
            if (index >= 0)
                return symbols[index] as FamilySymbol;
            else
                return null;
        }

        public static FamilySymbol GetLoadedFamilySymbol(Document doc, BuiltInCategory category, string typeName)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc).OfCategory(category).OfClass(typeof(FamilySymbol));
            List<Element> symbols = collector.WhereElementIsElementType().ToElements().ToList();

            int index = symbols.FindIndex(x => (x as FamilySymbol).Name == typeName);
            if (index >= 0)
                return symbols[index] as FamilySymbol;
            else
                return null;
        }

        /// <summary>
        /// ファミリ読み込み→シンボル取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="fileName"></param>
        /// <param name="typeName"></param>
        /// <returns></returns>
        public static FamilySymbol LoadFamily(Document doc, string fileName, string typeName, bool bOverwrite = false)
        {
            FamilySymbol symbol = null;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_LOAD_FAMILYSYMBOL)) {
                try {
                    Family family = null;
                    t.Start();
                    if (bOverwrite)
                        doc.LoadFamily(fileName, new FamilyLoadOptionOverwrite(), out family);
                    else
                        doc.LoadFamily(fileName, new FamilyLoadOption(), out family);

                    if (family != null) {
                        List<ElementId> ids = family.GetFamilySymbolIds().ToList();
                        if (ids.Count() == 1)
                            symbol = doc.GetElement(ids[0]) as FamilySymbol;
                        else {
                            int index = ids.FindIndex(x => (doc.GetElement(x) as FamilySymbol).Name == typeName);
                            if (index >= 0)
                                symbol = doc.GetElement(ids[index]) as FamilySymbol;
                        }
                    }
                    else {
                        // タイプ単位で読み込み
                        if (bOverwrite)
                            doc.LoadFamilySymbol(fileName, typeName, new FamilyLoadOptionOverwrite(), out symbol);
                        else
                            doc.LoadFamilySymbol(fileName, typeName, out symbol);
                    }

                    t.Commit();
                }
                catch (Exception) {
                    t.RollBack();
                    return symbol;
                }
            }

            return symbol;
        }

        public static Family LoadFamily(Document doc, string fileName, bool bOverwrite = false)
        {
            Family family = null;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_LOAD_FAMILYSYMBOL)) {
                try {
                    t.Start();

                    if (bOverwrite)
                        doc.LoadFamily(fileName, new FamilyLoadOptionOverwrite(), out family);
                    else
                        doc.LoadFamily(fileName, new FamilyLoadOption(), out family);
                    t.Commit();
                }
                catch (Exception) {
                    t.RollBack();
                    return family;
                }
            }

            return family;
        }
        #endregion ファミリ関連

        #region パラメータ関連

        public static bool SetParameter(Element elem, string paramName, object val)
        {
            Parameter param = elem.LookupParameter(paramName);
            if (param == null)
                return false;

            Type type = val.GetType();
            if (type == typeof(string))
                param.Set((string)val);
            else if (type == typeof(double))
                param.Set((double)val);
            else if (type == typeof(int))
                param.Set((int)val);
            else if (type == typeof(ElementId))
                param.Set((ElementId)val);
            else
                return false;

            return true;
        }

        #endregion

        #region オブジェクト選択

        public static Element GetSelectObject(UIDocument uidoc, Document doc, string statusPrompt, ISelectionFilter filter = null)
        {
            Selection selection = uidoc.Selection;
            Reference pick = null;

            try {
                if (filter != null)
                    pick = selection.PickObject(ObjectType.Element, filter, statusPrompt);
                else
                    pick = selection.PickObject(ObjectType.Element, statusPrompt);
            }
            catch (InvalidOperationException) {
                return null;
            }
            catch (ArgumentOutOfRangeException) {
                return null;
            }
            catch (ArgumentNullException) {
                return null;
            }
            catch (OperationCanceledException) {
                return null;
            }
            catch (Exception) {
                return null;
            }
            if (pick == null)
                return null;

            return doc.GetElement(pick.ElementId);
        }

        public static List<Element> GetSelectObjects(UIDocument uidoc, Document doc, string statusPrompt, ISelectionFilter filter = null)
        {
            Selection selection = uidoc.Selection;
            IList<Reference> picks = null;

            try {
                if (filter != null)
                    picks = selection.PickObjects(ObjectType.Element, filter, statusPrompt);
            }
            catch (InvalidOperationException) {
                return null;
            }
            catch (ArgumentOutOfRangeException) {
                return null;
            }
            catch (ArgumentNullException) {
                return null;
            }
            catch (OperationCanceledException) {
                return null;
            }
            catch (Exception) {
                return null;
            }
            if (picks == null)
                return null;

            List<Element> elementList = new List<Element>();
            foreach (Reference reference in picks) {
                elementList.Add(doc.GetElement(reference.ElementId));
            }

            return elementList;
        }

        #endregion オブジェクト選択

        #region ビュー・ビューテンプレート関連

        /// <summary>
        /// ビューテンプレートをコピー
        /// 平面図
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="viewTemplateName"></param>
        /// <returns></returns>
        public static ViewPlan CopyViewPlanTemplate(Document doc, string viewTemplateName)
        {
            try {
                Document viewTempDoc = doc.Application.OpenDocumentFile(FileManager.GetViewTemplateFilePath());

                // 該当ビューテンプレート検索
                ViewPlan srcViewPlan = GetViewPlanTemplate(viewTempDoc, viewTemplateName);
                ViewPlan copiedViewPlan = null;
                ICollection<ElementId> copied = null;
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COPY_VIEWTEMPLATE)) {
                    if (t.Start() == TransactionStatus.Started) {
                        CopyPasteOptions opt = new CopyPasteOptions();
                        opt.SetDuplicateTypeNamesHandler(new DuplicateTypeNameHandler());
                        copied = ElementTransformUtils.CopyElements(viewTempDoc, new List<ElementId>() { srcViewPlan.Id }, doc, Transform.Identity, opt);
                    }
                    t.Commit();
                }
                viewTempDoc.Close(false);

                if (copied != null && copied.Count != 0)
                    copiedViewPlan = doc.GetElement(copied.First()) as ViewPlan;

                return copiedViewPlan;
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// ビューテンプレートをコピー
        /// 断面図
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="viewTemplateName"></param>
        /// <returns></returns>
        public static ViewSection CopyViewSectionTemplate(Document doc, string viewTemplateName)
        {
            try {

                Document viewTempDoc = doc.Application.OpenDocumentFile(FileManager.GetViewTemplateFilePath());

                // 該当ビューテンプレート検索
                ViewSection srcViewSection = GetViewSectionTemplate(viewTempDoc, viewTemplateName);
                ViewSection copiedViewSection = null;
                ICollection<ElementId> copied = null;
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COPY_VIEWTEMPLATE)) {
                    if (t.Start() == TransactionStatus.Started) {
                        CopyPasteOptions opt = new CopyPasteOptions();
                        opt.SetDuplicateTypeNamesHandler(new DuplicateTypeNameHandler());
                        copied = ElementTransformUtils.CopyElements(viewTempDoc, new List<ElementId>() { srcViewSection.Id }, doc, Transform.Identity, opt);
                    }
                    t.Commit();
                }
                viewTempDoc.Close(false);

                if (copied != null && copied.Count != 0)
                    copiedViewSection = doc.GetElement(copied.First()) as ViewSection;

                return copiedViewSection;
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// ビューテンプレートをコピー
        /// 製図ビュー
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="viewTemplateName"></param>
        /// <returns></returns>
        public static ViewDrafting CopyViewDraftingTemplate(Document doc, string viewTemplateName)
        {
            try {
                Document viewTempDoc = doc.Application.OpenDocumentFile(FileManager.GetViewTemplateFilePath());

                // 該当ビューテンプレート検索
                ViewDrafting srcViewDrafting = GetViewDraftingTemplate(viewTempDoc, viewTemplateName);
                ViewDrafting copiedViewDrafting = null;
                ICollection<ElementId> copied = null;
                using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COPY_VIEWTEMPLATE)) {
                    if (t.Start() == TransactionStatus.Started) {
                        CopyPasteOptions opt = new CopyPasteOptions();
                        opt.SetDuplicateTypeNamesHandler(new DuplicateTypeNameHandler());
                        copied = ElementTransformUtils.CopyElements(viewTempDoc, new List<ElementId>() { srcViewDrafting.Id }, doc, Transform.Identity, opt);
                    }
                    t.Commit();
                }
                viewTempDoc.Close(false);

                if (copied != null && copied.Count != 0)
                    copiedViewDrafting = doc.GetElement(copied.First()) as ViewDrafting;

                return copiedViewDrafting;
            }
            catch (Exception) {
                return null;
            }
        }

        /// <summary>
        /// ビューフィルタ作成
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="filterName"></param>
        /// <param name="categories"></param>
        /// <param name="elementFilter"></param>
        /// <returns></returns>
        public static ParameterFilterElement CreateViewFilter(Document doc, string filterName, List<ElementId> categories, ElementFilter elementFilter)
        {
            // 同じ名称があったら一旦削除
            ParameterFilterElement filter = GetFilter(doc, filterName);

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CREATE_VIEWFILTER)) {
                // 同じ名前があったら一旦削除
                if (filter != null) {
                    if (t.Start() == TransactionStatus.Started) {
                        doc.Delete(filter.Id);
                    }
                    t.Commit();
                }

                if (t.Start() == TransactionStatus.Started) {
                    filter = ParameterFilterElement.Create(doc, filterName, categories, elementFilter);
                }
                t.Commit();
            }

            return filter;
        }

        public static ParameterFilterElement GetFilter(Document doc, string filterName)
        {
            ElementClassFilter classFilter = new ElementClassFilter(typeof(ParameterFilterElement));
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(classFilter);
            return (from element in collector
                    where element.Name.Equals(filterName)
                    select element).FirstOrDefault() as ParameterFilterElement;
        }

        public static bool IsViewInsideBlock(Outline viewSize, BoundingBoxXYZ blockSize)
        {
            double viewXSize = viewSize.MaximumPoint.X - viewSize.MinimumPoint.X;
            double sheetXSize = blockSize.Max.X - blockSize.Min.X;
            if (viewXSize > sheetXSize)
                return false;

            double viewYSize = viewSize.MaximumPoint.Y - viewSize.MinimumPoint.Y;
            double sheetYSize = blockSize.Max.Y - blockSize.Min.Y;
            if (viewYSize > sheetYSize)
                return false;

            return true;
        }

        public static bool IsViewInsideBlock(BoundingBoxUV viewSize, BoundingBoxXYZ blockSize, bool is90Rotate)
        {
            double viewXSize = is90Rotate ? viewSize.Max.V - viewSize.Min.V : viewSize.Max.U - viewSize.Min.U;
            double blockXSize = blockSize.Max.X - blockSize.Min.X;
            double viewYSize = is90Rotate ? viewSize.Max.U - viewSize.Min.U : viewSize.Max.V - viewSize.Min.V;
            double blockYSize = blockSize.Max.Y - blockSize.Min.Y;

            if (viewXSize > blockXSize)
                return false;

            if (viewYSize > blockYSize)
                return false;

            return true;
        }

        #endregion ビュー・ビューテンプレート関連

        #region 寸法作成関連

        public static ReferenceArray CreateRefArrayFirstAndLast(List<Element> elemList)
        {
            ReferenceArray refArray = new ReferenceArray();
            refArray.Append(new Reference(elemList.First()));
            refArray.Append(new Reference(elemList.Last()));

            return refArray;
        }

        public static ReferenceArray CreateRefArrayAll(List<Element> elemList)
        {
            ReferenceArray refArray = new ReferenceArray();
            foreach (Element elem in elemList) {
                refArray.Append(new Reference(elem));
            }

            return refArray;
        }

        /// <summary>
        /// 名称から要素の参照取得
        /// </summary>
        /// <param name="elem"></param>
        /// <param name="refName"></param>
        /// <returns></returns>
        public static Reference GetReferenceByName(FamilyInstance elem, string refName)
        {
            return elem.GetReferenceByName(refName);
        }

        #endregion 寸法作成関連

        #region 通芯と要素関連

        /// <summary>
        /// 構造柱が通芯上に配置されているか
        /// </summary>
        /// <param name="column"></param>
        /// <param name="gridName"></param>
        /// <returns></returns>
        public static bool IsColumnOnGrid(FamilyInstance column, string gridName)
        {
            try {
                string[] vals = ColumnUtilities.GetLocationMark(column).Split('-');
                if (vals.Count() != 2)
                    return false;
                return (vals[0] == gridName || vals[1] == gridName);
            }
            catch (Exception) {
                return false;
            }
        }

        public static double GetGridPos(Grid grid, bool bX)
        {
            return bX ? (grid.Curve as Line).Origin.X : (grid.Curve as Line).Origin.Y;
        }

        public static string GetColumnGridName(FamilyInstance column, bool bX)
        {
            try {
                string[] vals = ColumnUtilities.GetLocationMark(column).Split('-');
                if (vals.Count() != 2)
                    return string.Empty;
                return bX ? vals[0] : vals[1];
            }
            catch (Exception) {
                return string.Empty;
            }
        }

        public static bool IsGirderParallelToAxis(FamilyInstance girder, bool bXAxis)
        {
            try {
                LocationCurve loc = girder.Location as LocationCurve;
                return IsParallelOnPlane((loc.Curve as Line).Direction, bXAxis ? XYZ.BasisX : XYZ.BasisY);
            }
            catch (Exception) {
                return false;
            }
        }


        /// <summary>
        /// 大梁が通芯と平行か
        /// </summary>
        /// <param name="girder"></param>
        /// <param name="grid"></param>
        /// <returns></returns>
        public static bool IsGirderParallelToGrid(FamilyInstance girder, Grid grid)
        {
            try {
                LocationCurve loc = girder.Location as LocationCurve;
                return IsParallelOnPlane((loc.Curve as Line).Direction, (grid.Curve as Line).Direction);
            }
            catch (Exception) {
                return false;
            }
        }

        private static bool IsParallelOnPlane(XYZ dir1, XYZ dir2)
        {
            XYZ dir1OnPlane = new XYZ(dir1.X, dir1.Y, 0);
            XYZ dir1OnPlaneUnit = dir1OnPlane / dir1OnPlane.GetLength();
            XYZ dir2OnPlane = new XYZ(dir2.X, dir2.Y, 0);
            XYZ dir2OnPlaneUnit = dir2OnPlane / dir2OnPlane.GetLength();

            return dir1OnPlaneUnit.IsAlmostEqualTo(dir2OnPlaneUnit) ||
                dir1OnPlaneUnit.IsAlmostEqualTo(-dir2OnPlaneUnit);
        }

        public static bool IsSameDirectionOnPlane(XYZ dir1, XYZ dir2)
        {
            XYZ dir1OnPlane = new XYZ(dir1.X, dir1.Y, 0);
            XYZ dir1OnPlaneUnit = dir1OnPlane / dir1OnPlane.GetLength();
            XYZ dir2OnPlane = new XYZ(dir2.X, dir2.Y, 0);
            XYZ dir2OnPlaneUnit = dir2OnPlane / dir2OnPlane.GetLength();

            return dir1OnPlaneUnit.IsAlmostEqualTo(dir2OnPlaneUnit);
        }

        #endregion　通芯と要素関連

        /// <summary>
        /// 
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        public static Dictionary<string, List<MainRebarGroupModel>> GroupMainRebar(Document doc)
        {
            Dictionary<string, List<FamilyInstance>> columnListMap = GetColumnListMapByGridName(doc);

            Dictionary<string, List<MainRebarGroupModel>> groupMap = new Dictionary<string, List<MainRebarGroupModel>>();

            foreach (KeyValuePair<string, List<FamilyInstance>> item in columnListMap) {
                MainRebarGridLocationModel gridLocationModel = new MainRebarGridLocationModel(item.Key, item.Value);

                if (groupMap.ContainsKey(gridLocationModel.Mark)) {
                    bool bFound = false;
                    for (int i = 0; i < groupMap[gridLocationModel.Mark].Count; i++) {
                        if (groupMap[gridLocationModel.Mark][i].GridLocationList.First().IsSameGroup(gridLocationModel)) {
                            groupMap[gridLocationModel.Mark][i].GridLocationList.Add(gridLocationModel);
                            bFound = true;
                            break;
                        }
                    }
                    if (bFound == false) {
                        MainRebarGroupModel groupModel = new MainRebarGroupModel();
                        groupModel.GridLocationList = new List<MainRebarGridLocationModel>();
                        groupModel.GridLocationList.Add(gridLocationModel);
                        groupMap[gridLocationModel.Mark].Add(groupModel);
                    }
                }
                else {
                    MainRebarGroupModel groupModel = new MainRebarGroupModel();
                    groupModel.GridLocationList = new List<MainRebarGridLocationModel>();
                    groupModel.GridLocationList.Add(gridLocationModel);

                    groupMap.Add(gridLocationModel.Mark, new List<MainRebarGroupModel>() { groupModel });
                }
            }

            // グループのソート
            Dictionary<string, List<MainRebarGroupModel>> tmp = new Dictionary<string, List<MainRebarGroupModel>>();
            List<string> keys = groupMap.Keys.ToList();
            keys.Sort(/*delegate (string s1, string s2) { return string.Compare(s1, s2, StringComparison.InvariantCultureIgnoreCase); }*/);
            foreach (string key in keys) {
                List<MainRebarGroupModel> group = groupMap[key];
                group.Sort(
                    delegate (MainRebarGroupModel g1, MainRebarGroupModel g2) {
                        MainRebarGridLocationModel l1 = g1.GridLocationList.First();
                        MainRebarGridLocationModel l2 = g2.GridLocationList.First();
                        string[] s1 = l1.GridLocation.Split('-');
                        string[] s2 = l2.GridLocation.Split('-');
                        // X通芯の昇順
                        int compare1 = s1[0].CompareTo(s2[0])/*string.Compare(s1[0], s2[0], StringComparison.InvariantCultureIgnoreCase)*/;
                        // Y通芯の昇順
                        int compare2 = s1[1].CompareTo(s2[1])/*string.Compare(s1[1], s2[1], StringComparison.InvariantCultureIgnoreCase)*/;
                        return compare1 == 0 ? compare2 : compare1;
                    });
                tmp.Add(key, group);
            }
            return tmp;
        }

        /// <summary>
        /// Determine whether an element is visible in a view,
        /// by Colin Stark, described in
        /// http://stackoverflow.com/questions/44012630/determine-is-a-familyinstance-is-visible-in-a-view
        /// </summary>
        public static bool IsElementVisibleInView(this View view, Element el)
        {
            if (view == null) {
                throw new ArgumentNullException(nameof(view));
            }

            if (el == null) {
                throw new ArgumentNullException(nameof(el));
            }

            // Obtain the element's document.

            Document doc = el.Document;

            ElementId elId = el.Id;

            // Create a FilterRule that searches
            // for an element matching the given Id.

            FilterRule idRule = ParameterFilterRuleFactory
              .CreateEqualsRule(
                new ElementId(BuiltInParameter.ID_PARAM),
                elId);

            ElementParameterFilter idFilter = new ElementParameterFilter(idRule);

            // Use an ElementCategoryFilter to speed up the
            // search, as ElementParameterFilter is a slow filter.

            Category cat = el.Category;
            ElementCategoryFilter catFilter = new ElementCategoryFilter(cat.Id);

            // Use the constructor of FilteredElementCollector
            // that accepts a view id as a parameter to only
            // search that view.
            // Also use the WhereElementIsNotElementType filter
            // to eliminate element types.

            FilteredElementCollector collector =
                new FilteredElementCollector(doc, view.Id)
                  .WhereElementIsNotElementType()
                  .WherePasses(catFilter)
                  .WherePasses(idFilter);

            // If the collector contains any items, then
            // we know that the element is visible in the
            // given view.

            return collector.Any();
        }

        #region 比較関連
        public static bool IsNearlyZero(double val, int digit = 3)
        {
            return ((int)Math.Round(val * Math.Pow(10, digit))) == 0;
        }

        /// <summary>
        /// 2値が同じか
        /// </summary>
        /// <param name="val1">比較元の数値</param>
        /// <param name="val2">比較先の数値</param>
        /// <param name="digit">正確度</param>
        /// <returns></returns>
        public static bool IsNearlyEqual(double val1, double val2, int digit = 3)
        {
            return IsNearlyZero(val1 - val2, digit);
        }

        public static bool IsNearlyEqual(XYZ val1, XYZ val2, int digit = 3)
        {
            if (val1 == null && val2 == null)
                return true;
            else if ((val1 == null && val2 != null) || (val1 != null && val2 == null))
                return false;
            return IsNearlyEqual(val1.X, val2.X, digit)
                && IsNearlyEqual(val1.Y, val2.Y, digit)
                && IsNearlyEqual(val1.Z, val2.Z, digit);
        }

        public static bool IsNearlyLessThanZero(double val, int digit = 3)
        {
            return (int)Math.Round(val * Math.Pow(10, digit)) < 0;
        }

        public static bool IsNearlyLessThan(double val1, double val2, int digit = 3)
        {
            return IsNearlyLessThanZero(val1 - val2, digit);
        }

        public static bool IsNearlyLessThanAndEqualZero(double val, int digit = 3)
        {
            return (int)Math.Round(val * Math.Pow(10, digit)) <= 0;
        }

        public static bool IsNearlyLessThanAndEqual(double val1, double val2, int digit = 3)
        {
            return IsNearlyLessThanAndEqualZero(val1 - val2, digit);
        }
        #endregion 比較関連

        public static void AdjustDimensionXPos(Document doc, Dimension dim, double X)
        {
            XYZ loc = dim.Origin;
            //if (!Utilities.IsNearlyEqual(loc.X, X))
            ElementTransformUtils.MoveElement(doc, dim.Id, new XYZ(X, loc.Y, loc.Z));
        }

        #region 文字列

        /// <summary>
        /// レベル名称の取得(「FL」文字の除外)
        /// </summary>
        /// <param name="levelName">レベル名</param>
        /// <returns>「FL」文字を除外したレベル名称</returns>
        public static string GetLevelNo(string levelName)
        {
            return levelName.Replace("FL", string.Empty);
        }

        /// <summary>
        /// 鉄骨強度の取得(「Fc」文字の除外)
        /// </summary>
        /// <param name="materialVal">鉄骨強度の名称</param>
        /// <returns>「Fc」文字の除外鉄骨強度</returns>
        public static string GetConcreteStrength(string materialVal)
        {
            return materialVal.Replace("Fc", string.Empty);
        }

        public static string GetPcColumnGroupId(string groupId)
        {
            return groupId.Replace("C", string.Empty);
        }

        /// <summary>
        /// 呼び径文字列から径取得
        /// </summary>
        /// <param name="diameter">呼び径文字列</param>
        /// <returns>直径</returns>
        public static int GetRebarDiameter(string diameter)
        {
            //string str = diameter.Replace("D", "").Replace("d", "").Replace("T", "").Replace("t", "");

            int index = diameter.Length - 1;
            while (index >= 0) {
                string strTemp = diameter.Substring(index, 1);
                if (!int.TryParse(strTemp, out int iTemp))
                    break;
                index--;
            }

            // 後ろの数値のみ取得
            string str = diameter.Substring(index + 1, diameter.Length - (index + 1));

            if (int.TryParse(str, out int iVal))
                return iVal;

            return 0;
        }
        #endregion 文字列

        #region 要素作成

        /// <summary>
        /// 断面図ビューに詳細線分reference作成
        /// transaction中
        /// </summary>
        /// <param name="columnPos"></param>
        /// <param name="z"></param>
        /// <param name="view"></param>
        /// <returns></returns>
        public static Reference CreateDetailLineReference(XYZ columnPos, double z, ViewSection view)
        {
            Line line;
            if (IsNearlyEqual(view.ViewDirection, XYZ.BasisX) || IsNearlyEqual(view.ViewDirection, -XYZ.BasisX)) {
                line = Line.CreateBound(new XYZ(columnPos.X, columnPos.Y - 0.1, z), new XYZ(columnPos.X, columnPos.Y + 0.1, z));
            }
            else {
                line = Line.CreateBound(new XYZ(columnPos.X - 0.1, columnPos.Y, z), new XYZ(columnPos.X + 0.1, columnPos.Y, z));
            }
            DetailCurve baseEleTopLine = view.Document.Create.NewDetailCurve(view, line);
            return new Reference(baseEleTopLine);
        }
        #endregion 要素作成

        public static bool UpdateMappingTable()
        {
            string path = Path.Combine(FileManager.GetSettingFolderPath(), Const.FILES_TO_COPY.ElementAt(21));
            if (File.Exists(path) == false) {
                ShowErrorMessage(Properties.Resources.ERRMSG_PARAMETERMAPPING_MAPPINGFILENOTEXIST);
                return false;
            }

            Dictionary<string, string> dicParams = new Dictionary<string, string>();
            for (int i = 0; i < Const.MAPPING_PARAMS.Length; i++)
                dicParams.Add(Const.MAPPING_PARAMS[i], string.Empty);
            MappingTableExcelBookOperator mappingTable = new MappingTableExcelBookOperator();
            mappingTable.Open(path, GetMainWindowHandle());
            mappingTable.UpdateMappingTable(dicParams);
            List<string> emptyParams = new List<string>();
            for (int i = 0; i < dicParams.Count; i++) {
                string val = dicParams.ElementAt(i).Value.Trim();
                if (string.IsNullOrEmpty(val))
                    emptyParams.Add(dicParams.ElementAt(i).Key);
            }
            if (emptyParams.Any()) {
                ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_MAPPINGTABLE_EMPTYPARAMVAL, string.Join(", ", emptyParams)));
                return false;
            }
            App.thisApp.MappingTable = dicParams;
            return true;
        }

        public static string GetMappingTableValue(string key)
        {
            return App.thisApp.MappingTable != null && App.thisApp.MappingTable.ContainsKey(key) ? App.thisApp.MappingTable[key] : key;
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int SetWindowText(IntPtr hWnd, string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

        // 指定されたウィンドウをフォアグラウンドにしアクティブにする
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        /// <summary>
        /// メインウィンドウ取得
        /// </summary>
        /// <returns></returns>
        public static IntPtr GetMainWindowHandle()
        {
            return Process.GetCurrentProcess().MainWindowHandle;
        }
    }

    public class DuplicateTypeNameHandler : IDuplicateTypeNamesHandler
    {
        public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
        {
            return DuplicateTypeAction.UseDestinationTypes;
        }
    }
}