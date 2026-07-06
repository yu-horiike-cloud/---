using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Forms;
using static FsrpcProgress.ProgressConst;
using APP = Autodesk.Revit.ApplicationServices.Application;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    class UpdatePcColumnPlan
    {
        struct NOBELONGCOLUMN_INFO
        {
            public FamilyInstance column;
            public string prevGroupId;
            public string filePath;
        };

        string[] GROUPID_BRANCH =
        {
            "a",
            "b",
            "c",
            "d",
            "e",
            "f",
            "g",
            "h",
            "i",
            "j",
            "k",
            "l",
            "m",
            "n",
            "o",
            "p",
            "q",
            "r",
            "s",
            "t",
            "u",
            "v",
            "w",
            "x",
            "y",
            "z",
        };

        Document _doc;
        APP _app;
        OperationFlagModel _opFlag;

        ProgressManager _progress;

        public UpdatePcColumnPlan(Document doc, APP app)
        {
            _doc = doc;
            _app = app;
        }

        public UpdatePcColumnPlan(Document doc, APP app, OperationFlagModel opFlag)
        {
            _doc = doc;
            _app = app;
            _opFlag = opFlag;
        }

        public bool Execute(Element column = null)
        {
            // 提出・申請フラグ取得
            RevisionDataViewModel vm = null;
            if (Utilities.IsHistoryEnabled(_doc))
            {
                vm = App.thisApp.FsrpcRevisionData.GetRevisionData(_doc);
                if (vm == null)
                    vm = new RevisionDataViewModel();
                RevisionManagementDlg dlg = new RevisionManagementDlg(_doc, vm);
                System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(dlg)
                {
                    Owner = Utilities.GetMainWindowHandle(),
                };
                dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
                bool? result = dlg.ShowDialog();
                if (result == null || result.Value == false)
                {
                    Utilities.ShowInfoMessage(Properties.Resources.MSG_OPERATION_CANCELED);
                    return false;
                }
            }

            if (column != null)
            {
                return Create(vm, column);
            }
            else if (_opFlag.CreatePcColumnPlan == false)
            {
                // 初回作成時
                return Create(vm, column);
            }
            else
            {
                // 部材図rvt一覧が存在するか
                if (PreviousPcColumnPlanExist() == false)
                {
                    if (Utilities.ShowConfirmMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_NOTEXIST) == Microsoft.WindowsAPICodePack.Dialogs.TaskDialogResult.Ok)
                    {
                        return Create(vm, column);
                    }
                    return false;
                }

                // 更新時
                return Update(vm);
            }
        }

        bool PreviousPcColumnPlanExist()
        {
            string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);
            if (Directory.Exists(folder) == false)
                return false;

            List<PcColumnPlanGroupSaveModel> childList = App.thisApp.FsrpcRelDiagram.GetChildList(_doc);
            if (childList == null)
                return false;

            foreach (PcColumnPlanGroupSaveModel child in childList)
            {
                if (File.Exists(Path.Combine(folder, child.PcColumnFilePath)) == false)
                    return false;
            }
            return true;
        }

        #region 初回部材図作成処理

        /// <summary>
        /// 初回作成時
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        bool Create(RevisionDataViewModel revData, Element column = null)
        {
            // 部材図テンプレートが存在するか
            string tempFile = FileManager.GetPcColumnPlanTemplateForPrj(_doc.PathName);
            if (File.Exists(tempFile) == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_TEMPLATE_NOTEXIST);
                return false;
            }

            _progress = new ProgressManager(OPERATIONTYPE.PCCOLUMNPLANCREATE);
            _progress.Execute();

            List<PcColumnPlanGroupSaveModel> groupSaveModels = null;

            // 対象柱取得
            Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByBaseLevel(_doc);
            if (CheckCornerguardHeight(columnMap) == false)
            {
                return false;
            }

            // 共通設定取得
            CommonSettingModel commonSetting = App.thisApp.FsrpcConstructionData.GetCommonSetting(_doc);

            // 基礎レベル単位のテンプレート作成
            if (CreateTemplateForBaseLevel(columnMap, commonSetting, out Dictionary<Level, string> tempFileMap) == false)
            {
                // フォルダ削除
                DeleteAllPcColumnPlanFile(FileManager.GetPcColumnPlanFolder(_doc.PathName), false);

                _progress.CloseProcess();
                return false;
            }

            // 構造柱のグルーピング
            Dictionary<Level, List<PcColumnPlanGroupModel>> groupMap = GroupPcColumnPlan(columnMap);

#if DEBUG
            // テスト用　選択柱が属する部材図だけ作成
            if (column != null)
            {
                Dictionary<Level, List<PcColumnPlanGroupModel>> tmpMap = new Dictionary<Level, List<PcColumnPlanGroupModel>>();
                foreach (KeyValuePair<Level, List<PcColumnPlanGroupModel>> levelItem in groupMap)
                {
                    PcColumnPlanGroupModel group = levelItem.Value.Find(x => x.ColumnMemberList.FindIndex(y => y.Column.Id == column.Id) >= 0);
                    if (group != null)
                    {
                        tmpMap.Add(levelItem.Key, new List<PcColumnPlanGroupModel>() { group });
                        break;
                    }
                }
                groupMap = tmpMap;
            }
#endif

            // 先付部品情報取得
            List<AttachedPartModel> attachedPartsList = App.thisApp.FsrpcConstructionData.GetAttachedPartsInfo(_doc);

            // グループごとの部材図rvt作成
            if (CreatePcColumnPlanProcess(column, groupMap, tempFileMap, commonSetting, attachedPartsList, out groupSaveModels, revData) == false)
            {
                // フォルダ削除
                DeleteAllPcColumnPlanFile(FileManager.GetPcColumnPlanFolder(_doc.PathName), false);

                _progress.CloseProcess();
                return false;
            }

            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_UPDATE_PCCOLUMNPLAN))
            {
                try
                {
                    tg.Start();

                    // 部材図グループ設定
                    UpdatePcColumnPlanGroup(groupSaveModels);

                    // 部材図グループ情報保存
                    App.thisApp.FsrpcRelDiagram.SetFsrpcRelDiagram(_doc, true, string.Empty, groupSaveModels);

                    if (_opFlag != null)        // テストコード用
                    {
                        _opFlag.CreatePcColumnPlan = true;
                        _opFlag.PcColumnPlanLastUpdated = DateTimeUtilities.GetCurrentDateTime();
                        App.thisApp.FsrpcOperationFlag.SetOperationFlag(_doc, _opFlag);
                    }

                    tg.Assimilate();
                }
                catch (Exception e)
                {
                    _progress.CloseProcess();
                    Utilities.ShowExceptionMessage(e.Message);

                    return false;
                }
            }
            _progress.CloseProcess();

            return true;
        }

        /// <summary>
        /// 構造柱の部材図グループ属性の更新
        /// </summary>
        /// <param name="groupSaveModels"></param>
        void UpdatePcColumnPlanGroup(List<PcColumnPlanGroupSaveModel> groupSaveModels)
        {
            // 部材図グループ設定
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_UPDATE_PCCOLUMNPLANGROUP))
            {
                t.Start();
                foreach (PcColumnPlanGroupSaveModel grpCol in groupSaveModels)
                {
                    foreach (int id in grpCol.ColumnIdList)
                    {
                        Element col = _doc.GetElement(new ElementId(id));
                        col?.LookupParameter(Const.PCCOLUMNPLAN_PARAM_PCCOLUMNPLANGROUP).Set(grpCol.PcColumnGroupName);
                    }
                }
                t.Commit();
            }
        }

        /// <summary>
        /// 基準レベル単位のテンプレートファイル作成
        /// </summary>
        /// <returns></returns>
        bool CreateTemplateForBaseLevel(
            Dictionary<Level, List<FamilyInstance>> columnMap,
            CommonSettingModel commonSetting,
            out Dictionary<Level, string> baseLevelTempNameList)
        {
            baseLevelTempNameList = new Dictionary<Level, string>();

            string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);
            if (DeleteAllPcColumnPlanFile(folder) == false)
                return false;

            // プロジェクトのテンプレート取得
            string tempFile = FileManager.GetPcColumnPlanTemplateForPrj(_doc.PathName);

            int size = columnMap.Count;
            int no = 1;
            foreach (KeyValuePair<Level, List<FamilyInstance>> levelItem in columnMap)
            {
                // 進捗画面更新
                if (_progress.UpdateCurrentNumber((int)PCCOLUMNPLANCREATE_SUBTYPE.TEMPLATE, size, no++) == false)
                    return false;

                // テンプレートコピー
                string levelTempFile = FileManager.GetPcColumnPlanTemplateForLevel(_doc.PathName, levelItem.Key.Name);
                File.Copy(tempFile, levelTempFile);

                // ファイル開いてキープランの構造柱有無調整
                Document levelTempDoc = _app.OpenDocumentFile(levelTempFile);

                List<FamilyInstance> keyColumnList = Utilities.GetPCColumnPlanKeyplanColumnList(levelTempDoc);

                // 削除対象のキープラン構造柱取得
                List<ElementId> delList =
                    (from FamilyInstance instance in keyColumnList.FindAll(x => levelItem.Value.FindIndex(y => ColumnUtilities.GetLocationMark(y) == ColumnUtilities.GetLocationMark(x)) < 0)
                     select instance.Id).ToList();

                try
                {
                    using (Transaction t = new Transaction(levelTempDoc, Properties.Resources.TRANS_CREATE_LEVELTEMP_PCCOLUMNPLAN))
                    {
                        t.Start();
                        levelTempDoc.Delete(delList);
                        t.Commit();
                    }

                    // プロジェクト単位のグローバルパラメータ設定
                    PcColumnPlanGlobalParam globalParam = new PcColumnPlanGlobalParam(levelTempDoc);
                    globalParam.SetProjectGlobalParameter(commonSetting);
                }
                catch (Exception e)
                {
                    levelTempDoc.Close(false);
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
                levelTempDoc.Close(true);
                FileManager.DeleteAllBackupRvts(levelTempFile);

                baseLevelTempNameList.Add(levelItem.Key, levelTempFile);
            }

            return true;
        }

        /// <summary>
        /// PC柱部材図ファイル作成
        /// </summary>
        /// <param name="groupMap"></param>
        /// <param name="tempFileMap"></param>
        /// <returns></returns>
        bool CreatePcColumnPlanProcess(
            Element column,
            Dictionary<Level, List<PcColumnPlanGroupModel>> groupMap,
            Dictionary<Level, string> tempFileMap,
            CommonSettingModel commonSetting,
            List<AttachedPartModel> attachedPartsList,
            out List<PcColumnPlanGroupSaveModel> groupSaveModels,
            RevisionDataViewModel revData)
        {
            int groupNum = groupMap.Sum(x => x.Value.Count);
            int cnt = 1;

            string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);

            AttachedPartModel cornerGuard = attachedPartsList.Find(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CORNERGUARD);

            groupSaveModels = new List<PcColumnPlanGroupSaveModel>();

            foreach (KeyValuePair<Level, List<PcColumnPlanGroupModel>> levelGroupList in groupMap)
            {
                // 該当レベルのテンプレートファイル
                string tempFile = tempFileMap[levelGroupList.Key];

                // レベル単位のグループ連番
                int groupNo = 1;
                foreach (PcColumnPlanGroupModel groupItem in levelGroupList.Value)
                {
                    if (_progress.UpdateCurrentNumber((int)PCCOLUMNPLANCREATE_SUBTYPE.CREATE, groupNum, cnt) == false)
                        return false;
                    Utilities.SetStatusText(string.Format(Properties.Resources.STATUS_CREATING_PCCOLUMNPLAN, cnt++, groupNum));
                    string groupName = string.Format(Const.PCCOLUMNPLAN_GROUPNAME_FMT, Utilities.GetLevelNo(levelGroupList.Key.Name), groupNo);

                    string fileName = Path.Combine(folder, string.Format(Const.PCCOLUMNPLAN_FILENAME_FMT, groupName));
                    File.Copy(tempFile, fileName);

                    Document pcColumnDoc = _app.OpenDocumentFile(fileName);

                    using (TransactionGroup tg = new TransactionGroup(pcColumnDoc, Properties.Resources.TRANS_CREATE_PCCOLUMNPLAN))
                    {
                        tg.Start();

                        try
                        {
                            // キープラン柱更新
                            if (UpdateKeyPlan(pcColumnDoc, groupItem) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            PcColumnPlanColumnModel columnLeader = groupItem.ColumnMemberList.First();

                            // コーナーガード更新
                            if (UpdateCornerGuard(pcColumnDoc, columnLeader, cornerGuard, commonSetting
                                , out FamilyInstance cornerAb, out FamilyInstance cornerAc
                                , out FamilyInstance cornerBd, out FamilyInstance cornerCd, false) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // 下レベル高さ更新
                            if (UpdateBaseLevel(pcColumnDoc, columnLeader, out Level baseLevel, out Level baseElementLevel, out Level topLevel) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // グローバルパラメータ更新
                            if (UpdateGlobalParam(pcColumnDoc, columnLeader, commonSetting) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // インスタンスパラメータ更新
                            if (UpdateInstanceParam(pcColumnDoc, columnLeader, commonSetting, groupName) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // 先付部品配置
                            if (PlaceInsertData(pcColumnDoc, null, columnLeader, baseLevel, baseElementLevel, topLevel, revData
                                , out List<EditInsertViewModel> pcColumnInsertList, out EditConductorViewModel pcColumnConductorData, false) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // 寸法作成
                            if (CreateDimensions(pcColumnDoc, columnLeader, cornerAb, cornerAc, cornerBd, cornerCd
                                , baseElementLevel, false) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // タグ位置更新
                            if (UpdateTagPosition(pcColumnDoc) == false)
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }

                            // キープラン枠の調整
                            /*
                            if (UpdateKeyplanBorder(pcColumnDoc) == false) 
                            {
                                tg.RollBack();
                                pcColumnDoc.Close(false);
                                return false;
                            }
                            //*/

                            // 親子関係を保存
                            App.thisApp.FsrpcRelDiagram.SetFsrpcRelDiagram(pcColumnDoc, false, _doc.PathName, null);

                            // 保存用のグループ情報作成
                            PcColumnPlanGroupSaveModel saveModel = new PcColumnPlanGroupSaveModel(
                                    groupItem,
                                    pcColumnInsertList,
                                    pcColumnConductorData,
                                    groupName,
                                    fileName,
                                    levelGroupList.Key.Name);

                            // 履歴の作成
                            if (revData != null && (pcColumnInsertList.Count > 0 || pcColumnConductorData != null))
                            {
                                HistoryPartData data = new HistoryPartData();
                                if (pcColumnInsertList.Count > 0)
                                {
                                    data.IsInsertAdded = true;
                                    foreach (EditInsertViewModel insert in pcColumnInsertList)
                                        if (!data.AddedInsertNo.Contains(insert.AttachedPartsNo))
                                            data.AddedInsertNo.Add(insert.AttachedPartsNo);
                                }
                                if (pcColumnConductorData != null)
                                    data.IsConductorAdded = true;
                                if (saveModel.HistoryData == null)
                                    saveModel.HistoryData = new PcColumnPlanHistoryDataViewModel();
                                if (PcColumnPlanHistoryDataViewModel.AddAutoHistory(pcColumnDoc, data.HistoryContent, saveModel.HistoryData, revData) == false)
                                {
                                    tg.RollBack();
                                    pcColumnDoc.Close(false);
                                    return false;
                                }
                                saveModel.HasHistory = (saveModel.HistoryData != null) && (saveModel.HistoryData.HistoryList.Count > 0);
                            }
                            groupSaveModels.Add(saveModel);

                            tg.Assimilate();
                        }
                        catch (Exception e)
                        {
                            tg.RollBack();
                            pcColumnDoc.Close(false);
                            Utilities.ShowExceptionMessage(e.Message + Environment.NewLine + e.StackTrace);
                            return false;
                        }
                    }

                    pcColumnDoc.Close(true);
                    FileManager.DeleteAllBackupRvts(fileName);
                    groupNo++;
                }
            }

            // 階ごとのテンプレート削除
            foreach (KeyValuePair<Level, string> item in tempFileMap)
            {
                File.Delete(item.Value);
            }
            return true;
        }

        #endregion 初回部材図作成処理

        #region 部材図更新処理
        bool AddNewHistoryData(PcColumnPlanGroupSaveModel saveModel, Document pcColumnDoc, RevisionDataViewModel revData, PcColumnPlanHistoryItemViewModel item)
        {
            FamilySymbol historyNoSymbol = Utilities.GetLoadedFamilySymbol(pcColumnDoc, BuiltInCategory.OST_GenericAnnotation,
                Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME, Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME);
            if (historyNoSymbol.IsActive == false)
                historyNoSymbol.Activate();
            ViewSheet sheet = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
            Element element = new FilteredElementCollector(pcColumnDoc).OfClass(typeof(TextNoteType)).Where(x => x.Name == Const.PCCOLUMNPLAN_HISTORYCONTENT_FAMILYTYPENAME).ToList().First();

            using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_SET_CHANGE_HISTORY))
            {
                t.Start();
                if (item.DisplayIndex > 0)
                {
                    // 履歴の位置
                    XYZ loc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1];
                    TextNote note = TextNote.Create(pcColumnDoc, sheet.Id, loc, item.DisplayContent, element.Id);
                    note.VerticalAlignment = VerticalTextAlignment.Middle;
                    note.HorizontalAlignment = HorizontalTextAlignment.Left;
                    item.HistoryItemId = note.Id.IntegerValue;
                    // 履歴番号の位置
                    loc -= new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);
                    FamilyInstance historyNo = pcColumnDoc.Create.NewFamilyInstance(loc, historyNoSymbol, sheet);
                    historyNo.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                    item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                    item.RevisionNoId = historyNo.Id.IntegerValue;
                }
                t.Commit();
                if (saveModel.HistoryData == null)
                    saveModel.HistoryData = new PcColumnPlanHistoryDataViewModel();
                saveModel.HistoryData.CurrentRevisionNo = revData.CurrentRevision;
                saveModel.HistoryData.LastUpdated = DateTimeUtilities.GetCurrentDateTime();
                saveModel.HistoryData.RevisionData = revData;
                saveModel.HistoryData.HistoryList.Add(item);
                App.thisApp.FsrpcHistoryData.SetHistoryData(pcColumnDoc, saveModel.HistoryData);
            }
            return true;
        }

        bool TestCreateHistoryList(PcColumnPlanGroupSaveModel saveModel, Document pcColumnDoc, string groupName)
        {
            saveModel.HistoryData = PcColumnPlanHistoryDataViewModel.CreateTestData(groupName);
            FamilySymbol historyNoSymbol = Utilities.GetLoadedFamilySymbol(pcColumnDoc, BuiltInCategory.OST_GenericAnnotation
                , Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME, Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME);
            if (!historyNoSymbol.IsActive)
                historyNoSymbol.Activate();
            ViewSheet sheet = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
            Element element = new FilteredElementCollector(pcColumnDoc).OfClass(typeof(TextNoteType)).Where(x => x.Name == Const.PCCOLUMNPLAN_HISTORYCONTENT_FAMILYTYPENAME).ToList().First();

            using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_SET_CHANGE_HISTORY))
            {
                t.Start();
                for (int i = 0; i < saveModel.HistoryData.HistoryList.Count; i++)
                {
                    PcColumnPlanHistoryItemViewModel item = saveModel.HistoryData.HistoryList[i];
                    if (item.DisplayIndex > 0 && item.HistoryIndex == -1)
                    {
                        // 履歴の位置
                        XYZ loc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1];
                        TextNote note = TextNote.Create(pcColumnDoc, sheet.Id, loc, item.DisplayContent, element.Id);
                        note.VerticalAlignment = VerticalTextAlignment.Middle;
                        note.HorizontalAlignment = HorizontalTextAlignment.Left;
                        item.HistoryItemId = note.Id.IntegerValue;
                        // 履歴番号の位置
                        loc -= new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);
                        FamilyInstance historyNo = pcColumnDoc.Create.NewFamilyInstance(loc, historyNoSymbol, sheet);
                        historyNo.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                        item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                        item.RevisionNoId = historyNo.Id.IntegerValue;
                    }
                    item.HistoryIndex = i + 1;
                };
                t.Commit();
#if DEBUG
                App.thisApp.FsrpcHistoryData.SetHistoryData(pcColumnDoc, saveModel.HistoryData);
#endif
            }
            return true;
        }

        bool CreateHistoryList()
        {
            return true;
        }

        bool CreateHistoryItem()
        {
            return true;
        }

        bool Update(RevisionDataViewModel vm)
        {
            string tempFile = FileManager.GetPcColumnPlanTemplateForPrj(_doc.PathName);
            if (File.Exists(tempFile) == false)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PCCOLUMNPLAN_TEMPLATE_NOTEXIST);
                return false;
            }

            // 作成済みの部材図情報取得
            List<PcColumnPlanGroupSaveModel> pcColumnPlanSaveList = App.thisApp.FsrpcRelDiagram.GetChildList(_doc);
            List<Level> levelList = Utilities.GetLevelList(_doc);

            // レベル別にマッピング
            Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap = new Dictionary<string, List<PcColumnPlanGroupSaveModel>>();
            foreach (Level level in levelList)
            {
                List<PcColumnPlanGroupSaveModel> levelSaveModelList = pcColumnPlanSaveList.FindAll(x => x.LevelName == level.Name);
                if (levelSaveModelList.Count > 0)
                    pcColumnPlanSaveMap.Add(level.Name, levelSaveModelList);
            }

            // 現状でのグループ情報
            Dictionary<Level, List<FamilyInstance>> columnMap = Utilities.GetConvertTargetColumnListByBaseLevel(_doc);
            if (CheckCornerguardHeight(columnMap) == false)
            {
                return false;
            }

            // 部材図の前回作成日時取得
            string lastUpdate = _opFlag.PcColumnPlanLastUpdated;

            // 変更された柱マップ作成
            Dictionary<string, List<FamilyInstance>> updatedColumnMap = new Dictionary<string, List<FamilyInstance>>();
            foreach (KeyValuePair<Level, List<FamilyInstance>> levelColumns in columnMap)
            {
                // 変更された柱一覧取得
                List<FamilyInstance> updatedColumnList = levelColumns.Value.FindAll(x => DateTimeUtilities.IsAAfterB(App.thisApp.FsrpcColumnData.GetLastUpdated(_doc, x), lastUpdate));
                if (updatedColumnList.Count > 0)
                {
                    updatedColumnMap.Add(levelColumns.Key.Name, updatedColumnList);
                }
            }
            // TODO:
            if (updatedColumnMap.Count == 0 && pcColumnPlanSaveList.Find(x => x.HasHistory) == null)
            {
                // 変更なし
                if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_PCCOLUMNPLAN_NO_UPDATE) == Microsoft.WindowsAPICodePack.Dialogs.TaskDialogResult.Ok)
                {
                    // 部材図フォルダを削除
                    //DeleteAllPcColumnPlanFile(FileManager.GetPcColumnPlanFolder(_doc.PathName));

                    // 現在の部材図を一旦退避
                    string tempFolder = FileManager.GetPcColumnPlanTempFolder(_doc.PathName);
                    string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);

                    Directory.Move(folder, tempFolder);
                    // 全部作成し直し
                    if (Create(vm) == false)
                    {
                        // 作りかけの部材図リストを削除
                        DeleteAllPcColumnPlanFile(folder, false);

                        // 退避したリストを戻す
                        Directory.Move(tempFolder, folder);

                        return false;
                    }
                    else
                    {
                        // 退避したフォルダを削除
                        Directory.Delete(tempFolder, true);
                        return true;
                    }
                }
                else
                    // キャンセル
                    return false;
            }

            _progress = new ProgressManager(OPERATIONTYPE.PCCOLUMNPLANUPDATE);
            _progress.Execute();
            if (!_progress.UpdateCurrentNumber((int)PCCOLUMNPLANUPDATE_SUBTYPE.REGROUPING, (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.SIZE, (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.FIND_MODIFIEDCOLUMNS))
            {
                _progress.CloseProcess();
                return false;
            }

            // 構造柱のグルーピング
            Dictionary<Level, List<PcColumnPlanGroupModel>> currentGroupMapLevel = GroupPcColumnPlan(columnMap);
            Dictionary<string, List<PcColumnPlanGroupModel>> currentGroupMap = new Dictionary<string, List<PcColumnPlanGroupModel>>();
            foreach (KeyValuePair<Level, List<PcColumnPlanGroupModel>> levelItem in currentGroupMapLevel)
            {
                currentGroupMap.Add(levelItem.Key.Name, levelItem.Value);
            }

            // 編集により部材図に一時的に属さない柱一覧検索
            Dictionary<string, List<NOBELONGCOLUMN_INFO>> noBelongColumnMap;

            // 部材図情報更
            UpdatePcColumnPlanMap(
                ref pcColumnPlanSaveMap,
                out noBelongColumnMap,
                updatedColumnMap, currentGroupMap);

            // 今の部材図情報のリーダ柱から作成
            Dictionary<string, List<PcColumnPlanColumnModel>> pcColumnPlanColumnMap = new Dictionary<string, List<PcColumnPlanColumnModel>>();
            foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
            {
                List<PcColumnPlanColumnModel> levelLeaderColumnList = new List<PcColumnPlanColumnModel>();
                foreach (PcColumnPlanGroupSaveModel saveGroupModel in levelItem.Value)
                {
                    // saveGroupModelの最初の柱が属す現在グループ情報
                    PcColumnPlanGroupModel groupModel = currentGroupMap[levelItem.Key].Find(x => x.ColumnMemberList.FindIndex(y => saveGroupModel.ColumnIdList.First() == y.Column.Id.IntegerValue) >= 0);

                    levelLeaderColumnList.Add(groupModel.ColumnMemberList.Find(x => saveGroupModel.ColumnIdList.First() == x.Column.Id.IntegerValue));
                }
                pcColumnPlanColumnMap.Add(levelItem.Key, levelLeaderColumnList);
            }

            if (_progress.UpdateCurrentNumber((int)PCCOLUMNPLANUPDATE_SUBTYPE.REGROUPING
                , (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.SIZE
                , (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.COMBINE) == false)
            {
                _progress.CloseProcess();
                return false;
            }

            // 統合できるならする
            CombinePcColumnPlanMap(ref pcColumnPlanSaveMap, pcColumnPlanColumnMap);

            if (_progress.UpdateCurrentNumber((int)PCCOLUMNPLANUPDATE_SUBTYPE.REGROUPING
                , (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.SIZE
                , (int)PCCOLUMNPLANUPDATE_SUBTYPE_REGROUPING_TYPE.DIVIDE) == false)
            {
                _progress.CloseProcess();
                return false;
            }

            // グループに属さない柱が既存のグループに属せるか
            FindPcColumnGroupForNonBelongColumns(
                ref pcColumnPlanSaveMap,
                noBelongColumnMap,
                pcColumnPlanColumnMap,
                currentGroupMap);

            // 部材図ID更新
            UpdatePcColumnPlanGroupId(ref pcColumnPlanSaveMap);

            // グループマップ
            Dictionary<string, List<PcColumnPlanGroupModel>> newGroupMap = new Dictionary<string, List<PcColumnPlanGroupModel>>();

            foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
            {
                List<PcColumnPlanGroupModel> newGroupList = new List<PcColumnPlanGroupModel>();

                foreach (PcColumnPlanGroupSaveModel saveModel in levelItem.Value)
                {
                    PcColumnPlanGroupModel groupModel = new PcColumnPlanGroupModel();

                    foreach (int id in saveModel.ColumnIdList)
                    {
                        PcColumnPlanGroupModel currentGroup = currentGroupMap[levelItem.Key].Find(x => x.ColumnMemberList.FindIndex(y => y.Column.Id.IntegerValue == id) >= 0);
                        groupModel.ColumnMemberList.Add(currentGroup.ColumnMemberList.Find(x => x.Column.Id.IntegerValue == id));
                    }
                    newGroupList.Add(groupModel);
                }
                newGroupMap.Add(levelItem.Key, newGroupList);
            }

            {
                // 部材図ファイル更新処理
                // 現状の部材図フォルダを退避
                string tempFolder = FileManager.GetPcColumnPlanTempFolder(_doc.PathName);
                string folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);

                Directory.Move(folder, tempFolder);

                Directory.CreateDirectory(folder);
                if (UpdatePcColumnPlanProcess(pcColumnPlanSaveMap, newGroupMap
                    , out List<PcColumnPlanGroupSaveModel> groupSaveModels, folder, tempFolder, vm) == false)
                {
                    _progress.CloseProcess();

                    // tmpフォルダを元に戻す
                    Directory.Delete(folder, true);
                    Directory.Move(tempFolder, folder);

                    return false;
                }
                else
                {
                    using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_UPDATE_PCCOLUMNPLAN))
                    {
                        try
                        {
                            tg.Start();

                            // 部材図グループ設定
                            UpdatePcColumnPlanGroup(groupSaveModels);

                            // 部材図グループ情報保存
                            App.thisApp.FsrpcRelDiagram.SetFsrpcRelDiagram(_doc, true, string.Empty, groupSaveModels);

                            if (_opFlag != null)        // テストコード用
                            {
                                _opFlag.CreatePcColumnPlan = true;
                                _opFlag.PcColumnPlanLastUpdated = DateTimeUtilities.GetCurrentDateTime();
                                App.thisApp.FsrpcOperationFlag.SetOperationFlag(_doc, _opFlag);
                            }

                            tg.Assimilate();
                        }
                        catch (Exception e)
                        {
                            _progress.CloseProcess();
                            Utilities.ShowExceptionMessage(e.Message);

                            return false;
                        }
                    }

                    // tempフォルダを削除
                    Directory.Delete(tempFolder, true);
                }

            }
            _progress.CloseProcess();


            return true;
        }

        bool UpdatePcColumnPlanMap(
            ref Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap,
            out Dictionary<string, List<NOBELONGCOLUMN_INFO>> noBelongColumnMap,
            Dictionary<string, List<FamilyInstance>> updatedColumnMap,
            Dictionary<string, List<PcColumnPlanGroupModel>> currentGroupMap)
        {
            noBelongColumnMap = new Dictionary<string, List<NOBELONGCOLUMN_INFO>>();

            foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
            {
                if (updatedColumnMap.ContainsKey(levelItem.Key) == false)
                {
                    levelItem.Value.ForEach(x => x.SrcFilePath = x.PcColumnFilePath);
                    continue;
                }

                List<NOBELONGCOLUMN_INFO> noBelongColumnList = new List<NOBELONGCOLUMN_INFO>();

                /// メンバの柱が編集されているか
                foreach (PcColumnPlanGroupSaveModel pcColumnPlan in levelItem.Value)
                {
                    pcColumnPlan.SrcFilePath = pcColumnPlan.PcColumnFilePath;

                    List<FamilyInstance> updatedMemberList = updatedColumnMap[levelItem.Key].FindAll(x => pcColumnPlan.ColumnIdList.FindIndex(y => y == x.Id.IntegerValue) >= 0);
                    if (updatedMemberList.Count == 0)
                    {
                        // 変更なし→この部材図情報はこのまま
                        continue;
                    }
                    else if (updatedMemberList.Count < pcColumnPlan.ColumnIdList.Count)
                    {
                        // 一部の柱だけ変更あり
                        // メンバ情報だけ更新
                        if (pcColumnPlan.HistoryPart == null)
                            pcColumnPlan.HistoryPart = new HistoryPartData();
                        pcColumnPlan.HistoryPart.IsMemberDecreased = true;
                        foreach (FamilyInstance updatedMember in updatedMemberList)
                        {
                            Parameter mark = updatedMember.LookupParameter(Const.KEYPLAN_PARAM_PCNAME);
                            string markVal = mark == null ? string.Empty : mark.AsString();
                            pcColumnPlan.HistoryPart.DecreasedMemberMark.Add(markVal);
                            pcColumnPlan.ColumnIdList.Remove(updatedMember.Id.IntegerValue);
                            NOBELONGCOLUMN_INFO data = new NOBELONGCOLUMN_INFO()
                            {
                                column = updatedMember,
                                prevGroupId = pcColumnPlan.PcColumnGroupName,
                                filePath = pcColumnPlan.PcColumnFilePath,
                            };
                            noBelongColumnList.Add(data);
                        }

                        pcColumnPlan.IsEditMember = true;
                    }
                    else if (updatedMemberList.Count == pcColumnPlan.ColumnIdList.Count)
                    {
                        // 全部の柱に変更あり
                        // すべての柱が現在同じグループに属しているか
                        List<List<PcColumnPlanColumnModel>> updatedMemberGroupList = new List<List<PcColumnPlanColumnModel>>();

                        foreach (PcColumnPlanGroupModel group in currentGroupMap[levelItem.Key])
                        {
                            List<PcColumnPlanColumnModel> columnList = group.ColumnMemberList.FindAll(x => updatedMemberList.FindIndex(y => y.Id.IntegerValue == x.Column.Id.IntegerValue) >= 0);
                            if (columnList.Count > 0)
                            {
                                updatedMemberGroupList.Add(columnList);
                            }
                        }
                        if (updatedMemberGroupList.Count == 1)
                        {
                            // すべて同じグループ→部材図情報の更新                            
                            pcColumnPlan.ColumnData.PlacedInsertList = null;// updatedMemberGroupList.First().First().PlacedInsertList;       // 部材図作成後に回転済みの情報を保存
                            pcColumnPlan.ColumnData.PlacedConductorData = null;// updatedMemberGroupList.First().First().PlacedConductorData; // 部材図作成後に回転済みの情報を保存
                            pcColumnPlan.ColumnData.CornerGuardHeight = updatedMemberGroupList.First().First().CornerGuardHeightInnerUnit;

                            pcColumnPlan.IsEditAttachedParts = true;
                        }
                        else if (updatedMemberGroupList.Count > 1)
                        {
                            // 複数グループに分かれる
                            // 先頭の柱が属すグループの部材図情報とする
                            if (pcColumnPlan.HistoryPart == null)
                                pcColumnPlan.HistoryPart = new HistoryPartData();
                            pcColumnPlan.HistoryPart.IsMemberDecreased = true;
                            pcColumnPlan.ColumnData.PlacedInsertList = null;//updatedMemberGroupList.First().First().PlacedInsertList;       // 部材図作成後に回転済みの情報を保存
                            pcColumnPlan.ColumnData.PlacedConductorData = null;//updatedMemberGroupList.First().First().PlacedConductorData; // 部材図作成後に回転済みの情報を保存
                            pcColumnPlan.ColumnData.CornerGuardHeight = updatedMemberGroupList.First().First().CornerGuardHeightInnerUnit;

                            pcColumnPlan.IsEditAttachedParts = true;
                            pcColumnPlan.IsEditMember = true;

                            // メンバを更新
                            for (int i = 1; i < updatedMemberGroupList.Count; i++)
                            {
                                foreach (PcColumnPlanColumnModel columnModel in updatedMemberGroupList[i])
                                {
                                    Parameter mark = columnModel.Column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME);
                                    string markVal = mark == null ? string.Empty : mark.AsString();
                                    pcColumnPlan.HistoryPart.DecreasedMemberMark.Add(markVal);
                                    // 部材図メンバから削除
                                    pcColumnPlan.ColumnIdList.Remove(columnModel.Column.Id.IntegerValue);

                                    // 所属しないメンバに追加
                                    NOBELONGCOLUMN_INFO data = new NOBELONGCOLUMN_INFO()
                                    {
                                        column = columnModel.Column,
                                        prevGroupId = pcColumnPlan.PcColumnGroupName,
                                        filePath = pcColumnPlan.PcColumnFilePath,
                                    };
                                    noBelongColumnList.Add(data);
                                }
                            }
                        }
                    }
                }

                if (noBelongColumnList.Count > 0)
                {
                    noBelongColumnMap.Add(levelItem.Key, noBelongColumnList);
                }
            }
            return true;
        }

        /// <summary>
        /// 統合できる情報があったら統合する
        /// </summary>
        /// <param name="pcColumnPlanMap"></param>
        /// <returns></returns>
        bool CombinePcColumnPlanMap(
            ref Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap,
            Dictionary<string, List<PcColumnPlanColumnModel>> pcColumnPlanColumnMap)
        {
            foreach (KeyValuePair<string, List<PcColumnPlanColumnModel>> levelItem in pcColumnPlanColumnMap)
            {
                List<PcColumnPlanGroupSaveModel> levelSaveList = pcColumnPlanSaveMap[levelItem.Key];

                for (int i = 0; i < levelItem.Value.Count; i++)
                {
                    /*if (!levelSaveList[i].IsEditAttachedParts)
                    {
                        // 編集されていないグループ→統合されない
                        continue;
                    }*/

                    // 統合済みか？
                    if (levelSaveList[i].CombinedToGroupId != null &&
                        levelSaveList[i].CombinedToGroupId != string.Empty)
                    {
                        continue;
                    }

                    for (int j = 0; j < levelItem.Value.Count; j++)
                    {
                        if (i == j)
                            continue;

                        // 統合済みか？
                        if (levelSaveList[j].CombinedToGroupId != null &&
                            levelSaveList[j].CombinedToGroupId != string.Empty)
                        {
                            continue;
                        }
                        if (levelItem.Value[i].IsSameGroup(levelItem.Value[j]))
                        {
                            if (levelSaveList[i].ColumnIdList.Count + levelSaveList[j].ColumnIdList.Count <= Const.PCCOLUMNPLAN_GROUPMEMBER_MAX)
                            {
                                /*if (!levelSaveList[j].IsEditAttachedParts)
                                {
                                    // jに統合
                                    levelSaveList[j].ColumnIdList.AddRange(levelSaveList[i].ColumnIdList);
                                    levelSaveList[j].IsEditMember = true;
                                    if (levelSaveList[j].HistoryPart == null)
                                        levelSaveList[j].HistoryPart = new HistoryPartData();
                                    levelSaveList[j].HistoryPart.IsCombined = true;
                                    levelSaveList[j].HistoryPart.CombinedFrom.Add(levelSaveList[i].PcColumnGroupId);
                                    if (string.IsNullOrEmpty(levelSaveList[j].HistoryPart.CombinedTo))
                                        levelSaveList[j].HistoryPart.CombinedTo = levelSaveList[j].PcColumnGroupId;

                                    levelSaveList[i].ColumnIdList.Clear();
                                    levelSaveList[i].CombinedToGroupId = levelSaveList[j].PcColumnGroupId;
                                }
                                else
                                {*/
                                // 両方とも編集されたグループ→元の部材図IDが若い方に統合
                                if (IsIdASmaller(levelSaveList[j].PcColumnGroupName, levelSaveList[i].PcColumnGroupName))
                                {
                                    // jに統合
                                    levelSaveList[j].ColumnIdList.AddRange(levelSaveList[i].ColumnIdList);
                                    levelSaveList[j].IsEditMember = true;
                                    if (levelSaveList[j].HistoryPart == null)
                                        levelSaveList[j].HistoryPart = new HistoryPartData();
                                    levelSaveList[j].HistoryPart.IsCombined = true;
                                    if (!levelSaveList[j].HistoryPart.CombinedFrom.Contains(levelSaveList[i].PcColumnGroupName))
                                        levelSaveList[j].HistoryPart.CombinedFrom.Add(levelSaveList[i].PcColumnGroupName);
                                    if (string.IsNullOrEmpty(levelSaveList[j].HistoryPart.CombinedTo))
                                        levelSaveList[j].HistoryPart.CombinedTo = levelSaveList[j].PcColumnGroupName;

                                    levelSaveList[i].ColumnIdList.Clear();
                                    levelSaveList[i].CombinedToGroupId = levelSaveList[j].PcColumnGroupName;
                                }
                                else
                                {
                                    // iに統合
                                    levelSaveList[i].ColumnIdList.AddRange(levelSaveList[j].ColumnIdList);
                                    levelSaveList[i].IsEditMember = true;
                                    if (levelSaveList[i].HistoryPart == null)
                                        levelSaveList[i].HistoryPart = new HistoryPartData();
                                    levelSaveList[i].HistoryPart.IsCombined = true;
                                    if (!levelSaveList[i].HistoryPart.CombinedFrom.Contains(levelSaveList[j].PcColumnGroupName))
                                        levelSaveList[i].HistoryPart.CombinedFrom.Add(levelSaveList[j].PcColumnGroupName);
                                    if (string.IsNullOrEmpty(levelSaveList[i].HistoryPart.CombinedTo))
                                        levelSaveList[i].HistoryPart.CombinedTo = levelSaveList[i].PcColumnGroupName;

                                    levelSaveList[j].ColumnIdList.Clear();
                                    levelSaveList[j].CombinedToGroupId = levelSaveList[i].PcColumnGroupName;
                                }
                                /*}*/


                                //// 統合できる iに統合
                                //levelSaveList[i].ColumnIdList.AddRange(levelSaveList[j].ColumnIdList);
                                //levelSaveList[i].IsEditMember = true;

                                //levelSaveList[j].ColumnIdList.Clear();
                                //levelSaveList[j].CombinedToGroupId = levelSaveList[i].PcColumnGroupId;
                            }
                        }
                    }
                }
            }
            return true;
        }

        bool IsIdASmaller(string idA, string idB)
        {
            int noA = GetNumber(idA, out string branchA);
            int noB = GetNumber(idB, out string branchB);

            if (branchA.Length == 0 && branchB.Length == 0)
            {
                return (noA < noB);
            }
            else if (branchA.Length == 0)
            {
                // Bは枝番付き、Aは枝番無し→Aの方が若い
                return true;
            }
            else if (branchB.Length == 0)
            {
                // Aは枝番付き、Bは枝番無し→Bの方が若い
                return false;
            }
            else
            {
                // 両方枝番あり
                if (noA != noB)
                    return (noA < noB);
                else
                {
                    // 番号同じ→枝番で比べる
                    List<string> list = new List<string>() { branchA, branchB };
                    return (list.OrderBy(x => x).First() == branchA);
                }
            }
        }

        /// <summary>
        /// 部材図グループ番号・グループ枝番の取得
        /// </summary>
        /// <param name="id">部材図グループ</param>
        /// <param name="branch">部材図グループ</param>
        /// <returns>部材図グループ番号</returns>
        int GetNumber(string id, out string branch)
        {
            // C抜く
            string str = id.Substring(1);

            //branch = string.Empty;

            string strNo = Regex.Replace(str, @"[^0-9]", "");
            branch = Regex.Replace(str, @"[0-9]", "");

            return int.Parse(strNo);
        }

        bool FindPcColumnGroupForNonBelongColumns(
            ref Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap,
            Dictionary<string, List<NOBELONGCOLUMN_INFO>> noBelongColumnMap,
            Dictionary<string, List<PcColumnPlanColumnModel>> pcColumnPlanColumnMap,
            Dictionary<string, List<PcColumnPlanGroupModel>> currentGroupMap)
        {
            foreach (KeyValuePair<string, List<PcColumnPlanColumnModel>> levelItem in pcColumnPlanColumnMap)
            {
                if (!noBelongColumnMap.ContainsKey(levelItem.Key))
                    continue;

                while (noBelongColumnMap[levelItem.Key].Count > 0)
                {
                    NOBELONGCOLUMN_INFO noBelongColumnData = noBelongColumnMap[levelItem.Key].First();

                    // 現在属しているグループ
                    PcColumnPlanGroupModel group = currentGroupMap[levelItem.Key].Find(x => x.ColumnMemberList.FindIndex(y => y.Column.Id.IntegerValue == noBelongColumnData.column.Id.IntegerValue) >= 0);

                    // saveModelの柱と同じグループに属すか
                    int index = levelItem.Value.FindIndex(x => group.ColumnMemberList.FindIndex(y => y.Column.Id == x.Column.Id) >= 0);
                    if (index >= 0)
                    {
                        // 属すsaveModelのグループがある
                        pcColumnPlanSaveMap[levelItem.Key][index].IsEditMember = true;
                        pcColumnPlanSaveMap[levelItem.Key][index].ColumnIdList.Add(noBelongColumnData.column.Id.IntegerValue);
                        pcColumnPlanSaveMap[levelItem.Key][index].HistoryPart.IsMemberIncreased = true;
                        Parameter mark = noBelongColumnData.column.LookupParameter(Const.KEYPLAN_PARAM_PCNAME);
                        string markVal = mark == null ? string.Empty : mark.AsString();
                        pcColumnPlanSaveMap[levelItem.Key][index].HistoryPart.IncreasedMemberMark.Add(markVal);
                        noBelongColumnMap[levelItem.Key].Remove(noBelongColumnData);
                    }
                    else
                    {
                        // 新規saveModel作成
                        PcColumnPlanGroupSaveModel saveModel = new PcColumnPlanGroupSaveModel(
                            group,
                            null, //group.ColumnMemberList.First().PlacedInsertList,        // 部材図作成後に回転済みの情報を保存
                            null, //group.ColumnMemberList.First().PlacedConductorData,     // 部材図作成後に回転済みの情報を保存
                            string.Empty,
                            string.Empty,
                            levelItem.Key);
                        saveModel.IsEditMember = true;
                        saveModel.IsEditAttachedParts = true;
                        saveModel.DividedFromGroupId = noBelongColumnData.prevGroupId;      // このグループの先頭柱の前回部材図から分割されていることにする
                        saveModel.SrcFilePath = noBelongColumnData.filePath;
                        if (saveModel.HistoryPart == null)
                            saveModel.HistoryPart = new HistoryPartData();
                        saveModel.HistoryPart.IsDivided = true;
                        saveModel.HistoryPart.DivideFrom = noBelongColumnData.prevGroupId;

                        pcColumnPlanSaveMap[levelItem.Key].Add(saveModel);

                        noBelongColumnMap[levelItem.Key].RemoveAll(x => group.ColumnMemberList.FindIndex(y => y.Column.Id.IntegerValue == x.column.Id.IntegerValue) >= 0);
                    }

                }
            }

            return true;
        }

        /// <summary>
        /// 部材図IDの更新
        /// </summary>
        /// <param name="pcColumnPlanSaveMap"></param>
        /// <returns></returns>
        bool UpdatePcColumnPlanGroupId(ref Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap)
        {
            // 提出フラグ取得
            bool bFlag = _doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG) != null &&
                _doc.ProjectInformation.LookupParameter(Const.PCCOLUMNPLAN_PARAM_SUBMITFLAG).AsInteger() == 1;

            // 提出フラグON/OFFでナンバリング変更
            if (bFlag == false)
            {
                // C101からナンバリング
                foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
                {
                    string levelNo = Utilities.GetLevelNo(levelItem.Key);
                    int groupNo = 1;
                    foreach (PcColumnPlanGroupSaveModel pcColumnPlanSaveModel in levelItem.Value)
                    {
                        // 統合されたか？
                        if (pcColumnPlanSaveModel.CombinedToGroupId != null &&
                            pcColumnPlanSaveModel.CombinedToGroupId != string.Empty)
                            continue;

                        string groupName = string.Format(Const.PCCOLUMNPLAN_GROUPNAME_FMT, levelNo, groupNo);
                        pcColumnPlanSaveModel.NewGroupId = groupName;
                        groupNo++;
                    }
                }
            }
            else
            {
                // 分割されたものは枝番になる
                foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
                {
                    List<string> newGroupIdList = new List<string>();

                    // 統合も分割もされていないグループは元のIDのまま
                    List<PcColumnPlanGroupSaveModel> noChangeList = levelItem.Value.FindAll(
                        x =>
                        (x.DividedFromGroupId == null || x.DividedFromGroupId == string.Empty) &&
                        (x.CombinedToGroupId == null || x.CombinedToGroupId == string.Empty));
                    noChangeList.ForEach(x => x.NewGroupId = x.PcColumnGroupName);
                    newGroupIdList.AddRange((from PcColumnPlanGroupSaveModel noChange in noChangeList select noChange.NewGroupId).ToList());

                    // 分割されたグループ
                    List<PcColumnPlanGroupSaveModel> dividedList = levelItem.Value.FindAll(x => x.DividedFromGroupId != null && x.DividedFromGroupId != string.Empty);
                    foreach (PcColumnPlanGroupSaveModel divideGroup in dividedList)
                    {
                        string originalId = divideGroup.DividedFromGroupId.Substring(0, 4);

                        // 更新前後の部材図IDが、元のIDを元にしているもの一覧取得
                        List<string> sameOriginalIds = newGroupIdList.FindAll(x => x.Contains(originalId) && x != originalId);

                        divideGroup.NewGroupId = CreateNewGroupIdWithBranch(originalId, sameOriginalIds);
                        divideGroup.HistoryPart.DivideTo = divideGroup.NewGroupId;
                        newGroupIdList.Add(divideGroup.NewGroupId);
                    }
                }
            }
            return true;
        }

        string CreateNewGroupIdWithBranch(string originalId, List<string> sameOriginalIds)
        {
            if (sameOriginalIds.Count == 0)
                return originalId + GROUPID_BRANCH[0];

            string newId = originalId + GROUPID_BRANCH[0];
            int no = 0;
            while (sameOriginalIds.FindIndex(x => x == newId) >= 0)
            {
                no++;
                newId = originalId + GROUPID_BRANCH[no];
            }

            return newId;
        }

        /// <summary>
        /// 部材図の更新
        /// </summary>
        /// <param name="pcColumnPlanSaveMap"></param>
        /// <param name="pcColumnPlanGroupMap"></param>
        /// <param name="groupSaveModels"></param>
        /// <param name="folder">部材図格納フォルダ</param>
        /// <param name="tempFolder">一時的に部材図格納フォルダ</param>
        /// <param name="revData">履歴情報</param>
        /// <returns>true：成功、false：失敗</returns>
        bool UpdatePcColumnPlanProcess(
            Dictionary<string, List<PcColumnPlanGroupSaveModel>> pcColumnPlanSaveMap,
            Dictionary<string, List<PcColumnPlanGroupModel>> pcColumnPlanGroupMap,
            out List<PcColumnPlanGroupSaveModel> groupSaveModels,
            string folder,
            string tempFolder,
            RevisionDataViewModel revData)
        {
            List<AttachedPartModel> attachedPartsList = App.thisApp.FsrpcConstructionData.GetAttachedPartsInfo(_doc);
            AttachedPartModel cornerGuard = attachedPartsList.Find(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CORNERGUARD);

            // テンプレートからインサート納まり図の位置取得
            Dictionary<string, XYZ> fittingImagePosMap = GetInsertFittingImagePosition(
                attachedPartsList.FindAll(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.INSERT && x.FittingImageFamilyName != string.Empty));

            int size = pcColumnPlanSaveMap.Sum(x => x.Value.Count);
            int cnt = 0;
            groupSaveModels = new List<PcColumnPlanGroupSaveModel>();

            CommonSettingModel commonSetting = App.thisApp.FsrpcConstructionData.GetCommonSetting(_doc);

            foreach (KeyValuePair<string, List<PcColumnPlanGroupSaveModel>> levelItem in pcColumnPlanSaveMap)
            {
                for (int i = 0; i < levelItem.Value.Count; i++)
                {
                    if (!_progress.UpdateCurrentNumber((int)PCCOLUMNPLANUPDATE_SUBTYPE.UPDATE, size, ++cnt))
                    {
                        _progress.CloseProcess();
                        return false;
                    }
                    PcColumnPlanGroupSaveModel saveModel = levelItem.Value[i];
                    PcColumnPlanGroupModel groupModel = pcColumnPlanGroupMap[levelItem.Key][i];

                    // 統合されたか？
                    if (saveModel.CombinedToGroupId != null &&
                        saveModel.CombinedToGroupId != string.Empty)
                        continue;

                    // 元のファイルから部材図rvtコピー
                    string newFileName = Path.Combine(folder, string.Format(Const.PCCOLUMNPLAN_FILENAME_FMT, saveModel.NewGroupId));
                    string srcFileName = Path.Combine(tempFolder, saveModel.SrcFilePath);
                    File.Copy(srcFileName, newFileName);

                    Document pcColumnDoc = _app.OpenDocumentFile(newFileName);

                    using (TransactionGroup tg = new TransactionGroup(pcColumnDoc, Properties.Resources.TRANS_CREATE_PCCOLUMNPLAN))
                    {
                        try
                        {
                            tg.Start();

                            if (saveModel.IsEditMember)
                            {
                                // メンバ変更
                                if (UpdateKeyPlan(pcColumnDoc, groupModel) == false)
                                {
                                    tg.RollBack();
                                    _progress.CloseProcess();
                                    return false;
                                }
                            }

                            PcColumnPlanColumnModel columnLeader = groupModel.ColumnMemberList.First();

                            GetLevels(pcColumnDoc, out Level baseLevel, out Level baseElementLevel, out Level topLevel, out Level dummy);

                            if (saveModel.IsEditAttachedParts)
                            {
                                // 先付部品編集
                                if (PlaceInsertData(pcColumnDoc, saveModel, columnLeader, baseLevel, baseElementLevel, topLevel
                                    , revData, out List<EditInsertViewModel> pcColumnInsertList
                                    , out EditConductorViewModel pcColumnConductorData, true) == false)
                                {
                                    tg.RollBack();
                                    _progress.CloseProcess();
                                    return false;
                                }
                                saveModel.ColumnData.PlacedInsertList = pcColumnInsertList;
                                saveModel.ColumnData.PlacedConductorData = pcColumnConductorData;

                                // コーナーガード
                                if (UpdateCornerGuard(pcColumnDoc, columnLeader, cornerGuard, commonSetting
                                    , out FamilyInstance cornerAb, out FamilyInstance cornerAc, out FamilyInstance cornerBd
                                    , out FamilyInstance cornerCd, true) == false)
                                {
                                    tg.RollBack();
                                    _progress.CloseProcess();
                                    return false;
                                }

                                // 寸法作成
                                if (CreateDimensions(pcColumnDoc, columnLeader, cornerAb, cornerAc, cornerBd, cornerCd
                                    , baseLevel, true, fittingImagePosMap) == false)
                                {
                                    tg.RollBack();
                                    _progress.CloseProcess();
                                    return false;
                                }
                            }

                            // 部材図名称更新
                            if (saveModel.PcColumnGroupName != saveModel.NewGroupId)
                            {
                                if (UpdateInstanceParam(pcColumnDoc, saveModel.NewGroupId) == false)
                                {
                                    tg.RollBack();
                                    _progress.CloseProcess();
                                    return false;
                                }
                                saveModel.PcColumnGroupName = saveModel.NewGroupId;
                            }
                            saveModel.PcColumnFilePath = Path.GetFileName(newFileName);

                            // 履歴の追加（必要時）
                            if (revData != null)
                            {
                                if (saveModel.HistoryData == null)
                                    saveModel.HistoryData = App.thisApp.FsrpcHistoryData.GetHistoryData(pcColumnDoc);
                                if (saveModel.HistoryPart != null && saveModel.HistoryPart.HasHistory)
                                {
                                    if (saveModel.HistoryData == null)
                                        saveModel.HistoryData = new PcColumnPlanHistoryDataViewModel();
                                    if (PcColumnPlanHistoryDataViewModel.AddAutoHistory(pcColumnDoc, saveModel.HistoryPart.HistoryContent, saveModel.HistoryData, revData) == false)
                                    {
                                        tg.RollBack();
                                        _progress.CloseProcess();
                                        return false;
                                    }
                                }
                                saveModel.HasHistory = (saveModel.HistoryData != null) && (saveModel.HistoryData.HistoryList.Count > 0);
                            }
                            else
                            {
                                saveModel.HasHistory = false;
                            }

                            // 親子関係を保存
                            App.thisApp.FsrpcRelDiagram.SetFsrpcRelDiagram(pcColumnDoc, false, _doc.PathName, null);

                            // 保存用のグループ情報作成
                            groupSaveModels.Add(saveModel);

                            tg.Assimilate();
                            pcColumnDoc.Close(true);
                            FileManager.DeleteAllBackupRvts(newFileName);
                        }
                        catch (Exception e)
                        {
                            tg.RollBack();

                            pcColumnDoc.Close(false);
                            _progress.CloseProcess();

                            Utilities.ShowExceptionMessage(e.Message);
                            return false;
                        }
                    }
                }
            }

            return true;
        }


        Dictionary<string, XYZ> GetInsertFittingImagePosition(List<AttachedPartModel> insertWithFittingList)
        {
            Dictionary<string, XYZ> fittingImagePosMap = new Dictionary<string, XYZ>();

            // テンプレートを開く
            Document tempDoc = _app.OpenDocumentFile(FileManager.GetPcColumnPlanTemplateForPrj(_doc.PathName));
            ViewSheet sheet = Utilities.GetViewByName(tempDoc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
            foreach (AttachedPartModel insertWithFitting in insertWithFittingList)
            {
                FamilySymbol symnol = Utilities.GetLoadedFamilySymbol(tempDoc, BuiltInCategory.OST_GenericModel, insertWithFitting.FamilyName, insertWithFitting.TypeName);
                string viewName = string.Format(Const.PCCOLUMNPLAN_INSERT_FITTINGIMAGE_VIEWNAME, symnol.LookupParameter(Const.ATTACHEDPARTS_PARAM_NAME).AsString());
                Viewport viewport = Utilities.GetViewportByViewName(tempDoc, sheet, viewName);
                BoundingBoxXYZ box = viewport.get_BoundingBox(sheet);
                XYZ center = (box.Min + box.Max) / 2;
                fittingImagePosMap.Add(viewName, center);
            }
            tempDoc.Close(false);

            return fittingImagePosMap;
        }

        #endregion 部材図更新処理

        /// <summary>
        /// 部材図と基礎レベル単位のテンプレートを一旦すべて削除
        /// </summary>
        /// <param name="folder"></param>
        /// <returns></returns>
        bool DeleteAllPcColumnPlanFile(string folder, bool bRecreate = true)
        {
            try
            {
                // 部材図フォルダを一旦削除
                folder = FileManager.GetPcColumnPlanFolder(_doc.PathName);
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }

                // フォルダ再作成
                if (bRecreate)
                    Directory.CreateDirectory(folder);
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }


            return true;
        }

        /// <summary>
        /// PC柱部材図グルーピング
        /// </summary>
        /// <param name="columnMap"></param>
        /// <returns></returns>
        Dictionary<Level, List<PcColumnPlanGroupModel>> GroupPcColumnPlan(Dictionary<Level, List<FamilyInstance>> columnMap)
        {
            Dictionary<Level, List<PcColumnPlanGroupModel>> pcColumnGroupMap = new Dictionary<Level, List<PcColumnPlanGroupModel>>();

            CommonSettingModel commonSetting = App.thisApp.FsrpcConstructionData.GetCommonSetting(_doc);

            // 符号の設定情報取得
            List<MarkSettingModel> markSettingList = App.thisApp.FsrpcConstructionData.GetMarkSettingList(_doc);

            List<FamilyInstance> lowerLevelColumnList = null;

            foreach (KeyValuePair<Level, List<FamilyInstance>> levelItem in columnMap)
            {
                List<PcColumnPlanGroupModel> levelGroupList = new List<PcColumnPlanGroupModel>();

                List<PcColumnPlanColumnModel> columnDataList = new List<PcColumnPlanColumnModel>();
                levelItem.Value.ForEach(x => columnDataList.Add(new PcColumnPlanColumnModel(commonSetting.Chamfering, x, markSettingList, levelItem.Value, columnDataList, lowerLevelColumnList)));

                foreach (PcColumnPlanColumnModel columnData in columnDataList)
                {
                    //PcColumnPlanColumnModel columnData = new PcColumnPlanColumnModel(column, markSettingList, levelItem.Value, levelGroupList, lowerLevelColumnList);

                    // 同じグループが存在するか
                    // 同じグループでも59メンバいたらダメ
                    PcColumnPlanGroupModel group = levelGroupList.Find(
                        x => x.ColumnMemberList.Count > 0 &&
                        x.ColumnMemberList.Count < Const.PCCOLUMNPLAN_GROUPMEMBER_MAX &&
                        x.ColumnMemberList.First().IsSameGroup(columnData));
                    if (group != null)
                    {
                        group.ColumnMemberList.Add(columnData);
                    }
                    else
                    {
                        group = new PcColumnPlanGroupModel();
                        group.ColumnMemberList.Add(columnData);
                        levelGroupList.Add(group);
                    }
                }
                pcColumnGroupMap.Add(levelItem.Key, levelGroupList);

                lowerLevelColumnList = levelItem.Value;
            }

            return pcColumnGroupMap;
        }



        /// <summary>
        /// キープランファミリ切替と打設方向更新
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <returns></returns>
        bool UpdateKeyPlan(Document pcColumnDoc, PcColumnPlanGroupModel group)
        {
            using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_CREATE_PCCOLUMNPLAN))
            {
                try
                {
                    t.Start();

                    // キープラン柱取得
                    List<FamilyInstance> keyColumnList = Utilities.GetPCColumnPlanKeyplanColumnList(pcColumnDoc);

                    foreach (FamilyInstance keyColumn in keyColumnList)
                    {
                        PcColumnPlanColumnModel pcColumnData = group.ColumnMemberList.Find(x => ColumnUtilities.GetLocationMark(x.Column) == ColumnUtilities.GetLocationMark(keyColumn));
                        if (pcColumnData != null)
                        {
                            keyColumn.LookupParameter(Const.PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_SWITCH).Set(1);

                            // 打設方向
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_TOP).Set(pcColumnData.CastDirection == Const.CASTDIRECTION_TYPE.TOP ? 1 : 0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_BOTTOM).Set(pcColumnData.CastDirection == Const.CASTDIRECTION_TYPE.BOTTOM ? 1 : 0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_LEFT).Set(pcColumnData.CastDirection == Const.CASTDIRECTION_TYPE.LEFT ? 1 : 0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_RIGHT).Set(pcColumnData.CastDirection == Const.CASTDIRECTION_TYPE.RIGHT ? 1 : 0);

                            keyColumn.LookupParameter(Const.PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_PCNAME).Set(ColumnUtilities.GetPcName(pcColumnData.Column));

                        }
                        else
                        {
                            keyColumn.LookupParameter(Const.PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_SWITCH).Set(0);

                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_TOP).Set(0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_BOTTOM).Set(0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_LEFT).Set(0);
                            keyColumn.LookupParameter(Const.KEYPLAN_PARAM_CAST_RIGHT).Set(0);

                            keyColumn.LookupParameter(Const.PCCOLUMNPLAN_KEYPLANCOLUMN_PARAM_PCNAME).Set(string.Empty);
                        }
                    }

                    /*
                    Autodesk.Revit.DB.View keyplanView = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_VIEWPLANNAME_KEYPLAN);
                    if (keyplanView != null)
                    {
                        FilteredElementCollector collector = new FilteredElementCollector(pcColumnDoc, keyplanView.Id)
                            .OfCategory(BuiltInCategory.OST_Grids).WhereElementIsNotElementType();
                        List<Autodesk.Revit.DB.Grid> xGrids = (from Autodesk.Revit.DB.Grid grid in collector
                                                               where (grid.Curve as Line) != null &&
                                                                   ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisX, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisX, 0.1))
                                                               select grid).OrderBy(x => (x.Curve as Line).Origin.Y).ToList();
                        List<Autodesk.Revit.DB.Grid> yGrids = (from Autodesk.Revit.DB.Grid grid in collector
                                                               where (grid.Curve as Line) != null &&
                                                                   ((grid.Curve as Line).Direction.IsAlmostEqualTo(XYZ.BasisY, 0.1) || (grid.Curve as Line).Direction.IsAlmostEqualTo(-XYZ.BasisY, 0.1))
                                                               select grid).OrderBy(x => (x.Curve as Line).Origin.Y).ToList();
                        if (xGrids.Any() && yGrids.Any())
                        {
                            double oldXGridXMin = 0, oldXGridXMax = 0, oldXGridYMin = 0, oldXGridYMax = 0
                                , oldYGridXMin = 0, oldYGridXMax = 0, oldYGridYMin = 0, oldYGridYMax = 0;
                            for (int i = 0; i < xGrids.Count; i++)
                            {
                                Autodesk.Revit.DB.Grid xGrid = xGrids[i];
                                DatumPlane datum = pcColumnDoc.GetElement(xGrid.Id) as DatumPlane;
                                Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                                bool isXDir = Utilities.IsNearlyEqual((gdCrv as Line).Direction, XYZ.BasisX);
                                XYZ min = gdCrv.GetEndPoint(isXDir ? 0 : 1);
                                XYZ max = gdCrv.GetEndPoint(isXDir ? 1 : 0);
                                oldXGridXMin = i == 0 ? min.X : Math.Min(oldXGridXMin, min.X);
                                oldXGridXMax = i == 0 ? max.X : Math.Max(oldXGridXMax, max.X);
                                if (i == 0)
                                    oldXGridYMin = min.Y;
                                if (i == xGrids.Count - 1)
                                    oldXGridYMax = min.Y;
                            }
                            for (int i = 0; i < yGrids.Count; i++)
                            {
                                Autodesk.Revit.DB.Grid yGrid = yGrids[i];
                                DatumPlane datum = pcColumnDoc.GetElement(yGrid.Id) as DatumPlane;
                                Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                                bool isYDir = Utilities.IsNearlyEqual((gdCrv as Line).Direction, XYZ.BasisY);
                                XYZ min = gdCrv.GetEndPoint(isYDir ? 0 : 1);
                                XYZ max = gdCrv.GetEndPoint(isYDir ? 1 : 0);
                                oldYGridYMin = i == 0 ? min.Y : Math.Min(oldYGridYMin, min.Y);
                                oldYGridYMax = i == 0 ? max.Y : Math.Max(oldYGridYMax, max.Y);
                                if (i == 0)
                                    oldYGridXMin = min.X;
                                if (i == yGrids.Count - 1)
                                    oldYGridXMax = min.X;
                            }
                            double leftDistance = Math.Abs(oldXGridXMin - oldYGridXMin);
                            double rightDistance = Math.Abs(oldXGridXMax - oldYGridXMax);
                            double topDistance = Math.Abs(oldXGridYMax - oldYGridYMax);
                            double btmDistance = Math.Abs(oldXGridYMin - oldYGridYMin);
                            double newXGridXMin = oldXGridXMin, newXGridXMax = oldXGridXMax
                                , newXGridYMin = oldXGridYMin, newXGridYMax = oldXGridYMax
                                , newYGridXMin = oldYGridXMin, newYGridXMax = oldYGridXMax
                                , newYGridYMin = oldYGridYMin, newYGridYMax = oldYGridYMax;
                            if (leftDistance > Const.GRID_DISTANCE)
                                newXGridXMin = oldYGridXMin - Math.Min(rightDistance, Const.GRID_DISTANCE);
                            if (rightDistance > Const.GRID_DISTANCE)
                                newXGridXMax = oldYGridXMax + Math.Min(leftDistance, Const.GRID_DISTANCE);
                            if (topDistance > Const.GRID_DISTANCE)
                                newYGridYMax = oldXGridYMax + Math.Min(topDistance, Const.GRID_DISTANCE);
                            if (btmDistance > Const.GRID_DISTANCE)
                                newYGridYMin = oldXGridYMin - Math.Min(btmDistance, Const.GRID_DISTANCE);
                            bool needAdjust = false;
                            if (Utilities.IsNearlyEqual(oldXGridXMin, newXGridXMin) == false
                                || Utilities.IsNearlyEqual(oldXGridXMax, newXGridXMax) == false)
                            {
                                needAdjust = true;
                                for (int i = 0; i < xGrids.Count; i++)
                                {
                                    Autodesk.Revit.DB.Grid xGrid = xGrids[i];
                                    DatumPlane datum = pcColumnDoc.GetElement(xGrid.Id) as DatumPlane;
                                    Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                                    Line line = gdCrv as Line;
                                    bool isXDir = Utilities.IsNearlyEqual(line.Direction, XYZ.BasisX);
                                    XYZ min = gdCrv.GetEndPoint(isXDir ? 0 : 1);
                                    XYZ max = gdCrv.GetEndPoint(isXDir ? 1 : 0);
                                    Curve curve = Line.CreateBound(
                                        isXDir ? new XYZ(newXGridXMin, min.Y, min.Z) : new XYZ(newXGridXMax, max.Y, max.Z)
                                        , isXDir ? new XYZ(newXGridXMax, max.Y, max.Z) : new XYZ(newXGridXMin, min.Y, min.Z));
                                    if (xGrid.GetDatumExtentTypeInView(isXDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView) != DatumExtentType.ViewSpecific)
                                        xGrid.SetDatumExtentType(isXDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView, DatumExtentType.ViewSpecific);
                                    xGrid.SetCurveInView(DatumExtentType.ViewSpecific, keyplanView, curve);
                                }
                            }
                            if (Utilities.IsNearlyEqual(oldYGridYMin, newYGridYMin) == false
                                || Utilities.IsNearlyEqual(oldYGridYMax, newYGridYMax) == false)
                            {
                                needAdjust = true;
                                for (int i = 0; i < yGrids.Count; i++)
                                {
                                    Autodesk.Revit.DB.Grid yGrid = yGrids[i];
                                    DatumPlane datum = pcColumnDoc.GetElement(yGrid.Id) as DatumPlane;
                                    Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                                    Line line = gdCrv as Line;
                                    bool isYDir = Utilities.IsNearlyEqual(line.Direction, XYZ.BasisY);
                                    XYZ min = gdCrv.GetEndPoint(isYDir ? 0 : 1);
                                    XYZ max = gdCrv.GetEndPoint(isYDir ? 1 : 0);
                                    Curve curve = Line.CreateBound(
                                        isYDir ? new XYZ(min.X, newYGridYMin, min.Z) : new XYZ(max.X, newYGridYMax, max.Z)
                                        , isYDir ? new XYZ(max.X, newYGridYMax, max.Z) : new XYZ(min.X, newYGridYMin, min.Z));
                                    if (yGrid.GetDatumExtentTypeInView(isYDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView) != DatumExtentType.ViewSpecific)
                                        yGrid.SetDatumExtentType(isYDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView, DatumExtentType.ViewSpecific);
                                    yGrid.SetCurveInView(DatumExtentType.ViewSpecific, keyplanView, curve);
                                }
                            }
                            if (needAdjust)
                            {
                                keyplanView.CropBox = new BoundingBoxXYZ()
                                {
                                    Min = new XYZ(newXGridXMin - Const.GRID_DISTANCE, newYGridYMin - Const.GRID_DISTANCE, 0),
                                    Max = new XYZ(newXGridXMax + Const.GRID_DISTANCE, newYGridYMax + Const.GRID_DISTANCE, 0),
                                };
                                keyplanView.CropBoxActive = true;
                                keyplanView.CropBoxVisible = false;
                                ViewSheet sheet = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_SHEETNAME) as ViewSheet;
                                Viewport vp = Utilities.GetViewportOfView(pcColumnDoc, Properties.Resources.NAME_VIEWPORT_TYPENAME_NOTITLE, keyplanView, sheet);
                                if (vp != null)
                                {
                                    Outline outline = vp.GetBoxOutline();
                                    XYZ min = outline.MinimumPoint;
                                    XYZ max = outline.MaximumPoint;
                                    Element titleBlock = Utilities.GetTitleBlock(pcColumnDoc, sheet);
                                    double oldWidth = titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_WIDTH).AsDouble();
                                    double newWidth = max.X - min.X;
                                    titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_WIDTH).Set(newWidth / 2);
                                    titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_HEIGHT)?.Set(max.Y - min.Y);
                                    if (titleBlock.Pinned)
                                        titleBlock.Pinned = false;
                                    ElementTransformUtils.MoveElement(pcColumnDoc, titleBlock.Id, new XYZ(newWidth, 0, 0));
                                    titleBlock.Pinned = true;
                                    if (vp.Pinned)
                                        vp.Pinned = false;
                                    ElementTransformUtils.MoveElement(pcColumnDoc, vp.Id, new XYZ(Const.KEYPLAN_BOTTOMRIGHT_POSITION.X - max.X, 0, 0));
                                    vp.Pinned = true;
                                }
                            }
                        }
                    }
                    //*/

                    t.Commit();
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }


        /// <summary>
        /// グローバルパラメータの更新
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <returns></returns>
        bool UpdateGlobalParam(Document pcColumnDoc, PcColumnPlanColumnModel columnLeader, CommonSettingModel commonSetting)
        {
            PcColumnPlanGlobalParam globalParam = new PcColumnPlanGlobalParam(pcColumnDoc);

            return globalParam.SetAllGlobalParameter(columnLeader, commonSetting);
        }

        /// <summary>
        /// インスタンスパラメータの更新
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <param name="commonSetting"></param>
        /// <returns></returns>
        bool UpdateInstanceParam(Document pcColumnDoc, PcColumnPlanColumnModel columnLeader, CommonSettingModel commonSetting, string groupName)
        {
            PcColumnPlanInstanceParam instanceParam = new PcColumnPlanInstanceParam(pcColumnDoc);

            return instanceParam.SetInstanceParameter(columnLeader, commonSetting, groupName);
        }

        bool UpdateInstanceParam(Document pcColumnDoc, string groupName)
        {
            PcColumnPlanInstanceParam instanceParam = new PcColumnPlanInstanceParam(pcColumnDoc);

            return instanceParam.SetInstanceParameter(groupName);
        }

        /// <summary>
        /// 下レベル高さ更新
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <returns></returns>
        bool UpdateBaseLevel(Document pcColumnDoc, PcColumnPlanColumnModel columnLeader, out Level baseLevel, out Level baseElementLevel, out Level topLevel)
        {
            GetLevels(pcColumnDoc, out baseLevel, out baseElementLevel, out topLevel, out Level keyplanLevel);
            try
            {
                ViewSection rebarView = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_VIEWSECTIONNAME_REBARPLACEMENT) as ViewSection;
                List<Element> elemsOnRebarView = Utilities.GetElementListOnView(pcColumnDoc, rebarView, BuiltInCategory.OST_TextNotes);

                /*ViewSection dInnerView = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_VIEWSECTIONNAME_D_INNER) as ViewSection;
                List<Element> elemsOnDInnerView = Utilities.GetElementListOnView(pcColumnDoc, dInnerView, BuiltInCategory.OST_TextNotes);*/
                ViewSection dView = Utilities.GetViewByName(pcColumnDoc, Const.PCCOLUMNPLAN_VIEWSECTIONNAME_D) as ViewSection;
                List<Element> elemsOnDView = Utilities.GetElementListOnView(pcColumnDoc, dView, BuiltInCategory.OST_TextNotes);

                using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_UPDATE_PCCOLUMNPLAN))
                {
                    t.Start();

                    // 下レベルの高さ
                    double baseLevelElevation;
                    if (columnLeader.IsSplitTopColumn)
                    {
                        // 上層柱なら、下層柱の下端を決定した要素のオフセット
                        baseLevelElevation = -columnLeader.SplitBottomColumn.ConvertModel.BaseModel.Offset;
                    }
                    else
                    {
                        baseLevelElevation = -columnLeader.ConvertModel.BaseModel.Offset;
                    }
                    baseLevel.Elevation = baseLevelElevation;

                    string levelName = (columnLeader.Column.Document.GetElement(columnLeader.BaseLevelId) as Level).Name;


                    // 下レベルの名称(表示のみ、実レベル名称は変更しない)
                    TextNote baseLevelText = elemsOnRebarView.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_TEMP_BASELEVEL_TEXT)) as TextNote;
                    baseLevelText.Text = string.Format(Const.PCCOLUMNPLAN_LEVELNAME_FMT, levelName);

                    // 高さ移動
                    ElementTransformUtils.MoveElement(pcColumnDoc, baseLevelText.Id, new XYZ(0, 0, baseLevelElevation));


                    // 上レベルの名称(表示のみ、実レベル名称は変更しない)
                    TextNote topLevelTextRebar = elemsOnRebarView.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_TEMP_TOPLEVEL_TEXT)) as TextNote;
                    TextNote topLevelTextD = elemsOnDView.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_TEMP_TOPLEVEL_TEXT)) as TextNote;
                    string topName = string.Format(Const.PCCOLUMNPLAN_LEVELNAME_FMT, (columnLeader.Column.Document.GetElement(columnLeader.UpperLevelId) as Level).Name);
                    topLevelTextRebar.Text = topName;
                    topLevelTextD.Text = topName;

                    // 高さ移動
                    double topLevelElevation = columnLeader.UpperLevelElevation - (columnLeader.BaseLevelElevation - baseLevelElevation);
                    ElementTransformUtils.MoveElement(pcColumnDoc, topLevelTextRebar.Id, new XYZ(0, 0, topLevelElevation - Const.PCCOLUMNPLAN_TEMP_TOPLEVEL_ELEVATION));
                    ElementTransformUtils.MoveElement(pcColumnDoc, topLevelTextD.Id, new XYZ(0, 0, topLevelElevation - Const.PCCOLUMNPLAN_TEMP_TOPLEVEL_ELEVATION));

                    // 基礎レベル名称を下端の要素によって決定(表示のみ、実レベル名称は変更しない)
                    TextNote baseElementLevelTextRebar = elemsOnRebarView.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_BASELEVELNAME[0])) as TextNote;
                    TextNote baseElementLevelTextD = elemsOnDView.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_BASELEVELNAME[0])) as TextNote;

                    // 分割柱の上層なら下層柱の下端決定要素を確認
                    string baseName;
                    if (columnLeader.SplitBottomColumn != null)
                        baseName = Const.PCCOLUMNPLAN_BASELEVELNAME[(int)columnLeader.SplitBottomColumn.ConvertModel.BaseModel.BaseElemType];
                    else
                        baseName = Const.PCCOLUMNPLAN_BASELEVELNAME[(int)columnLeader.ConvertModel.BaseModel.BaseElemType];

                    baseElementLevelTextRebar.Text = baseName;
                    baseElementLevelTextD.Text = baseName;

                    // 部材図名称用のレベル名称更新
                    keyplanLevel.Name = Utilities.GetLevelNo(levelName);

                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }


            return true;
        }


        void GetLevels(Document pcColumnDoc, out Level baseLevel, out Level baseElementLevel, out Level topLevel, out Level keyplanLevel)
        {
            List<Level> levelList = Utilities.GetLevelList(pcColumnDoc, false);

            // 基準レベル取得
            baseElementLevel = levelList.Find(x => x.Name == Const.PCCOLUMNPLAN_TEMP_BASEELEMENTLEVELNAME);

            // 下レベル取得
            baseLevel = levelList.Find(x => x.Name == Const.PCCOLUMNPLAN_TEMP_BASELEVELNAME);

            // 上レベル取得
            topLevel = levelList.Find(x => x.Name == Const.PCCOLUMNPLAN_TEMP_TOPEVELNAME);

            keyplanLevel = levelList.Find(x => x.Name == Const.PCCOLUMNPLAN_TEMP_KEYPLANLEVELNAME);
        }

        /// <summary>
        /// コーナーガード更新
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <param name="cornerGuard"></param>
        /// <returns></returns>
        bool UpdateCornerGuard(Document pcColumnDoc, PcColumnPlanColumnModel columnLeader,
            AttachedPartModel cornerGuard, CommonSettingModel commonSetting,
            out FamilyInstance ab, out FamilyInstance ac, out FamilyInstance bd, out FamilyInstance cd,
            bool bUpdate)
        {
            // 打設方向から各コーナーガードの有無取得
            GetCornerGuardDirection(columnLeader, out bool bAB, out bool bAC, out bool bBD, out bool bCD);

            // 4方向のコーナーガード取得
            List<FamilyInstance> cornerGuardInstanceList = Utilities.GetFamilyInstanceList(pcColumnDoc, BuiltInCategory.OST_GenericModel, cornerGuard.FamilyName, cornerGuard.TypeName);
            ab = cornerGuardInstanceList.Find(x => x.GetTransform().BasisX.IsAlmostEqualTo(XYZ.BasisX));
            ac = cornerGuardInstanceList.Find(x => x.GetTransform().BasisX.IsAlmostEqualTo(XYZ.BasisY));
            bd = cornerGuardInstanceList.Find(x => x.GetTransform().BasisX.IsAlmostEqualTo(-XYZ.BasisY));
            cd = cornerGuardInstanceList.Find(x => x.GetTransform().BasisX.IsAlmostEqualTo(-XYZ.BasisX));

            try
            {
                using (Transaction t = new Transaction(pcColumnDoc, Properties.Resources.TRANS_UPDATE_SHOWCORNERGUARD))
                {

                    List<ElementId> delIds = new List<ElementId>();

                    if (bAB == false && ab != null)
                        delIds.Add(ab.Id);
                    if (bAC == false && ac != null)
                        delIds.Add(ac.Id);
                    if (bBD == false && bd != null)
                        delIds.Add(bd.Id);
                    if (bCD == false && cd != null)
                        delIds.Add(cd.Id);

                    t.Start();

                    pcColumnDoc.Delete(delIds);

                    // オフセットをクリアランス+下端設定
                    // 下端は編集される
                    //if (!bUpdate)
                    {
                        double bottomHeight = (columnLeader.CornerGuardBottomHeight == -1) ? commonSetting.CornerGuardBottomInnerUnit : columnLeader.CornerGuardBottomHeightInnerUnit;
                        double offset = columnLeader.MarkSetting.SlabClearanceInternalUnits + bottomHeight;
                        if (bAB)
                        {
                            ab.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);
                            ab.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bAC)
                        {
                            ac.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);
                            ac.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bBD)
                        {
                            bd.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);
                            bd.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bCD)
                        {
                            cd.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);
                            cd.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                    }

                    // 高さ設定
                    if (bUpdate == false)
                    {
                        if (bAB)
                        {
                            ab.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bAC)
                        {
                            ac.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bBD)
                        {
                            bd.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                        if (bCD)
                        {
                            cd.LookupParameter(Const.CORNERGUARD_PARAM_SIZE).Set(columnLeader.CornerGuardHeightInnerUnit);
                        }
                    }

                    t.Commit();
                }

            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }


        void GetCornerGuardDirection(PcColumnPlanColumnModel columnLeader, out bool bAB, out bool bAC, out bool bBD, out bool bCD)
        {
            bAB = false;
            bAC = false;
            bBD = false;
            bCD = false;

            // 分割柱の上層柱ならすべてOFF
            if (columnLeader.IsSplitTopColumn)
                return;

            switch (columnLeader.CastDirection)
            {
                case Const.CASTDIRECTION_TYPE.TOP:
                    // 左上=AC
                    bAC = columnLeader.CornerGuardLeftTop;
                    // 右上=AB
                    bAB = columnLeader.CornerGuardRightTop;
                    // 左下=CD
                    bCD = columnLeader.CornerGuardLeftBottom;
                    // 右下=BD
                    bBD = columnLeader.CornerGuardRightBottom;
                    break;

                case Const.CASTDIRECTION_TYPE.LEFT:
                    // 左上=AB
                    bAB = columnLeader.CornerGuardLeftTop;
                    // 右上=BD
                    bBD = columnLeader.CornerGuardRightTop;
                    // 左下=AC
                    bAC = columnLeader.CornerGuardLeftBottom;
                    // 右下=CD
                    bCD = columnLeader.CornerGuardRightBottom;
                    break;

                case Const.CASTDIRECTION_TYPE.BOTTOM:
                    // 左上=BD
                    bBD = columnLeader.CornerGuardLeftTop;
                    // 右上=CD
                    bCD = columnLeader.CornerGuardRightTop;
                    // 左下=AB
                    bAB = columnLeader.CornerGuardLeftBottom;
                    // 右下=AC
                    bAC = columnLeader.CornerGuardRightBottom;
                    break;

                case Const.CASTDIRECTION_TYPE.RIGHT:
                    // 左上=CD
                    bCD = columnLeader.CornerGuardLeftTop;
                    // 右上=AC
                    bAC = columnLeader.CornerGuardRightTop;
                    // 左下=BD
                    bBD = columnLeader.CornerGuardLeftBottom;
                    // 右下=AB
                    bAB = columnLeader.CornerGuardRightBottom;
                    break;
            }
        }

        /// <summary>
        /// 先付部品配置
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <returns></returns>
        bool PlaceInsertData(
            Document pcColumnDoc,
            PcColumnPlanGroupSaveModel group,
            PcColumnPlanColumnModel columnLeader,
            Level baseLevel,
            Level baseElementLevel,
            Level topLevel,
            RevisionDataViewModel revData,
            out List<EditInsertViewModel> pcColumnInsertList,
            out EditConductorViewModel pcColumnConductorData,
            bool bUpdate)
        {
            PcColumnPlanPlaceAttachedParts placeAttachedParts = new PcColumnPlanPlaceAttachedParts(pcColumnDoc, baseLevel, baseElementLevel, topLevel);

            return placeAttachedParts.PlaceAttachedParts(group, columnLeader, revData, out pcColumnInsertList, out pcColumnConductorData, bUpdate);
        }

        /// <summary>
        /// 寸法・タグ作成
        /// </summary>
        /// <param name="pcColumnDoc"></param>
        /// <param name="columnLeader"></param>
        /// <param name="cornerAb"></param>
        /// <param name="cornerAc"></param>
        /// <param name="cornerBd"></param>
        /// <param name="cornerCd"></param>
        /// <returns></returns>
        bool CreateDimensions(
            Document pcColumnDoc,
            PcColumnPlanColumnModel columnLeader,
            FamilyInstance cornerAb,
            FamilyInstance cornerAc,
            FamilyInstance cornerBd,
            FamilyInstance cornerCd,
            Level level,
            bool bUpdate,
            Dictionary<string, XYZ> fittingImagePosMap = null)
        {
            PcColumnPlanDimensions dimensions = new PcColumnPlanDimensions(pcColumnDoc, cornerAb, cornerAc, cornerBd, cornerCd, fittingImagePosMap, level);

            return dimensions.Execute(columnLeader, bUpdate);
        }

        bool UpdateTagPosition(Document pcColumnDoc)
        {
            PcColumnPlanUpdateTagPosition tagPosition = new PcColumnPlanUpdateTagPosition(pcColumnDoc);
            return tagPosition.Execute();
        }

        bool UpdateKeyplanBorder(Document pcColumnDoc)
        {
            Utilities.GetFamilyInstanceList(pcColumnDoc, BuiltInCategory.OST_Viewports, Properties.Resources.NAME_VIEWPORT_TYPENAME_NOTITLE);
            return true;
        }


        bool CheckCornerguardHeight(Dictionary<Level, List<FamilyInstance>> columnMap)
        {
            foreach (KeyValuePair<Level, List<FamilyInstance>> levelItem in columnMap)
            {
                if (levelItem.Value.FindAll(x =>
                    (x.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).HasValue == false
                        || x.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).AsDouble() == 0)
                    && (x.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTTOP).AsInteger() == 1
                        || x.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTTOP).AsInteger() == 1
                        || x.LookupParameter(Const.COLUMN_PARAM_CORNER_LEFTBOTTOM).AsInteger() == 1
                        || x.LookupParameter(Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM).AsInteger() == 1)).Count > 0)
                {
                    _progress.CloseProcess();

                    Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_PCCOLUMNPLAN_CORNERGUARDHEIGHT, levelItem.Key.Name));
                    return false;
                }
            }
            return true;
        }
    }
}
