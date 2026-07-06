#region
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.Setting;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static FsrpcProgress.ProgressConst;
using Application = Autodesk.Revit.ApplicationServices.Application;
using View = Autodesk.Revit.DB.View;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;
#endregion

namespace FsrpcDiagram.ColumnKeyPlan
{
    /// <summary>
    /// 柱キープラン作成コマンド
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    class ColumnKeyPlanCmd : IExternalCommand
    {
        /// <summary>プログレスバー</summary>
        ProgressManager _progress;

        /// <summary>
        /// KEYPLAN作成コマンド押下時の処理
        /// </summary>
        /// <param name="commandData">コマンドデータ</param>
        /// <param name="message">メッセージ</param>
        /// <param name="elements">メッセージの対象要素</param>
        /// <returns>処理結果</returns>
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
            if (opFlag != null && opFlag.Convert)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_OPERATION_CONVERT_TRUE);
                return Result.Cancelled;
            }
            if (opFlag == null)
                opFlag = new OperationFlagModel();
            // マッピングテーブルの更新
            if (Utilities.UpdateMappingTable() == false)
                return Result.Cancelled;

            // 対象柱取得
            Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByBaseLevel(doc);

            // キープランシート・ビューが作成済みか
            List<View> oldKeyPlanList = GetOldViewList(doc, columnMap);

            if (oldKeyPlanList.Count > 0)
            {
                if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_DELETE_KEYPLANVIEW) != WINDLG.TaskDialogResult.Ok)
                    return Result.Cancelled;

                // 削除対象のビューがアクティブビューか
                if (oldKeyPlanList.FindIndex(x => doc.ActiveView.Id.IntegerValue == x.Id.IntegerValue) >= 0)
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_DELETE_ACTIVEVIEW);
                    return Result.Cancelled;
                }
            }

            MessageWithCommands msgWCmd = new MessageWithCommands(
                Properties.Resources.MSG_TITLE_CONFIRM,
                Properties.Resources.MSG_KEYPLAN_CONFIRM_USE_DESIGNMODEL,
                Properties.Resources.MSG_KEYPLAN_CONFIRM_TITLE_USE_DESIGNMODEL,
                WINDLG.TaskDialogStandardIcon.Information,
                WINDLG.TaskDialogStandardButtons.Cancel,
                new string[] { Properties.Resources.MSG_KEYPLAN_CONFIRM_ALTER_USE_MSG, Properties.Resources.MSG_KEYPLAN_CONFIRM_ALTER_NOTUSE_MSG },
                Utilities.GetMainWindowHandle());

            Dictionary<string, List<DesignLinkColumnModel>> designDatas = null;
            double cornerGuardBottom = 0;

            if (msgWCmd.Result == 0)
            {
                // 意匠モデルを選択
                OpenFileDialog dlg = new OpenFileDialog()
                {
                    Filter = Properties.Resources.LABEL_SELECTDESIGNMODEL_FILTER,
                    Title = Properties.Resources.LABEL_SELECTDESIGNMODEL_TITLE,
                };
                if (dlg.ShowDialog() != DialogResult.OK)
                {
                    return Result.Cancelled;
                }

                _progress = new ProgressManager(OPERATIONTYPE.COLUMNKEYPLAN);
                _progress.Execute();
                _progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DESIGNMODEL, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.OPEN);
                designDatas = GetCornerGuardFromDesignModel(app, dlg.FileName, out cornerGuardBottom);
                if (designDatas == null)
                {
                    // キャンセル
                    return Result.Cancelled;
                }
            }
            else if (msgWCmd.Result == 1)
            {
                _progress = new ProgressManager(OPERATIONTYPE.COLUMNKEYPLAN);
                _progress.Execute();
                _progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DESIGNMODEL, 1, 0);

                // デフォルト値
                designDatas = new Dictionary<string, List<DesignLinkColumnModel>>();
                cornerGuardBottom = UnitUtils.ConvertToInternalUnits(Const.PROJECT_CORNERGUARDBOTTOM_DEFAULT, UnitTypeId.Millimeters);
            }
            else
            {
                // キャンセル
                return Result.Cancelled;
            }

            App.thisApp.IsCreatingKeyPlanView = true;
            bool bRet = CreateColumnKeyPlan(uidoc, doc, columnMap, designDatas, cornerGuardBottom, oldKeyPlanList, opFlag, (msgWCmd.Result == 0));
            _progress.CloseProcess();

            App.thisApp.IsCreatingKeyPlanView = false;
            if (bRet)
            {
                // 正常終了
                Utilities.ShowMessage(
                    Properties.Resources.MSG_TITLE_INFO,
                    Properties.Resources.MSG_KEYPLAN_FINISH,
                    WINDLG.TaskDialogStandardButtons.Ok,
                    WINDLG.TaskDialogStandardIcon.Information);
            }
            Utilities.SetStatusText(Properties.Resources.STATUS_OPERATION_FINISH);

            return Result.Succeeded;
        }

        /// <summary>
        /// 既存KEYPLANビュー一覧の取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="columnMap">レベル毎の構造柱インスタンス辞書</param>
        /// <returns>既存KEYPLANビュー一覧</returns>
        List<View> GetOldViewList(Document doc, Dictionary<Level, List<FamilyInstance>> columnMap)
        {
            List<View> oldViewList = new List<View>();

            foreach (KeyValuePair<Level, List<FamilyInstance>> levelData in columnMap)
            {
                string name = string.Format(Const.KEYPLAN_VIEWNAME_FMT, levelData.Key.Name);
                View view = Utilities.GetViewByName(doc, name, typeof(ViewPlan));
                if (view != null)
                    oldViewList.Add(view);

                View sheet = Utilities.GetViewByName(doc, name, typeof(ViewSheet));
                if (sheet != null)
                    oldViewList.Add(sheet);
            }

            return oldViewList;
        }

        /// <summary>
        /// キープランビュー作成
        /// </summary>
        /// <param name="uidoc">UIドキュメント</param>
        /// <param name="doc">ドキュメント</param>
        /// <param name="columnMap">レベル毎構造柱インスタンス一覧</param>
        /// <param name="designDatas">意匠モデルから取得したコーナーガードなどデザインデータ</param>
        /// <param name="cornerGuardBottom">コーナーガード-コンクリート下端からの高さ</param>
        /// <param name="oldKeyPlanList">既存KEYPLANビュー・シート一覧</param>
        /// <param name="opFlag">オペレーションフラグ</param>
        /// <param name="bDesignModel">意匠モデル利用有無フラグ</param>
        /// <returns>true：成功, false：失敗</returns>
        bool CreateColumnKeyPlan(
            UIDocument uidoc,
            Document doc,
            Dictionary<Level, List<FamilyInstance>> columnMap,
            Dictionary<string, List<DesignLinkColumnModel>> designDatas,
            double cornerGuardBottom,
            List<View> oldKeyPlanList,
            OperationFlagModel opFlag,
            bool bDesignModel)
        {
            // 設定情報取得
            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SETTING))
                return false;

            if (!CheckKeyViewSettingModel(doc, out double zoom, out DimensionType dimensionType))
            {
                _progress.CloseProcess();

                // 設定ミス
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_KEYPLAN_SETTING);
                return false;
            }

            // 平面図ビューファミリタイプ取得
            ViewFamilyType viewFamilyType = Utilities.GetViewFamilyFloorPlanType(doc);

            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_COLUMN_KEYPLAN))
            {
                tg.Start();

                try
                {
                    if (oldKeyPlanList.Count > 0)
                    {
                        if (!DeleteOldViewAndSheetList(doc, oldKeyPlanList))
                        {
                            tg.RollBack();
                            return false;
                        }
                    }

                    // プロジェクト設定情報取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.PROJECTSETTING))
                    {
                        tg.RollBack();
                        return false;
                    }

                    FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
                    ProjectSettingModel projectSetting = fsrpcConstructionData.GetProjectSetting(doc);
                    if (projectSetting == null)
                    {
                        // デフォルト情報生成
                        projectSetting = new ProjectSettingModel(doc);
                    }
                    // コーナーガード-コンクリート下端高さを更新
                    if (projectSetting.CommonSetting.CornerGuardBottom == 0 || bDesignModel)
                        projectSetting.CommonSetting.CornerGuardBottom = UnitUtils.ConvertFromInternalUnits(cornerGuardBottom, UnitTypeId.Millimeters);
                    fsrpcConstructionData.SetProjectSetting(doc, projectSetting);

                    // 共有パラメータ設定					
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SHAREDPARAM))
                    {
                        tg.RollBack();
                        return false;
                    }

                    SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
                    sharedParameterManager.SetKeyPlanParam();

                    // ビューテンプレート取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.VIETEMPLATE))
                    {
                        tg.RollBack();
                        return false;
                    }
                    ViewPlan viewTemplate = GetViewTemplate(doc);
                    if (viewTemplate == null)
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_VIEWTEMPLATE_NOTEXIST);
                        tg.RollBack();
                        return false;
                    }
                    HideNotParallelGridFromViewTemplate(doc, viewTemplate);

                    // 打設方向用の柱ファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.COLUMNFAMILY))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol[] symbolList = GetKeyPlanColumnFamilySymbol(doc);

                    // タグファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.TAGFAMILY))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol tagSymbol = GetKeyPlanTagFamilySymbol(doc);

                    // 符号タグファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.MARKTAGFAMILY))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol markTagSymbol = GetKeyPlanMarkTagFamilySymbol(doc);

                    // 図面枠ファミリシンボル取得
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.TITLEBLOCK))
                    {
                        tg.RollBack();
                        return false;
                    }
                    FamilySymbol titleBlock = GetKeyPlanTitleBlockFamilySymbol(doc);

                    if (symbolList[(int)Const.CASTDIRECTION_TYPE.TOP] == null ||
                        symbolList[(int)Const.CASTDIRECTION_TYPE.LEFT] == null ||
                        symbolList[(int)Const.CASTDIRECTION_TYPE.BOTTOM] == null ||
                        symbolList[(int)Const.CASTDIRECTION_TYPE.RIGHT] == null ||
                        tagSymbol == null || titleBlock == null || markTagSymbol == null)
                    {
                        _progress.CloseProcess();
                        tg.RollBack();
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_KEYPLANFAMILY_MISSING);
                        return false;
                    }
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SETTING, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_SETTING_TYPE.SIZE))
                    {
                        tg.RollBack();
                        return false;
                    }

                    List<Grid> gridXList = Utilities.GetGridList(doc, true, true);
                    List<Grid> gridYList = Utilities.GetGridList(doc, false, true);

                    int size = columnMap.Count;
                    if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.VIEW, size, 0))
                    {
                        tg.RollBack();
                        return false;
                    }
                    if (columnMap.Count == 0 || columnMap.Sum(x => x.Value.Count) == 0)
                    {
                        _progress.CloseProcess();
                        tg.RollBack();
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_TARGETCOLUMN_NOTEXIST);
                        return false;
                    }

                    int cnt = 0;
                    List<ViewPlan> keyPlanList = new List<ViewPlan>();
                    List<string> concreteStrengthList = new List<string>();
                    foreach (KeyValuePair<Level, List<FamilyInstance>> item in columnMap)
                    {
                        // ステータス文字列更新
                        Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CREATING_KEYPLAN_VIEW, ++cnt, size));
                        if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.VIEW, size, cnt))
                        {
                            tg.RollBack();
                            return false;
                        }

                        // ビュー生成
                        if (!CreateView(doc, item.Key, viewFamilyType, viewTemplate, out ViewPlan viewPlan))
                        {
                            tg.RollBack();
                            return false;
                        }

                        // ビュー切り替え
                        uidoc.ActiveView = viewPlan;

                        // 打設方向表示用柱を表示						
                        if (!PlaceKeyplanColumns(
                            doc,
                            item.Value,
                            viewPlan,
                            item.Key,
                            symbolList,
                            tagSymbol,
                            markTagSymbol,
                            zoom,
                            designDatas.ContainsKey(item.Key.Name) ? designDatas[item.Key.Name] : null,
                            out string concreteStrength))
                        {
                            tg.RollBack();
                            return false;
                        }
                        keyPlanList.Add(viewPlan);
                        concreteStrengthList.Add(concreteStrength);
                    }

                    // シート生成
                    if (!CreateSheet(doc, keyPlanList, concreteStrengthList, titleBlock, viewTemplate, zoom, projectSetting.CommonSetting.Chamfering))
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 寸法作成
                    if (!CreateDimensions(doc, keyPlanList, dimensionType, gridXList, gridYList, viewTemplate.Scale))
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 処理フラグ更新
                    opFlag.KeyPlan = true;
                    App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);

                }
                catch (Exception e)
                {
                    _progress.CloseProcess();
                    tg.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
                tg.Assimilate();
            }
            return true;
        }

        /// <summary>
        /// 前回作成キープランビュー・シート削除
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="oldKeyPlanList">既存KEYPLANビュー・シート一覧</param>
        /// <returns>true：成功, false：失敗</returns>
        bool DeleteOldViewAndSheetList(Document doc, List<View> oldKeyPlanList)
        {
            List<ElementId> delIds = (from View view in oldKeyPlanList select view.Id).ToList();

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_DELETE_KEYPLANVIEW))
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
        /// 意匠モデルからコーナーガード情報取得
        /// </summary>
        /// <param name="app">アプリケーション</param>
        /// <param name="designModel">デザインモデルのファイル名</param>
        /// <param name="cornerGuardBottom">コーナーガード-コンクリート下端からの高さ</param>
        /// <returns>レベル毎コーナーガード情報辞書</returns>
        Dictionary<string, List<DesignLinkColumnModel>> GetCornerGuardFromDesignModel(Application app, string designModel, out double cornerGuardBottom)
        {
            bool bFoundCornerGuardBottom = false;
            cornerGuardBottom = 0;

            Dictionary<string, List<DesignLinkColumnModel>> datas = new Dictionary<string, List<DesignLinkColumnModel>>();

            Document designDoc = app.OpenDocumentFile(designModel);

            if (_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DESIGNMODEL, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.GET) == false)
            {
                designDoc.Close(false);
                return null;
            }

            List<Level> levels = Utilities.GetLevelList(designDoc);

            List<FamilyInstance> columnAllList = Utilities.GetDesignConvertTargetColumnList(designDoc);

            foreach (Level level in levels)
            {
                // レベル単位で構造柱取得
                List<FamilyInstance> columnList = columnAllList.FindAll(x => x.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId() == level.Id);
                if (columnList.Count == 0)
                    continue;

                List<DesignLinkColumnModel> levelData = new List<DesignLinkColumnModel>();
                foreach (FamilyInstance column in columnList)
                {
                    DesignLinkColumnModel data = new DesignLinkColumnModel()
                    {
                        LocationMark = ColumnUtilities.GetLocationMark(column),
                        CornerA = GetCornerGuard(column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERA)),
                        CornerB = GetCornerGuard(column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERB)),
                        CornerC = GetCornerGuard(column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERC)),
                        CornerD = GetCornerGuard(column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERD)),
                        //CornerHeight = GetCornerGuardHeight(column.Symbol),
                    };

                    // フェーズ２の意匠の柱躯体ファミリパラメータが変更したため、対応する
                    if (data.CornerA)
                    {
                        data.CornerHeight = GetCornerGuardHeight(designDoc, column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERHEIGHT_A));
                    }
                    else if (data.CornerB)
                    {
                        data.CornerHeight = GetCornerGuardHeight(designDoc, column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERHEIGHT_B));
                    }
                    else if (data.CornerC)
                    {
                        data.CornerHeight = GetCornerGuardHeight(designDoc, column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERHEIGHT_C));
                    }
                    else if (data.CornerD)
                    {
                        data.CornerHeight = GetCornerGuardHeight(designDoc, column, Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERHEIGHT_D));
                    }
                    else
                    {
                        // nothing
                    }

                    levelData.Add(data);

                    // 下端高さ取得
                    if (!bFoundCornerGuardBottom)
                        bFoundCornerGuardBottom = GetCornerGuardBottom(column, out cornerGuardBottom);
                }

                datas.Add(level.Name, levelData);
            }

            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DESIGNMODEL, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.CLOSE))
            {
                designDoc.Close(false);
                return null;
            }

            designDoc.Close(false);

            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DESIGNMODEL, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE, (int)KEYPLAN_SUBTYPE_DESIGNMODEL_TYPE.SIZE))
                return null;

            return datas;
        }

        /// <summary>
        /// コーナーガード有無取得
        /// </summary>
        /// <param name="symbol">意匠モデルでの構造柱タイプ</param>
        /// <param name="paramName">コーナーガード属性名</param>
        /// <returns>true：コーナーガードあり, false：コーナーガードなし</returns>
        bool GetCornerGuard(FamilySymbol symbol, string paramName)
        {
            Parameter param = symbol.LookupParameter(paramName);
            return param != null && param.AsInteger() == 1;
        }

        /// <summary>
        /// コーナーガード-コンクリート下端からの高さ取得
        /// </summary>
        /// <param name="symbol">意匠モデルでの構造柱タイプ</param>
        /// <param name="cornerGuardBottom">コーナーガード-コンクリート下端からの高さ</param>
        /// <returns>true：成功, false：失敗</returns>
        bool GetCornerGuardBottom(FamilySymbol symbol, out double cornerGuardBottom)
        {
            cornerGuardBottom = 0;
            Parameter param = symbol.LookupParameter(Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERBOTTOM));
            if (param == null)
                return false;
            cornerGuardBottom = param.AsDouble();
            return true;
        }

        /// <summary>
        /// コーナーガード高さ取得
        /// </summary>
        /// <param name="symbol">意匠モデルでの構造柱タイプ</param>
        /// <returns>コーナーガード高さ</returns>
        double GetCornerGuardHeight(FamilySymbol symbol)
        {
            Parameter param = symbol.get_Parameter(BuiltInParameter.CASEWORK_HEIGHT);
            return param == null ? 0 : param.AsDouble();
        }

        /// <summary>
        /// コーナーガード有無取得
        /// </summary>
        /// <param name="instance">意匠モデルでの構造柱インスタンス</param>
        /// <param name="paramName">コーナーガード有無の属性名</param>
        /// <returns>true：成功, false：失敗</returns>
        bool GetCornerGuard(FamilyInstance instance, string paramName)
        {
            Parameter param = instance.LookupParameter(paramName);
            return param != null && param.AsInteger() == 1;
        }

        /// <summary>
        /// コーナーガード-コンクリート下端からの高さ取得
        /// </summary>
        /// <param name="instance">意匠モデルでの構造柱インスタンス</param>
        /// <param name="cornerGuardBottom">コーナーガード-コンクリート下端からの高さ</param>
        /// <returns>true：成功, false：失敗</returns>
        bool GetCornerGuardBottom(FamilyInstance instance, out double cornerGuardBottom)
        {
            cornerGuardBottom = 0;
            Parameter param = instance.LookupParameter(Utilities.GetMappingTableValue(Const.DESIGNCOLUMN_PARAM_CORNERBOTTOM));
            if (param == null)
                return false;
            cornerGuardBottom = param.AsDouble();
            return true;
        }

        /// <summary>
        /// コーナーガード高さ取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="instance">意匠モデルでの構造柱インスタンス</param>
        /// <param name="parameter">コーナーガード情報を保持する属性名</param>
        /// <returns>コーナーガード高さ</returns>
        double GetCornerGuardHeight(Document doc, FamilyInstance instance, string parameter)
        {
            Parameter para = instance.LookupParameter(parameter);
            ElementId eid = para.AsElementId();
            //ElementId eid = para.Id;
            FamilySymbol cornerFamily;
            try {
                Element elem = doc.GetElement(eid);
                cornerFamily = elem as FamilySymbol;
            }
            catch{
                return 0;
            }
            if (cornerFamily == null) {
                return 0;
            }
            //FamilySymbol cornerFamily = doc.GetElement(instance.LookupParameter(parameter).AsElementId()) as FamilySymbol;
            Parameter param = cornerFamily.get_Parameter(BuiltInParameter.CASEWORK_HEIGHT);
            return param == null ? 0 : param.AsDouble();
        }

        /// <summary>
        /// ビュー生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="level">対象レベル</param>
        /// <param name="viewFamilyType">対象ビューファミリタイプ</param>
        /// <param name="viewTemplate">対象ビューテンプレート</param>
        /// <param name="viewPlan">生成したKEYPLANビュー</param>
        /// <returns>true：成功, false：失敗</returns>
        bool CreateView(Document doc, Level level, ViewFamilyType viewFamilyType, ViewPlan viewTemplate, out ViewPlan viewPlan)
        {
            viewPlan = null;
            string viewName = string.Format(Const.KEYPLAN_VIEWNAME_FMT, level.Name);
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COLUMN_KEYPLAN))
            {
                try
                {
                    if (t.Start() == TransactionStatus.Started)
                    {
                        Element currentView = Utilities.GetViewByName(doc, viewName);
                        if (currentView != null)
                            doc.Delete(currentView.Id);

                        viewPlan = ViewPlan.Create(doc, viewFamilyType.Id, level.Id);
                        viewPlan.Name = viewName;
                        viewPlan.ViewTemplateId = viewTemplate.Id;
                    }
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
        /// キープラン構造柱配置
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="columnList">構造柱インスタンス一覧</param>
        /// <param name="viewPlan">対象ビュー</param>
        /// <param name="level">対象レベル</param>
        /// <param name="symbolList">打設方向構造柱ファミリタイプ</param>
        /// <param name="tagSymbol">対象タグタイプ</param>
        /// <param name="markTagSymbol">マークタグタイプ</param>
        /// <param name="zoom">デフォルメ倍率</param>
        /// <param name="designData">意匠モデルから取得したコーナーガードなどデザインデータ</param>
        /// <param name="concreteStrength">鉄筋強度</param>
        /// <returns>true：成功, false：失敗</returns>
        bool PlaceKeyplanColumns(
            Document doc,
            List<FamilyInstance> columnList,
            ViewPlan viewPlan,
            Level level,
            FamilySymbol[] symbolList,
            FamilySymbol tagSymbol,
            FamilySymbol markTagSymbol,
            double zoom,
            List<DesignLinkColumnModel> designData,
            out string concreteStrength)
        {
            // コンクリート強度検索
            bool bFound = false;
            concreteStrength = string.Empty;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COLUMN_KEYPLAN))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    //if (!symbol.IsActive)
                    //	symbol.Activate();

                    if (tagSymbol.IsActive == false)
                        tagSymbol.Activate();

                    if (markTagSymbol.IsActive == false)
                        markTagSymbol.Activate();

                    // 打設方向表示用柱を表示
                    foreach (FamilyInstance column in columnList)
                    {
                        LocationPoint p = column.Location as LocationPoint;
                        if (p == null)
                            continue;
                        try
                        {
                            // 元の構造柱から情報取得
                            if (bFound == false)
                            {
                                concreteStrength = Utilities.GetConcreteStrength(column.Symbol.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM).AsValueString());
                                bFound = true;
                            }

                            double width = ColumnUtilities.GetWidth(column, false);
                            double length = ColumnUtilities.GetDepth(column, false);

                            string locationMark = ColumnUtilities.GetLocationMark(column);

                            // インスタンス配置
                            XYZ pt = new XYZ(p.Point.X, p.Point.Y, p.Point.Z + level.Elevation);
                            Const.CASTDIRECTION_TYPE castType = Const.GetCastDirection(column.LookupParameter(Const.COLUMN_PARAM_CASTDIRECTION).AsString());
                            FamilySymbol symbol = symbolList[(int)castType];
                            if (symbol.IsActive == false)
                                symbol.Activate();
                            FamilyInstance instance = doc.Create.NewFamilyInstance(pt, symbol, viewPlan);

                            // パラメータ設定 デフォルメ倍
                            instance.LookupParameter(Const.KEYPLAN_PARAM_WIDTH).Set(width * zoom);
                            instance.LookupParameter(Const.KEYPLAN_PARAM_LENGTH).Set(length * zoom);

                            // コーナーガード初期値設定
                            int index = -1;
                            if (designData != null && (index = designData.FindIndex(x => x.LocationMark == locationMark)) >= 0)
                            {
                                // キープラン構造柱に設定
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTTOP).Set(designData[index].CornerA ? 1 : 0);
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTBOTTOM).Set(designData[index].CornerB ? 1 : 0);
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTBOTTOM).Set(designData[index].CornerC ? 1 : 0);
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTTOP).Set(designData[index].CornerD ? 1 : 0);
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).Set(designData[index].CornerHeight);

                                // 構造柱に設定
                                column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTTOP).Set(designData[index].CornerA ? 1 : 0);
                                column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM).Set(designData[index].CornerB ? 1 : 0);
                                column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTBOTTOM).Set(designData[index].CornerC ? 1 : 0);
                                column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTTOP).Set(designData[index].CornerD ? 1 : 0);
                                column.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).Set(designData[index].CornerHeight);
                            }
                            else
                            {
                                // キープラン構造柱に構造柱の値を設定
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTTOP).Set(column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTTOP).AsInteger());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTBOTTOM).Set(column.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM).AsInteger());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTBOTTOM).Set(column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTBOTTOM).AsInteger());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTTOP).Set(column.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTTOP).AsInteger());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).Set(column.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).AsDouble());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).Set(column.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger());
                                instance.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).Set(column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble());
                            }

                            // 打設方向
                            column.LookupParameter(Const.COLUMN_PARAM_CASTDIRECTION).Set(Const.GetCastDirectionVal(castType));

                            // 部材名称
                            string pcName = ColumnUtilities.DefinePcName(column);
                            instance.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).Set(pcName);
                            bool bSplit = column.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 1;
                            instance.LookupParameter(Const.KEYPLAN_PARAM_PCNAME_TAG).Set(bSplit
                                ? ColumnUtilities.GetPcNameTop(column) + " " + ColumnUtilities.DefinePcNameBottom(column)
                                : pcName);

                            // 符号
                            instance.LookupParameter(Const.COLUMN_PARAM_MARK).Set(column.Symbol.LookupParameter(Utilities.GetMappingTableValue(Const.COLUMN_PARAM_MARK)).AsString());

                            // 元の構造柱ID保存
                            instance.LookupParameter(Const.KEYPLAN_PARAM_LINKCOLUMNID).Set(column.Id.ToString());

                            // 主筋計画図グループメンバー属性の設定
                            instance.LookupParameter(Const.COLUMN_PARAM_GROUP_MEMBER).Set(0);
                            instance.LookupParameter(Const.COLUMN_PARAM_NOT_GROUP_MEMBER).Set(1);

                            Reference instanceReference = new Reference(instance);
                            // タグ配置　キーファミリより1mxzoom下
                            XYZ tagPt = new XYZ(pt.X, pt.Y - UnitUtils.ConvertToInternalUnits(1000 * zoom, UnitTypeId.Millimeters), pt.Z);
                            IndependentTag tag = IndependentTag.Create(doc, tagSymbol.Id, viewPlan.Id, instanceReference, false, TagOrientation.Horizontal, tagPt);

                            // 符号タグ配置
                            IndependentTag markTag = IndependentTag.Create(doc, markTagSymbol.Id, viewPlan.Id, instanceReference, false, TagOrientation.Horizontal, pt);
                            markTag.Pinned = true;      // 表示位置固定
                        }
                        catch (Exception e)
                        {
                            Utilities.ShowExceptionMessage(e.Message);
                            t.RollBack();
                            return false;
                        }

                    }
                }
                t.Commit();
            }

            return true;
        }

        /// <summary>
        /// 通芯間の寸法生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="keyPlanList">KEYPLANビュー一覧</param>
        /// <param name="dimensionType">寸法タイプ</param>
        /// <param name="gridXList">X軸通芯一覧</param>
        /// <param name="gridYList">Y軸通芯一覧</param>
        /// <param name="scale">ビュースケール</param>
        /// <returns>true：成功, false：失敗</returns>
        bool CreateDimensions(Document doc, List<ViewPlan> keyPlanList, DimensionType dimensionType, List<Grid> gridXList, List<Grid> gridYList, int scale)
        {

            // 作成位置決定
            double leftEnd = Math.Min(gridXList.Min(x => (x.Curve as Line).GetEndPoint(0).X), gridXList.Min(x => (x.Curve as Line).GetEndPoint(1).X));
            double bottomEnd = Math.Min(gridYList.Min(x => (x.Curve as Line).GetEndPoint(0).Y), gridYList.Min(x => (x.Curve as Line).GetEndPoint(1).Y));

            // 始点がそろっていない通芯を対象外とする
            List<Grid> gridXListForDimension = gridXList.FindAll(x =>
                Utilities.IsNearlyEqual((x.Curve as Line).GetEndPoint(0).X, leftEnd) ||
                Utilities.IsNearlyEqual((x.Curve as Line).GetEndPoint(1).X, leftEnd));

            List<Grid> gridYListForDimension = gridYList.FindAll(x =>
                Utilities.IsNearlyEqual((x.Curve as Line).GetEndPoint(0).Y, bottomEnd) ||
                Utilities.IsNearlyEqual((x.Curve as Line).GetEndPoint(1).Y, bottomEnd));


            double interval = Const.DIMENSION_INTERVAL * scale;

            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DIMENSION, 1, 0))
            {
                return false;
            }

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COLUMN_KEYPLAN))
            {
                try
                {
                    if (t.Start() == TransactionStatus.Started)
                    {
                        ReferenceArray refArrayAllX = null, refArrayEachX = null, refArrayAllY = null, refArrayEachY = null;
                        Line lineAllX = null, lineEachX = null, lineAllY = null, lineEachY = null;

                        if (gridXListForDimension.Count >= 2)
                        {
                            // X方向　全通芯間の寸法
                            refArrayAllX = Utilities.CreateRefArrayFirstAndLast(gridXListForDimension.Select(x => x as Element).ToList());
                            lineAllX = Line.CreateBound(
                                new XYZ(leftEnd + interval, (gridXListForDimension.First().Curve as Line).Origin.Y, 0),
                                new XYZ(leftEnd + interval, (gridXListForDimension.Last().Curve as Line).Origin.Y, 0));

                            // X方向 各通芯間の寸法						
                            refArrayEachX = Utilities.CreateRefArrayAll(gridXListForDimension.Select(x => x as Element).ToList());
                            lineEachX = Line.CreateBound(
                                new XYZ(leftEnd + 2 * interval, (gridXListForDimension.First().Curve as Line).Origin.Y, 0),
                                new XYZ(leftEnd + 2 * interval, (gridXListForDimension.Last().Curve as Line).Origin.Y, 0));
                        }

                        if (gridYListForDimension.Count >= 2)
                        {
                            // Y方向　全通芯間の寸法
                            refArrayAllY = Utilities.CreateRefArrayFirstAndLast(gridYListForDimension.Select(x => x as Element).ToList());
                            lineAllY = Line.CreateBound(
                                new XYZ((gridYListForDimension.First().Curve as Line).Origin.X, bottomEnd + interval, 0),
                                new XYZ((gridYListForDimension.Last().Curve as Line).Origin.X, bottomEnd + interval, 0));

                            // Y方向　各通芯間の寸法
                            refArrayEachY = Utilities.CreateRefArrayAll(gridYListForDimension.Select(x => x as Element).ToList());
                            lineEachY = Line.CreateBound(
                                new XYZ((gridYListForDimension.First().Curve as Line).Origin.X, bottomEnd + 2 * interval, 0),
                                new XYZ((gridYListForDimension.Last().Curve as Line).Origin.X, bottomEnd + 2 * interval, 0));
                        }

                        //int cnt = 0;
                        foreach (ViewPlan keyPlan in keyPlanList)
                        {
                            //if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DIMENSION, keyPlanList.Count, ++cnt))
                            //{
                            //	return false;
                            //}

                            if (gridXListForDimension.Count >= 2)
                            {
                                // X方向　全通芯間の寸法							
                                Dimension dimensionAllX = doc.Create.NewDimension(keyPlan, lineAllX, refArrayAllX);
                                if (dimensionAllX.GetTypeId() != dimensionType.Id)
                                    dimensionAllX.ChangeTypeId(dimensionType.Id);

                                // X方向 各通芯間の寸法	
                                Dimension dimensionEachX = doc.Create.NewDimension(keyPlan, lineEachX, refArrayEachX);
                                if (dimensionEachX.GetTypeId() != dimensionType.Id)
                                    dimensionEachX.ChangeTypeId(dimensionType.Id);
                            }

                            if (gridYListForDimension.Count >= 2)
                            {
                                // Y方向　全通芯間の寸法
                                Dimension dimensionAllY = doc.Create.NewDimension(keyPlan, lineAllY, refArrayAllY);
                                if (dimensionAllY.GetTypeId() != dimensionType.Id)
                                    dimensionAllY.ChangeTypeId(dimensionType.Id);

                                // Y方向　各通芯間の寸法							
                                Dimension dimensionEachY = doc.Create.NewDimension(keyPlan, lineEachY, refArrayEachY);
                                if (dimensionEachY.GetTypeId() != dimensionType.Id)
                                    dimensionEachY.ChangeTypeId(dimensionType.Id);
                            }

                        }
                    }
                    t.Commit();

                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }

            }

            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.DIMENSION, 1, 1))
            {
                return false;
            }

            return true;
        }

        //ReferenceArray CreateRefArrayFirstAndLast(List<Grid> gridList)
        //{
        //	ReferenceArray refArray = new ReferenceArray();
        //	refArray.Append(new Reference(gridList.First()));
        //	refArray.Append(new Reference(gridList.Last()));

        //	return refArray;
        //}

        //ReferenceArray CreateRefArrayAll(List<Grid> gridList)
        //{
        //	ReferenceArray refArray = new ReferenceArray();
        //	foreach (Grid grid in gridList)
        //	{
        //		refArray.Append(new Reference(grid));
        //	}

        //	return refArray;
        //}

        /// <summary>
        /// シート生成
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="keyPlanList">KEYPLANビュー一覧</param>
        /// <param name="concreteStrengthList">主筋強度一覧</param>
        /// <param name="titleBlock">図面枠</param>
        /// <param name="viewTemplate">ビューテンプレート</param>
        /// <param name="zoom"></param>
        /// <param name="chamfering"></param>
        /// <returns>true：成功, false：失敗</returns>
        bool CreateSheet(
            Document doc,
            List<ViewPlan> keyPlanList,
            List<string> concreteStrengthList,
            FamilySymbol titleBlock,
            ViewPlan viewTemplate,
            double zoom,
            bool chamfering)
        {
            int sheetNo = 0;

            if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SHEET, keyPlanList.Count, 0))
                return false;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_COLUMN_KEYPLAN))
            {
                try
                {
                    ElementType viewportType = Utilities.GetViewportTypeWithNothing(doc);

                    //foreach (ViewPlan keyPlan in keyPlanList)
                    for (int i = 0; i < keyPlanList.Count; i++)
                    {
                        if (!_progress.UpdateCurrentNumber((int)KEYPLAN_SUBTYPE.SHEET, keyPlanList.Count, i + 1))
                            return false;

                        ViewPlan keyPlan = keyPlanList[i];

                        t.Start();
                        ViewSheet sheet = ViewSheet.Create(doc, titleBlock.Id);
                        sheet.Name = keyPlan.Name;

                        // 図面番号
                        sheet.get_Parameter(BuiltInParameter.SHEET_NUMBER).Set(string.Format(Const.KEYPLAN_SHEETNO_FMT, ++sheetNo));

                        // 発行目的
                        try
                        {
                            sheet.LookupParameter(Const.SHEET_PARAM_PURPOSE).Set(Const.KEYPLAN_SHEET_PURPOSE);
                        }
                        catch (Exception) { }

                        Viewport viewport = Viewport.Create(doc, sheet.Id, keyPlan.Id, Const.KEYPLAN_VIEW_SHEETPOSITION);
                        if (viewportType != null)
                        {
                            viewport.ChangeTypeId(viewportType.Id);
                        }
                        t.Commit();

                        // 図面枠取得
                        Element titleBlockInstance = Utilities.GetTitleBlock(doc, sheet);
                        if (titleBlockInstance != null)
                        {
                            // コンクリート強度設定
                            t.Start();
                            titleBlockInstance.LookupParameter(Const.TITLEBLOCK_PARAM_CONCRETESTRENGTH).Set(concreteStrengthList[i]);
                            t.Commit();
                        }

                        if (sheetNo == 1)
                        {
                            // 最初のシートでサイズ確認→おさまらなかったらviewTemplateの縮尺更新
                            for (int j = 0; j < Const.KEYPLAN_SCALE_TYPE.Length; j++)
                            {
                                t.Start();
                                viewTemplate.Scale = Const.KEYPLAN_SCALE_TYPE[j];
                                t.Commit();
                                if (IsViewInsideOfTitleBlock(keyPlan.Outline))
                                    break;
                            }

                            t.Start();
                            XYZ move = new XYZ(
                                Const.KEYPLAN_VIEW_SHEETPOSITION.X - (viewport.GetBoxOutline().MinimumPoint.X + viewport.GetBoxOutline().MaximumPoint.X) / 2,
                                Const.KEYPLAN_VIEW_SHEETPOSITION.Y - (viewport.GetBoxOutline().MinimumPoint.Y + viewport.GetBoxOutline().MaximumPoint.Y) / 2,
                                0);
                            ElementTransformUtils.MoveElement(doc, viewport.Id, move);

                            // 図面枠の縮尺表示設定
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_SCALESTRING).Set(string.Format(Const.TITLEBLOCK_VAL_SCALEFMT, viewTemplate.Scale));
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_COLUMNSCALESTRING).Set(string.Format(Const.TITLEBLOCK_VAL_SCALEFMT, Math.Round(viewTemplate.Scale / zoom, 0, MidpointRounding.AwayFromZero)));
                            // 面取り
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_CHAMFERING).Set(chamfering ? 1 : 0);
                            t.Commit();
                        }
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

        /// <summary>
        /// ビューが図面枠に収まるか
        /// </summary>
        /// <param name="viewSize">ビューサイズ</param>
        /// <returns>true：ビューが図面枠に収める、false：ビューが図面枠に収めない</returns>
        bool IsViewInsideOfTitleBlock(BoundingBoxUV viewSize)
        {
            double viewXSize = viewSize.Max.U - viewSize.Min.U;
            double sheetXSize = Const.KEYPLAN_TITLEBLOCK_BOX.Max.X - Const.KEYPLAN_TITLEBLOCK_BOX.Min.X;
            if (viewXSize > sheetXSize)
                return false;

            double viewYSize = viewSize.Max.V - viewSize.Min.V;
            double sheetYSize = Const.KEYPLAN_TITLEBLOCK_BOX.Max.Y - Const.KEYPLAN_TITLEBLOCK_BOX.Min.Y;
            if (viewYSize > sheetYSize)
                return false;

            return true;
        }

        /// <summary>
        /// 設定情報を取得→キープラン設定情報が有効か確認
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="zoom">デフォルメ倍率</param>
        /// <param name="dimensionType">寸法タイプ</param>
        /// <returns>true：成功, false：失敗</returns>
        bool CheckKeyViewSettingModel(Document doc, out double zoom, out DimensionType dimensionType)
        {
            zoom = 0;
            dimensionType = null;
            SettingFileXml xml = new SettingFileXml();
            if (!xml.LoadSetting(out SettingModel setting))
                return false;

            zoom = setting.KeyViewSetting.ZoomCoeff;

            dimensionType = Utilities.GetLinearDimensionType(doc, setting.KeyViewSetting.ViewSetting.DimensionName);
            if (dimensionType == null)
                return false;

            return true;
        }

        /// <summary>
        /// キープラン柱ファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>キープラン構造柱のファミリシンボル</returns>
        FamilySymbol[] GetKeyPlanColumnFamilySymbol(Document doc)
        {
            FamilySymbol[] symbolList = new FamilySymbol[]
            {
                GetKeyPlanColumnFamilySymbol(doc, Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTTOP),
                GetKeyPlanColumnFamilySymbol(doc, Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTLEFT),
                GetKeyPlanColumnFamilySymbol(doc, Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTBOTTOM),
                GetKeyPlanColumnFamilySymbol(doc, Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTRIGHT),
            };
            return symbolList;
        }

        /// <summary>
        /// KEYPLANビューの構造柱タイプの取得
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="typeName">構造柱タイプの名称</param>
        /// <returns>構造柱タイプ</returns>
        FamilySymbol GetKeyPlanColumnFamilySymbol(Document doc, string typeName)
        {
            // ロードされていなかったらロード
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, Const.KEYPLAN_COLUMN_FAMILYNAME, typeName);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.KEYPLAN_COLUMN_FAMILYNAME), typeName);
            }
            return symbol;
        }

        /// <summary>
        /// キープランタグファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>キープランタグファミリシンボル</returns>
        FamilySymbol GetKeyPlanTagFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.KEYPLAN_TAG_FAMILYNAME, Const.KEYPLAN_TAG_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.KEYPLAN_TAG_FAMILYNAME), Const.KEYPLAN_TAG_FAMILYNAME);
            }

            return symbol;
        }

        /// <summary>
        /// キープラン符号タグファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>キープラン符号タグファミリ</returns>
        FamilySymbol GetKeyPlanMarkTagFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponentTags, Const.KEYPLAN_MARKTAG_FAMILYNAME, Const.KEYPLAN_MARKTAG_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.KEYPLAN_MARKTAG_FAMILYNAME), Const.KEYPLAN_MARKTAG_FAMILYNAME);
            }

            return symbol;
        }

        /// <summary>
        /// 図面枠ファミリ取得
        /// プロジェクトになかったらロード
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>図面枠ファミリシンボル</returns>
        FamilySymbol GetKeyPlanTitleBlockFamilySymbol(Document doc)
        {
            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_TitleBlocks, Const.KEYPLAN_TITLEBLOCK_FAMILYNAME, Const.KEYPLAN_TITLEBLOCK_FAMILYNAME);
            if (symbol == null)
            {
                symbol = Utilities.LoadFamily(doc, FileManager.GetFamilyFilePath(Const.KEYPLAN_TITLEBLOCK_FAMILYNAME), Const.KEYPLAN_TITLEBLOCK_FAMILYNAME);
            }
            return symbol;
        }

        /// <summary>
        /// ビューテンプレート取得
        /// プロジェクトになかったらコピー
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <returns>ビューテンプレート取得</returns>
        ViewPlan GetViewTemplate(Document doc)
        {
            ViewPlan view = Utilities.GetViewPlanTemplate(doc, Const.KEYPLAN_VIEWTEMPLATENAME);
            if (view == null)
            {
                view = Utilities.CopyViewPlanTemplate(doc, Const.KEYPLAN_VIEWTEMPLATENAME);
            }

            return view;
        }

        /// <summary>
        /// 軸に平行でない通芯を非表示設定
        /// </summary>
        /// <param name="doc">ドキュメント</param>
        /// <param name="viewTemplate">ビューテンプレート</param>
        /// <returns>true：成功、false：失敗</returns>
        bool HideNotParallelGridFromViewTemplate(Document doc, ViewPlan viewTemplate)
        {
            // 平行でない通り芯取得
            //List<Grid> notParallelList = Utilities.GetGridNotParallelToAxisList(doc);
            List<Grid> gridWoutColumnList = Utilities.GetGridWoutTargetColumnList(doc);
            if (gridWoutColumnList == null || gridWoutColumnList.Count == 0)
                return true;

            List<ElementId> categories = new List<ElementId>() { new ElementId(BuiltInCategory.OST_Grids) };

            // フィルタ条件作成
            List<ElementFilter> filterRule = new List<ElementFilter>();
            foreach (Grid grid in gridWoutColumnList)
            {
                filterRule.Add(new ElementParameterFilter(ParameterFilterRuleFactory.CreateEqualsRule(new ElementId(BuiltInParameter.DATUM_TEXT), grid.Name, true)));
            }
            LogicalOrFilter logicalOrFilter = new LogicalOrFilter(filterRule);

            // 非表示にするフィルタ作成
            ParameterFilterElement filter = Utilities.CreateViewFilter(doc, Const.KEYPLAN_GRID_FILTERNAME, categories, logicalOrFilter);
            if (filter == null)
                return false;

            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_VIEWFILTER))
            {
                if (t.Start() == TransactionStatus.Started)
                {
                    viewTemplate.AddFilter(filter.Id);
                    viewTemplate.SetFilterVisibility(filter.Id, false);
                }

                t.Commit();
            }

            return true;
        }
    }
}
