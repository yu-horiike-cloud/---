#region
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.Setting;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using MS.WindowsAPICodePack.Internal;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using static FsrpcDiagram.Utils.Const;
using static FsrpcProgress.ProgressConst;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
#endregion

namespace FsrpcDiagram.ColumnMainRebarPlan
{

    [Transaction(TransactionMode.Manual)]
    internal class ColumnMainRebarPlanCmd : IExternalCommand
    {
        ProgressManager _progress;

        #region 読み込んだファミリシンボル
        /// <summary>
        /// 主筋ファミリシンボル
        /// </summary>
        FamilySymbol _rebarBtmSymbol;
        FamilySymbol _rebarTopSymbol;
        FamilySymbol _rebarTopAndBtmSymbol;
        FamilySymbol _rebarTopLowerSymbol;

        FamilySymbol _fixedPlateSymbol;

        FamilySymbol _columnTopTagSymbol;
        FamilySymbol _columnBtmTagSymbol;

        FamilySymbol _rebarTagWListSymbol;
        FamilySymbol _rebarTagWoListSymbol;

        // FSRPC_主筋図_継手タグ.rfa
        FamilySymbol _jointTagSymbol;
        // FSRPC_主筋図_定着板タグ.rfa
        FamilySymbol _fixedPlateTagSymbol;
        // FSRPC_主筋図_床オフセット注釈.rfa
        FamilySymbol _floorOffsetAnnoSymbol;
        // FSRPC_主筋図_バンドプレートで決定注釈.rfa
        FamilySymbol _bandPlateAnnoSymbol;
        // 定着板凡例ファミリ取得
        FamilySymbol _fixedPlateLegendSymbol;
        // FSRPC_主筋図_図面枠.rfa
        FamilySymbol _titleBlockSymbol;

        #endregion

        ProjectSettingModel _projectSetting;
        // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
        MarkSettingModel GetMarkSetting(FamilyInstance column)
        {
            return _projectSetting.MarkSettingList.Find(x => x.Mark == column.Symbol.Name);
        }

        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            if (Utilities.IsParentDocument(doc) == false)
                return Result.Cancelled;

            // モデル変換済みか確認
            OperationFlagModel opFlag = App.thisApp.FsrpcOperationFlag.GetOperationFlag(doc);
            if (opFlag == null || opFlag.Convert == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_CONVERT_FALSE);
                return Result.Cancelled;
            }
            // プロジェクト設定済みか確認
            if (opFlag.ProjectSetting == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_PROJECTSETTING_FALSE);
                return Result.Cancelled;
            }
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            // 柱主筋計画図作成済みか
            List<View> oldViewList = GetOldViewList(doc);
            if (oldViewList.Count > 0)
            {
                if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_DELETE_COLUMNMAINREBARPLAN) != WINDLG.TaskDialogResult.Ok)
                    return Result.Cancelled;

                // 削除対象のビューがアクティブビューか
                if (oldViewList.FindIndex(x => doc.ActiveView.Id.IntegerValue == x.Id.IntegerValue) >= 0)
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_DELETE_ACTIVEVIEW);
                    return Result.Cancelled;
                }
            }

            // 柱主筋最大本数をチェック
            List<ElementId> lst_Ids = CheckColumnMainRebar(doc);
            if (lst_Ids.Count > 0)
            {
                uidoc.Selection.SetElementIds(lst_Ids);
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_MAINREBAR_CHECK_COLUMN);
                return Result.Cancelled;
            }

            _progress = new ProgressManager(OPERATIONTYPE.COLUMNMAINREBARPLAN);
            _progress.Execute();

            // 時間取得
            DateTime startTime = DateTime.Now;
            bool bRet = CreateColumnMainRebarPlan(doc, oldViewList, opFlag);
            DateTime endTime = DateTime.Now;

            _progress.CloseProcess();

#if DEBUG
            TaskDialog.Show("debug", string.Format("開始時間：{0}\r\n終了時間：{1}", startTime.ToShortTimeString(), endTime.ToShortTimeString()));
#endif
            if (bRet)
            {
                // 正常終了
                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_COLUMNMAINREBARPLAN_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information);
            }
            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);
            App.thisApp.IsCreatingRebarView = false;

            return Result.Succeeded;
        }

        /// <summary>
        /// 既存主筋計画図ビューの取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>既存主筋計画図ビュー一覧</returns>
        List<View> GetOldViewList(Document doc)
        {
            List<View> oldViewList = new List<View>();

            List<View> viewSectionList = Utilities.GetViewList(doc, typeof(ViewSection)).FindAll(x => x.Name.StartsWith(Const.MAINREBARPLAN_VIEWNAME_FMT_PREFIX));
            if (viewSectionList.Count > 0) {
                oldViewList.AddRange(viewSectionList);
            }

            List<View> viewKeyplanList = Utilities.GetViewList(doc, typeof(ViewSchedule)).FindAll(x => x.Name.StartsWith(string.Format(Const.MAINREBARPLAN_KEYPLANNAME_FMT, string.Empty)));
            if (viewKeyplanList.Count > 0) {
                oldViewList.AddRange(viewKeyplanList);
            }

            List<View> viewDraftingList = Utilities.GetViewList(doc, typeof(ViewDrafting)).FindAll(x => x.Name.StartsWith(string.Format(Const.MAINREBARPLAN_DRAFTING_VIEWNAME_FMT, string.Empty)));
            if (viewDraftingList.Count > 0) {
                oldViewList.AddRange(viewDraftingList);
            }

            List<View> viewSheetList = Utilities.GetViewList(doc, typeof(ViewSheet)).FindAll(x => x.Name.StartsWith(string.Format(Const.MAINREBARPLAN_SHEETNAME_FMT, string.Empty)));
            if (viewSheetList.Count > 0) {
                oldViewList.AddRange(viewSheetList);
            }

            List<View> viewPlanKeyplanList = Utilities.GetViewList(doc, typeof(ViewPlan)).FindAll(x => x.Name.StartsWith(string.Format(Const.MAINREBARPLAN_KEYPLANNAME_FMT, string.Empty)));
            if (viewPlanKeyplanList.Count > 0) {
                oldViewList.AddRange(viewPlanKeyplanList);
            }

            return oldViewList;
        }

        /// <summary>
        /// 主筋計画図の生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="oldViewList">既存ビュー一覧</param>
        /// <param name="opFlag">処理フラグ</param>
        /// <returns>true：成功、false：失敗</returns>
        private bool CreateColumnMainRebarPlan(Document doc, List<View> oldViewList, OperationFlagModel opFlag)
        {
            // 処理枠1スタート
            if (CheckViewSettingModel(doc, out DimensionType dimensionType, out int scale) == false) {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_COLUMNMAINREBARPLAN_SETTING);
                return false;
            }
            double adjustMin = 0;
            double adjustMax = 0;

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_COLUMNMAINREBARPLAN)) {
                tg.Start();

                adjustMin = UnitUtils.ConvertToInternalUnits(Const.MAINREBARPLAN_ADJUST_MIN * scale / 100, UnitTypeId.Millimeters);
                adjustMax = UnitUtils.ConvertToInternalUnits(Const.MAINREBARPLAN_ADJUST_MAX * scale / 100, UnitTypeId.Millimeters);

                // 共有パラメータ設定
                if (_progress.UpdateCurrentNumber((int)COLUMNMAINREBAR_SUBTYPE.SETTING, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.SIZE, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.SHAREDPARAM) == false) {
                    tg.RollBack();
                    return false;
                }
                SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
                sharedParameterManager.SetRebarPlanParam();

                // ビューテンプレート取得
                if (_progress.UpdateCurrentNumber((int)COLUMNMAINREBAR_SUBTYPE.SETTING, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.SIZE, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.VIEWTEMPLATE) == false) {
                    tg.RollBack();
                    return false;
                }

                // 前回ビュー・シート削除
                if (oldViewList.Count > 0) {
                    if (DeleteOldViewAndSheetList(doc, oldViewList) == false) {
                        tg.RollBack();
                        return false;
                    }
                }
                
                ViewSection viewTemplate = GetViewSectionTemplate(doc);
                ViewDrafting draftingTemplate = GetViewDraftingTemplate(doc);
                if (viewTemplate == null || draftingTemplate == null) {
                    tg.RollBack();
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_VIEWTEMPLATE_NOTEXIST);
                    return false;
                }
                // ビューポートタイプ取得
                ElementType viewportType = Utilities.GetViewportTypeWithNothing(doc);

                // 必要なファミリの取得
                if (_progress.UpdateCurrentNumber((int)COLUMNMAINREBAR_SUBTYPE.SETTING, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.SIZE, (int)COLUMNMAINREBAR_SUBTYPE_SETTING_TYPE.FAMILYSYMBOL) == false) {
                    tg.RollBack();
                    return false;
                }
                // FSRPC_主筋図_主筋.rfa
                _rebarBtmSymbol = GetRebarFamilySymbol(doc, Const.MAINREBARPLAN_MAINREBAR_BOTTOMANDMIDDLE);
                _rebarTopSymbol = GetRebarFamilySymbol(doc, Const.MAINREBARPLAN_MAINREBAR_TOP);
                _rebarTopAndBtmSymbol = GetRebarFamilySymbol(doc, Const.MAINREBARPLAN_MAINREBAR_BOTTOMANDTOP);
                _rebarTopLowerSymbol = GetRebarFamilySymbol(doc, Const.MAINREBARPLAN_MAINREBAR_TOP_LOWER);

                // FSRPC_主筋図_定着板.rfa
                _fixedPlateSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, Const.MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME);
                // FSPRC_主筋図_構造柱タグ.rfa
                _columnTopTagSymbol = GetColumnTagFamilySymbol(doc, true);
                _columnBtmTagSymbol = GetColumnTagFamilySymbol(doc, false);

                // FSRPC_主筋図_主筋タグ.rfa
                _rebarTagWListSymbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.MAINREBARPLAN_REBARTAG_FAMILYNAME, Const.MAINREBARPLAN_REBAR_WITH_LIST);
                if (null == _rebarTagWListSymbol)
                    _rebarTagWListSymbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.MAINREBARPLAN_REBARTAG_FAMILYNAME), Const.MAINREBARPLAN_REBAR_WITH_LIST);
                _rebarTagWoListSymbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.MAINREBARPLAN_REBARTAG_FAMILYNAME, Const.MAINREBARPLAN_REBAR_WITHOUT_LIST);
                if (null == _rebarTagWoListSymbol)
                    _rebarTagWoListSymbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.MAINREBARPLAN_REBARTAG_FAMILYNAME), Const.MAINREBARPLAN_REBAR_WITHOUT_LIST);
                // FSRPC_主筋図_継手タグ.rfa
                _jointTagSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.MAINREBARPLAN_JOINTTAG_FAMILYNAME);
                // FSRPC_主筋図_定着板タグ.rfa
                _fixedPlateTagSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.MAINREBARPLAN_FIXEDPLATELEGENDTAG_FAMILYNAME);
                // FSRPC_主筋図_床オフセット注釈.rfa
                _floorOffsetAnnoSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_GenericAnnotation, Const.FRAMINGELEVATION_FLOOROFFSET_ANNOTATION_FAMILYNAME);
                // FSRPC_主筋図_バンドプレートで決定注釈.rfa
                _bandPlateAnnoSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_GenericAnnotation, Const.MAINREBARPLAN_BANDPLATE_ANNOTATION_FAMILYNAME);
                // 定着板凡例ファミリ取得
                _fixedPlateLegendSymbol = GetFixedPlateLegendFamilySymbol(doc);
                // FSRPC_主筋図_図面枠.rfa
                _titleBlockSymbol = GetFamilySymbol(doc, BuiltInCategory.OST_TitleBlocks, Const.MAINREBARPLAN_TITLEBLOCK_FAMILYNAME);

                if (_rebarBtmSymbol == null
                    || _rebarTopSymbol == null
                    || _rebarTopAndBtmSymbol == null
                    || _rebarTopLowerSymbol == null
                    || _fixedPlateSymbol == null
                    || _columnTopTagSymbol == null
                    || _columnBtmTagSymbol == null
                    || _rebarTagWListSymbol == null
                    || _rebarTagWoListSymbol == null
                    || _jointTagSymbol == null
                    || _fixedPlateTagSymbol == null
                    || _floorOffsetAnnoSymbol == null
                    || _bandPlateAnnoSymbol == null
                    || _fixedPlateLegendSymbol == null
                    || _titleBlockSymbol == null) {
                    tg.RollBack();
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_COLUMNMAINREBARPLANFAMILY_MISSING);
                    return false;
                }

                // 処理枠2スタート
                // プロジェクト設定情報取得
                FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
                _projectSetting = fsrpcConstructionData.GetProjectSetting(doc);
                if (_projectSetting == null) {
                    // デフォルト情報生成
                    _projectSetting = new ProjectSettingModel(doc);
                }

                // 通り芯取得
                List<Grid> gridListX = Utilities.GetGridList(doc, true, true);
                int gridNum = gridListX.Count;

                // グルーピング
                if (_progress.UpdateCurrentNumber((int)COLUMNMAINREBAR_SUBTYPE.GROUPING, 1, 0) == false) {
                    tg.RollBack();
                    return false;
                }
                // 処理枠2,3スタート
                Dictionary<string, List<MainRebarGroupModel>> map = Utilities.GroupMainRebar(doc);
                if (map.Count == 0) {
                    tg.RollBack();
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_TARGETCOLUMN_NOTEXIST);
                    return false;
                }
                int groupNo = 1;
                int count = map.Sum(p => p.Value.Count);
                List<Level> levels = Utilities.GetLevelList(doc);

                // スケール設定
                if (SetScale(doc, scale, viewTemplate) == false) {
                    tg.RollBack();
                    return false;
                }

                // 立面図ビューファミリタイプ
                ViewFamilyType viewFamilyType = Utilities.GetViewFamilySectionType(doc);
                FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;
                ViewSheet prevViewSheet = null;
                foreach (KeyValuePair<string, List<MainRebarGroupModel>> markGroups in map) {
                    foreach (MainRebarGroupModel group in markGroups.Value) {
                        if (_progress.UpdateCurrentNumber((int)COLUMNMAINREBAR_SUBTYPE.SHEET, count, groupNo) == false) {
                            tg.RollBack();
                            return false;
                        }
                        if (CreateSheet(doc,
                                        levels,
                                        fsrpcColumnData,
                                        viewTemplate,
                                        viewFamilyType,
                                        draftingTemplate,
                                        viewportType,
                                        dimensionType,
                                        scale,
                                        markGroups.Key,
                                        groupNo,
                                        group,
                                        adjustMin,
                                        adjustMax,
                                        ref prevViewSheet) == false) {
                            tg.RollBack();
                            return false;
                        }
                        groupNo++;
                    }
                }

                // 処理フラグ設定
                opFlag.MainRebar = true;
                App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);

                tg.Assimilate();
            }
            return true;
        }

        /// <summary>
        /// 前回作成ビュー・シート削除
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="oldViewList">既存ビュー一覧</param>
        /// <returns>true：成功、false：失敗</returns>
        bool DeleteOldViewAndSheetList(Document doc, List<View> oldViewList)
        {
            List<ElementId> delIds = (from View view in oldViewList select view.Id).ToList();

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_DELETE_COLUMNMAINREBARPLAN))
            {
                t.Start();

                try
                {
                    doc.Delete(delIds);
                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// シートの生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="levels">レベル一覧</param>
        /// <param name="viewTemplate">ビューテンプレート</param>
        /// <param name="draftingTemplate">製図ビューテンプレート</param>
        /// <param name="viewportType">ビューポートタイプ</param>
        /// <param name="dimType">寸法タイプ</param>
        /// <param name="scale">ビュースケール</param>
        /// <param name="mark">符号</param>
        /// <param name="groupNo">主筋計画グループ番号</param>
        /// <param name="group">主筋計画グループ情報一覧</param>
        /// <param name="adjustMin">調整値（小さい）</param>
        /// <param name="adjustMax">調整値（大きい）</param>
        /// <returns>true：成功、false：失敗</returns>
        private bool CreateSheet(Document doc, List<Level> levels,
                                 FsrpcColumnData fsrpcColumnData,
                                 ViewSection viewTemplate,
                                 ViewFamilyType viewFamilyType,
                                 ViewDrafting draftingTemplate,
                                 ElementType viewportType,
                                 DimensionType dimType,
                                 int scale,
                                 string mark,
                                 int groupNo,
                                 MainRebarGroupModel group,
                                 double adjustMin,
                                 double adjustMax,
                                 ref ViewSheet prevViewSheet)
        {
            using (Transaction t = new Transaction(doc))
            {
                try
                {
                    List<MainRebarColumnModel> columnList = group.GridLocationList.First().ColumnList;
                    if (CreateNecessaryViews(doc,
                                              t,
                                              levels,
                                              fsrpcColumnData,
                                              viewTemplate,
                                              viewFamilyType,
                                              draftingTemplate,
                                              dimType,
                                              scale,
                                              mark,
                                              groupNo,
                                              group,
                                              adjustMin,
                                              out ViewSection view,
                                              out List<Level> levelsOnView,
                                              out ViewPlan keyplan,
                                              out ViewDrafting draft) == false) {
                        return false;
                    }

                    if (CreateViewSheet(doc,
                                        t,
                                        mark,
                                        group,
                                        view,
                                        _titleBlockSymbol,
                                        viewportType,
                                        scale,
                                        levelsOnView,
                                        keyplan,
                                        draft,
                                        columnList,
                                        adjustMin,
                                        adjustMax,
                                        ref prevViewSheet) == false) {
                        return false;
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message + Environment.NewLine + e.StackTrace);
                    return false;
                }
            }
            return true;
        }

        private bool CreateNecessaryViews(Document doc,
                                          Transaction t,
                                          List<Level> levels,
                                          FsrpcColumnData fsrpcColumnData,
                                          ViewSection viewTemplate,
                                          ViewFamilyType viewFamilyType,
                                          ViewDrafting draftingTemplate,
                                          DimensionType dimType,
                                          int scale,
                                          string mark,
                                          int groupNo,
                                          MainRebarGroupModel group,
                                          double adjustMin,
                                          out ViewSection view,
                                          out List<Level> levelsOnView,
                                          out ViewPlan keyplan,
                                          out ViewDrafting draft)
        {
            view = null;
            levelsOnView = null;
            keyplan = null;
            draft = null;
            t.Start(Properties.Resources.TRANS_COLUMNMAINREBARPLAN);
            group.GroupNo = groupNo.ToString(Const.MAINREBARPLAN_MAINREBARGROUP_ZEROPADDING);
            string viewName = string.Format(Const.MAINREBARPLAN_VIEWNAME_FMT, group.GroupNo, mark);
            FamilySymbol targetSymbol;
            BoundingBoxXYZ sectionBox = CreateSectionBox(doc, group.GridLocationList.First());
            view = ViewSection.CreateSection(doc, viewFamilyType.Id, sectionBox);
            view.Name = viewName;
            view.ViewTemplateId = viewTemplate.Id;

            // ビューをトリミング
            view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION).Set(1);
            view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE).Set(0);
            List<MainRebarColumnModel> columnList = group.GridLocationList.First().ColumnList;

            List<ColumnRebarModel> rebarList = new List<ColumnRebarModel>();
            string lowerColumnRebarD = default(string);
            FamilyInstance upperColumn = null, lowerColumn = null;
            bool isSecondColumn, isPenultimate;
            double lowerColumnRebarBottom = default(double);

            LAYER_TYPE originalColumnLayerType;

            for (int i = 0; i < columnList.Count; i++)
            {
                // 符号情報取得
                FamilyInstance columnFamily = columnList[i].Column;
                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                string colMark = columnFamily.Symbol.Name;
                MarkSettingModel markSetting = _projectSetting.MarkSettingList.Find(x => x.Mark == colMark);

                // 柱の下端をオフセットにして主筋ファミリ配置
                LocationPoint p = columnList[i].Column.Location as LocationPoint;

                double columnBottom = ColumnUtilities.GetAbsoluteOffest(columnFamily);
                int layerType;
                isSecondColumn = i == 1;
                isPenultimate = i + 2 == columnList.Count;
                ColumnConvertModel data = fsrpcColumnData.GetColumnData(doc, columnFamily);

                string jointTypeName = markSetting.JointTypeName;
                if (jointTypeName.Equals(Properties.Resources.NAME_JOINTTYPE_SUPERUXSA) == false
                    && jointTypeName.Equals(Properties.Resources.NAME_JOINTTYPE_NXTWO) == false)
                {
                    Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_INVALID_JOINTTYPENAME, colMark));
                    return false;
                }
                string topDiameter = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_REBARDIAMETER)).AsString();
                string btmDiameter = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_REBARDIAMETER)).AsString();

                bool isDivided = columnFamily.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() != default(int);
                bool isLower = false, isUpper = false;
                if (isDivided)
                {
                    string pcname = ColumnUtilities.GetPcName(columnFamily);
                    isUpper = pcname.EndsWith(Const.PCNAME_UPPER_COLUMN);
                    isLower = pcname.EndsWith(Const.PCNAME_LOWER_COLUMN);
                }

                if (columnList.Count == 1)
                {
                    layerType = (int)Const.LAYER_TYPE.BOTTOMANDTOP;
                    upperColumn = null;
                    targetSymbol = _rebarTopAndBtmSymbol;

                    originalColumnLayerType = LAYER_TYPE.BOTTOMANDTOP;
                }
                else if (i == 0)
                {
                    layerType = (int)Const.LAYER_TYPE.BOTTOM;
                    upperColumn = columnList[i + 1].Column;
                    targetSymbol = _rebarBtmSymbol;

                    originalColumnLayerType = LAYER_TYPE.BOTTOM;
                }
                else if (i == columnList.Count - 1)
                {
                    layerType = (int)Const.LAYER_TYPE.TOP;
                    upperColumn = null;
                    targetSymbol = _rebarTopSymbol;

                    originalColumnLayerType = LAYER_TYPE.TOP;
                }
                else
                {
                    // 中間層
                    layerType = (int)Const.LAYER_TYPE.MIDDLE;
                    upperColumn = columnList[i + 1].Column;
                    targetSymbol = _rebarBtmSymbol;

                    originalColumnLayerType = LAYER_TYPE.MIDDLE;
                }

                if (isDivided)
                {
                    // 分割柱
                    if (columnList.Count == 2)
                    {
                        // 元の柱が最上層且つ最下層
                        //layerType = (int)Const.LAYER_TYPE.BOTTOMANDTOP;

                        originalColumnLayerType = LAYER_TYPE.BOTTOMANDTOP;
                        if (i == 0)
                        {
                            // 最上層且つ最下層の下層柱
                            targetSymbol = _rebarBtmSymbol;
                        }
                        else
                        {
                            // 最上層且つ最下層の上層柱→最下層シンボル
                            targetSymbol = _rebarTopAndBtmSymbol;
                        }
                    }
                    else
                    {
                        if (isSecondColumn)
                        {
                            // 最下層の上層柱
                            originalColumnLayerType = LAYER_TYPE.BOTTOM;
                        }
                        else if (isPenultimate)
                        {
                            // 最上層の下層柱
                            originalColumnLayerType = LAYER_TYPE.TOP;
                            targetSymbol = _rebarTopLowerSymbol;
                        }
                    }
                }

                if (Const.SLEEVE_LENGTH_SUPERUX.ContainsKey(btmDiameter) == false
                    || (Const.SLEEVE_LENGTH_SUPERUX.ContainsKey(topDiameter) == false && originalColumnLayerType != LAYER_TYPE.TOP && originalColumnLayerType != LAYER_TYPE.BOTTOMANDTOP)       // 最上層の柱頭径はスリーブ確認不要
                    || Const.FIXEDPLATE_DIAMETER.ContainsKey(topDiameter) == false)
                {
                    Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_INVALID_COL_DIAMETER, columnFamily.Symbol.Name));
                    return false;
                }

                columnList[i].MemberNameList = new List<string>();
                foreach (MainRebarGridLocationModel gridLocation in group.GridLocationList)
                {
                    if (gridLocation == group.GridLocationList.First())
                        continue;
                    columnList[i].MemberNameList.Add(gridLocation.ColumnList[i].Column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString());
                }
                XYZ pt = new XYZ(p.Point.X, p.Point.Z, columnBottom);

                if (targetSymbol.IsActive == false)
                    targetSymbol.Activate();

                FamilyInstance rebarFamily = doc.Create.NewFamilyInstance(pt, targetSymbol, view);
                if (SetParamInFamily(doc,
                                     rebarFamily,
                                     columnFamily,
                                     upperColumn,
                                     lowerColumn,
                                     data,
                                     originalColumnLayerType,
                                     isUpper,
                                     isLower,
                                     jointTypeName,
                                     topDiameter,
                                     btmDiameter,
                                     lowerColumnRebarD,
                                     columnList[i].MemberNameList,
                                     i == 0 ? null : rebarList[i - 1],
                                     out ColumnRebarModel columnRebarModel,
                                     ref lowerColumnRebarBottom) == false)

                {
                    Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_INVALID_COL_LEN
                        , columnFamily.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString()));
                    return false;
                }
                rebarList.Add(columnRebarModel);
                if (isLower == false)
                {
                    // 分割の下層柱の場合は更新しない
                    lowerColumnRebarD = topDiameter;
                }
                lowerColumn = columnFamily;
                columnList[i].Rebar = rebarFamily;
                columnList[i].LayerTypeRebar = layerType;
            }
            for (int i = 0; i < group.GridLocationList.Count; i++)
            {
                MainRebarGridLocationModel grid = group.GridLocationList[i];
                for (int j = 0; j < grid.ColumnList.Count; j++)
                {
                    fsrpcColumnData.SetRebarInfoWithoutTrans(doc, grid.ColumnList[j].Column, rebarList[j]);

                    // 共有パラメータ設定
                    SetRebarSharedParam(columnList[j].LayerTypeRebar, grid.ColumnList[j].Column, rebarList[j], group);
                }
            }
            t.Commit();
            group.View = view;

            // シート生成
            int firstLeveIndex = levels.FindIndex(x => x.Id.IntegerValue == columnList.First().BaseLevelId.IntegerValue);
            Level firstLevel = levels[firstLeveIndex];
            int lastLevelIndex = levels.FindIndex(x => x.Id.IntegerValue == columnList.Last().UpperLevelId.IntegerValue);
            levelsOnView = new List<Level>();
            for (int i = firstLeveIndex; i <= lastLevelIndex; i++)
                levelsOnView.Add(levels[i]);

            // 寸法生成
            CreateDimension(doc, t, view, levels, dimType/*, scale*/, columnList, adjustMin);

            // キープランビュー生成
            double multiple = 0;
            string keyplanName = string.Format(Const.KEYPLAN_VIEWNAME_FMT, firstLevel.Name);
            View keyplanView = Utilities.GetViewByName(doc, keyplanName, typeof(ViewPlan));
            List<Grid> xGrids = Utilities.GetGridList(doc, true, true);
            List<Grid> yGrids = Utilities.GetGridList(doc, false, true);
            GetMinDistance(xGrids, yGrids, out double minXDis, out double minYDis);
            double maxMultiple = GetMaxMultiple(doc, keyplanView, minXDis, minYDis);
            /*
            ViewPlan keyplanTemplate = Utilities.GetViewPlanTemplate(doc, Const.COLUMNMAINREBAR_KEYPLAN_VIEWTEMPLATENAME);
            if (null == keyplanTemplate)
                keyplanTemplate = Utilities.CopyViewPlanTemplate(doc, Const.KEYPLAN_VIEWTEMPLATENAME);
            //*/

            /*
            // 通芯と構造柱以外の物の削除
            if (null != keyplanTemplate)
            {
                List<Element> delElements = new FilteredElementCollector(doc, keyplanTemplate.Id).WhereElementIsNotElementType()
                    .Where(x => x.Category != null && (x.Category.Id.IntegerValue == (int)BuiltInCategory.OST_DetailComponentTags || x.Category.Id.IntegerValue == (int)BuiltInCategory.OST_Dimensions))
                    .ToList();
                doc.Delete(delElements.Select(x => x.Id).ToArray());
            }
            //*/
            if (CreateKeyplanView(doc, t, maxMultiple, firstLevel, group/*, keyplanTemplate*/, ref multiple, out keyplan) == false)
                return false;

            // 定着板凡例生成
            MainRebarColumnModel col = group.GridLocationList.First().ColumnList.Last();
            string topDia = col.Rebar.LookupParameter(Const.REBARFAMILY_PARAM_TOP_MAINDIAMETER).AsString();
            if (CreateFixedPlateView(doc, t, group.GroupNo, Const.FIXEDPLATE_DIAMETER[topDia], draftingTemplate, _fixedPlateLegendSymbol, out draft) == false)
                return false;

            return true;
        }

        void GetMinDistance(List<Grid> xGrids, List<Grid> yGrids, out double minXDis, out double minYDis)
        {
            minXDis = double.MaxValue;
            minYDis = double.MaxValue;
            for (int i = 0; i < xGrids.Count - 1; i++)
            {
                Grid currentGrid = xGrids[i];
                Grid nextGrid = xGrids[i + 1];
                Line currentGridLine = currentGrid.Curve as Line;
                Line nextGridLine = nextGrid.Curve as Line;
                if (null != currentGridLine && null != nextGridLine && minXDis > nextGridLine.Distance(currentGridLine.Origin))
                    minXDis = nextGridLine.Distance(currentGridLine.Origin);
            }
            for (int i = 0; i < yGrids.Count - 1; i++)
            {
                Grid currentGrid = yGrids[i];
                Grid nextGrid = yGrids[i + 1];
                Line currentGridLine = currentGrid.Curve as Line;
                Line nextGridLine = nextGrid.Curve as Line;
                if (null != currentGridLine && null != nextGridLine && minYDis > nextGridLine.Distance(currentGridLine.Origin))
                    minYDis = nextGridLine.Distance(currentGridLine.Origin);
            }
        }

        double GetMaxMultiple(Document doc, View keyplanView, double minXDis, double minYDis)
        {
            double maxMultiple = 0;
            List<FamilyInstance> cols = Utilities.GetFamilyInstanceList(doc, BuiltInCategory.OST_DetailComponents, Const.KEYPLAN_COLUMN_FAMILYNAME);
            if (cols.Any())
            {
                FamilyInstance col = cols.First();
                double width = col.LookupParameter(Const.KEYPLAN_PARAM_WIDTH).AsDouble();
                double length = col.LookupParameter(Const.KEYPLAN_PARAM_LENGTH).AsDouble();
                double cornerGuardLen = col.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LENGTH).AsDouble();
                double castSize = col.LookupParameter(Const.KEYPLAN_PARAM_CAST_SIZE).AsDouble();
                double maxX = minXDis / (width + Math.Max(cornerGuardLen, castSize) * 2);
                double maxY = minYDis / (length + Math.Max(cornerGuardLen, castSize) * 2);
                maxMultiple = Math.Min(maxX, maxY);
                for (int i = 0; maxMultiple <= Const.KEYPLAN_SCALE_MULTIPLE_MAX; i++)
                {
                    double multiple = Const.KEYPLAN_SCALE_MULTIPLE_MIN + i * Const.KEYPLAN_SCALE_MULTIPLE_STEP;
                    if (multiple <= maxX && multiple <= maxY)
                        maxMultiple = multiple;
                    else
                        break;
                }
            }
            return maxMultiple;
        }

        /// <summary>
        /// 主筋の共有パラメータの設定
        /// </summary>
        /// <param name="column">構造柱</param>
        /// <param name="rebarInfo">主筋情報</param>
        void SetRebarSharedParam(int layerType, FamilyInstance column, ColumnRebarModel rebarInfo, MainRebarGroupModel group)
        {
            column.LookupParameter(Const.REBAR_PARAM_THROUGHLENGTH).Set(rebarInfo.ThroughLength);

            // 中止まり筋長さがない場合は設定しない
            if (rebarInfo.CutoffLength != default(double))
                column.LookupParameter(Const.REBAR_PARAM_CUTOFFLENGTH).Set(rebarInfo.CutoffLength);
            column.LookupParameter(Const.REBAR_PARAM_MAINREBARGROUP).Set(group.GroupNo);
            column.LookupParameter(Const.REBAR_PARAM_LAYERTYPE).Set(layerType);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_TOPNUM).Set(rebarInfo.SubRebarTopCount);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_BOTTOMNUM).Set(rebarInfo.SubRebarBottomCount);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_XLENGTH).Set(rebarInfo.SubRebarLengthX);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_YLENGTH).Set(rebarInfo.SubRebarLengthY);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_BOTTOMX).Set(rebarInfo.SubRebarBottomX);
            column.LookupParameter(Const.REBAR_PARAM_SUBREBAR_BOTTOMY).Set(rebarInfo.SubRebarBottomY);
        }

        /// <summary>
        /// ビューシートの作成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="mark">符号</param>
        /// <param name="group">主筋計画グループ</param>
        /// <param name="view">断面図</param>
        /// <param name="titleBlock">タイトルブロック</param>
        /// <param name="viewportType">ビューポートタイプ</param>
        /// <param name="scale">ビュースケール</param>
        /// <param name="levels">レベル一覧（対象柱のレベルのみ）</param>
        /// <param name="keyplan">キープランビュー</param>
        /// <param name="draft"></param>
        /// <param name="columnList">主筋柱一覧</param>
        /// <param name="adjustMin">調整値（小さい）</param>
        /// <param name="adjustMax">調整値（大きい）</param>
        /// <returns>true：成功、false：失敗</returns>
        bool CreateViewSheet(Document doc,
                             Transaction t,
                             string mark,
                             MainRebarGroupModel group,
                             ViewSection view,
                             FamilySymbol titleBlock,
                             ElementType viewportType,
                             int scale,
                             List<Level> levels,
                             ViewPlan keyplan,
                             ViewDrafting draft,
                             List<MainRebarColumnModel> columnList,
                             double adjustMin,
                             double adjustMax,
                             ref ViewSheet prevViewSheet)
        {
            bool isFirstFrame = null == prevViewSheet;
            ViewSheet sheet = null;
            if (isFirstFrame)
            {
                // シート作成
                t.Start(Properties.Resources.TRANS_COLUMNMAINREBARPLAN);
                sheet = ViewSheet.Create(doc, titleBlock.Id);
                sheet.Name = string.Format(Const.MAINREBARPLAN_SHEETNAME_FMT, group.GroupNo);
                sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.MAINREBARPLAN_SHEETNO_FMT, group.GroupNo));
                sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.MAINREBARPLAN_SHEET_PURPOSE);
                t.Commit();
            }
            else
            {
                sheet = prevViewSheet;
            }

            // 1つ目のビュー貼り付け
            int testIndex = isFirstFrame ? 0 : 1;
            if (PlaceViewport(doc,
                              t,
                              view,
                              sheet,
                              Const.GetMainRebarPlanViewSheetPosition(testIndex),
                              viewportType,
                              out Viewport viewport,
                              null) == false)
                return false;

            BoundingBoxXYZ lastBBox = null;
            BoundingBoxXYZ firstBBox = null;
            List<int> divIndexList = new List<int>();

            int startIndex = 0;
            int divIndexIndex = 0;

            // ビュー分割する必要あり
            List<ViewSection> viewList = new List<ViewSection> { view };
            if (Utilities.IsViewInsideBlock(viewport.GetBoxOutline(), Const.MAINREBARPLAN_VIEWPORT_BOX[6 + testIndex]) == false)
            {
                ///*
                try {
                    divIndexList = GetDivideViewPosition(doc, view, viewport, group, mark, levels);
                }
                catch {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_MAINREBAR_DIVSIZE_OVER);
                    return false;
                }
                if (divIndexList.Count > 0)
                {
                    if (divIndexList.Count > Const.MAINREBARPLAN_VIEWNUM_PERSHEET - 1)
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_MAINREBAR_DIVSIZE_OVER);
                        return false;
                    }
                    // その分だけビューコピー
                    foreach (int divIndex in divIndexList)
                    {
                        t.Start();
                        ElementId id = view.Duplicate(ViewDuplicateOption.WithDetailing);
                        t.Commit();
                        viewList.Add(doc.GetElement(id) as ViewSection);
                    }

                    startIndex = 0;
                    divIndexIndex = 0;

                    // ビューのセクションと名称を更新
                    //t.Start();
                    for (int i = 0; i < viewList.Count; i++)
                    {
                        ViewSection viewSection = viewList[i];
                        if (UpdateCropBox(
                            doc,
                            viewSection,
                            group,
                            mark,
                            levels[startIndex],
                            (divIndexIndex >= divIndexList.Count ? levels.Last() : levels[divIndexList[divIndexIndex]]),
                            out BoundingBoxXYZ box,
                            true) == false)
                            return false;

                        startIndex = divIndexIndex >= divIndexList.Count ? levels.Count - 1 : divIndexList[divIndexIndex];
                        divIndexIndex++;
                    }
                }
                //*/
                // シートの上部に収めないので、新しいシートを生成
                if (isFirstFrame == false)
                {
                    isFirstFrame = true;
                    // シート作成
                    t.Start(Properties.Resources.TRANS_COLUMNMAINREBARPLAN);
                    sheet = ViewSheet.Create(doc, titleBlock.Id);
                    sheet.Name = string.Format(Const.MAINREBARPLAN_SHEETNAME_FMT, group.GroupNo);
                    sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.MAINREBARPLAN_SHEETNO_FMT, group.GroupNo));
                    sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.MAINREBARPLAN_SHEET_PURPOSE);
                    t.Commit();
                    prevViewSheet = null;
                }
            }
            else
            {
                if (isFirstFrame)
                    prevViewSheet = sheet;
                else
                {
                    prevViewSheet = null;
                    t.Start(Properties.Resources.TRANS_COLUMNMAINREBARPLAN);
                    sheet.Name = string.Format("{0}～{1}", sheet.Name, group.GroupNo);
                    string sheetNo = sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).AsString();
                    sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format("{0}～{1}", sheetNo, group.GroupNo));
                    t.Commit();
                }
            }

            // タグ配置とビューポート位置調整
            startIndex = 0;
            divIndexIndex = 0;

            for (int i = 0; i < viewList.Count; i++)
            {
                // タグ配置
                t.Start();
                for (int j = 0; j < columnList.Count; j++)
                {
                    CreateTag(
                        doc,
                        viewList[i],
                        (j == columnList.Count - 1),
                        columnList[j],
                        levels,
                        levels[startIndex],
                        (divIndexIndex >= divIndexList.Count ? levels.Last() : levels[divIndexList[divIndexIndex]]),
                        adjustMin, adjustMax);

                }
                t.Commit();


                // ビューポート貼り付け
                if (i == 0)
                {
                    if (PlaceViewport(doc,
                                      t,
                                      viewList[i],
                                      sheet,
                                      GetMainRebarPlanViewSheetPosition(isFirstFrame ? 0 : 1),
                                      viewportType,
                                      out viewport,
                                      viewport.Id) == false) {
                        return false;
                    }

                    firstBBox = viewport.get_BoundingBox(sheet);
                }
                else
                {
                    if (PlaceViewport(doc,
                                      t,
                                      viewList[i],
                                      sheet,
                                      GetMainRebarPlanViewSheetPosition(i),
                                      viewportType,
                                      out viewport,
                                      null) == false) {
                        return false;
                    }

                    //// 下端を最初のビューポートに合わせる
                    //BoundingBoxXYZ currentBox = viewport.get_BoundingBox(sheet);

                    //XYZ trans = new XYZ(0, firstBBox.Min.Y - currentBox.Min.Y, 0);

                    //t.Start();
                    //ElementTransformUtils.MoveElement(doc, viewport.Id, trans);
                    //t.Commit();

                }

                if (i == viewList.Count - 1)
                {
                    lastBBox = viewport.get_BoundingBox(sheet);
                }

                startIndex = divIndexIndex >= divIndexList.Count ? levels.Count - 1 : divIndexList[divIndexIndex];
                divIndexIndex++;
            }

            t.Start("図面枠の縮尺表示設定");
            // 図面枠の縮尺表示設定
            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_SCALESTRING).Set(string.Format(Const.TITLEBLOCK_VAL_SCALEFMT, scale));
            IEnumerable<Element> elements = new FilteredElementCollector(doc).WherePasses(new FamilyInstanceFilter(doc, titleBlock.Id)).Where(p => p.OwnerViewId == sheet.Id);
            if (null != elements && elements.Count() > 0)
            {
                Element element = elements.First();
                element.LookupParameter(isFirstFrame ? Const.COLUMN_PARAM_MARK : Const.COLUMN_PARAM_MARK2).Set(mark);
                element.LookupParameter(isFirstFrame ? Const.MAINREBARTITLEBLOCK_PARAM_QUANTITY : Const.MAINREBARTITLEBLOCK_PARAM_QUANTITY2)
                    .Set(string.Format(Const.MAINREBARTITLEBLOCK_PARAMVAL_QUANTITY_FMT, group.GridLocationList.Count));
            }
            t.Commit();

            if (PlaceFixedPlateLegend(isFirstFrame, doc, t, draft, sheet, viewportType, out Viewport fixedPlateViewport) == false) {
                return false;
            }

            if (PlaceKeyplan(isFirstFrame, doc, t, sheet, GetMainRebarPlanViewSheetPosition(0), keyplan, viewportType, out Viewport keyplanViewport) == false) {
                return false;
            }
            return true;
        }

        /// <summary>
        /// タグの作成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="view">断面図</param>
        /// <param name="isRebarTop">最上階の構造柱フラグ</param>
        /// <param name="model">主筋計画図の構造柱の情報</param>
        /// <param name="levels">レベル一覧</param>
        /// <param name="startLevel">最下階</param>
        /// <param name="lastLevel">最上階</param>
        /// <param name="adjustMin">調整値（小さい）</param>
        /// <param name="adjustMax">調整値（大きい）</param>
        private void CreateTag(Document doc,
                               ViewSection view,
                               bool isRebarTop,
                               MainRebarColumnModel model,
                               List<Level> levels,
                               Level startLevel,
                               Level lastLevel,
                               double adjustMin,
                               double adjustMax)
        {
            // ビューの範囲内の柱か
            if (model.UpperLevelElevation <= startLevel.Elevation || model.BaseLevelElevation >= lastLevel.Elevation)
                return;

            BoundingBoxXYZ box = model.Column.get_BoundingBox(view);
            XYZ min = box.Min;
            XYZ max = box.Max;
            XYZ mid = new XYZ((min.X + max.X) / 2, (min.Y + max.Y) / 2, (min.Z + max.Z) / 2);

            // コピーされたビューでこの柱の鉄筋インスタンスを検索
            Element rebar = Utilities.GetElementListOnView(doc, view, BuiltInCategory.OST_DetailComponents).FindAll(
                x => x.GetType() == typeof(FamilyInstance) &&
                (x as FamilyInstance).Symbol.FamilyName == MAINREBARPLAN_REBAR_FAMILYNAME &&
                x.LookupParameter(REBARFAMILY_PARAM_COLUMNREPRESENTATIVE).AsString() == ColumnUtilities.GetPcName(model.Column)).First();

            Reference rebarRef = new Reference(rebar);

            // ㉔ 部材名称タグ
            // ㉕ 構造柱タグ
            // ㉖ コンクリート強度
            IndependentTag rebarTag = IndependentTag.Create(doc,
                                                            view.Id,
                                                            rebarRef,
                                                            false,
                                                            TagMode.TM_ADDBY_CATEGORY,
                                                            TagOrientation.Vertical,
                                                            new XYZ(mid.X - adjustMin * 3, min.Y, mid.Z + adjustMin));
            if (null != rebarTag)
            {
                FamilySymbol rebarTagType = (model.MemberNameList.Count == 0 || model.MemberNameList.Count > 9) ? _rebarTagWoListSymbol : _rebarTagWListSymbol;
                rebarTag.ChangeTypeId(rebarTagType.Id);
            }

            // ㉗ 鉄筋情報
            IndependentTag columnTopTag = IndependentTag.Create(doc,
                                                                view.Id,
                                                                rebarRef,
                                                                false,
                                                                TagMode.TM_ADDBY_CATEGORY,
                                                                TagOrientation.Horizontal,
                                                                new XYZ(max.X + adjustMin * 4.5, max.Y, max.Z - adjustMin * 0.5)
                                                                );
            columnTopTag?.ChangeTypeId(_columnTopTagSymbol.Id);
            IndependentTag columnBtmTag = IndependentTag.Create(doc,
                                                                view.Id,
                                                                rebarRef,
                                                                false,
                                                                TagMode.TM_ADDBY_CATEGORY,
                                                                TagOrientation.Horizontal,
                                                                new XYZ(max.X + adjustMin * 4.5, min.Y, min.Z + adjustMin * 0.5)
                                                                );
            if (null != columnBtmTag) {
                columnBtmTag.ChangeTypeId(_columnBtmTagSymbol.Id);
            }

            // ㉘ 継手名称
            IndependentTag jointTag = IndependentTag.Create(doc, view.Id, rebarRef, false
                , TagMode.TM_ADDBY_CATEGORY, TagOrientation.Vertical
                , new XYZ(min.X - adjustMin * 1.5, min.Y, min.Z + adjustMin));
            if (null != jointTag)
                jointTag.ChangeTypeId(_jointTagSymbol.Id);

            // ㉙ 定着板名称
            if (isRebarTop)
            {
                BoundingBoxXYZ rebarBox = rebar.get_BoundingBox(view);
                // エラーが発生しないように一時対応
                if (null == rebarBox)
                    rebarBox = box;
                // 柱の下端のＺ座標の取得
                ElementId lvlId = model.Column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId();
                double lvlLoc = levels.Find(p => p.Id == lvlId).Elevation;
                double lvlOffset = model.Column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble();
                // 柱の下端から定着板までの高さの取得
                double rebarBtm = model.Rebar.LookupParameter(Const.REBARFAMILY_PARAM_REBARBOTTOM).AsDouble();
                double throughLen = model.Rebar.LookupParameter(Const.REBARFAMILY_PARAM_THROUGHLENGTH).AsDouble();
                double fixedPlateZ = lvlLoc + lvlOffset + rebarBtm + throughLen;
                IndependentTag fixedPlateTag = IndependentTag.Create(doc, view.Id, rebarRef, false
                    , TagMode.TM_ADDBY_CATEGORY, TagOrientation.Horizontal
                    , new XYZ(rebarBox.Max.X + adjustMax * 2, rebarBox.Max.Y, fixedPlateZ + adjustMax));
                if (null != fixedPlateTag)
                {
                    fixedPlateTag.ChangeTypeId(_fixedPlateTagSymbol.Id);
                    fixedPlateTag.HasLeader = true;
                    fixedPlateTag.LeaderEndCondition = LeaderEndCondition.Free;
                    fixedPlateTag.LeaderElbow = new XYZ(rebarBox.Max.X + adjustMax, rebarBox.Max.Y, fixedPlateZ + adjustMax);
                    Parameter param = rebar.LookupParameter(Const.REBARFAMILY_PARAM_REBARLOC);
                    // 定着版のX座標：配筋の端から1番目の配筋位置の調整が必要
                    fixedPlateTag.LeaderEnd = new XYZ(rebarBox.Max.X - (null == param ? 0 : param.AsDouble()), rebarBox.Max.Y, fixedPlateZ);
                }
            }

            // ㉚ レベル高さからスラブ上端の差分
            if (model.ConvertModel.BaseModel.BaseElemType == ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR)
            {
                FamilyInstance anno = doc.Create.NewFamilyInstance(
                    new XYZ(max.X + adjustMin * 0.5, min.Y, min.Z + adjustMin / 2)
                    , _floorOffsetAnnoSymbol, view);
                string strOffset = (model.ConvertModel.BaseModel.Offset == 0 ? Properties.Resources.STR_PLUSMINUS : string.Empty) +
                    UnitUtils.ConvertFromInternalUnits(model.ConvertModel.BaseModel.Offset, UnitTypeId.Millimeters).ToString("N0");
                anno.LookupParameter(Const.ANNO_PARAM_FLOOROFFSET).Set(strOffset);
            }
            // ㉛ バンドプレートで下端決定した注釈
            else if (model.ConvertModel.BaseModel.BaseElemType == ColumnBaseConvertModel.BASEELEM_TYPE.DIAPHRAGM)
            {
                doc.Create.NewFamilyInstance(
                    new XYZ(max.X + adjustMin, min.Y, min.Z + adjustMin * 2.5)
                    , _bandPlateAnnoSymbol, view);
            }
        }

        /// <summary>
        /// 寸法の作成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="view">断面図</param>
        /// <param name="levels">レベル一覧</param>
        /// <param name="dimensionType">寸法タイプ</param>
        /// <param name="scale">スケール</param>
        /// <param name="columnList">主筋計画図の柱一覧</param>
        /// <param name="adjustMin">調整値（小さい値）</param>
        private void CreateDimension(Document doc,
                                     Transaction t,
                                     ViewSection view,
                                     List<Level> levels,
                                     DimensionType dimensionType/*, int scale*/,
                                     List<MainRebarColumnModel> columnList,
                                     double adjustMin)
        {
            double interval = Const.DIMENSION_INTERVAL/* * scale*/;
            double minX = double.MaxValue;
            double maxX = double.MinValue;
            double minZ = double.MaxValue;
            double maxZ = double.MinValue;
            ColumnDimension lvlDim = new ColumnDimension() { DimType = dimensionType, };
            ColumnDimension clearanceDim = new ColumnDimension() { DimType = dimensionType, };
            ColumnDimension overDim = new ColumnDimension() { DimType = dimensionType, };
            ColumnDimension fixedPlateDim = new ColumnDimension() { DimType = dimensionType, };
            List<ColumnDimension> diaphragmDims = new List<ColumnDimension>();
            List<ColumnDimension> slabDims = new List<ColumnDimension>();
            List<ColumnDimension> diaDims = new List<ColumnDimension>();
            List<ColumnDimension> midRebarDims = new List<ColumnDimension>();
            List<ColumnDimension> slabColDims = new List<ColumnDimension>();
            List<ColumnDimension> rebarColDims = new List<ColumnDimension>();
            List<ColumnDimension> diffRebarDims = new List<ColumnDimension>();

            #region 寸法の要素の調整
            // ④ レベル間寸法
            ///*
            lvlDim = new ColumnDimension()
            {
                Left = levels.FindAll(x => x.get_BoundingBox(view) != null).Min(x => x.get_BoundingBox(view).Min.X) - interval,
                Top = levels.Last().Elevation,
                Btm = levels.First().Elevation,
                Arr = Utilities.CreateRefArrayAll(levels.Select(x => (x as Element)).ToList()),
                DimType = dimensionType,
            };//*/

#if DEBUG
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
#endif
            for (int i = 0; i < columnList.Count; i++)
            {
                MainRebarColumnModel column = columnList[i];
                ColumnConvertModel convertModel = column.ConvertModel;
                if (null == convertModel)
                    continue;
                // 下端を決定した要素の取得
                int baseEleId = convertModel.BaseModel.BaseElementId;
                Element baseEle = null;

                Reference baseEleTopRef = null;
                Reference baseEleBtmRef = null;

                ColumnBaseConvertModel.BASEELEM_TYPE type = convertModel.BaseModel.BaseElemType;
                if (baseEleId != -1)
                {
                    ElementId elementId = new ElementId(baseEleId);
                    baseEle = doc.GetElement(elementId);
                    if (null != baseEle)
                    {
                        //if (!view.IsElementVisibleInView(baseEle))
                        {
                            t.Start("寸法生成");
                            view.SetWorksetVisibility(baseEle.WorksetId, WorksetVisibility.Visible);
                            t.Commit();
                        }

                        XYZ columnPos = (column.Column.Location as LocationPoint).Point;
                        double baseElemTopZ = column.BaseLevelElevation + column.ConvertModel.BaseModel.Offset;
                        double baseElemBottomZ = column.BaseLevelElevation + column.ConvertModel.BaseModel.BottomOffset;
                        t.Start("詳細線分作成");
                        baseEleTopRef = Utilities.CreateDetailLineReference(columnPos, baseElemTopZ, view);
                        baseEleBtmRef = Utilities.CreateDetailLineReference(columnPos, baseElemBottomZ, view);
                        t.Commit();
                    }
                }
                // 柱の上端・下端の取得
                GeomUtilities.GetTopBottomFaceForReference(column.Column, view, out PlanarFace colTop, out PlanarFace colBtm);
                BoundingBoxXYZ colBox = column.Column.get_BoundingBox(view);
                minX = Math.Min(minX, colBox.Min.X);
                maxX = Math.Max(maxX, colBox.Max.X);
                if (i == 0)
                    minZ = Math.Min(minZ, colBox.Min.Z);
                if (i == columnList.Count - 1)
                    maxZ = Math.Max(maxZ, colBox.Max.Z);
                // ダイヤフラムの上端・下端の取得
                int diaId = convertModel.DiaphragmModel.DiaphragmId;
                Element diaEle = null;
                Reference diaTop = null;
                Reference diaBtm = null;
                Reference stiffenerTop = null;
                Reference stiffenerBtm = null;
                if (diaId != -1)
                {
                    diaEle = doc.GetElement(new ElementId(diaId));
                    if (null != diaEle && diaEle is FamilyInstance instance)
                    {
                        diaTop = instance.GetReferenceByName(Const.DIAPHRAGM_REF_DIAPHRAGM_TOP);
                        diaBtm = instance.GetReferenceByName(Const.DIAPHRAGM_REF_DIAPHRAGM_BTM);
                        stiffenerTop = instance.GetReferenceByName(Const.DIAPHRAGM_REF_STIFFENER_TOP);
                        stiffenerBtm = instance.GetReferenceByName(Const.DIAPHRAGM_REF_STIFFENER_BOTTOM);
                    }
                }
                // 主筋の上端・下端の取得
                BoundingBoxXYZ rebarBox = column.Rebar.get_BoundingBox(view);
                Reference rebarTop = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_REBAR_TOP);
                Reference rebarBtm = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_REBAR_BTM);

                // ⑤ 床とのクリアランス
                // ⑥ 柱コンクリート高さ
                // ⑦ 柱コンクリート上端～上階スラブ上端
                ///*
                if (null != baseEleTopRef)
                {
                    //if (view.IsElementVisibleInView(baseEle))
                    {
                        if (type == ColumnBaseConvertModel.BASEELEM_TYPE.DIAPHRAGM)
                        {
                            if (null != diaTop)
                                clearanceDim.Arr.Append(diaTop);
                        }
                        else if (type != ColumnBaseConvertModel.BASEELEM_TYPE.BOTTOMCOLUMN)
                        {
                            if (null != baseEleTopRef)
                                clearanceDim.Arr.Append(baseEleTopRef);
                        }
                    }
#if DEBUG
                    if (null != baseEleTopRef)
                        builder.AppendLine(string.Format("baseEleId={0}, baseEleEdgeTop={1}, visible={2}, createdPhaseId={3}", baseEle.Id, baseEleTopRef.ConvertToStableRepresentation(doc), view.IsElementVisibleInView(baseEle), baseEle.CreatedPhaseId));
#endif
                }
                if (null != colBtm)
                {
                    //if (view.IsElementVisibleInView(column.Column))
                    clearanceDim.Arr.Append(colBtm.Reference);
#if DEBUG
                    builder.AppendLine(string.Format("colId={0}, colBtm={1}, visible={2}, createdPhaseId={3}, faceNormal={4}", column.Column.Id, colBtm.Reference.ConvertToStableRepresentation(doc), view.IsElementVisibleInView(column.Column), column.Column.CreatedPhaseId, colBtm.FaceNormal));
#endif
                }
                if (null != colTop)
                {
                    //if (view.IsElementVisibleInView(column.Column))
                    clearanceDim.Arr.Append(colTop.Reference);
#if DEBUG
                    builder.AppendLine(string.Format("colId={0}, colTop={1}, visible={2}, createdPhaseId={3}, faceNormal={4}", column.Column.Id, colTop.Reference.ConvertToStableRepresentation(doc), view.IsElementVisibleInView(column.Column), column.Column.CreatedPhaseId, colTop.FaceNormal));
#endif
                }//*/


                string pcName = ColumnUtilities.GetPcName(column.Column);

                // ⑧ 柱コンクリート上端～下部バンドプレート下端（逃げ高さ）
                // ⑨ ダイヤフラム高さ（全体）
                ///*
                ColumnDimension diaphragmDim = new ColumnDimension() { DimType = dimensionType, };
                if (!pcName.EndsWith(Const.PCNAME_LOWER_COLUMN))      // 分割の下層柱なら⑧⑨寸法作成しない
                {
                    if (null != colTop)
                        diaphragmDim.Arr.Append(colTop.Reference);
                    if (null != diaBtm)
                        diaphragmDim.Arr.Append(diaBtm);
                    if (null != diaTop)
                        diaphragmDim.Arr.Append(diaTop);
                    diaphragmDims.Add(diaphragmDim);
                }
                //*/

                // ⑩ スラブ厚さ
                ///*
                if (type == ColumnBaseConvertModel.BASEELEM_TYPE.FLOOR)
                {
                    ColumnDimension slabDim = new ColumnDimension() { DimType = dimensionType, };
                    if (null != baseEleBtmRef/* && view.IsElementVisibleInView(baseEle)*/)
                        slabDim.Arr.Append(baseEleBtmRef);
                    if (null != baseEleTopRef/* && view.IsElementVisibleInView(baseEle)*/)
                        slabDim.Arr.Append(baseEleTopRef);
                    slabDims.Add(slabDim);
                }//*/

                // ⑪ 下部バンドプレート高さ
                // ⑫ 鉛直スチフナ高さ
                // ⑬ 上部バンドプレート高さ
                ///*
                ColumnDimension diaDim = new ColumnDimension() { DimType = dimensionType, };
                if (null != diaBtm)
                    diaDim.Arr.Append(diaBtm);
                if (null != stiffenerBtm)
                    diaDim.Arr.Append(stiffenerBtm);
                if (null != stiffenerTop)
                    diaDim.Arr.Append(stiffenerTop);
                if (null != diaTop)
                    diaDim.Arr.Append(diaTop);
                diaDims.Add(diaDim);//*/

                // ⑭ 中止まり筋長さ
                ///*
                Parameter param = column.Rebar.LookupParameter(Const.REBARFAMILY_PARAM_CUTOFFDISPLAY);
                // 中止まり筋ある場合
                if (null != param && param.AsInteger() == 1)
                {
                    ColumnDimension midRebarDim = new ColumnDimension() { DimType = dimensionType, };
                    if (column.LayerTypeRebar == (int)Const.LAYER_TYPE.TOP || column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOMANDTOP)
                    {
                        Reference btm = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_REBAR_MID_TOP_LVL);
                        if (null != btm)
                            midRebarDim.Arr.Append(btm);
                        if (null != rebarTop)
                            midRebarDim.Arr.Append(rebarTop);
                    }
                    else
                    {
                        if (null != rebarBtm)
                            midRebarDim.Arr.Append(rebarBtm);
                        Reference top = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_REBAR_MID_OTHER_LVL);
                        if (null != top)
                            midRebarDim.Arr.Append(top);
                    }
                    midRebarDims.Add(midRebarDim);
                }//*/

                // ⑮ スラブ上端～主筋下端（最下層）
                // ⑯ 主筋下端～コンクリート上端（最下層・中間層）
                // ⑰ 柱コンクリート上端～上階スラブ上端
                // ⑱ スラブ上端～下階主筋上端（中間層）
                ///*
                ColumnDimension slabColDim = new ColumnDimension() { DimType = dimensionType, };
                if (column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOM || column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOMANDTOP)
                {
                    if (type == ColumnBaseConvertModel.BASEELEM_TYPE.DIAPHRAGM)
                    {
                        if (null != diaTop)
                            clearanceDim.Arr.Append(diaTop);
                    }
                    else
                    {
                        if (null != baseEleTopRef/* && view.IsElementVisibleInView(baseEle)*/)
                            slabColDim.Arr.Append(baseEleTopRef);
                    }
                }
                if (null != rebarBtm)
                    slabColDim.Arr.Append(rebarBtm);
                if (null != colTop)
                    slabColDim.Arr.Append(colTop.Reference);
                // →→⑰⑱ 上階スラブ上端
                // 分割柱の下層柱以外で上階スラブ上端追加
                if (pcName.EndsWith(Const.PCNAME_LOWER_COLUMN) == false && (i <= columnList.Count - 2)
                    && (column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOM || column.LayerTypeRebar == (int)Const.LAYER_TYPE.MIDDLE))
                {
                    MainRebarColumnModel upperCol = columnList[i + 1];
                    Element element = doc.GetElement(new ElementId(upperCol.ConvertModel.BaseModel.BaseElementId));
                    if (null != element)
                    {
                        //if (!view.IsElementVisibleInView(element))
                        {
                            t.Start("寸法生成");
                            view.SetWorksetVisibility(element.WorksetId, WorksetVisibility.Visible);
                            t.Commit();
                        }

                        XYZ upperColumnPos = (upperCol.Column.Location as LocationPoint).Point;
                        double baseModelZ = upperCol.ConvertModel.BaseModel.Offset + upperCol.BaseLevelElevation;
                        t.Start("詳細線分作成");
                        Reference upperBaseEleTopRef = CreateDetailLineReference(upperColumnPos, baseModelZ, view);
                        t.Commit();
                        if (upperBaseEleTopRef != null)
                            slabColDim.Arr.Append(upperBaseEleTopRef);
                    }
                }
                // →→⑱ 下階主筋上端（中間層）
                //if (i >= 1 && (column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOM || column.LayerTypeRebar == (int)Const.LAYER_TYPE.MIDDLE))
                {
                    //MainRebarColumnModel lowerCol = columnList[i - 1];
                    // 自身の主筋上端
                    Reference lowerBtm = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_REBAR_TOP);
                    if (null != lowerBtm)
                        slabColDim.Arr.Append(lowerBtm);
                }
                slabColDims.Add(slabColDim);//*/

                // ⑲ 通し筋長さ
                // ⑳ 下階主筋上端～主筋下端（中間層・最上層）
                ///*
                if (null != rebarBtm)
                    overDim.Arr.Append(rebarBtm);
                if (null != rebarTop)
                    overDim.Arr.Append(rebarTop);//*/

                // ㉒ 定着板頭部高さ（最上層）
                ///*
                if (column.LayerTypeRebar == (int)Const.LAYER_TYPE.TOP || column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOMANDTOP)
                {
                    Reference btm = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_FIXEDPLATE_BTM);
                    if (null != btm)
                        fixedPlateDim.Arr.Append(btm);
                    if (null != rebarTop)
                        fixedPlateDim.Arr.Append(rebarTop);
                    fixedPlateDim.Left = (null == rebarBox ? colBox.Max.X : rebarBox.Max.X) + adjustMin / 2;
                }//*/

                // ⑯ 主筋下端～コンクリート上端（最下層・中間層）
                // ㉑ 柱コンクリート上端～主筋上端（最上層）
                // ㉓ 背面かぶり厚さ（最上層）
                ///*
                ColumnDimension rebarColDim = new ColumnDimension() { DimType = dimensionType, };
                if (null != rebarBtm)
                    rebarColDim.Arr.Append(rebarBtm);
                if (null != colTop)
                    rebarColDim.Arr.Append(colTop.Reference);
                if (column.LayerTypeRebar == (int)Const.LAYER_TYPE.TOP || column.LayerTypeRebar == (int)Const.LAYER_TYPE.BOTTOMANDTOP)
                {
                    if (null != rebarTop)
                        rebarColDim.Arr.Append(rebarTop);
                    if (null != stiffenerTop)
                        rebarColDim.Arr.Append(stiffenerTop);
                }
                rebarColDims.Add(rebarColDim);//*/

                // ㉔主筋差分の寸法
                bool isDiffThrough2 = column.Rebar.LookupParameter(Const.REBAR_PARAM_DIFFTHROUGH2).AsInteger() == 1;
                bool isDiffThrough7 = column.Rebar.LookupParameter(Const.REBAR_PARAM_DIFFTHROUGH7).AsInteger() == 1;
                Reference diffRebarBtm = column.Rebar.GetReferenceByName(Const.MAINREBARPLAN_DIFF_REBAR_BTM);
                if ((isDiffThrough2 || isDiffThrough7) && null != rebarBtm && null != diffRebarBtm)
                {
                    ColumnDimension diffRebarDim = new ColumnDimension() { DimType = dimensionType, };
                    diffRebarDim.Arr.Append(rebarBtm);
                    diffRebarDim.Arr.Append(diffRebarBtm);
                    diffRebarDims.Add(diffRebarDim);
                }
            }
            #endregion 寸法の要素の調整

            #region 寸法位置の調整
            //////// 柱の左側 ////////
            // ⑩ スラブ厚さ
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in slabDims)
                {
                    dim.Left = minX - adjustMin * 2.5;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    Dimension ele = dim.CreateDimension(doc, view);
#if DEBUG
                    builder.AppendLine(string.Format("left={0}, locX={1}", dim.Left
                        , ele == null ? "null" : (ele.Curve as Line).Origin.X.ToString()));
#endif
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１０）スラブ厚さ寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑪ 下部バンドプレート高さ
            // ⑫ 鉛直スチフナ高さ
            // ⑬ 上部バンドプレート高さ
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in diaDims)
                {
                    dim.Left = minX - adjustMin * 3;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    dim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１１）～１３）ダイヤフラム寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑧ 柱コンクリート上端～下部バンドプレート下端（逃げ高さ）
            // ⑨ ダイヤフラム高さ（全体）
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in diaphragmDims)
                {
                    dim.Left = minX - adjustMin * 3.5;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    dim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：８）逃げ高さ～９）ダイヤフラム高さ間寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑤ 床とのクリアランス
            // ⑥ 柱コンクリート高さ
            // ⑦ 柱コンクリート上端～上階スラブ上端
            ///*
            try
            {
                t.Start("寸法生成");
                clearanceDim.Left = minX - adjustMin * 4;
                clearanceDim.Top = maxZ;
                clearanceDim.Btm = minZ;
                clearanceDim.CreateDimension(doc, view);
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：５）～７）床とのクリアランス寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ④ レベル間寸法
            ///*
            t.Start("寸法生成");
            lvlDim.Left = minX - adjustMin * 4.5;
            lvlDim.CreateDimension(doc, view);
            t.Commit();//*/

            //////// 柱の右側 ////////
            // ⑭ 中止まり筋長さ
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in midRebarDims)
                {
                    dim.Left = maxX + adjustMin * 2;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    dim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１４）中止まり筋長さ寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑮ スラブ上端～主筋下端（最下層）
            // ⑯ 主筋下端～コンクリート上端（最下層・中間層）
            // ⑰ 柱コンクリート上端～上階スラブ上端
            // ⑱ スラブ上端～下階主筋上端（中間層）
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in slabColDims)
                {
                    dim.Left = maxX + adjustMin * 2.5;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    dim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１５）１６）１７）１８）寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑲ 通し筋長さ
            // ⑳ 下階主筋上端～主筋下端（中間層・最上層）
            ///*
            try
            {
                t.Start("寸法生成");
                overDim.Left = maxX + adjustMin * 3;
                overDim.Top = maxZ;
                overDim.Btm = minZ;
                overDim.CreateDimension(doc, view);
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１９）２０）寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ㉒ 定着板頭部高さ（最上層）
            ///*
            try
            {
                t.Start("寸法生成");
                fixedPlateDim.Top = maxZ;
                fixedPlateDim.Btm = minZ;
                fixedPlateDim.CreateDimension(doc, view);
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：２２）定着版寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ⑯ 主筋下端～コンクリート上端（最下層・中間層）
            // ㉑ 柱コンクリート上端～主筋上端（最上層）
            // ㉓ 背面かぶり厚さ（最上層）
            ///*
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension dim in rebarColDims)
                {
                    dim.Left = maxX + adjustMin * 3.5;
                    dim.Top = maxZ;
                    dim.Btm = minZ;
                    dim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                //Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：１６）２１）２３）寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif
            }//*/

            // ㉔主筋差分の寸法
            try
            {
                t.Start("寸法生成");
                foreach (ColumnDimension diffRebarDim in diffRebarDims)
                {
                    diffRebarDim.Top = maxZ;
                    diffRebarDim.Btm = minZ;
                    diffRebarDim.Left = maxX + adjustMin * 1.5;
                    diffRebarDim.CreateDimension(doc, view);
                }
                t.Commit();
            }
            catch (Exception ex)
            {
                if (t.HasStarted())
                    t.RollBack();
#if DEBUG
                Utilities.ShowExceptionMessage(string.Format("ビュー：{0}、エラー箇所：２４）寸法の生成\r\n{1}\r\n{2}", view.Name, ex.Message, ex.StackTrace));
#endif            
            }
            #endregion 寸法位置の調整
#if DEBUG
            System.IO.File.WriteAllText(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "tmp.txt"), builder.ToString());
#endif
        }

        /// <summary>
        /// 詳細線分の作成
        /// </summary>
        /// <param name="columnPos">構造柱の配置位置</param>
        /// <param name="z">柱の基準レベルのオフセット</param>
        /// <param name="view">断面図</param>
        /// <returns>詳細線分のレファレンス</returns>
        Reference CreateDetailLineReference(XYZ columnPos, double z, ViewSection view)
        {
            Line line = Line.CreateBound(new XYZ(columnPos.X - 0.1, columnPos.Y, z), new XYZ(columnPos.X + 0.1, columnPos.Y, z));
            DetailCurve baseEleTopLine = view.Document.Create.NewDetailCurve(view, line);
            return new Reference(baseEleTopLine);
        }

        /// <summary>
        /// 主筋ファミリ属性の設定
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="rebarFamily">主筋ファミリ</param>
        /// <param name="columnFamily">構造柱ファミリ</param>
        /// <param name="upperColumn">上層の構造柱</param>
        /// <param name="lowerColumn">下層の構造柱</param>
        /// <param name="data">変換情報</param>
        /// <param name="groupNum">グループ番号</param>
        /// <param name="originalColumnLayerType">元々の層タイプ種類</param>
        /// <param name="isUpper"></param>
        /// <param name="isLower"></param>
        /// <param name="jointTypeName"></param>
        /// <param name="topDiameter"></param>
        /// <param name="btmDiameter"></param>
        /// <param name="lowerColumnRebarD"></param>
        /// <param name="nameList"></param>
        /// <param name="columnRebarModel"></param>
        /// <param name="lowerColumnRebarBottom"></param>
        /// <returns></returns>
        private bool SetParamInFamily(Document doc,
                                      FamilyInstance rebarFamily,
                                      FamilyInstance columnFamily,
                                      FamilyInstance upperColumn,
                                      FamilyInstance lowerColumn,
                                      ColumnConvertModel data,
                                      LAYER_TYPE originalColumnLayerType,
                                      bool isUpper,
                                      bool isLower,
                                      string jointTypeName,
                                      string topDiameter,
                                      string btmDiameter,
                                      string lowerColumnRebarD,
                                      IList<string> nameList,
                                      ColumnRebarModel lowerRebar,
                                      out ColumnRebarModel columnRebarModel,
                                      ref double lowerColumnRebarBottom)
        {
            int subRebarTopCount, subRebarBottomCount;
            double cutoffLength, throughLength, subRebarLengthX, subRebarLengthY, subRebarBottomX, subRebarBottomY;
            string pcName = columnFamily.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString();
            double width = ColumnUtilities.GetWidth(columnFamily);
            double depth = ColumnUtilities.GetDepth(columnFamily);
            string widthStr = ConvertUtilities.FeetToMilli(width).ToString();
            string depthStr = ConvertUtilities.FeetToMilli(depth).ToString();
            string concrete = columnFamily.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM).AsValueString();

            string multilineText = string.Join(Environment.NewLine, nameList);

            int topX1 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X1COUNT)).AsInteger();
            int topX2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X2COUNT)).AsInteger();
            int topY1 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y1COUNT)).AsInteger();
            int topY2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y2COUNT)).AsInteger();
            int bottomX1 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X1COUNT)).AsInteger();
            int bottomX2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X2COUNT)).AsInteger();
            int bottomY1 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y1COUNT)).AsInteger();
            int bottomY2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).AsInteger();

            
            // 副主筋の本数を追加する
            int topXSub2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_SUBX2COUNT)).AsInteger();
            int topYSub2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_SUBY2COUNT)).AsInteger();
            int bottomXSub2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_SUBX2COUNT)).AsInteger();
            int bottomYSub2 = columnFamily.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_SUBY2COUNT)).AsInteger();

            if (topX2 == 2) {
                topX2 += topXSub2;
            }
            if (topY2 == 2) {
                topY2 += topYSub2;
            }
            if (bottomX2 == 2) {
                bottomX2 += bottomXSub2;
            }
            if (bottomY2 == 2) {
                bottomY2 += bottomYSub2;
            }

            //string jointName = GetJointName(jointTypeName, btmDiameter);
            string jointName;
            if (isUpper)
                jointName = GetJointName(jointTypeName, btmDiameter);
            else
            {
                if (originalColumnLayerType == LAYER_TYPE.BOTTOM || originalColumnLayerType == LAYER_TYPE.BOTTOMANDTOP)
                    jointName = GetJointName(jointTypeName, btmDiameter);
                else
                    jointName = GetJointName(jointTypeName, lowerColumnRebarD);
            }

            double sleeveLength = 0, e = 0, rebarBottom = 0;

            // #2236：分割柱の場合のスリーブ長を決定する径の変更
            switch (originalColumnLayerType)
            {
                case LAYER_TYPE.BOTTOM:
                case LAYER_TYPE.BOTTOMANDTOP:
                    // 元の柱が最下層、もしくは最下層且つ最上層
                    // →元の柱の柱脚主筋径
                    (sleeveLength, e) = GetSleeveLengths(jointTypeName, btmDiameter);
                    break;
                case LAYER_TYPE.MIDDLE:
                case LAYER_TYPE.TOP:
                    // 元の柱が中間階、もしくは最上層
                    if (isUpper)
                    {
                        // 分割の上層柱
                        // →元の柱の柱脚主筋径
                        (sleeveLength, e) = GetSleeveLengths(jointTypeName, btmDiameter);
                    }
                    else
                    {
                        // 分割なし、もしくは分割の下層柱
                        // →下階の柱の柱頭主筋径
                        (sleeveLength, e) = GetSleeveLengths(jointTypeName, lowerColumnRebarD);
                    }
                    break;
            }
            rebarBottom = sleeveLength - e;
            int topDiam = Utilities.GetRebarDiameter(topDiameter);
            int btmDiam = Utilities.GetRebarDiameter(btmDiameter);

            if (isUpper || isLower)
            {
                double divLength = columnFamily.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble();
                throughLength = GetThroughLengthInDivColumn(doc,
                                                            jointTypeName,
                                                            columnFamily,
                                                            upperColumn,
                                                            data,
                                                            originalColumnLayerType,
                                                            topDiameter,
                                                            btmDiameter,
                                                            lowerColumnRebarD,
                                                            isLower,
                                                            divLength);

                cutoffLength = GetCutoffLengthInDivColumn(doc,
                                                          jointTypeName,
                                                          columnFamily,
                                                          upperColumn,
                                                          lowerColumn,
                                                          data,
                                                          topDiameter,
                                                          btmDiameter,
                                                          lowerColumnRebarD,
                                                          isLower,
                                                          originalColumnLayerType,
                                                          divLength,
                                                          lowerColumnRebarBottom,
                                                          out double originalCutoffLength,
                                                          out double cutoffBottom);

                // 分割柱の本数の補正
                if (isLower)
                {
                    // 下層柱
                    AdjustRebarCountForLowerColumn(
                        ref topX1,
                        ref topX2,
                        ref topY1,
                        ref topY2,
                        ref bottomX1,
                        ref bottomX2,
                        ref bottomY1,
                        ref bottomY2,
                        cutoffLength,
                        originalCutoffLength,
                        originalColumnLayerType);
                }
                else
                {
                    // 上層柱
                    AdjustRebarCountForUpperColumn(ref topX1,
                                                   ref topX2,
                                                   ref topY1,
                                                   ref topY2,
                                                   ref bottomX1,
                                                   ref bottomX2,
                                                   ref bottomY1,
                                                   ref bottomY2,
                                                   cutoffLength,
                                                   originalCutoffLength,
                                                   originalColumnLayerType);
                }

                // 分割柱の補助筋
                GetSubRebarInfoInDivColumn(columnFamily,
                                           isLower,
                                           originalColumnLayerType,
                                           topX1,
                                           topY1,
                                           bottomX1,
                                           bottomY1,
                                           topDiam,
                                           btmDiam,
                                           rebarBottom,
                                           throughLength,
                                           cutoffLength,
                                           out subRebarTopCount,
                                           out subRebarBottomCount,
                                           out subRebarLengthX,
                                           out subRebarLengthY,
                                           out subRebarBottomX,
                                           out subRebarBottomY,
                                           cutoffBottom);
            }
            else
            {
                // 分割なしの場合
                throughLength = GetThroughLength(doc,
                                                 jointTypeName,
                                                 columnFamily,
                                                 upperColumn,
                                                 data,
                                                 originalColumnLayerType,
                                                 topDiameter,
                                                 btmDiameter,
                                                 lowerColumnRebarD);

                cutoffLength = GetCutoffLength(
                    doc,
                    data,
                    btmDiameter,
                    GetBaseElementHeight(columnFamily));

                GetSubRebaInfo(doc,
                               columnFamily,
                               data,
                               originalColumnLayerType,
                               topX1,
                               topY1,
                               bottomX1,
                               bottomY1,
                               cutoffLength,
                               rebarBottom,
                               topDiameter,
                               btmDiameter,
                               out subRebarTopCount,
                               out subRebarBottomCount,
                               out subRebarLengthX,
                               out subRebarLengthY,
                               out subRebarBottomX,
                               out subRebarBottomY);
            }

            // 250829
            // X方向の柱幅とY方向の柱幅が入力値と一致するなら最大本数を取得する
            
            double Dx = columnFamily.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_WIDTH).AsDouble();
            double Dy =  columnFamily.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_SECTION_COMMON_HEIGHT).AsDouble();

            string filePath = Path.Combine(FileManager.GetSettingFolderPath(), Const.SETTINGCOLUMNFILE_NAME);
            int maxX = 0;
            int maxY = 0;

            if (File.Exists(filePath)) {

                XElement root = XElement.Load(filePath);

                Dictionary<(string Dx, string Dy), (string X, string Y)> dict = root.Elements("Condition")
                                                                                .Where(x => (bool)x.Attribute("IsChecked"))
                                                                                .ToDictionary(x => ((string)x.Attribute("Dx"), (string)x.Attribute("Dy")), x => ((string)x.Attribute("XRebar"), (string)x.Attribute("YRebar")));

                foreach (var kvp in dict) {
                    double dxValue;
                    double dyValue;
                    // 完全一致
                    if (double.TryParse(kvp.Key.Dx, out dxValue) && double.TryParse(kvp.Key.Dy, out dyValue)) {
                        if (dxValue == Math.Round(ConvertUtilities.FeetToMilli(Dx)) && dyValue == Math.Round(ConvertUtilities.FeetToMilli(Dy))) {
                            maxX = int.Parse(kvp.Value.X);
                            maxY = int.Parse(kvp.Value.Y);
                        }
                    }
                }
            }

            // 分割柱の本数補正後に設定
            columnRebarModel = new ColumnRebarModel()
            {
                BottomX1Count = bottomX1,
                BottomX2Count = bottomX2,
                BottomY1Count = bottomY1,
                BottomY2Count = bottomY2,
                TopX1Count = topX1,
                TopX2Count = topX2,
                TopY1Count = topY1,
                TopY2Count = topY2,
                OriginalLayerType = originalColumnLayerType,

                ThroughLength = throughLength,
                CutoffLength = cutoffLength,
                SubRebarLengthX = subRebarLengthX,
                SubRebarLengthY = subRebarLengthY,
                SubRebarBottomX = subRebarBottomX,
                SubRebarBottomY = subRebarBottomY,
                SubRebarTopCount = subRebarTopCount,
                SubRebarBottomCount = subRebarBottomCount,

                // 250829
                MaxXCount = maxX,
                MaxYCount = maxY,

                Width = Dx,
                Depth = Dy,
            };

            if (throughLength <= 0)
                return false;

            if (isUpper || isLower)
            {
                // 分割あり場合（#2241の対応）
                // 上層柱の柱頭・柱脚→元の柱の柱頭
                // 下層柱の柱頭・柱脚→元の柱の柱脚
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_MAINDIAMETER).Set(isLower ? btmDiameter : topDiameter);
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_MAINDIAMETER).Set(isLower ? btmDiameter : topDiameter);

                int diameter = Utilities.GetRebarDiameter(isLower ? btmDiameter : topDiameter);
                rebarFamily.LookupParameter(REBARFAMILY_PARAM_REBARDIAMETER_GRAPHIC).Set(UnitUtils.ConvertToInternalUnits(diameter, UnitTypeId.Millimeters));
            }
            else
            {
                // 分割なしの場合
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_MAINDIAMETER).Set(topDiameter);
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_MAINDIAMETER).Set(btmDiameter);

                int diameter = Utilities.GetRebarDiameter(btmDiameter);
                rebarFamily.LookupParameter(REBARFAMILY_PARAM_REBARDIAMETER_GRAPHIC).Set(UnitUtils.ConvertToInternalUnits(diameter, UnitTypeId.Millimeters));
            }
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_REBARBOTTOM).Set(rebarBottom);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNWIDTH).Set(width);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_THROUGHLENGTH).Set(throughLength);

            //rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_CUTOFFDISPLAY).Set(cutoffLength == 0 ? 0 :1);
            if (cutoffLength != default(double))
            {
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_CUTOFFLENGTH).Set(cutoffLength);
            }

            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNSIZE).Set(string.Format(Const.MAINREBARPLAN_COLUMNSIZE_FORMAT, widthStr, depthStr));
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNREPRESENTATIVE).Set(pcName);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNLIST).Set(multilineText);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_FIXEDPLATENAME).Set(_projectSetting.CommonSetting.FixedPlateName);

            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_X1COUNT).Set(topX1);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_X2COUNT).Set(topX2);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_Y1COUNT).Set(topY1);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_TOP_Y2COUNT).Set(topY2);

            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_X1COUNT).Set(bottomX1);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_X2COUNT).Set(bottomX2);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_Y1COUNT).Set(bottomY1);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_BOTTOM_Y2COUNT).Set(bottomY2);

            // 下階柱頭主筋本数の設定
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_LOWERCOL_TOP_X1COUNT)
                .Set(null == lowerRebar ? 0 : lowerRebar.TopX1Count);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_LOWERCOL_TOP_X2COUNT)
                .Set(null == lowerRebar ? 0 : lowerRebar.TopX2Count);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_LOWERCOL_TOP_Y1COUNT)
                .Set(null == lowerRebar ? 0 : lowerRebar.TopY1Count);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_LOWERCOL_TOP_Y2COUNT)
                .Set(null == lowerRebar ? 0 : lowerRebar.TopY2Count);

            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_CONCRETE).Set(concrete.Insert(Const.MAINREBARPLAN_CONCRETE_FORMAT_NUM, Const.MAINREBARPLAN_CONCRETE_FORMAT));
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_JOINT).Set(jointName);
            rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_FUKASHI).Set(UnitUtils.ConvertToInternalUnits(_projectSetting.CommonSetting.FukashiSize, UnitTypeId.Millimeters));

            // 補助筋設定
            rebarFamily.LookupParameter(REBARFAMILY_PARAM_TOP_SUBREBARCOUNT).Set(subRebarTopCount);
            rebarFamily.LookupParameter(REBARFAMILY_PARAM_BOTTOM_SUBREBARCOUNT).Set(subRebarBottomCount);
            lowerColumnRebarBottom = rebarBottom;

            // 250829
            // 最大本数入力
            if (rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_MAXCOUNTX) != null) {
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_MAXCOUNTX).Set(maxX);
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_MAXCOUNTY).Set(maxY);
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNDX).Set(Dx);
                rebarFamily.LookupParameter(Const.REBARFAMILY_PARAM_COLUMNDY).Set(Dy);
            }

            return true;
        }

        /// <summary>
        /// 分割柱の下層柱の主筋本数補正
        /// </summary>
        /// <param name="topX1">柱頭 X方向1段主筋本数</param>
        /// <param name="topX2">柱頭 X方向2段主筋本数</param>
        /// <param name="topY1">柱頭 Y方向1段主筋本数</param>
        /// <param name="topY2">柱頭 Y方向2段主筋本数</param>
        /// <param name="bottomX1">柱脚 X方向1段主筋本数</param>
        /// <param name="bottomX2">柱脚 X方向2段主筋本数</param>
        /// <param name="bottomY1">柱脚 Y方向1段主筋本数</param>
        /// <param name="bottomY2">柱脚 Y方向2段主筋本数</param>
        /// <param name="cutoffLength">中止まり筋の中さ</param>
        /// <param name="layerType">元の柱の層タイプ種類</param>
        void AdjustRebarCountForLowerColumn(
            ref int topX1,
            ref int topX2,
            ref int topY1,
            ref int topY2,
            ref int bottomX1,
            ref int bottomX2,
            ref int bottomY1,
            ref int bottomY2,
            double cutoffLength,
            double originalCutoffLength,
            LAYER_TYPE layerType)
        {
            if (layerType == LAYER_TYPE.TOP)
            {
                // 最上層
                if (cutoffLength > 0)
                {
                    // 中止まり筋がある→そのまま
                }
                else
                {
                    // 中止まり筋がない→すべて柱脚の数
                    topX1 = bottomX1;
                    topX2 = bottomX2;
                    topY1 = bottomY1;
                    topY2 = bottomY2;
                }
            }
            else
            {
                // 最下層・最下層且つ最上層・中間層
                if (cutoffLength > 0)
                {
                    if (Utilities.IsNearlyEqual(originalCutoffLength, cutoffLength))
                    {
                        // 元の柱の中止まり筋長さと同じ→下層柱で中止まり筋が止まっている→そのまま
                    }
                    else
                    {
                        // 上層柱まで中止まり筋が伸びている→柱頭も柱脚の数
                        topX1 = bottomX1;
                        topX2 = bottomX2;
                        topY1 = bottomY1;
                        topY2 = bottomY2;
                    }
                }
                else
                {
                    // すべて柱脚の数
                    topX1 = bottomX1;
                    topX2 = bottomX2;
                    topY1 = bottomY1;
                    topY2 = bottomY2;
                }
            }
        }

        /// <summary>
        /// 分割柱の上層柱の主筋本数補正
        /// </summary>
        /// <param name="topX1">柱頭 X方向1段主筋本数</param>
        /// <param name="topX2">柱頭 X方向2段主筋本数</param>
        /// <param name="topY1">柱頭 Y方向1段主筋本数</param>
        /// <param name="topY2">柱頭 Y方向2段主筋本数</param>
        /// <param name="bottomX1">柱脚 X方向1段主筋本数</param>
        /// <param name="bottomX2">柱脚 X方向2段主筋本数</param>
        /// <param name="bottomY1">柱脚 Y方向1段主筋本数</param>
        /// <param name="bottomY2">柱脚 Y方向2段主筋本数</param>
        /// <param name="cutoffLength">中止まり筋の長さ</param>
        /// <param name="layerType">元の柱の層タイプ種類</param>
        void AdjustRebarCountForUpperColumn(ref int topX1,
                                            ref int topX2,
                                            ref int topY1,
                                            ref int topY2,
                                            ref int bottomX1,
                                            ref int bottomX2,
                                            ref int bottomY1,
                                            ref int bottomY2,
                                            double cutoffLength,
                                            double originalCutoffLength,
                                            LAYER_TYPE layerType)
        {
            if (layerType == LAYER_TYPE.TOP)
            {
                // 最上層
                if (cutoffLength > 0)
                {
                    // 中止まり筋がある
                    if (Utilities.IsNearlyEqual(originalCutoffLength, cutoffLength))
                    {
                        // 元の柱の中止まり筋と長さが同じ→上層柱で中止まり筋が止まっている→そのまま
                    }
                    else
                    {
                        // 下層柱まで中止まり筋が伸びている→柱脚も柱頭の数
                        bottomX1 = topX1;
                        bottomX2 = topX2;
                        bottomY1 = topY1;
                        bottomY2 = topY2;
                    }
                }
                else
                {
                    // 最上層→すべて柱頭の数
                    bottomX1 = topX1;
                    bottomX2 = topX2;
                    bottomY1 = topY1;
                    bottomY2 = topY2;
                }
            }
            else
            {
                // 最下層・最下層且つ最上層・中間層
                if (cutoffLength > 0)
                {
                    // 中止まり筋がある→そのまま
                }
                else
                {
                    // 中止まり筋がない→すべて柱頭の数
                    bottomX1 = topX1;
                    bottomX2 = topX2;
                    bottomY1 = topY1;
                    bottomY2 = topY2;
                }
            }
        }

        /// <summary>
        /// 断面図の作成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="groupLeader">主筋計画グループの最初メンバー</param>
        /// <returns>作成した断面図のBoundingBox</returns>
        private BoundingBoxXYZ CreateSectionBox(Document doc, MainRebarGridLocationModel groupLeader)
        {
            XYZ columnPos = (groupLeader.ColumnList.First().Column.Location as LocationPoint).Point;

            //double minX = columnPos.X - Const.MAINREBARPLAN_VIEW_WIDTH / 2;
            double maxX = columnPos.X + Const.MAINREBARPLAN_VIEW_WIDTH / 2;

            // ビューの下端決定
            double minZ =
                (doc.GetElement(groupLeader.ColumnList.First().BaseLevelId) as Level).Elevation
                + groupLeader.ColumnList.First().ConvertModel.BaseModel.Offset
                - Const.MAINREBARPLAN_VIEW_HEIGHTADJUST;

            // ビューの上端決定
            double maxZ =
                (doc.GetElement(groupLeader.ColumnList.Last().UpperLevelId) as Level).Elevation
                + Math.Max(groupLeader.ColumnList.Last().UpperLevelOffset, 0)
                + Const.MAINREBARPLAN_VIEW_HEIGHTADJUST;

            BoundingBoxXYZ sectionBox = new BoundingBoxXYZ
            {
                Min = new XYZ(0, minZ, columnPos.Y - Const.MAINREBARPLAN_VIEW_DEPTH / 2),
                Max = new XYZ(Const.MAINREBARPLAN_VIEW_WIDTH, maxZ, columnPos.Y + Const.MAINREBARPLAN_VIEW_DEPTH / 2),
            };

            Transform transform = Transform.Identity;
            transform.Origin = new XYZ(maxX, 0, 0);

            transform.BasisX = -XYZ.BasisX;
            transform.BasisY = XYZ.BasisZ;
            transform.BasisZ = transform.BasisX.CrossProduct(XYZ.BasisZ);
            sectionBox.Transform = transform;

            sectionBox.set_MinEnabled(0, true);
            sectionBox.set_MinEnabled(1, true);
            sectionBox.set_MinEnabled(2, true);

            sectionBox.set_MaxEnabled(0, true);
            sectionBox.set_MaxEnabled(1, true);
            sectionBox.set_MaxEnabled(2, true);

            sectionBox.Enabled = true;
            return sectionBox;
        }

        /// <summary>
        /// 定着板凡例ビューの生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="groupNo">グループ番号</param>
        /// <param name="dia">定着具の直径</param>
        /// <param name="viewTemplate">ビューテンプレート</param>
        /// <param name="fixedPlateLegendSymbol">定着具のファミリシンボル</param>
        /// <param name="draft">製図ビュー</param>
        /// <returns>true：成功、false：失敗</returns>
        private bool CreateFixedPlateView(Document doc, Transaction t, string groupNo, int dia
            , ViewDrafting viewTemplate, FamilySymbol fixedPlateLegendSymbol, out ViewDrafting draft)
        {
            t.Start("定着板凡例ビューの生成");

            // ファミリタイプの変更が必要★★★
            draft = ViewDrafting.Create(doc, Utilities.GetViewDraftingFamilyType(doc).Id);
            draft.Name = string.Format(Const.MAINREBARPLAN_DRAFTING_VIEWNAME_FMT, groupNo);
            draft.ViewTemplateId = viewTemplate.Id;

            // ファミリ配置
            if (!fixedPlateLegendSymbol.IsActive)
                fixedPlateLegendSymbol.Activate();

            FamilyInstance instance = doc.Create.NewFamilyInstance(XYZ.Zero, fixedPlateLegendSymbol, draft);
            instance.LookupParameter(Const.FIXEDPLATE_PARAM_DIAMETER)?.Set(dia);
            t.Commit();
            return true;

        }

        /// <summary>
        /// ファミリシンボル取得(ファミリ名とタイプ名の一致するもの限定)
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="builtInCategory">ビルドインカテゴリ</param>
        /// <param name="constName">タイプ名</param>
        /// <returns>取得したファミリシンボル</returns>
        private FamilySymbol GetFamilySymbol(Document doc, BuiltInCategory builtInCategory, string constName)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, builtInCategory, constName, constName);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(constName), constName);
            }
            return symbol;
        }

        /// <summary>
        /// 主筋のファミリシンボル取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="typeName">タイプ名</param>
        /// <returns>主筋のファミリシンボル</returns>
        private FamilySymbol GetRebarFamilySymbol(Document doc, string typeName)
        {
            //string typeName;
            //if (layerType == (int)Const.LAYER_TYPE.TOP)
            //{
            //    typeName = Const.MAINREBARPLAN_MAINREBAR_TOP;
            //}
            //else if (layerType == (int)Const.LAYER_TYPE.BOTTOMANDTOP)
            //{
            //    typeName = Const.MAINREBARPLAN_MAINREBAR_BOTTOMANDTOP;
            //}
            //else
            //{
            //    typeName = Const.MAINREBARPLAN_MAINREBAR_BOTTOMANDMIDDLE;
            //}

            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, Const.MAINREBARPLAN_REBAR_FAMILYNAME, typeName);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.MAINREBARPLAN_REBAR_FAMILYNAME), typeName);
            }
            return symbol;
        }

        /// <summary>
        /// 構造柱タグのファミリシンボル取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="isColumnTop">柱頭フラグ</param>
        /// <returns>構造柱タグのファミリシンボル</returns>
        private FamilySymbol GetColumnTagFamilySymbol(Document doc, bool isColumnTop)
        {
            string typeName = isColumnTop ? Const.MAINREBARPLAN_COLUMNTAG_TOP : Const.MAINREBARPLAN_COLUMNTAG_BOTTOM;
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.MAINREBARPLAN_COLUMNTAG_FAMILYNAME, typeName);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.MAINREBARPLAN_COLUMNTAG_FAMILYNAME), typeName);
            }
            return symbol;
        }

        /// <summary>
        /// 定着板凡例ファミリシンボル取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>定着板凡例ファミリシンボル</returns>
        private FamilySymbol GetFixedPlateLegendFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, Const.MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME, Const.MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME), Const.MAINREBARPLAN_FIXEDPLATELEGEND_FAMILYNAME);
            }
            return symbol;
        }

        /// <summary>
        /// 製図ビューテンプレート取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>製図ビューテンプレート</returns>
        private ViewDrafting GetViewDraftingTemplate(Document doc)
        {
            ViewDrafting view = Utilities.GetViewDraftingTemplate(doc, Const.MAINREBARPLAN_DRAFTING_VIEWTEMPLATENAME);
            if (view == null)
            {
                view = Utilities.CopyViewDraftingTemplate(doc, Const.MAINREBARPLAN_DRAFTING_VIEWTEMPLATENAME);
            }
            return view;
        }

        /// <summary>
        /// 断面図テンプレートの取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>断面図テンプレート</returns>
        private ViewSection GetViewSectionTemplate(Document doc)
        {
            ViewSection view = Utilities.GetViewSectionTemplate(doc, Const.MAINREBARPLAN_VIEWTEMPLATENAME);
            if (view == null)
            {
                view = Utilities.CopyViewSectionTemplate(doc, Const.MAINREBARPLAN_VIEWTEMPLATENAME);
            }
            return view;
        }

        /// <summary>
        /// 設定情報の取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="dimensionType">寸法タイプ</param>
        /// <param name="scale">ビュースケール</param>
        /// <returns>設定情報</returns>
        private bool CheckViewSettingModel(
            Document doc,
            out DimensionType dimensionType,
            out int scale)
        {
            dimensionType = null;
            scale = 0;

            SettingFileXml xml = new SettingFileXml();
            if (xml.LoadSetting(out SettingModel setting) == false)
                return false;

            dimensionType = Utilities.GetLinearDimensionType(doc, setting.RebarViewSetting.ViewSetting.DimensionName);
            if (dimensionType == null)
                return false;

            scale = setting.RebarViewSetting.Scale;
            return true;
        }

        ///// <summary>
        ///// 柱下端の高さを取得
        ///// </summary>
        ///// <param name="doc"></param>
        ///// <param name="column"></param>
        ///// <param name="isIncludingClearance"></param>
        ///// <returns></returns>
        //private double GetColumnBottomHeight(Document doc, FamilyInstance column)
        //{
        //	return ColumnUtilities.GetAbsoluteOffest(column);
        //	//double offset = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM).AsDouble();
        //	//Level level = doc.GetElement(column.LevelId) as Level;
        //	//double height = level.Elevation + offset;

        //	////基準レベル+オフセット-クリアランス
        //	//if (includingClearance)
        //	//	height -= GetMarkSetting(column).SlabClearanceInternalUnits;
        //	//return height;
        //}

        /// <summary>
        /// 下端を決定した要素の上端高さ取得
        /// </summary>
        /// <param name="column">構造柱</param>
        /// <returns>下端を決定した要素の上端高さ</returns>
        private double GetBaseElementHeight(FamilyInstance column)
        {
            return ColumnUtilities.GetAbsoluteOffest(column) - GetMarkSetting(column).SlabClearanceInternalUnits;
        }

        /// <summary>
        /// 構造柱の上部レベルのオフセットの取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="column">構造柱</param>
        /// <returns>上部レベルのオフセット</returns>
        private double GetColumnTopHeight(Document doc, FamilyInstance column)
        {
            double offset = column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM).AsDouble();
            Level level = doc.GetElement(column.LevelId) as Level;
            return level.Elevation + offset;
        }

        /// <summary>
        /// 内法寸法取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <param name="data"></param>
        /// <returns></returns>
        private double GetColumnHoLength(Document doc, /*FamilyInstance column,*/ ColumnConvertModel data, double bottom)
        {
            List<ColumnGirderConvertModel> girders = data.ColumnGirderConvertArray;
            double highestGirderBottom = girders.Where(x => x.GirderId != -1).Max(x => x.Bottom);
            int id = girders.First(x => x.GirderId != -1).GirderId;
            FamilyInstance girder = doc.GetElement(new ElementId(id)) as FamilyInstance;
            Level girderLevel = doc.GetElement(girder.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId()) as Level;
            //double girderOffset = girder.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble();
            return girderLevel.Elevation + highestGirderBottom - bottom;
        }

        /// <summary>
        /// スリーブ長さ・リーパー長さの取得(単位フィート)
        /// </summary>
        /// <param name="targetJointTypeName"></param>
        /// <param name="rebarDiameter"></param>
        /// <returns></returns>
        private (double sleeveLength, double e) GetSleeveLengths(string targetJointTypeName, string rebarDiameter)
        {
            double sleeveLength, e;
            if (targetJointTypeName == Properties.Resources.NAME_JOINTTYPE_SUPERUXSA)
            {
                sleeveLength = Const.SLEEVE_LENGTH_SUPERUX[rebarDiameter];
                e = Const.SLEEVE_E_SUPERUX[rebarDiameter];
            }
            else if (targetJointTypeName == Properties.Resources.NAME_JOINTTYPE_NXTWO)
            {
                sleeveLength = Const.SLEEVE_LENGTH_NX2[rebarDiameter];
                e = Const.SLEEVE_E_NX2[rebarDiameter];
            }
            else
                return (0, 0);

            return (ConvertUtilities.MilliToFeet(sleeveLength), ConvertUtilities.MilliToFeet(e));
        }

        /*
        /// <summary>
        /// プロジェクト設定で柱に当てた継手タイプ名称を取得
        /// </summary>
        /// <param name="projectSetting"></param>
        /// <param name="column"></param>
        /// <returns></returns>
        //private string GetJointTypeName(ProjectSettingModel projectSetting, string colMark)
        //{
        //    List<MarkSettingModel> data = projectSetting.MarkSettingList;
        //    return data.First(x => x.Mark == colMark).JointTypeName;
        //}//*/

        /// <summary>
        /// 継手名称を取得
        /// </summary>
        /// <param name="jointTypeName">継手タイプ名称</param>
        /// <param name="diameter">直径</param>
        /// <returns>継手名称</returns>
        private string GetJointName(string jointTypeName, string diameter)
        {
            if (jointTypeName == Properties.Resources.NAME_JOINTTYPE_SUPERUXSA)
            {
                return Const.SLEEVE_NAME_SUPERUX[diameter];
            }
            else if (jointTypeName == Properties.Resources.NAME_JOINTTYPE_NXTWO)
            {
                return Const.SLEEVE_NAME_NX2[diameter];
            }
            return null;
        }

        /// <summary>
        /// 通し筋長さ取得(単位フィート)
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="jointTypeName">継手タイプ名称</param>
        /// <param name="column">構造柱</param>
        /// <param name="upperColumn">上階の構造柱</param>
        /// <param name="data">変換情報</param>
        /// <param name="originalLayerType">元々の層タイプ種類</param>
        /// <param name="topRebarD">柱頭 主筋の直径</param>
        /// <param name="bottomRebarD">柱脚 主筋の直径</param>
        /// <param name="lowerColumnTopRebarD">下階の柱頭 主筋の直径</param>
        /// <returns>通し筋長さ</returns>
        private double GetThroughLength(
            Document doc,
            string jointTypeName,
            FamilyInstance column,
            FamilyInstance upperColumn,
            ColumnConvertModel data,
            LAYER_TYPE originalLayerType,
            string topRebarD,
            string bottomRebarD,
            string lowerColumnTopRebarD)
        {
            double top = 0, sleeveLength = 0, e = 0;


            if (originalLayerType == LAYER_TYPE.BOTTOM || originalLayerType == LAYER_TYPE.BOTTOMANDTOP)
                (sleeveLength, e) = GetSleeveLengths(jointTypeName, bottomRebarD);
            else
                (sleeveLength, e) = GetSleeveLengths(jointTypeName, lowerColumnTopRebarD);

            double bottom = GetBaseElementHeight(column) + GetMarkSetting(column).SlabClearanceInternalUnits + (sleeveLength - e);


            if (originalLayerType == LAYER_TYPE.TOP || originalLayerType == LAYER_TYPE.BOTTOMANDTOP)
            {
                top = GetRebarTopInTopLayerColumn(doc, data, topRebarD);
            }
            else
            {
                //中間層・最下層
                //▲主筋上端(上階スラブ上端からの位置：{上階床クリアランス}＋{上階スリーブ長さ}-{上階E}-20mm)
                double upperSleeveLength, upperE;
                // 「NameMembers」の代わりに構造柱のファミリタイプ名に変更
                string colMark = upperColumn.Symbol.Name;
                MarkSettingModel upperMarkSetting = GetMarkSetting(upperColumn);

                (upperSleeveLength, upperE) = GetSleeveLengths(upperMarkSetting.JointTypeName, topRebarD);
                top = GetBaseElementHeight(upperColumn) + upperMarkSetting.SlabClearanceInternalUnits +
                    (upperSleeveLength - upperE - ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_THOUGHTLENGTH_ADJUST));
            }
            
            if (originalLayerType == LAYER_TYPE.TOP || originalLayerType == LAYER_TYPE.BOTTOMANDTOP) {
                //251008
                //ここに飲み込み長の差分を設定する
                MarkSettingModel columnMarkSetting = GetMarkSetting(column);
                double swwallowLength = columnMarkSetting.SwallowLength;
                if (swwallowLength > 0) {
                    double columnZ = column.get_BoundingBox(null).Max.Z;
                    //double sabun = top - columnZ;
                    //if (sabun > ConvertUtilities.MilliToFeet(swwallowLength)) {
                    //    double distance = sabun - ConvertUtilities.MilliToFeet(swwallowLength);
                    //    top -= distance;
                    //}
                    double girderZ = GetRebarTopInTopLayerColumn(doc, data);
                    double sabun = girderZ - columnZ;
                    if (sabun > ConvertUtilities.MilliToFeet(swwallowLength)) {
                        double distance = sabun - ConvertUtilities.MilliToFeet(swwallowLength);
                        top = girderZ - distance;
                    }
                }
            }

            return top - bottom;
        }

        /// <summary>
        /// 最上層の柱における主筋上端取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="data">変換情報</param>
        /// <param name="rebarDiameter">主筋の直径</param>
        /// <returns>最上層の柱における主筋上端</returns>
        private double GetRebarTopInTopLayerColumn(Document doc, ColumnConvertModel data, string rebarDiameter)
        {
            //①各梁せい下端から、梁せい×0.75の高さを比べて一番高い位置を取得
            //②①に、Lb＋50mm（誤差）
            List<ColumnGirderConvertModel> girders = data.ColumnGirderConvertArray.FindAll(x => !x.IsCantilever);
            double highestGirderBottomPlusHeigtht = girders.Where(x => x.GirderId != -1).Max(x => x.Bottom + x.Height * MAINREBARPLAN_GIRDERHEIGHT_COEFFICIENT);
            int id = girders.First(x => x.GirderId != -1).GirderId;
            FamilyInstance girder = doc.GetElement(new ElementId(id)) as FamilyInstance;
            Level girderLevel = doc.GetElement(girder.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM).AsElementId()) as Level;
            return girderLevel.Elevation + highestGirderBottomPlusHeigtht + ConvertUtilities.MilliToFeet((EG_LB.ContainsKey(rebarDiameter) ? EG_LB[rebarDiameter] : 0) + Const.MAINREBARPLAN_EGEXTRALENGTH);
        }

        /// <summary>
        /// 最上層の柱における主筋上端取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="data">変換情報</param>
        /// <param name="rebarDiameter">主筋の直径</param>
        /// <returns>最上層の柱における主筋上端</returns>
        private double GetRebarTopInTopLayerColumn(Document doc, ColumnConvertModel data)
        {
            List<ColumnGirderConvertModel> girders = data.ColumnGirderConvertArray.FindAll(x => !x.IsCantilever);
            double highestGirderBottomPlusHeigtht = girders.Where(x => x.GirderId != -1).Max(x => x.Bottom + x.Height * MAINREBARPLAN_GIRDERHEIGHT_COEFFICIENT);
            int id = girders.First(x => x.GirderId != -1).GirderId;
            FamilyInstance girder = doc.GetElement(new ElementId(id)) as FamilyInstance;
            return girder.get_BoundingBox(null).Max.Z;
        }

        /// <summary>
        /// 分割柱の通し筋長さ取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="jointTypeName">継手タイプ名称</param>
        /// <param name="column">構造柱</param>
        /// <param name="upperColumn">上層の構造柱</param>
        /// <param name="data">変換情報</param>
        /// <param name="originalLayerType">元々の層タイプ種類</param>
        /// <param name="topRebarD">柱頭 主筋の直径</param>
        /// <param name="bottomRebarD">柱脚 主筋の直径</param>
        /// <param name="lowerRebarTopD">下層構造柱の柱頭 主筋の直径</param>
        /// <param name="isLowerColumn">下層構造柱フラグ</param>
        /// <param name="divLength">分割長さ</param>
        /// <returns>分割柱の通し筋長さ</returns>
        private double GetThroughLengthInDivColumn(
            Document doc,
            string jointTypeName,
            FamilyInstance column,
            FamilyInstance upperColumn,
            ColumnConvertModel data,
            LAYER_TYPE originalLayerType,
            string topRebarD,
            string bottomRebarD,
            string lowerRebarTopD,
            bool isLowerColumn,
            double divLength)
        {
            double top = 0, bottom = 0, sleeveLength = 0, e = 0, columnBottom = 0;
            double clearance = GetMarkSetting(column).SlabClearanceInternalUnits;
            columnBottom = ColumnUtilities.GetAbsoluteOffest(column);

            switch (originalLayerType)
            {
                case LAYER_TYPE.BOTTOM:
                case LAYER_TYPE.BOTTOMANDTOP:

                    // 最下層もしくは最下層且つ最上層
                    // 元の柱の柱脚主筋径でスリーブ長さを決定 上層も下層も同じ
                    (sleeveLength, e) = GetSleeveLengths(jointTypeName, bottomRebarD);
                    break;
                case LAYER_TYPE.MIDDLE:
                case LAYER_TYPE.TOP:
                    if (isLowerColumn)
                    {
                        // 下層柱→下の階の柱頭主筋径で決定
                        (sleeveLength, e) = GetSleeveLengths(jointTypeName, lowerRebarTopD);
                    }
                    else
                    {
                        // 上層柱→元の柱の柱脚主筋径で決定
                        (sleeveLength, e) = GetSleeveLengths(jointTypeName, bottomRebarD);
                    }
                    break;
            }

            bottom = columnBottom + (sleeveLength - e);

            if (isLowerColumn == false)
            {
                // 上層柱
                if (originalLayerType == LAYER_TYPE.TOP || originalLayerType == LAYER_TYPE.BOTTOMANDTOP)
                {
                    // 最上層
                    top = GetRebarTopInTopLayerColumn(doc, data, topRebarD);
                }
                else
                {
                    //中間層・最下層
                    //▲主筋上端(上階スラブ上端からの位置：{上階床クリアランス}＋{上階スリーブ長さ}-{上階E}-20mm)
                    double upperSleeveLength, upperE;
                    MarkSettingModel upperMarkSetting = GetMarkSetting(upperColumn);

                    (upperSleeveLength, upperE) = GetSleeveLengths(upperMarkSetting.JointTypeName, topRebarD);
                    top = GetBaseElementHeight(upperColumn) + upperMarkSetting.SlabClearanceInternalUnits +
                        (upperSleeveLength - upperE - ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_THOUGHTLENGTH_ADJUST));
                }
            }
            else
            {
                // 下層柱
                double upperSleeveLength, upperE;   // 上層柱のスリーブ長
                MarkSettingModel markSetting = GetMarkSetting(column);

                (upperSleeveLength, upperE) = GetSleeveLengths(markSetting.JointTypeName, bottomRebarD);
                top = ColumnUtilities.GetAbsoluteOffest(upperColumn) + upperSleeveLength - upperE - ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_THOUGHTLENGTH_ADJUST);
            }
            
            if (originalLayerType == LAYER_TYPE.TOP || originalLayerType == LAYER_TYPE.BOTTOMANDTOP) {
                //251008
                //ここに飲み込み長の差分を設定する
                MarkSettingModel columnMarkSetting = GetMarkSetting(column);
                double swwallowLength = columnMarkSetting.SwallowLength;
                if (swwallowLength > 0) {
                    double columnZ = column.get_BoundingBox(null).Max.Z;
                    //double sabun = top - columnZ;
                    //if (sabun > ConvertUtilities.MilliToFeet(swwallowLength)) {
                    //    double distance = sabun - ConvertUtilities.MilliToFeet(swwallowLength);
                    //    top -= distance;
                    //}
                    double girderZ = GetRebarTopInTopLayerColumn(doc, data);
                    double sabun = girderZ - columnZ;
                    if (sabun > ConvertUtilities.MilliToFeet(swwallowLength)) {
                        double distance = sabun - ConvertUtilities.MilliToFeet(swwallowLength);
                        top = girderZ - distance;
                    }
                }
            }

            return top - bottom;
        }

        /// <summary>
        /// 分割柱の中止まり筋長さ取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="jointTypeName">継手タイプ名称</param>
        /// <param name="column">構造柱</param>
        /// <param name="upperColumn">上層の構造柱</param>
        /// <param name="lowerColumn">下層の構造柱</param>
        /// <param name="data">変換情報</param>
        /// <param name="topRebarD">柱頭 主筋の直径</param>
        /// <param name="bottomRebarD">柱脚 主筋の直径</param>
        /// <param name="lowerRebarDiameter">下層 主筋の直径</param>
        /// <param name="isLowerColumn">下層構造柱フラグ</param>
        /// <param name="originalLayerType">元の柱の層タイプ</param>
        /// <param name="divLength">分割長さ</param>
        /// <param name="lowerColumnRebarBottom">下層構造柱 主筋の下端</param>
        /// <param name="originalCutoffLength">元々の中止まり筋の長さ</param>
        /// <param name="cutoffBottom">中止まり筋の下端</param>
        /// <returns>分割柱の中止まり筋長さ</returns>
        private double GetCutoffLengthInDivColumn(
            Document doc,
            string jointTypeName,
            FamilyInstance column,
            FamilyInstance upperColumn,
            FamilyInstance lowerColumn,
            ColumnConvertModel data,
            string topRebarD,
            string bottomRebarD,
            string lowerRebarDiameter,
            bool isLowerColumn,
            LAYER_TYPE originalLayerType,
            double divLength,
            double lowerColumnRebarBottom,
            out double originalCutoffLength,
            out double cutoffBottom)
        {

            // 元の柱の中止まり筋長さ取得
            originalCutoffLength = GetCutoffLength(doc, data, bottomRebarD,
                GetBaseElementHeight(isLowerColumn ? column : lowerColumn));

            double top;// bottom;
            double clearance = GetMarkSetting(column).SlabClearanceInternalUnits;

            // 上層柱のスリーブ長・e取得
            double upperSleeveLength, upperE;
            (upperSleeveLength, upperE) = GetSleeveLengths(jointTypeName, bottomRebarD);       // 上層柱のスリーブ→柱脚径で取得

            // 下層柱のスリーブ長・e取得
            double bottomSleeveLength, bottomE;
            // 最下層又は最下層且つ最上層は自身の柱脚径・その他は下階の柱頭径で取得
            (bottomSleeveLength, bottomE) = GetSleeveLengths(jointTypeName, (originalLayerType == LAYER_TYPE.BOTTOM || originalLayerType == LAYER_TYPE.BOTTOMANDTOP) ? bottomRebarD : lowerRebarDiameter);

            double columnBottom = ColumnUtilities.GetAbsoluteOffest(column);


            //元の一つの柱だったときの中止まり筋長さを取得
            if (isLowerColumn)
            {

                // 最上層の下層柱
                if (originalLayerType == LAYER_TYPE.TOP)
                {
                    // 中止まり筋の下端取得
                    double originalRebarBottom = GetRebarTopInTopLayerColumn(doc, data, topRebarD) - originalCutoffLength;
                    cutoffBottom = originalRebarBottom;

                    // 上層柱の下端取得
                    double upperColumnBottom = ColumnUtilities.GetAbsoluteOffest(upperColumn);

                    if (originalRebarBottom > upperColumnBottom)
                        return default(double);     // 下層柱まで中止まり筋が伸びていない
                    else
                    {
                        top = upperColumnBottom + (upperSleeveLength - upperE - ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_THOUGHTLENGTH_ADJUST));
                        cutoffBottom = originalRebarBottom;
                    }
                    //柱上端から最低500mmの飲み込みを確保する
                    if (columnBottom + divLength - cutoffBottom < UnitUtils.ConvertToInternalUnits(MAINREBARPLAN_SHORTESTCUTOFFLENGTH, UnitTypeId.Millimeters))
                    {
                        cutoffBottom = columnBottom + divLength - UnitUtils.ConvertToInternalUnits(MAINREBARPLAN_SHORTESTCUTOFFLENGTH, UnitTypeId.Millimeters);
                    }
                }
                else
                {
                    // 最下層・中間階

                    //元の柱の中止まり筋上端より低い位置に分割長さがあるなら下層と上層に分かれる
                    if (originalCutoffLength + (bottomSleeveLength - bottomE) > divLength)
                    {
                        cutoffBottom = columnBottom + (bottomSleeveLength - bottomE);
                        top = columnBottom + divLength + clearance + (upperSleeveLength - upperE - ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_THOUGHTLENGTH_ADJUST));
                    }
                    else
                    {
                        // 上層まで伸びていない
                        cutoffBottom = columnBottom + (bottomSleeveLength - bottomE);
                        return originalCutoffLength;
                    }
                }

            }
            //上層柱
            else
            {
                if (originalLayerType == LAYER_TYPE.TOP)
                {
                    // 中止まり筋の上端・下端取得
                    double originalRebarTop = GetRebarTopInTopLayerColumn(doc, data, topRebarD);
                    double originalRebarBottom = originalRebarTop - originalCutoffLength;

                    if (originalRebarBottom > columnBottom)
                    {
                        cutoffBottom = originalRebarBottom;
                        return originalCutoffLength;     // 下層柱まで中止まり筋が伸びていない→元の中止まり筋長さと同じ
                    }
                    else
                    {
                        // 下層柱まで伸びている→通し筋と同じ
                        top = originalRebarTop;
                        cutoffBottom = columnBottom + upperSleeveLength - upperE;
                    }
                }
                else
                {
                    // 下層柱の下端
                    double lowerColumnBottom = ColumnUtilities.GetAbsoluteOffest(lowerColumn);

                    //元の柱の中止まり筋上端より低い位置に分割長さがあるなら下層と上層に分かれる
                    if (originalCutoffLength + (bottomSleeveLength - bottomE) > divLength)
                    {
                        cutoffBottom = columnBottom + upperSleeveLength - upperE;
                        top = lowerColumnBottom + lowerColumnRebarBottom + originalCutoffLength;
                    }
                    else
                    {
                        // 上層柱まで伸びていない
                        cutoffBottom = 0;
                        return 0;
                    }
                }
            }
            if (top - cutoffBottom < ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SHORTESTCUTOFFLENGTH))
                return ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SHORTESTCUTOFFLENGTH);
            return top - cutoffBottom;
        }


        /// <summary>
        /// 中止まり筋長さ取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="data">変換情報</param>
        /// <param name="bottomRebarD">自身の柱脚径</param>
        /// <param name="bottom">下端</param>
        /// <returns>中止まり筋長さ</returns>
        private double GetCutoffLength(
            Document doc,
            ColumnConvertModel data,
            string bottomRebarD,
            double bottom)
        {
            double length;
            //Roundup({内法寸法}/2+15x{鉄筋径}, 10mm}+100mm

            double ho = GetColumnHoLength(doc, data, bottom);
            //int diameter = int.Parse(rebarDiameter.Remove(0, 1));

            int diameter = Utilities.GetRebarDiameter(bottomRebarD);
            length = (ConvertUtilities.FeetToMilli(ho) / 2) + (15 * diameter);
            length = (Math.Ceiling(length / 10) * 10) + 100;
            return ConvertUtilities.MilliToFeet(length);
        }

        /// <summary>
        /// 分割柱じゃない場合の補助筋情報取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="column">構造柱</param>
        /// <param name="data">変換情報</param>
        /// <param name="originalLayerType">元の層タイプ種類</param>
        /// <param name="topX1">柱頭 X方向1段主筋本数</param>
        /// <param name="topY1">柱頭 Y方向1段主筋本数</param>
        /// <param name="bottomX1">柱脚 X方向1段主筋本数</param>
        /// <param name="bottomY1">柱脚 Y方向1段主筋本数</param>
        /// <param name="cutoffLength">中止まり筋の長さ</param>
        /// <param name="mainRebarBottom">柱脚の主筋</param>
        /// <param name="topDiameter">主筋の直径</param>
        /// <param name="topCount">柱頭 主筋総本数</param>
        /// <param name="bottomCount">柱脚 主筋総本数</param>
        /// <param name="subRebarLengthX">X補助筋の長さ</param>
        /// <param name="subRebarLengthY">Y補助筋の長さ</param>
        /// <param name="subRebarBottomX">X補助筋の下端</param>
        /// <param name="subRebarBottomY">Y補助筋の下端</param>
        private void GetSubRebaInfo(
            Document doc,
            FamilyInstance column,
            ColumnConvertModel data,
            //int layerType,
            LAYER_TYPE originalLayerType,
            int topX1,
            int topY1,
            int bottomX1,
            int bottomY1,
            double cutoffLength,
            double mainRebarBottom,
            string topDiameter,
            string bottomDiameter,
            out int topCount,
            out int bottomCount,
            out double subRebarLengthX,
            out double subRebarLengthY,
            out double subRebarBottomX,
            out double subRebarBottomY)
        {
            int topCountX = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                topCountY = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                bottomCountX = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                bottomCountY = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO;
            double columnBottom, columnLength, subRebarTop, subRebarBottom, columnInterval, cutoffInterval;
            columnLength = column.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble();
            columnBottom = ColumnUtilities.GetAbsoluteOffest(column);
            columnInterval = ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SUBREBARLENGTH_COLUMNINTERVAL);
            cutoffInterval = ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SUBREBARLENGTH_CUTOFFINTERVAL);
            double width = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetWidth(column, false), UnitTypeId.Millimeters);
            double depth = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetDepth(column, false), UnitTypeId.Millimeters);
            int topDiam = Utilities.GetRebarDiameter(topDiameter);
            int bottomDiam = Utilities.GetRebarDiameter(bottomDiameter);
            subRebarLengthX = columnLength - 2 * columnInterval;
            subRebarLengthY = columnLength - 2 * columnInterval;
            subRebarBottomX = columnInterval;
            subRebarBottomY = columnInterval;

            switch (originalLayerType)
            {
                case LAYER_TYPE.TOP:
                    if (HasSubrebar(depth, topDiam, topX1) == false && HasSubrebar(depth, bottomDiam, bottomX1) == false)
                    {
                        subRebarLengthX = default;
                        subRebarBottomX = default;
                        topCountX = default;
                        bottomCountX = default;
                    }
                    else if (HasSubrebar(depth, topDiam, topX1) == false || HasSubrebar(depth, bottomDiam, bottomX1) == false)
                    {
                        subRebarTop = GetRebarTopInTopLayerColumn(doc, data, topDiameter) - cutoffLength + cutoffInterval;
                        subRebarBottom = columnBottom + columnInterval;
                        subRebarLengthX = subRebarTop - subRebarBottom;
                        if (HasSubrebar(depth, topDiam, topX1) == false)
                            topCountX = default;
                        if (HasSubrebar(depth, bottomDiam, bottomX1) == false)
                            bottomCountX = default;
                    }

                    if (HasSubrebar(width, topDiam, topY1) == false && HasSubrebar(width, bottomDiam, bottomY1) == false)
                    {
                        subRebarLengthY = default;
                        subRebarBottomY = default;
                        topCountY = default;
                        bottomCountY = default;
                    }
                    else if (HasSubrebar(width, topDiam, topY1) == false || HasSubrebar(width, bottomDiam, bottomY1) == false)
                    {
                        subRebarTop = GetRebarTopInTopLayerColumn(doc, data, topDiameter) - cutoffLength + cutoffInterval;
                        subRebarBottom = columnBottom + columnInterval;
                        subRebarLengthY = subRebarTop - subRebarBottom;
                        if (HasSubrebar(width, topDiam, topY1) == false)
                            topCountY = default;
                        if (HasSubrebar(width, bottomDiam, bottomY1) == false)
                            bottomCountY = default;

                    }
                    break;

                case LAYER_TYPE.BOTTOM:
                case LAYER_TYPE.BOTTOMANDTOP:
                case LAYER_TYPE.MIDDLE:     // ★要確認
                    if (HasSubrebar(depth, topDiam, topX1) == false && HasSubrebar(depth, bottomDiam, bottomX1) == false)
                    {
                        subRebarLengthX = default;
                        subRebarBottomX = default;
                        topCountX = default;
                        bottomCountX = default;
                    }
                    else if (HasSubrebar(depth, topDiam, topX1) == false || HasSubrebar(depth, bottomDiam, bottomX1) == false)
                    {
                        subRebarTop = columnBottom + columnLength - columnInterval;
                        subRebarBottom = columnBottom + mainRebarBottom + cutoffLength - cutoffInterval;
                        subRebarLengthX = subRebarTop - subRebarBottom;
                        subRebarBottomX = mainRebarBottom + cutoffLength - cutoffInterval;
                        if (HasSubrebar(depth, topDiam, topX1) == false)
                            topCountX = default;
                        if (HasSubrebar(depth, bottomDiam, bottomX1) == false)
                            bottomCountX = default;
                    }

                    if (HasSubrebar(width, topDiam, topY1) == false && HasSubrebar(width, bottomDiam, bottomY1) == false)
                    {
                        subRebarLengthY = default;
                        subRebarBottomY = default;
                        topCountY = default;
                        bottomCountY = default;
                    }
                    else if (HasSubrebar(width, topDiam, topY1) == false || HasSubrebar(width, bottomDiam, bottomY1) == false)
                    {
                        subRebarTop = columnBottom + columnLength - columnInterval;
                        subRebarBottom = columnBottom + mainRebarBottom + cutoffLength - cutoffInterval;
                        subRebarLengthY = subRebarTop - subRebarBottom;
                        subRebarBottomY = mainRebarBottom + cutoffLength - cutoffInterval;
                        if (HasSubrebar(width, topDiam, topY1) == false)
                            topCountY = default;
                        if (HasSubrebar(width, bottomDiam, bottomY1) == false)
                            bottomCountY = default;
                    }
                    break;

            }
            topCount = topCountX + topCountY;
            bottomCount = bottomCountX + bottomCountY;
        }

        /// <summary>
        /// 分割柱の場合の補助筋情報取得
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="column"></param>
        /// <param name="isLowerColumn"></param>
        /// <param name="originalLayerType"></param>
        /// <param name="topX1">柱頭 X方向1段主筋本数</param>
        /// <param name="topY1">柱頭 Y方向1段主筋本数</param>
        /// <param name="bottomX1">柱脚 X方向1段主筋本数</param>
        /// <param name="bottomY1">柱脚 Y方向1段主筋本数</param>
        /// <param name="mainRebarBottom">主筋下端</param>
        /// <param name="throughLength">通し筋の長さ</param>
        /// <param name="cutoffLength">中止まり筋の長さ</param>
        /// <param name="topCount">柱頭 主筋総本数</param>
        /// <param name="bottomCount">柱脚 主筋総本数</param>
        /// <param name="subRebarLengthX">X補助筋の長さ</param>
        /// <param name="subRebarLengthY">Y補助筋の長さ</param>
        /// <param name="subRebarBottomX">X補助筋の下端</param>
        /// <param name="subRebarBottomY">Y補助筋の下端</param>
        private void GetSubRebarInfoInDivColumn(FamilyInstance column,
                                                bool isLowerColumn,
                                                LAYER_TYPE originalLayerType,
                                                int topX1,
                                                int topY1,
                                                int bottomX1,
                                                int bottomY1,
                                                int topDiam,
                                                int btmDiam,
                                                double mainRebarBottom,
                                                double throughLength,
                                                double cutoffLength,
                                                out int topCount,
                                                out int bottomCount,
                                                out double subRebarLengthX,
                                                out double subRebarLengthY,
                                                out double subRebarBottomX,
                                                out double subRebarBottomY,
                                                double cutoffBottom)
        {
            int topCountX = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                topCountY = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                bottomCountX = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO,
                bottomCountY = Const.MAINREBARPLAN_SUBREBARLCOUNT_TWO;
            double subRebarTop, subRebarBottom;

            double columnLength = ColumnUtilities.GetHeight(column);
            double columnBottom = ColumnUtilities.GetAbsoluteOffest(column);
            double columnInterval = ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SUBREBARLENGTH_COLUMNINTERVAL);        // 20mm空ける
            double cutoffInterval = ConvertUtilities.MilliToFeet(Const.MAINREBARPLAN_SUBREBARLENGTH_CUTOFFINTERVAL);        // 150mmオーバーラップ
            double widthWoFukushi = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetWidth(column, false), UnitTypeId.Millimeters);
            double depthWoFukashi = UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetDepth(column, false), UnitTypeId.Millimeters);
            subRebarBottomX = columnInterval;
            subRebarBottomY = columnInterval;

            if (HasSubrebar(depthWoFukashi, topDiam, topX1) == false && HasSubrebar(depthWoFukashi, btmDiam, bottomX1) == false)
            {
                // 柱脚＆柱頭X1段筋の主筋間隔が300mm以下→X方向の補助筋がない
                subRebarLengthX = 0;
                subRebarBottomX = 0;
                topCountX = 0;
                bottomCountX = 0;
            }
            else if (HasSubrebar(depthWoFukashi, topDiam, topX1) && HasSubrebar(depthWoFukashi, btmDiam, bottomX1))
            {
                if (originalLayerType == LAYER_TYPE.TOP && isLowerColumn == false)
                    // コンクリート下端+20mm ～ コンクリート上端-20mm
                    subRebarLengthX = columnLength - 2 * columnInterval;
                else
                    // コンクリート下端+20mm ～ コンクリート上端-20mm
                    subRebarLengthX = columnLength - 2 * columnInterval;
            }
            else
            {
                if (originalLayerType == LAYER_TYPE.TOP && isLowerColumn == false)
                {
                    // 中止まり筋と150mmオーバーラップ
                    // 上から伸びている
                    subRebarBottom = columnBottom + columnInterval;
                    subRebarTop = cutoffBottom + cutoffInterval;
                    subRebarBottomX = subRebarBottom - columnBottom;
                    subRebarLengthX = subRebarTop - subRebarBottom;
                    // 柱頭に補助筋無し
                    topCountX = 0;
                }
                else
                {
                    // 中止まり筋と150mmオーバーラップ
                    // 下から伸びている
                    subRebarBottom = columnBottom + mainRebarBottom + cutoffLength - cutoffInterval;
                    subRebarTop = columnBottom + columnLength - columnInterval;
                    subRebarBottomX = subRebarBottom - columnBottom;
                    subRebarLengthX = subRebarTop - subRebarBottom;
                    bottomCountX = 0;
                }
            }

            if (HasSubrebar(widthWoFukushi, topDiam, topY1) == false && HasSubrebar(widthWoFukushi, btmDiam, bottomY1) == false)
            {
                // 柱脚＆柱頭Y1段筋の主筋間隔が300mm以下→Y方向の補助筋がない
                subRebarLengthY = 0;
                subRebarBottomY = 0;
                topCountY = 0;
                bottomCountY = 0;
            }
            else if (HasSubrebar(widthWoFukushi, topDiam, topY1) && HasSubrebar(widthWoFukushi, btmDiam, bottomY1))
            {
                if (originalLayerType == LAYER_TYPE.TOP && isLowerColumn == false)
                    // コンクリート下端+20mm ～ コンクリート上端-20mm
                    subRebarLengthY = columnLength - 2 * columnInterval;
                else
                    // コンクリート下端+20mm ～ コンクリート上端-20mm
                    subRebarLengthY = columnLength - 2 * columnInterval;
            }
            else
            {
                if (originalLayerType == LAYER_TYPE.TOP && isLowerColumn == false)
                {
                    // 中止まり筋と150mmオーバーラップ
                    // 上から伸びている
                    subRebarBottom = columnBottom + columnInterval;
                    subRebarTop = cutoffBottom + cutoffInterval;
                    subRebarBottomY = subRebarBottom - columnBottom;
                    subRebarLengthY = subRebarTop - subRebarBottom;
                    // 柱頭に補助筋無し
                    topCountY = 0;
                }
                else
                {
                    // 中止まり筋と150mmオーバーラップ
                    // 下から伸びている
                    subRebarBottom = columnBottom + mainRebarBottom + cutoffLength - cutoffInterval;
                    subRebarTop = columnBottom + columnLength - columnInterval;
                    subRebarBottomY = subRebarBottom - columnBottom;
                    subRebarLengthY = subRebarTop - subRebarBottom;
                    bottomCountY = 0;
                }
            }

            topCount = topCountX + topCountY;
            bottomCount = bottomCountX + bottomCountY;
        }

        /// <summary>
        /// 補助筋が短いかどうか
        /// </summary>
        /// <param name="columnSize">柱サイズ（フカシを含めない）</param>
        /// <param name="diameter">呼び径</param>
        /// <param name="cnt1">1段筋の主筋本数</param>
        /// <returns>
        /// true：短い補助筋（中止まり筋上端と150mm重複 ～ コンクリート上端・下端から20mm離れるまで）
        /// false：長い補助筋（コンクリート下端+20mm ～ コンクリート上端-20mm）
        /// </returns>
        bool IsShortSubrebar(double columnSize, int diameter, int cnt1)
        {
            bool isMax7Rebar = Utilities.IsMax7Rebar(columnSize, diameter);
            double interval3 = (columnSize - (Const.MAINREBARPLAN_REBAR_INTERVAL1 + Const.MAINREBARPLAN_REBAR_INTERVAL2) * 2) / (isMax7Rebar ? 4 : 5);
            double interval4 = (columnSize - (Const.MAINREBARPLAN_REBAR_INTERVAL1 + Const.MAINREBARPLAN_REBAR_INTERVAL2) * 2) / (isMax7Rebar ? 4 : 5);
            double interval5 = isMax7Rebar ? 0 : (columnSize - (Const.MAINREBARPLAN_REBAR_INTERVAL1 + Const.MAINREBARPLAN_REBAR_INTERVAL2 + interval3 + interval4) * 2);
            double interval = 0;
            switch (cnt1)
            {
                case 2:
                    interval = columnSize - Const.MAINREBARPLAN_REBAR_INTERVAL1 * 2;
                    break;

                case 4:
                    interval = columnSize - (Const.MAINREBARPLAN_REBAR_INTERVAL1 + Const.MAINREBARPLAN_REBAR_INTERVAL2) * 2;
                    break;

                case 5:
                    interval = columnSize - (Const.MAINREBARPLAN_REBAR_INTERVAL1 + Const.MAINREBARPLAN_REBAR_INTERVAL2) * 2 - interval3;
                    break;

                case 6:
                    interval = interval4 * 2 + interval5;
                    break;

                case 7:
                    interval = interval4 + interval5;
                    break;

                case 8:
                    interval = interval5;
                    break;

                default:
                    break;
            }
            return interval < Const.MAINREBARPLAN_SUBREBARLENGTH_REBARINTERVAL;
        }

        bool HasSubrebar(double columnSize, int diameter, int cnt1)
        {
            return cnt1 <= (Utilities.IsMax7Rebar(columnSize, diameter) ? 5 : 6);
        }

        /// <summary>
        /// ビューポートの配置
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="view">ビュー</param>
        /// <param name="sheet">ビューシート</param>
        /// <param name="pos">配置位置</param>
        /// <param name="viewportType">ビューポートタイプ</param>
        /// <param name="viewport">ビューポート</param>
        /// <param name="existId">既存ビューID</param>
        /// <returns>true：成功、false：失敗</returns>
        bool PlaceViewport(Document doc,
                           Transaction t,
                           View view,
                           ViewSheet sheet,
                           XYZ pos,
                           ElementType viewportType,
                           out Viewport viewport,
                           ElementId existId)
        {
            viewport = null;
            try
            {
                t.Start(Properties.Resources.TRANS_PLACE_VIEWPORT);
                if (existId != null)
                {
                    doc.Delete(existId);
                }

                viewport = Viewport.Create(doc, sheet.Id, view.Id, XYZ.Zero);
                if (viewportType != null && viewport.GetTypeId() != viewportType.Id) {
                    viewport.ChangeTypeId(viewportType.Id);
                }
                // ビューポートの回転
                viewport.Rotation = ViewportRotation.Counterclockwise;

                // ビューポートの右端中心を配置枠の右端中心にあわせる
                BoundingBoxXYZ currentBox = viewport.get_BoundingBox(sheet);
                XYZ trans = pos.Subtract(new XYZ(-(currentBox.Min.X + currentBox.Max.X) / 2, (currentBox.Min.Y + currentBox.Max.Y) / 2, 0));
                //XYZ trans = pos.Subtract(new XYZ(currentBox.Max.X, (currentBox.Min.Y + currentBox.Max.Y) / 2, 0));
                ElementTransformUtils.MoveElement(doc, viewport.Id, trans);
                t.Commit();
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 定着板凡例の配置
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="draft">製図ビュー</param>
        /// <param name="sheet">ビューシート</param>
        /// <param name="viewportType">ビューティータイプ</param>
        /// <param name="viewport">ビューポート</param>
        /// <returns>true：成功、false：失敗</returns>
        bool PlaceFixedPlateLegend(bool isFirstFrame, Document doc, Transaction t, ViewDrafting draft, ViewSheet sheet
            , ElementType viewportType, out Viewport viewport)
        {
            viewport = null;

            try
            {
                t.Start();
                viewport = Viewport.Create(doc, sheet.Id, draft.Id, XYZ.Zero);
                if (viewportType != null && viewport.GetTypeId() != viewportType.Id)
                    viewport.ChangeTypeId(viewportType.Id);
                // ビューポートの回転
                viewport.Rotation = ViewportRotation.Counterclockwise;
                BoundingBoxXYZ draftBox = viewport.get_BoundingBox(sheet);
                ElementTransformUtils.MoveElement(doc, viewport.Id, new XYZ(
                    MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 2 : 3].Min.X - draftBox.Min.X
                    , MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 2 : 3].Min.Y - draftBox.Min.Y
                    , 0));
                t.Commit();
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 集計表の配置
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="sheet">ビューシート</param>
        /// <param name="keyplan">キープランビュー</param>
        /// <param name="viewportType">ビューポートタイプ</param>
        /// <param name="viewport">キープランビューポート</param>
        /// <returns>true：成功、false：失敗</returns>
        bool PlaceKeyplan(bool isFirstFrame,
                          Document doc,
                          Transaction t,
                          ViewSheet sheet,
                          XYZ pos,
                          ViewPlan keyplan,
                          ElementType viewportType,
                          out Viewport viewport)
        {
            viewport = null;
            try
            {
                t.Start("集計表グラフィックの生成");
                viewport = Viewport.Create(doc, sheet.Id, keyplan.Id, XYZ.Zero);
                if (viewportType != null && viewport.GetTypeId() != viewportType.Id)
                    viewport.ChangeTypeId(viewportType.Id);
                    string viewName = keyplan.Name;

                if (!viewName.Contains("キープラン")) {
                    // ビューポートの回転
                    viewport.Rotation = ViewportRotation.Counterclockwise;
                }
                BoundingBoxXYZ box = viewport.get_BoundingBox(sheet);
                
                XYZ trans = pos.Subtract(new XYZ(box.Max.X, Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y, 0));
                //ElementTransformUtils.MoveElement(doc, viewport.Id, trans);
                ElementTransformUtils.MoveElement(doc, viewport.Id, new XYZ(
                    trans.X
                    , Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y
                    , 0));

                    //ElementTransformUtils.MoveElement(doc, viewport.Id, new XYZ(
                    //    box.Max.X
                    //    , Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y
                    //    , 0));

                //if (viewName.Contains("キープラン")) {
                //    XYZ trans = pos.Subtract(new XYZ(box.Max.X, Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y, 0));
                //    ElementTransformUtils.MoveElement(doc, viewport.Id, trans);
                //    //ElementTransformUtils.MoveElement(doc, viewport.Id, new XYZ(
                //    //    box.Max.X
                //    //    , Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y
                //    //    , 0));
                //    
                //}
                //else {
                //    ElementTransformUtils.MoveElement(doc, viewport.Id, new XYZ(
                //        Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Min.X - box.Min.X
                //        , Const.MAINREBARPLAN_VIEWPORT_BOX[isFirstFrame ? 4 : 5].Max.Y - box.Max.Y
                //        , 0));
                //}
                t.Commit();
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }
            return true;
        }

        /// <summary>
        /// ビュースケールの設定
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="scale">スケール（数値部分）</param>
        /// <param name="viewTemplate">断面図ビューテンプレート</param>
        /// <returns>true：成功、false：失敗</returns>
        bool SetScale(Document doc, int scale, ViewSection viewTemplate)
        {
            using (Transaction t = new Transaction(doc, "ビュースケールの設定"))
            {
                try
                {
                    t.Start(Properties.Resources.TRANS_FIND_SCALE);
                    viewTemplate.Scale = scale;
                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// ビューが図面枠に収まるか
        /// </summary>
        /// <param name="viewSize">ビューサイズ</param>
        /// <returns>true：ビューが図面枠に収める、false：ビューが図面枠に収めない</returns>
        bool IsViewInsideOfTitleBlock(BoundingBoxUV viewSize)
        {
            double viewXSize = viewSize.Max.U - viewSize.Min.U + (Const.DIMENSION_INTERVAL * 2);
            double sheetXSize = Const.MAINREBARPLAN_TITLELOCK_BOX.Max.X - Const.MAINREBARPLAN_TITLELOCK_BOX.Min.X;
            if (viewXSize > sheetXSize)
                return false;

            double viewYSize = viewSize.Max.V - viewSize.Min.V + (Const.DIMENSION_INTERVAL * 2);
            double sheetYSize = Const.MAINREBARPLAN_TITLELOCK_BOX.Max.Y - Const.MAINREBARPLAN_TITLELOCK_BOX.Min.Y;
            if (viewYSize > sheetYSize)
                return false;

            return true;
        }

        /// <summary>
        /// 1シートにいくつビューを貼り付けるか決定
        /// </summary>
        /// <param name="viewSize">ビューサイズ</param>
        /// <returns>シートの中にビューインデックス</returns>
        int GetViewNumPerSheet(BoundingBoxUV viewSize)
        {
            int size = 1;

            double viewYSize = viewSize.Max.V - viewSize.Min.V + (Const.DIMENSION_INTERVAL * 2);
            double sheetYSize = Const.MAINREBARPLAN_TITLELOCK_BOX.Max.Y - Const.MAINREBARPLAN_TITLELOCK_BOX.Min.Y;

            // いくつ貼り付けられるか確認
            while (true)
            {
                double viewYTemp = viewYSize * (size + 1) + Const.MAINREBARPLAN_VIEWHEIGHT_INTERVAL * size;
                if (viewYTemp > sheetYSize)
                    break;
                size += 1;
            }
            return size;
        }

        /// <summary>
        /// 1ビューを分割するレベル取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="view">断面図</param>
        /// <param name="group">主筋計画グループ</param>
        /// <param name="mark">符号</param>
        /// <param name="levelList">レベル一覧</param>
        /// <returns>分割位置の一覧</returns>
        List<int> GetDivideViewPosition(Document doc, ViewSection view, Viewport viewport, MainRebarGroupModel group, string mark, List<Level> levelList)
        {
            List<int> dividePos = new List<int>();

            int divIndex = 0;
            int startIndex = 0;
            while (divIndex != levelList.Count - 1)
            {
                divIndex = GetDivideViewPosition(doc, view, viewport, group, mark, levelList, startIndex);
                if (divIndex == levelList.Count - 1)
                    break;

                dividePos.Add(divIndex);
                startIndex = divIndex;

                //if (dividePos.Count >= Const.MAINREBARPLAN_VIEWNUM_PERSHEET - 1)
                //	break;
            }

            return dividePos;
        }

        /// <summary>
        /// 1ビューを分割するレベル取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="view">断面図</param>
        /// <param name="group">主筋計画グループ</param>
        /// <param name="mark">符号</param>
        /// <param name="levelList">レベル一覧</param>
        /// <param name="startIndex">開始インデックス</param>
        /// <returns>分割するレベル</returns>
        int GetDivideViewPosition(Document doc, ViewSection view, Viewport viewport, MainRebarGroupModel group, string mark, List<Level> levelList, int startIndex)
        {
            int divIndex = levelList.Count - 1;

            if (Const.MAINREBARPLAN_VIEWPORT_BOX.Count() == 5 + startIndex) {
                return divIndex;
            }

            double sheetXSize = Const.MAINREBARPLAN_VIEWPORT_BOX[5 + startIndex].Max.Y - Const.MAINREBARPLAN_VIEWPORT_BOX[5 + startIndex].Min.Y;

            // 現在のセクションボックス
            BoundingBoxXYZ box = view.get_BoundingBox(null);

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_FIND_VIEWDIVPOS))
            {
                tg.Start();

                while (divIndex > startIndex + 1)
                {
                    UpdateCropBox(doc, view, group, mark, levelList[startIndex], levelList[divIndex], out BoundingBoxXYZ boxXYZ);
                    BoundingBoxUV viewSize = view.Outline;
                    double viewYSize = viewSize.Max.V - viewSize.Min.V;

                    if (viewYSize < sheetXSize)
                    {
                        tg.RollBack();
                        return divIndex;
                    }

                    divIndex--;
                }
                tg.RollBack();       // 元に戻す
            }

            return divIndex;
        }

        /// <summary>
        /// ビュー表示範囲を更新
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="view"></param>
        /// <param name="grid"></param>
        /// <param name="startGrid"></param>
        /// <param name="lastGrid"></param>
        /// <param name="bXAxis"></param>
        /// <param name="bUpdate"></param>
        /// <returns></returns>
        bool UpdateCropBox(Document doc, ViewSection view, MainRebarGroupModel group, string mark, Level startLevel, Level lastLevel
            , out BoundingBoxXYZ boxXYZ, bool bUpdate = false)
        {
            // 現在のセクションボックス
            BoundingBoxXYZ box = boxXYZ = view.get_BoundingBox(null);

            double minY, maxY;
            minY = startLevel.Elevation - Const.MAINREBARPLAN_VIEWHEIGHT_ADJUST;
            maxY = lastLevel.Elevation + Const.MAINREBARPLAN_VIEWHEIGHT_ADJUST * 1.5;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_CHANGE_VIEWSECTIONBOX))
            {
                try
                {
                    t.Start();
                    // 分割位置でセクションボックス再作成
                    if (bUpdate)
                    {
                        view.CropBox = UpdateSectionBox(minY, maxY, box);
                        view.Name = string.Format(
                            Const.MAINREBARPLAN_VIEWNAME_BETWEEN_FMT, group.GroupNo, mark, startLevel.Name, lastLevel.Name);
                    }
                    boxXYZ = view.CropBox;
                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// ビュー断面ボックス作成　Y軸沿い
        /// </summary>
        /// <param name="minY"></param>
        /// <param name="maxY"></param>
        /// <param name="minZ"></param>
        /// <param name="maxZ"></param>
        /// <returns></returns>
        BoundingBoxXYZ CreateSectionBoxForYAxisView(double minY, double maxY, double minZ, double maxZ, double location, double depth)
        {
            BoundingBoxXYZ sectionBox = new BoundingBoxXYZ
            {
                Min = new XYZ(-maxY, minZ, -location),
                Max = new XYZ(-minY, maxZ, -location + depth),
            };

            Transform transform = Transform.Identity;
            transform.Origin = XYZ.Zero;
            transform.BasisX = -XYZ.BasisY;
            transform.BasisY = XYZ.BasisZ;
            transform.BasisZ = transform.BasisX.CrossProduct(XYZ.BasisZ);
            sectionBox.Transform = transform;

            sectionBox.set_MinEnabled(0, true);
            sectionBox.set_MinEnabled(1, true);
            sectionBox.set_MinEnabled(2, true);

            sectionBox.set_MaxEnabled(0, true);
            sectionBox.set_MaxEnabled(1, true);
            sectionBox.set_MaxEnabled(2, true);

            sectionBox.Enabled = true;
            return sectionBox;
        }

        /// <summary>
        /// 断面ボックスの更新
        /// </summary>
        /// <param name="minY">Y座標の最小値</param>
        /// <param name="maxY">Y座標の最大値</param>
        /// <param name="preBox">変更前のBoundingBox</param>
        /// <returns>変更後のBoundingBox</returns>
        BoundingBoxXYZ UpdateSectionBox(double minY, double maxY, BoundingBoxXYZ preBox)
        {
            preBox.Min = new XYZ(preBox.Min.X, minY, preBox.Min.Z);
            preBox.Max = new XYZ(preBox.Max.X, maxY, preBox.Max.Z);

            return preBox;
        }

        /// <summary>
        /// キープランビューの生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="t">トランジション</param>
        /// <param name="firstLevel">最下階</param>
        /// <param name="group">主筋計画図グループ情報</param>
        /// <param name="keyplanView">生成したキープランビュー</param>
        /// <returns>true：成s功、false；失敗</returns>
        bool CreateKeyplanView(Document doc,
                               Transaction t,
                               double maxMultiple,
                               Level firstLevel,
                               MainRebarGroupModel group/*, ViewPlan viewTemplate*/,
                               ref double multiple,
                               out ViewPlan keyplanView)
        {
            string viewName = string.Format(Const.KEYPLAN_VIEWNAME_FMT, firstLevel.Name);
            View srcView = Utilities.GetViewByName(doc, viewName, typeof(ViewPlan));
            int scale = srcView.Scale;

            t.Start(Properties.Resources.TRANS_COLUMN_KEYPLAN);
            ElementId viewId = srcView.Duplicate(ViewDuplicateOption.WithDetailing);
            keyplanView = doc.GetElement(viewId) as ViewPlan;
            keyplanView.Name = string.Format(Const.MAINREBARPLAN_KEYPLANNAME_FMT, group.GroupNo);
            keyplanView.ViewTemplateId = /*viewTemplate?.Id ?? */ElementId.InvalidElementId;
            //t.Commit();
            if (multiple == default(double))
                for (int i = 0; multiple <= Const.KEYPLAN_SCALE_MULTIPLE_MAX; i++)
                {
                    multiple = Const.KEYPLAN_SCALE_MULTIPLE_MIN + i * Const.KEYPLAN_SCALE_MULTIPLE_STEP;
                    // スケールなどの調整
                    //t.Start(Properties.Resources.TRANS_COLUMN_KEYPLAN);
                    keyplanView.Scale = 2000;//(int)(scale * multiple);
                    //t.Commit();
                    if (Utilities.IsViewInsideBlock(keyplanView.Outline, Const.MAINREBARPLAN_VIEWPORT_BOX[4], true))
                        break;
                }
            //t.Start(Properties.Resources.TRANS_COLUMN_KEYPLAN);
            // 通芯と構造柱以外の物の削除
            ///*
            List<Element> delElements = new FilteredElementCollector(doc, viewId).WhereElementIsNotElementType()
                .Where(x => x.Category != null && (x.Category.Id.IntegerValue == (int)BuiltInCategory.OST_DetailComponentTags || x.Category.Id.IntegerValue == (int)BuiltInCategory.OST_Dimensions))
                .ToList();
            doc.Delete(delElements.Select(x => x.Id).ToArray());
            //*/
            List<Element> detailComonents = new FilteredElementCollector(doc, viewId).WhereElementIsNotElementType()
                .OfCategory(BuiltInCategory.OST_DetailComponents).ToList();
            List<FamilyInstance> cols = Utilities.GetConvertTargetColumnListByBaseLevel(doc, firstLevel);
            // グループメンバーの更新
            for (int i = 0; i < group.GridLocationList.Count; i++)
            {
                MainRebarGridLocationModel location = group.GridLocationList[i];
                FamilyInstance col = cols.Find(x => ColumnUtilities.GetLocationMark(x) == location.GridLocation);
                Element detailComponent = detailComonents.Find(x => x.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString() == col.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString());
                detailComponent?.LookupParameter(Const.COLUMN_PARAM_GROUP_MEMBER).Set(1);
                detailComponent?.LookupParameter(Const.COLUMN_PARAM_NOT_GROUP_MEMBER).Set(0);
            }
            // 詳細項目の構造柱の幅・奥行・打設方向サイズの調整
            double minMultiple = Math.Min(multiple, maxMultiple);
            for (int i = 0; i < detailComonents.Count; i++)
            {
                Element detailComponent = detailComonents[i];
                detailComponent.LookupParameter(Const.KEYPLAN_PARAM_WIDTH).Set(detailComponent.LookupParameter(Const.KEYPLAN_PARAM_WIDTH).AsDouble() * minMultiple);
                detailComponent.LookupParameter(Const.KEYPLAN_PARAM_LENGTH).Set(detailComponent.LookupParameter(Const.KEYPLAN_PARAM_LENGTH).AsDouble() * minMultiple);
                detailComponent.LookupParameter(Const.KEYPLAN_PARAM_CAST_SIZE).Set(detailComponent.LookupParameter(Const.KEYPLAN_PARAM_CAST_SIZE).AsDouble() * minMultiple);
                detailComponent.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LENGTH).Set(detailComponent.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LENGTH).AsDouble() * minMultiple);
            }
            t.Commit();
            return true;
        }

        /// <summary>
        /// 柱主筋最大本数チェックを行う
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>最大主筋本数を超える柱ID一覧</returns>
        List<ElementId> CheckColumnMainRebar(Document doc)
        {
            List<FamilyInstance> lst_Columns = Utilities.GetConvertTargetColumnList(doc);
            List<ElementId> ids = new List<ElementId>();

            foreach (FamilyInstance item in lst_Columns)
            {
                string top_rebardiameter = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_REBARDIAMETER)).AsString();
                string bottom_rebardiameter = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_REBARDIAMETER)).AsString();

                if (top_rebardiameter.Equals(MAINREBAR_DIAMETER) == false
                    && bottom_rebardiameter.Equals(MAINREBAR_DIAMETER) == false)
                {
                    continue;
                }

                double width = ConvertUtilities.FeetToMilli(ColumnUtilities.GetDepth(item));
                double depth = ConvertUtilities.FeetToMilli(ColumnUtilities.GetWidth(item));

                int topX1 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X1COUNT)).AsInteger();
                int topX2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_X2COUNT)).AsInteger();
                int topY1 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y1COUNT)).AsInteger();
                int topY2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_TOP_Y2COUNT)).AsInteger();
                int bottomX1 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X1COUNT)).AsInteger();
                int bottomX2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_X2COUNT)).AsInteger();
                int bottomY1 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y1COUNT)).AsInteger();
                int bottomY2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_BOTTOM_Y2COUNT)).AsInteger();
                
                // 副主筋の本数を追加する
                int topXSub2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue("柱頭_X方向2段副主筋本数")).AsInteger();
                int topYSub2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue("柱頭_Y方向2段副主筋本数")).AsInteger();
                int bottomXSub2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue("柱脚_X方向2段副主筋本数")).AsInteger();
                int bottomYSub2 = item.Symbol.LookupParameter(Utilities.GetMappingTableValue("柱脚_Y方向2段副主筋本数")).AsInteger();

                if (topX2 == 2) {
                    topX2 += topXSub2;
                }
                if (topY2 == 2) {
                    topY2 += topYSub2;
                }
                if (bottomX2 == 2) {
                    bottomX2 += bottomXSub2;
                }
                if (bottomY2 == 2) {
                    bottomY2 += bottomYSub2;
                }


                if (width == MAINREBARPLAN_COLUMNSIZE_920 && depth == MAINREBARPLAN_COLUMNSIZE_920)
                {
                    if (topX1 > MAINREBARPLAN_MAX7REBAR || topX2 > MAINREBARPLAN_MAX7REBAR ||
                        topY1 > MAINREBARPLAN_MAX7REBAR || topY2 > MAINREBARPLAN_MAX7REBAR ||
                        bottomX1 > MAINREBARPLAN_MAX7REBAR || bottomX2 > MAINREBARPLAN_MAX7REBAR ||
                        bottomY1 > MAINREBARPLAN_MAX7REBAR || bottomY2 > MAINREBARPLAN_MAX7REBAR)
                    {
                        ids.Add(item.Id);
                    }
                }
                else if (width == MAINREBARPLAN_COLUMNSIZE_920 && depth == MAINREBARPLAN_COLUMNSIZE_970)
                {
                    if (topX1 > MAINREBARPLAN_MAX7REBAR || topX2 > MAINREBARPLAN_MAX7REBAR ||
                        topY1 > MAINREBARPLAN_MAX8REBAR || topY2 > MAINREBARPLAN_MAX8REBAR ||
                        bottomX1 > MAINREBARPLAN_MAX7REBAR || bottomX2 > MAINREBARPLAN_MAX7REBAR ||
                        bottomY1 > MAINREBARPLAN_MAX8REBAR || bottomY2 > MAINREBARPLAN_MAX8REBAR)
                    {
                        ids.Add(item.Id);
                    }
                }
                else if (width == MAINREBARPLAN_COLUMNSIZE_970 && depth == MAINREBARPLAN_COLUMNSIZE_920)
                {
                    if (topX1 > MAINREBARPLAN_MAX8REBAR || topX2 > MAINREBARPLAN_MAX8REBAR ||
                        topY1 > MAINREBARPLAN_MAX7REBAR || topY2 > MAINREBARPLAN_MAX7REBAR ||
                        bottomX1 > MAINREBARPLAN_MAX8REBAR || bottomX2 > MAINREBARPLAN_MAX8REBAR ||
                        bottomY1 > MAINREBARPLAN_MAX7REBAR || bottomY2 > MAINREBARPLAN_MAX7REBAR)
                    {
                        ids.Add(item.Id);
                    }
                }
                else
                {
                    // nothing
                }
            }

            return ids;
        }
    }
}